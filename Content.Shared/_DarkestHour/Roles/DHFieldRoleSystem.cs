using Content.Shared.Damage;
using Content.Shared.Damage.Systems;
using Content.Shared.Hands;
using Content.Shared.Hands.Components;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Movement.Systems;
using Content.Shared.Stunnable;
using Content.Shared.Weapons.Ranged.Components;
using Content.Shared.Weapons.Ranged.Events;
using Content.Shared.Weapons.Ranged.Systems;
using Robust.Shared.Containers;
using Robust.Shared.Network;

namespace Content.Shared._DarkestHour.Roles;

/// <summary>
/// Пассивы и стойки боевых ролей (<see cref="DHFieldRoleComponent"/>): разброс оружия в руках, скорость, защита от
/// сбивания с ног, стойкость к огню, множители времени установки пулемёта и захвата ПЗРК.
/// </summary>
public sealed partial class DHFieldRoleSystem : EntitySystem
{
    [Dependency] private SharedContainerSystem _container = default!;
    [Dependency] private SharedGunSystem _gun = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private MovementSpeedModifierSystem _speed = default!;
    [Dependency] private INetManager _net = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<DHFieldRoleComponent, DidEquipHandEvent>(OnRoleEquip);
        SubscribeLocalEvent<DHFieldRoleComponent, DidUnequipHandEvent>(OnRoleUnequip);
        SubscribeLocalEvent<DHFieldRoleComponent, DamageModifyEvent>(OnDamageModify);

        SubscribeLocalEvent<DHCombatStanceComponent, ComponentStartup>(OnStanceChanged);
        SubscribeLocalEvent<DHCombatStanceComponent, ComponentShutdown>(OnStanceChanged);
        SubscribeLocalEvent<DHCombatStanceComponent, RefreshMovementSpeedModifiersEvent>(OnStanceSpeed);
        SubscribeLocalEvent<DHCombatStanceComponent, KnockDownAttemptEvent>(OnStanceKnockdown);
        SubscribeLocalEvent<DHCombatStanceComponent, DidEquipHandEvent>(OnStanceEquip);
        SubscribeLocalEvent<DHCombatStanceComponent, DidUnequipHandEvent>(OnStanceUnequip);

        SubscribeLocalEvent<DHSuppressedComponent, ComponentStartup>(OnSuppressedChanged);
        SubscribeLocalEvent<DHSuppressedComponent, ComponentShutdown>(OnSuppressedChanged);
        SubscribeLocalEvent<DHSuppressedComponent, RefreshMovementSpeedModifiersEvent>(OnSuppressedSpeed);
        SubscribeLocalEvent<DHSuppressedComponent, DidEquipHandEvent>(OnSuppressedEquip);
        SubscribeLocalEvent<DHSuppressedComponent, DidUnequipHandEvent>(OnSuppressedUnequip);

