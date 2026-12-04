using System.Numerics;
using Content.Server._DarkestHour.Assault;
using Content.Server._DarkestHour.Atmos.Fire;
using Content.Server._DarkestHour.ControlPoints;
using Content.Shared._DarkestHour.Assault;
using Content.Shared._DarkestHour.Atmos.Fire;
using Content.Shared._DarkestHour.Aviation;
using Content.Shared._DarkestHour.Roles;
using Content.Shared._DarkestHour.Vehicles;
using Content.Shared.Actions;
using Content.Shared.Doors.Components;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.Popups;
using Content.Shared.Projectiles;
using Content.Shared.Weapons.Ranged.Components;
using Content.Shared.Weapons.Ranged.Events;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server._DarkestHour.Roles;

/// <summary>Пуля бойца с пассивом «пролома»: по дверям и шлюзам бьёт сильнее.</summary>
[RegisterComponent]
public sealed partial class DHBreachProjectileComponent : Component
{
    [DataField]
    public float Multiplier = 1f;
}

/// <summary>Пуля подавляющего огня: попадание подавляет цель.</summary>
[RegisterComponent]
public sealed partial class DHSuppressiveProjectileComponent : Component
{
    [ViewVariables]
    public EntityUid? Shooter;
}

/// <summary>Цель, отмеченная снайпером: подсвечена на тактической карте стороны до указанного времени.</summary>
[RegisterComponent]
public sealed partial class DHMarkedTargetComponent : Component
{
    [ViewVariables]
    public Dictionary<DHAssaultFaction, TimeSpan> Until = new();
}

/// <summary>
/// Активные способности боевых ролей (решение автора 2026-12-04): выдача действий, стойки, «Огненная стена»,
/// «Метка цели», «Воздушная тревога», подавление и пролом дверей пулями.
/// </summary>
public sealed partial class DHFieldRoleAbilitySystem : EntitySystem
{
    [Dependency] private SharedActionsSystem _actions = default!;
    [Dependency] private DHFieldRoleSystem _role = default!;
    [Dependency] private DHFireSystem _fire = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private SharedMapSystem _map = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private DHTacticalMapSystem _tacMap = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private SharedTransformSystem _transform = default!;

    private static readonly ProtoId<DHFlammableReagentPrototype> FireWallFuel = "Napalm";

    /// <summary>Подавление от одного попадания/близкого промаха, с.</summary>
    private static readonly TimeSpan SuppressTime = TimeSpan.FromSeconds(3);

    /// <summary>Радиус «близкого промаха» вокруг точки прицеливания.</summary>
    private const float NearMissRadius = 1.5f;

    private readonly HashSet<Entity<MobStateComponent>> _nearby = new();

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<DHFieldRoleComponent, ComponentStartup>(OnRoleStartup);
        SubscribeLocalEvent<DHFieldRoleComponent, ComponentShutdown>(OnRoleShutdown);
        SubscribeLocalEvent<DHFieldRoleComponent, DHCombatStanceActionEvent>(OnStanceAction);
        SubscribeLocalEvent<DHFieldRoleComponent, DHFireWallActionEvent>(OnFireWall);
        SubscribeLocalEvent<DHFieldRoleComponent, DHMarkTargetActionEvent>(OnMarkTarget);
        SubscribeLocalEvent<DHFieldRoleComponent, DHAirAlertActionEvent>(OnAirAlert);

        SubscribeLocalEvent<DHHolderModifiedGunComponent, AmmoShotEvent>(OnAmmoShot);
        SubscribeLocalEvent<DHBreachProjectileComponent, ProjectileHitEvent>(OnBreachHit);
        SubscribeLocalEvent<DHSuppressiveProjectileComponent, ProjectileHitEvent>(OnSuppressiveHit);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var now = _timing.CurTime;
        var stances = EntityQueryEnumerator<DHCombatStanceComponent>();
        while (stances.MoveNext(out var uid, out var stance))
        {
            if (stance.End <= now)
                RemCompDeferred<DHCombatStanceComponent>(uid);
        }

