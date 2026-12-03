using System.Numerics;
using Content.Server._DarkestHour.Assault;
using Content.Shared._DarkestHour.Levels;
using Content.Shared._DarkestHour.Recon;
using Content.Shared.DoAfter;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction;
using Content.Shared.Interaction.Events;
using Content.Shared.Popups;
using Content.Shared.Power.EntitySystems;
using Content.Shared.PowerCell;
using Content.Shared.Verbs;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Map.Components;
using Robust.Shared.Timing;

namespace Content.Server._DarkestHour.Recon;

/// <summary>
/// Генератор маскировочного поля и ЭМ-глушилка (решения автора 2026-12-03): развернуть в руке (~5 с), включить и
/// выключить нажатием, мощность — альтернативным действием, свернуть — тоже. Включённый тратит батарею; села —
/// выключается. Чужой генератор можно выключить и забрать. Действующие поля — <see cref="Fields"/>.
/// </summary>
public sealed partial class DHCamoFieldSystem : EntitySystem
{
    [Dependency] private SharedAppearanceSystem _appearance = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedBatterySystem _battery = default!;
    [Dependency] private SharedDoAfterSystem _doAfter = default!;
    [Dependency] private DHElectronicWarfareSystem _ew = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedMapSystem _map = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private PowerCellSystem _powerCell = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private DHZLevelSystem _zLevels = default!;

    private static readonly SoundSpecifier ToggleSound = new SoundPathSpecifier("/Audio/Machines/quickbeep.ogg");

    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(1);
    private TimeSpan _nextUpdate;

    /// <summary>Действующее поле (или глушилка).</summary>
    public sealed class Field
    {
        public EntityUid Generator;
        public EntityUid Ground;
        public int Level;
        public Vector2 Position;
        public float Radius;
        public bool Jammer;
        public DHCamoFieldPower Power;

        /// <summary>Пробито точечным сканом: сейчас ничего не прячет.</summary>
        public bool Breached;
    }

    private readonly List<Field> _fields = new();

