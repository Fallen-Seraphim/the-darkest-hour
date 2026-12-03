using System.Numerics;
using Content.Server._DarkestHour.Assault;
using Content.Shared._DarkestHour.Assault;
using Content.Shared._DarkestHour.Recon;
using Content.Shared._DarkestHour.Vehicles;
using Content.Shared.Interaction.Events;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.Popups;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Physics.Components;
using Robust.Shared.Player;
using Robust.Shared.Timing;

namespace Content.Server._DarkestHour.Recon;

/// <summary>
/// Карманный сканер (решение автора 2026-12-03, вместо детектора движения): включённый в руках или на поясе раз в
/// пару секунд показывает владельцу направление на ближайший контакт и силу сигнала (стоящего слышно слабее
/// идущего), а на тактическую карту стороны — сектор «контакт в эту сторону, ~N м». Скрытых маскировкой не видит,
/// работающее поле или глушилку чувствует как «аномалию». Включённый сам светится для перехвата противника.
/// </summary>
public sealed partial class DHPocketScannerSystem : EntitySystem
{
    [Dependency] private SharedAppearanceSystem _appearance = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private DHCamoFieldSystem _fields = default!;
    [Dependency] private DHElectronicWarfareSystem _ew = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private SharedTransformSystem _transform = default!;

    private static readonly SoundSpecifier ToggleSound = new SoundPathSpecifier("/Audio/Machines/quickbeep.ogg");
    private static readonly SoundSpecifier PingSound = new SoundPathSpecifier("/Audio/Machines/beep.ogg");

    /// <summary>Стоящего сканер «слышит» слабее идущего.</summary>
    private const float StillFactor = 0.6f;

    private const float MovingSpeed = 0.3f;

    /// <summary>Отметка сканера на тактической карте стороны.</summary>
    public sealed class Bearing
    {
        public DHAssaultFaction Side;
        public EntityUid Holder;
        public EntityUid Map;
        public Vector2 From;
        public float Angle;
        public int Distance;
        public TimeSpan Until;
    }

    private readonly List<Bearing> _bearings = new();

    public IReadOnlyList<Bearing> Bearings => _bearings;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<DHPocketScannerComponent, UseInHandEvent>(OnUse);
    }

    private void OnUse(Entity<DHPocketScannerComponent> ent, ref UseInHandEvent args)
    {
        if (args.Handled)
            return;

        args.Handled = true;
        SetActive(ent, !ent.Comp.Active);
        _popup.PopupEntity(Loc.GetString(ent.Comp.Active ? "dh-pocket-scanner-on" : "dh-pocket-scanner-off"),
            args.User, args.User);
    }

    public void SetActive(Entity<DHPocketScannerComponent> ent, bool active)
    {
        if (ent.Comp.Active == active)
            return;

        ent.Comp.Active = active;
        Dirty(ent);
        _appearance.SetData(ent.Owner, DHPocketScannerVisuals.Active, active);
        _audio.PlayPvs(ToggleSound, ent.Owner);
    }

    /// <summary>Включённые сканеры в руках или на поясе живых: (носитель, где он).</summary>
    public IEnumerable<(EntityUid Holder, Vector2 Position)> ActiveScanners()
    {
        var query = EntityQueryEnumerator<DHPocketScannerComponent, TransformComponent>();
        while (query.MoveNext(out _, out var scanner, out var xform))
        {
            var holder = xform.ParentUid;
            if (scanner.Active && holder.IsValid() && HasComp<MobStateComponent>(holder))
                yield return (holder, _transform.GetWorldPosition(holder));
        }
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var now = _timing.CurTime;
        _bearings.RemoveAll(b => b.Until <= now);

        var query = EntityQueryEnumerator<DHPocketScannerComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var scanner, out var xform))
        {
            if (!scanner.Active || now < scanner.NextScan)
                continue;

            scanner.NextScan = now + scanner.Interval;

            // Работает в руках или на поясе: родитель — живой игрок (или ИИ брони).
            var holder = xform.ParentUid;
            if (!TryComp<ActorComponent>(holder, out var actor))
                continue;

            var center = _transform.GetMapCoordinates(holder);
            var side = TryComp<DHAssaultFighterComponent>(holder, out var own) ? own.Faction : (DHAssaultFaction?) null;

            Vector2? best = null;
            var bestDistance = float.MaxValue;
            var bestStrength = 0f;
            var anomaly = false;

            void Consider(Vector2 position, float distance, float factor, bool isAnomaly)
            {
                if (distance >= bestDistance)
                    return;

                bestDistance = distance;
                best = position;
                bestStrength = Math.Clamp((1f - distance / scanner.Range) * factor, 0.05f, 1f);
                anomaly = isAnomaly;
            }

            foreach (var mob in _lookup.GetEntitiesInRange<MobStateComponent>(center, scanner.Range))
            {
                var target = mob.Owner;
                if (target == holder || !_mobState.IsAlive(target, mob.Comp) || HasComp<DHCamoHiddenComponent>(target))
                    continue;

                // Свои не в счёт; вне «Штурма» (сторон нет) — любой, кроме того, на ком сканер (ИИ брони — на носителе).
                if (TryComp<DHAssaultFighterComponent>(target, out var fighter) ? fighter.Faction == side && side != null
                        : side != null)
                {
                    continue;
                }

                var position = _transform.GetWorldPosition(target);
                var distance = Vector2.Distance(position, center.Position);
                if (distance < 0.5f)
                    continue;

                var moving = TryComp<PhysicsComponent>(target, out var physics) &&
                             physics.LinearVelocity.Length() >= MovingSpeed;
                Consider(position, distance, moving ? 1f : StillFactor, false);
            }

            foreach (var vehicle in _lookup.GetEntitiesInRange<DHVehicleComponent>(center, scanner.Range))
            {
                if (side != null && vehicle.Comp.Faction == side || HasComp<DHCamoHiddenComponent>(vehicle))
                    continue;

                var position = _transform.GetWorldPosition(vehicle);
                Consider(position, Vector2.Distance(position, center.Position), 1.2f, false);
            }

            if (_ew.Ground(xform.MapUid) is { } ground)
            {
                foreach (var field in _fields.Fields)
                {
                    if (field.Ground != ground)
                        continue;

                    var distance = MathF.Max(0f, Vector2.Distance(field.Position, center.Position) - field.Radius);
                    if (distance < scanner.Range)
                        Consider(field.Position, distance, 0.8f, true);
                }
            }

            if (best is not { } found)
                continue;

            var direction = found - center.Position;
            RaiseNetworkEvent(new DHPocketScanEvent(direction, bestStrength, (int) MathF.Round(bestDistance), anomaly),
                actor.PlayerSession);
            _audio.PlayEntity(PingSound, Filter.SinglePlayer(actor.PlayerSession), uid, false,
                AudioParams.Default.WithVolume(-14f + 10f * bestStrength));

            if (side is { } faction && xform.MapUid is { } map && !anomaly)
            {
                _bearings.RemoveAll(b => b.Holder == holder);
                _bearings.Add(new Bearing
                {
                    Side = faction,
                    Holder = holder,
                    Map = map,
                    From = center.Position,
                    Angle = MathF.Atan2(direction.Y, direction.X),
                    Distance = (int) MathF.Round(bestDistance),
                    Until = now + scanner.Interval * 2,
                });
            }
        }
    }
}