        var suppressed = EntityQueryEnumerator<DHSuppressedComponent>();
        while (suppressed.MoveNext(out var uid, out var comp))
        {
            if (comp.End <= now)
                RemCompDeferred<DHSuppressedComponent>(uid);
        }
    }

    // ---------------------------------------------------------------- выдача

    private void OnRoleStartup(Entity<DHFieldRoleComponent> ent, ref ComponentStartup args)
    {
        foreach (var proto in ent.Comp.Actions)
        {
            EntityUid? action = null;
            _actions.AddAction(ent, ref action, proto);
            ent.Comp.ActionEntities.Add(action);
        }

        _role.RefreshHeldGuns(ent);
    }

    private void OnRoleShutdown(Entity<DHFieldRoleComponent> ent, ref ComponentShutdown args)
    {
        foreach (var action in ent.Comp.ActionEntities)
        {
            _actions.RemoveAction(ent.Owner, action);
        }

        ent.Comp.ActionEntities.Clear();
    }

    // ---------------------------------------------------------------- стойки

    private void OnStanceAction(Entity<DHFieldRoleComponent> ent, ref DHCombatStanceActionEvent args)
    {
        if (args.Handled || !_mobState.IsAlive(ent))
            return;

        args.Handled = true;

        // Новая стойка заменяет прежнюю.
        var stance = EnsureComp<DHCombatStanceComponent>(ent);
        stance.SpeedMultiplier = args.SpeedMultiplier;
        stance.SpreadMultiplier = args.SpreadMultiplier;
        stance.DamageMultiplier = args.DamageMultiplier;
        stance.KnockdownImmune = args.KnockdownImmune;
        stance.Suppressive = args.Suppressive;
        stance.End = _timing.CurTime + TimeSpan.FromSeconds(args.Duration);
        Dirty(ent.Owner, stance);
        _role.RefreshHolder(ent);

        if (args.Popup is { } popup)
            _popup.PopupEntity(Loc.GetString(popup), ent, ent, PopupType.Medium);
    }

    // ---------------------------------------------------------------- огненная стена

    private void OnFireWall(Entity<DHFieldRoleComponent> ent, ref DHFireWallActionEvent args)
    {
        if (args.Handled || !_mobState.IsAlive(ent) || !_proto.TryIndex(FireWallFuel, out var fuel))
            return;

        var xform = Transform(ent);
        if (xform.GridUid is not { } gridUid || !TryComp<MapGridComponent>(gridUid, out var grid))
        {
            _popup.PopupEntity(Loc.GetString("dh-field-role-firewall-no-ground"), ent, ent);
            return;
        }

        args.Handled = true;

        // Направление взгляда, приведённое к стороне света, — в координатах сетки.
        var worldDir = _transform.GetWorldRotation(xform).GetCardinalDir().ToVec();
        var gridRotation = _transform.GetWorldRotation(gridUid);
        var dir = (-gridRotation).RotateVec(worldDir);
        var forward = new Vector2i((int) MathF.Round(dir.X), (int) MathF.Round(dir.Y));
        var across = new Vector2i(-forward.Y, forward.X);

        var origin = _map.TileIndicesFor(gridUid, grid, xform.Coordinates);
        var center = origin + forward * args.Distance;
        var half = args.Length / 2;
        for (var i = -half; i <= half; i++)
        {
            _fire.SpawnFire(gridUid, center + across * i, fuel, args.Duration);
        }

        _popup.PopupEntity(Loc.GetString("dh-field-role-firewall"), ent, PopupType.MediumCaution);
    }

    // ---------------------------------------------------------------- метка цели

    private void OnMarkTarget(Entity<DHFieldRoleComponent> ent, ref DHMarkTargetActionEvent args)
    {
        if (args.Handled || !TryComp<DHAssaultFighterComponent>(ent, out var own))
            return;

        var target = args.Target;
        var enemy = TryComp<DHAssaultFighterComponent>(target, out var fighter) && fighter.Faction != own.Faction ||
                    TryComp<DHVehicleComponent>(target, out var vehicle) && vehicle.Faction != own.Faction;
        if (!enemy)
        {
            _popup.PopupEntity(Loc.GetString("dh-field-role-mark-not-enemy"), ent, ent);
            return;
        }

        args.Handled = true;
        var marked = EnsureComp<DHMarkedTargetComponent>(target);
        marked.Until[own.Faction] = _timing.CurTime + TimeSpan.FromSeconds(args.Duration);
        _popup.PopupEntity(Loc.GetString("dh-field-role-mark", ("target", target)), ent, ent);
    }

    /// <summary>Отмечена ли цель для этой стороны (подсветка на тактической карте).</summary>
    public bool IsMarked(EntityUid target, DHAssaultFaction faction)
    {
        return TryComp<DHMarkedTargetComponent>(target, out var marked) &&
               marked.Until.TryGetValue(faction, out var until) && until > _timing.CurTime;
    }

    // ---------------------------------------------------------------- воздушная тревога

    private void OnAirAlert(Entity<DHFieldRoleComponent> ent, ref DHAirAlertActionEvent args)
    {
        if (args.Handled || !_mobState.IsAlive(ent) || !TryComp<DHAssaultFighterComponent>(ent, out var own))
            return;

        args.Handled = true;

        var count = 0;
        var aircraft = EntityQueryEnumerator<DHAircraftComponent>();
        while (aircraft.MoveNext(out var plane))
        {
            if (plane.State is DHAircraftState.Airborne or DHAircraftState.Returning or DHAircraftState.Pass)
                count++;
        }

        var dropships = EntityQueryEnumerator<DHDropshipComponent>();
        while (dropships.MoveNext(out var ship))
        {
            if (ship.State == DHDropshipState.InFlight)
                count++;
        }

        _tacMap.SetAirAlert(own.Faction, _timing.CurTime + TimeSpan.FromSeconds(args.Duration));

        var message = count > 0
            ? Loc.GetString("dh-field-role-air-alert", ("count", count))
            : Loc.GetString("dh-field-role-air-alert-clear");
        var popup = count > 0 ? PopupType.LargeCaution : PopupType.Medium;

        var xform = Transform(ent);
        var position = _transform.GetWorldPosition(xform);
        var fighters = EntityQueryEnumerator<DHAssaultFighterComponent, TransformComponent>();
        while (fighters.MoveNext(out var uid, out var fighter, out var fighterXform))
        {
            if (fighter.Faction != own.Faction || fighterXform.MapID != xform.MapID ||
                Vector2.Distance(_transform.GetWorldPosition(fighterXform), position) > args.WarnRange)
            {
                continue;
            }

            _popup.PopupEntity(message, uid, uid, popup);
        }
    }

    // ---------------------------------------------------------------- пули

    private void OnAmmoShot(Entity<DHHolderModifiedGunComponent> ent, ref AmmoShotEvent args)
    {
        if (_role.Holder(ent) is not { } holder)
            return;

        TryComp<DHCombatStanceComponent>(holder, out var stance);
        TryComp<DHFieldRoleComponent>(holder, out var role);

        var damage = stance?.DamageMultiplier ?? 1f;
        var breach = role?.DoorDamageMultiplier ?? 1f;
        var suppressive = stance?.Suppressive ?? false;

        foreach (var projectile in args.FiredProjectiles)
        {
            if (!TryComp<ProjectileComponent>(projectile, out var comp))
                continue;

            if (!MathHelper.CloseTo(damage, 1f))
                comp.Damage = comp.Damage * damage;

            if (breach > 1f)
                EnsureComp<DHBreachProjectileComponent>(projectile).Multiplier = breach;

            if (suppressive)
                EnsureComp<DHSuppressiveProjectileComponent>(projectile).Shooter = holder;
        }

        // Близкие промахи: противник у точки прицеливания тоже прижат к земле.
        if (suppressive && TryComp<GunComponent>(ent, out var gun) && gun.ShootCoordinates is { } aim)
        {
            var mapAim = _transform.ToMapCoordinates(aim);
            _nearby.Clear();
            _lookup.GetEntitiesInRange(mapAim, NearMissRadius, _nearby, LookupFlags.Dynamic);
            foreach (var mob in _nearby)
            {
                Suppress(mob, holder);
            }
        }
    }

    private void OnBreachHit(Entity<DHBreachProjectileComponent> ent, ref ProjectileHitEvent args)
    {
        if (HasComp<DoorComponent>(args.Target))
            args.Damage *= ent.Comp.Multiplier;
    }

    private void OnSuppressiveHit(Entity<DHSuppressiveProjectileComponent> ent, ref ProjectileHitEvent args)
    {
        Suppress(args.Target, ent.Comp.Shooter);
    }

    /// <summary>Подавить противника стрелка на несколько секунд (своих не трогает).</summary>
    public void Suppress(EntityUid target, EntityUid? shooter)
    {
        if (target == shooter || !HasComp<MobStateComponent>(target) || !_mobState.IsAlive(target))
            return;

        if (shooter is { } source &&
            TryComp<DHAssaultFighterComponent>(source, out var own) &&
            TryComp<DHAssaultFighterComponent>(target, out var other) &&
            own.Faction == other.Faction)
        {
            return;
        }

        var end = _timing.CurTime + SuppressTime;
        if (TryComp<DHSuppressedComponent>(target, out var suppressed))
        {
            suppressed.End = end;
            return;
        }

        suppressed = new DHSuppressedComponent { End = end };
        AddComp(target, suppressed);
        Dirty(target, suppressed);
        _popup.PopupEntity(Loc.GetString("dh-field-role-suppressed"), target, target, PopupType.SmallCaution);
    }
}