    /// <summary>Работающие генераторы и глушилки (обновляется раз в секунду).</summary>
    public IReadOnlyList<Field> Fields => _fields;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<DHCamoFieldGeneratorComponent, UseInHandEvent>(OnUseInHand);
        SubscribeLocalEvent<DHCamoFieldGeneratorComponent, DHCamoFieldDeployDoAfterEvent>(OnDeployed);
        SubscribeLocalEvent<DHCamoFieldGeneratorComponent, DHCamoFieldFoldDoAfterEvent>(OnFolded);
        SubscribeLocalEvent<DHCamoFieldGeneratorComponent, ActivateInWorldEvent>(OnActivate);
        SubscribeLocalEvent<DHCamoFieldGeneratorComponent, GetVerbsEvent<AlternativeVerb>>(OnVerbs);
    }

    #region Развернуть, свернуть, включить

    private void OnUseInHand(Entity<DHCamoFieldGeneratorComponent> ent, ref UseInHandEvent args)
    {
        if (args.Handled || ent.Comp.Deployed)
            return;

        args.Handled = true;
        _doAfter.TryStartDoAfter(new DoAfterArgs(EntityManager, args.User, ent.Comp.DeployTime,
            new DHCamoFieldDeployDoAfterEvent(), ent, used: ent)
        {
            BreakOnMove = true,
            NeedHand = true,
        });
    }

    private void OnDeployed(Entity<DHCamoFieldGeneratorComponent> ent, ref DHCamoFieldDeployDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled || ent.Comp.Deployed)
            return;

        var user = args.User;
        var userXform = Transform(user);
        if (userXform.GridUid is not { } grid || !TryComp<MapGridComponent>(grid, out var gridComp))
        {
            _popup.PopupEntity(Loc.GetString("dh-camo-field-no-ground"), user, user);
            return;
        }

        args.Handled = true;
        var coordinates = _map.GridTileToLocal(grid, gridComp, _map.TileIndicesFor(grid, gridComp, userXform.Coordinates));
        _hands.TryDrop(user, ent.Owner, coordinates, checkActionBlocker: false);
        _transform.SetCoordinates(ent.Owner, coordinates);
        _transform.AnchorEntity(ent.Owner, Transform(ent));

        ent.Comp.Deployed = true;
        Dirty(ent);
        _popup.PopupEntity(Loc.GetString(ent.Comp.Jammer ? "dh-jammer-deployed" : "dh-camo-field-deployed",
            ("user", user)), ent.Owner, PopupType.Small);
        SetActive(ent, true, user);
    }

    private void OnFolded(Entity<DHCamoFieldGeneratorComponent> ent, ref DHCamoFieldFoldDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled || !ent.Comp.Deployed)
            return;

        args.Handled = true;
        SetActive(ent, false, null);
        ent.Comp.Deployed = false;
        ent.Comp.Breach = 0f;
        Dirty(ent);
        _transform.Unanchor(ent.Owner, Transform(ent));
        _hands.PickupOrDrop(args.User, ent.Owner);
    }

    private void OnActivate(Entity<DHCamoFieldGeneratorComponent> ent, ref ActivateInWorldEvent args)
    {
        if (args.Handled || !args.Complex || !ent.Comp.Deployed)
            return;

        args.Handled = true;
        SetActive(ent, !ent.Comp.Active, args.User);
    }

    private void OnVerbs(Entity<DHCamoFieldGeneratorComponent> ent, ref GetVerbsEvent<AlternativeVerb> args)
    {
        if (!args.CanAccess || !args.CanInteract || args.Hands == null)
            return;

        var user = args.User;
        if (!ent.Comp.Jammer)
        {
            var next = ent.Comp.Power switch
            {
                DHCamoFieldPower.Low => DHCamoFieldPower.Medium,
                DHCamoFieldPower.Medium => DHCamoFieldPower.High,
                _ => DHCamoFieldPower.Low,
            };

            args.Verbs.Add(new AlternativeVerb
            {
                Text = Loc.GetString("dh-camo-field-power-verb",
                    ("power", Loc.GetString("dh-camo-field-power-" + next.ToString().ToLowerInvariant()))),
                Priority = 1,
                Act = () =>
                {
                    ent.Comp.Power = next;
                    ent.Comp.Breach = 0f;
                    Dirty(ent);
                    _audio.PlayPvs(ToggleSound, ent.Owner);
                    _popup.PopupEntity(Loc.GetString("dh-camo-field-power-set",
                        ("power", Loc.GetString("dh-camo-field-power-" + next.ToString().ToLowerInvariant()))), ent.Owner, user);
                },
            });
        }

        if (!ent.Comp.Deployed)
            return;

        args.Verbs.Add(new AlternativeVerb
        {
            Text = Loc.GetString(ent.Comp.Active ? "dh-camo-field-off-verb" : "dh-camo-field-on-verb"),
            Priority = 2,
            Act = () => SetActive(ent, !ent.Comp.Active, user),
        });

        args.Verbs.Add(new AlternativeVerb
        {
            Text = Loc.GetString("dh-camo-field-fold-verb"),
            Act = () => _doAfter.TryStartDoAfter(new DoAfterArgs(EntityManager, user, ent.Comp.FoldTime,
                new DHCamoFieldFoldDoAfterEvent(), ent, target: ent)
            {
                BreakOnMove = true,
                NeedHand = true,
            }),
        });
    }

    public void SetActive(Entity<DHCamoFieldGeneratorComponent> ent, bool active, EntityUid? user)
    {
        var prefix = ent.Comp.Jammer ? "dh-jammer" : "dh-camo-field";
        if (active && !ent.Comp.Deployed)
            return;

        if (active && !HasCharge(ent))
        {
            if (user is { } who)
                _popup.PopupEntity(Loc.GetString(prefix + "-no-battery"), ent.Owner, who);
            return;
        }

        if (ent.Comp.Active == active)
            return;

        ent.Comp.Active = active;
        if (!active)
            ent.Comp.Breach = 0f;
        else if (user is { } owner && TryComp<DHAssaultFighterComponent>(owner, out var fighter))
            ent.Comp.Faction = fighter.Faction;
        Dirty(ent);
        _appearance.SetData(ent.Owner, DHCamoFieldVisuals.Active, active);
        _audio.PlayPvs(ToggleSound, ent.Owner);
        if (user is { } u)
            _popup.PopupEntity(Loc.GetString(prefix + (active ? "-on" : "-off")), ent.Owner, u);
    }

    private bool HasCharge(Entity<DHCamoFieldGeneratorComponent> ent)
    {
        return _powerCell.TryGetBatteryFromSlot(ent.Owner, out var battery) &&
               _battery.GetCharge(battery.Value.AsNullable()) >= ent.Comp.DrawRate;
    }

    #endregion

    #region Пробитие

    /// <summary>Пробить поле: <see cref="DHCamoFieldGeneratorComponent.BreachedTime"/> оно ничего не прячет.</summary>
    public void SetBreached(EntityUid generator)
    {
        if (!TryComp<DHCamoFieldGeneratorComponent>(generator, out var comp))
            return;

        comp.Breach = 0f;
        comp.BreachedUntil = _timing.CurTime + comp.BreachedTime;
        Dirty(generator, comp);
    }

    #endregion

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var now = _timing.CurTime;
        if (now < _nextUpdate)
            return;

        _nextUpdate = now + Interval;
        _fields.Clear();

        var seconds = (float) Interval.TotalSeconds;
        var query = EntityQueryEnumerator<DHCamoFieldGeneratorComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var comp, out var xform))
        {
            if (comp.BreachedUntil is { } until && until <= now)
            {
                comp.BreachedUntil = null;
                Dirty(uid, comp);
            }

            if (!comp.Active)
                continue;

            // Сорвали с места или сунули в рюкзак — выключается.
            if (!comp.Deployed || !xform.Anchored)
            {
                comp.Deployed = xform.Anchored && comp.Deployed;
                SetActive((uid, comp), false, null);
                continue;
            }

            if (!_powerCell.TryGetBatteryFromSlot(uid, out var battery) ||
                _battery.GetCharge(battery.Value.AsNullable()) < comp.DrawRate * seconds)
            {
                SetActive((uid, comp), false, null);
                _popup.PopupEntity(Loc.GetString(comp.Jammer ? "dh-jammer-depleted" : "dh-camo-field-depleted"), uid,
                    PopupType.SmallCaution);
                continue;
            }

            _battery.UseCharge(battery.Value.AsNullable(), comp.DrawRate * seconds);

            if (_ew.Ground(xform.MapUid) is not { } ground)
                continue;

            _fields.Add(new Field
            {
                Generator = uid,
                Ground = ground,
                Level = _zLevels.TryGetLevel(xform.MapUid, out var level) ? level.Level : 0,
                Position = _transform.GetWorldPosition(xform),
                Radius = comp.Radius,
                Jammer = comp.Jammer,
                Power = comp.Power,
                Breached = comp.BreachedUntil != null,
            });
        }
    }

    /// <summary>
    /// Прячущее поле над точкой (своего и соседних Z-уровней), не пробитое. Глушилки не прячут.
    /// </summary>
    public Field? Covering(EntityUid ground, int level, Vector2 position)
    {
        foreach (var field in _fields)
        {
            if (!field.Jammer && !field.Breached && field.Ground == ground && Math.Abs(field.Level - level) <= 1 &&
                Vector2.Distance(field.Position, position) <= field.Radius)
            {
                return field;
            }
        }

        return null;
    }

    /// <summary>Глушилка над точкой (скан здесь видит только помехи).</summary>
    public Field? JammerAt(EntityUid ground, int level, Vector2 position)
    {
        foreach (var field in _fields)
        {
            if (field.Jammer && field.Ground == ground && Math.Abs(field.Level - level) <= 1 &&
                Vector2.Distance(field.Position, position) <= field.Radius)
            {
                return field;
            }
        }

        return null;
    }
}