        SubscribeLocalEvent<DHHolderModifiedGunComponent, GunRefreshModifiersEvent>(OnGunRefresh);
    }

    // ---------------------------------------------------------------- API

    /// <summary>Множитель времени установки станка/гнезда пулемёта.</summary>
    public float MountDelayMultiplier(EntityUid user)
    {
        return TryComp<DHFieldRoleComponent>(user, out var role) ? role.MountDelayMultiplier : 1f;
    }

    /// <summary>Множитель времени захвата цели ПЗРК.</summary>
    public float ManpadsLockMultiplier(EntityUid user)
    {
        return TryComp<DHFieldRoleComponent>(user, out var role) ? role.ManpadsLockMultiplier : 1f;
    }

    /// <summary>Кто держит оружие в руках (если держит).</summary>
    public EntityUid? Holder(EntityUid gun)
    {
        if (!_container.TryGetContainingContainer((gun, null, null), out var container) ||
            !HasComp<HandsComponent>(container.Owner))
        {
            return null;
        }

        return container.Owner;
    }

    /// <summary>Пометить оружие в руках бойца и пересчитать его разброс.</summary>
    public void RefreshHeldGuns(EntityUid user)
    {
        if (!HasComp<HandsComponent>(user))
            return;

        foreach (var held in _hands.EnumerateHeld(user))
        {
            RefreshGun(held);
        }
    }

    /// <summary>Пересчитать скорость бойца и разброс оружия в его руках.</summary>
    public void RefreshHolder(EntityUid user)
    {
        _speed.RefreshMovementSpeedModifiers(user);
        RefreshHeldGuns(user);
    }

    private void RefreshGun(EntityUid item)
    {
        if (!HasComp<GunComponent>(item))
            return;

        // Метку ставит сервер (она сетевая); клиент только пересчитывает уже помеченное оружие.
        if (!HasComp<DHHolderModifiedGunComponent>(item))
        {
            if (_net.IsClient)
                return;

            AddComp<DHHolderModifiedGunComponent>(item);
        }

        _gun.RefreshModifiers(item);
    }

    // ---------------------------------------------------------------- роль

    private void OnRoleEquip(Entity<DHFieldRoleComponent> ent, ref DidEquipHandEvent args)
    {
        RefreshGun(args.Equipped);
    }

    private void OnRoleUnequip(Entity<DHFieldRoleComponent> ent, ref DidUnequipHandEvent args)
    {
        if (HasComp<DHHolderModifiedGunComponent>(args.Unequipped))
            _gun.RefreshModifiers(args.Unequipped);
    }

    private void OnDamageModify(Entity<DHFieldRoleComponent> ent, ref DamageModifyEvent args)
    {
        if (MathHelper.CloseTo(ent.Comp.HeatDamageMultiplier, 1f))
            return;

        var set = new DamageModifierSet();
        set.Coefficients["Heat"] = ent.Comp.HeatDamageMultiplier;
        args.Damage = DamageSpecifier.ApplyModifierSet(args.Damage, set);
    }

    // ---------------------------------------------------------------- стойка

    private void OnStanceChanged<T>(Entity<DHCombatStanceComponent> ent, ref T args)
    {
        if (TerminatingOrDeleted(ent))
            return;

        _speed.RefreshMovementSpeedModifiers(ent.Owner);
        RefreshHeldGuns(ent);
    }

    private void OnStanceSpeed(Entity<DHCombatStanceComponent> ent, ref RefreshMovementSpeedModifiersEvent args)
    {
        if (ent.Comp.LifeStage <= ComponentLifeStage.Running)
            args.ModifySpeed(ent.Comp.SpeedMultiplier, ent.Comp.SpeedMultiplier);
    }

    private void OnStanceKnockdown(Entity<DHCombatStanceComponent> ent, ref KnockDownAttemptEvent args)
    {
        if (ent.Comp.KnockdownImmune)
            args.Cancelled = true;
    }

    private void OnStanceEquip(Entity<DHCombatStanceComponent> ent, ref DidEquipHandEvent args)
    {
        RefreshGun(args.Equipped);
    }

    private void OnStanceUnequip(Entity<DHCombatStanceComponent> ent, ref DidUnequipHandEvent args)
    {
        if (HasComp<DHHolderModifiedGunComponent>(args.Unequipped))
            _gun.RefreshModifiers(args.Unequipped);
    }

    // ---------------------------------------------------------------- подавление

    private void OnSuppressedChanged<T>(Entity<DHSuppressedComponent> ent, ref T args)
    {
        if (TerminatingOrDeleted(ent))
            return;

        _speed.RefreshMovementSpeedModifiers(ent.Owner);
        RefreshHeldGuns(ent);
    }

    private void OnSuppressedSpeed(Entity<DHSuppressedComponent> ent, ref RefreshMovementSpeedModifiersEvent args)
    {
        if (ent.Comp.LifeStage <= ComponentLifeStage.Running)
            args.ModifySpeed(ent.Comp.SpeedMultiplier, ent.Comp.SpeedMultiplier);
    }

    private void OnSuppressedEquip(Entity<DHSuppressedComponent> ent, ref DidEquipHandEvent args)
    {
        RefreshGun(args.Equipped);
    }

    private void OnSuppressedUnequip(Entity<DHSuppressedComponent> ent, ref DidUnequipHandEvent args)
    {
        if (HasComp<DHHolderModifiedGunComponent>(args.Unequipped))
            _gun.RefreshModifiers(args.Unequipped);
    }

    // ---------------------------------------------------------------- оружие

    /// <summary>Итоговый множитель разброса для того, кто держит оружие.</summary>
    public float SpreadMultiplier(EntityUid user)
    {
        var k = 1f;
        if (TryComp<DHFieldRoleComponent>(user, out var role))
            k *= role.SpreadMultiplier;

        if (TryComp<DHCombatStanceComponent>(user, out var stance) && stance.LifeStage <= ComponentLifeStage.Running)
            k *= stance.SpreadMultiplier;

        if (TryComp<DHSuppressedComponent>(user, out var suppressed) && suppressed.LifeStage <= ComponentLifeStage.Running)
            k *= suppressed.SpreadMultiplier;

        return k;
    }

    private void OnGunRefresh(Entity<DHHolderModifiedGunComponent> ent, ref GunRefreshModifiersEvent args)
    {
        if (Holder(ent) is not { } holder)
            return;

        var k = SpreadMultiplier(holder);
        if (MathHelper.CloseTo(k, 1f))
            return;

        args.MinAngle *= k;
        args.MaxAngle *= k;
    }
}
