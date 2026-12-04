using System.Numerics;
using Content.Server.Weapons.Ranged.Systems;
using Content.Shared._DarkestHour.Structures;
using Content.Shared._DarkestHour.Weapons.Ranged.Grenades;
using Content.Shared.Containers.ItemSlots;
using Content.Shared.Popups;
using Content.Shared.Projectiles;
using Content.Shared.Trigger;
using Content.Shared.Trigger.Systems;
using Content.Shared.Weapons.Ranged.Components;
using Content.Shared.Weapons.Ranged.Events;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Map;
using Robust.Shared.Physics.Components;

namespace Content.Server._DarkestHour.Weapons.Grenades;

/// <summary>
/// Гранаты в полёте (решение автора 2026-12-04): взведение после <see cref="DHGrenadeShellComponent.ArmDistance"/>,
/// подрыв при попадании или в воздухе на дальности клика (40-мм), предел дальности; выстрел из подствольника;
/// кумулятивная струя ручной ПТ-гранаты. Эффекты гранаты — обычные «по срабатыванию» компоненты с ключом timer.
/// </summary>
public sealed partial class DHGrenadeShellSystem : EntitySystem
{
    private const string TimerKey = "timer";

    [Dependency] private GunSystem _gun = default!;
    [Dependency] private ItemSlotsSystem _slots = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private TriggerSystem _trigger = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<DHGrenadeShellComponent, MapInitEvent>(OnShellInit);
        SubscribeLocalEvent<DHGrenadeShellComponent, ProjectileHitEvent>(OnShellHit);
        SubscribeLocalEvent<DHGrenadeLauncherComponent, AmmoShotEvent>(OnLauncherShot);
        SubscribeLocalEvent<DHUnderbarrelComponent, DHUnderbarrelFireEvent>(OnUnderbarrelFire);
        SubscribeLocalEvent<DHAntiArmorJetOnTriggerComponent, TriggerEvent>(OnJetTrigger);
    }

    private void OnShellInit(Entity<DHGrenadeShellComponent> ent, ref MapInitEvent args)
    {
        ent.Comp.Origin ??= _transform.GetWorldPosition(ent);
    }

    /// <summary>Гранатомёт: подрыв в воздухе на дальности, куда целились.</summary>
    private void OnLauncherShot(Entity<DHGrenadeLauncherComponent> ent, ref AmmoShotEvent args)
    {
        if (!TryComp<GunComponent>(ent, out var gun) || gun.ShootCoordinates is not { } target)
            return;

        var to = _transform.ToMapCoordinates(target).Position;
        foreach (var projectile in args.FiredProjectiles)
        {
            if (!TryComp<DHGrenadeShellComponent>(projectile, out var shell))
                continue;

            var from = _transform.GetWorldPosition(projectile);
            shell.Origin = from;
            shell.BurstDistance = Math.Clamp(Vector2.Distance(from, to), shell.ArmDistance, Math.Min(shell.MaxRange, ent.Comp.MaxRange));
        }
    }

    private float Traveled(EntityUid uid, DHGrenadeShellComponent shell)
    {
        return shell.Origin is { } origin ? Vector2.Distance(_transform.GetWorldPosition(uid), origin) : 0f;
    }

    private void OnShellHit(Entity<DHGrenadeShellComponent> ent, ref ProjectileHitEvent args)
    {
        if (ent.Comp.Done)
            return;

        // Не взвелась — осечка: снаряд просто бьёт и пропадает.
        if (Traveled(ent, ent.Comp) < ent.Comp.ArmDistance)
        {
            ent.Comp.Done = true;
            return;
        }

        Detonate(ent, args.Shooter);
    }

    private void Detonate(Entity<DHGrenadeShellComponent> ent, EntityUid? user)
    {
        ent.Comp.Done = true;
        _trigger.Trigger(ent, user, TimerKey);
        QueueDel(ent);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var query = EntityQueryEnumerator<DHGrenadeShellComponent>();
        while (query.MoveNext(out var uid, out var shell))
        {
            if (shell.Done || shell.Origin == null)
                continue;

            var traveled = Traveled(uid, shell);
            var limit = shell.BurstDistance ?? shell.MaxRange;
            if (traveled >= limit)
                Detonate((uid, shell), CompOrNull<ProjectileComponent>(uid)?.Shooter);
        }
    }

    #region Подствольник

    private void OnUnderbarrelFire(Entity<DHUnderbarrelComponent> ent, ref DHUnderbarrelFireEvent args)
    {
        if (args.Handled)
            return;

        var user = args.Performer;
        var gun = Transform(ent).ParentUid;
        if (!_slots.TryGetSlot(gun, ent.Comp.Slot, out var slot) || slot.Item is not { } grenade ||
            !TryComp<CartridgeAmmoComponent>(grenade, out var cartridge))
        {
            _popup.PopupEntity(Loc.GetString("dh-underbarrel-empty"), user, user);
            return;
        }

        var from = _transform.GetMapCoordinates(user);
        var to = _transform.ToMapCoordinates(args.Target);
        var offset = to.Position - from.Position;
        if (from.MapId != to.MapId || offset.LengthSquared() < 0.25f)
            return;

        args.Handled = true;
        var direction = Vector2.Normalize(offset);
        var projectile = Spawn(cartridge.Prototype, new MapCoordinates(from.Position + direction * 0.6f, from.MapId));
        if (TryComp<DHGrenadeShellComponent>(projectile, out var shell))
        {
            shell.Origin = from.Position;
            shell.BurstDistance = Math.Clamp(offset.Length(), shell.ArmDistance, Math.Min(shell.MaxRange, ent.Comp.MaxRange));
        }

        var velocity = TryComp<PhysicsComponent>(user, out var body) ? body.LinearVelocity : Vector2.Zero;
        _gun.ShootProjectile(projectile, direction, velocity, gun, user, ent.Comp.Speed);
        _audio.PlayPvs(ent.Comp.Sound, user);
        QueueDel(grenade);
    }

    #endregion

    #region Ручная ПТ-граната

    private void OnJetTrigger(Entity<DHAntiArmorJetOnTriggerComponent> ent, ref TriggerEvent args)
    {
        if (args.Key != null && !ent.Comp.KeysIn.Contains(args.Key))
            return;

        var coords = _transform.GetMapCoordinates(ent);
        EntityUid? best = null;
        var bestDistance = float.MaxValue;
        foreach (var vehicle in _lookup.GetEntitiesInRange<DHFortifiedComponent>(coords, ent.Comp.Range))
        {
            if (vehicle.Comp.VehicleClass == null)
                continue;

            var distance = Vector2.Distance(_transform.GetWorldPosition(vehicle), coords.Position);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = vehicle;
            }
        }

        if (best is not { } target)
            return;

        var offset = _transform.GetWorldPosition(target) - coords.Position;
        var direction = offset.LengthSquared() > 0.0001f ? Vector2.Normalize(offset) : new Vector2(0f, -1f);
        var jet = Spawn(ent.Comp.Jet, new MapCoordinates(coords.Position - direction * 0.4f, coords.MapId));
        _gun.ShootProjectile(jet, direction, Vector2.Zero, ent, args.User, 30f);
    }

    #endregion
}
