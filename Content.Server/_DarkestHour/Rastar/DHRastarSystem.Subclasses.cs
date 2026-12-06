using System.Linq;
using System.Numerics;
using Content.Shared._DarkestHour.Rastar;
using Content.Shared._DarkestHour.Movement;
using Content.Shared._DarkestHour.Roles;
using Content.Shared.Damage;
using Content.Shared.Damage.Systems;
using Content.Shared.Mobs.Components;
using Content.Shared.Movement.Systems;
using Content.Shared.Popups;
using Content.Shared.Weapons.Melee;
using Content.Shared.Weapons.Melee.Events;
using Robust.Shared.GameStates;
using Robust.Shared.Map;
using Robust.Shared.Physics.Events;
using Robust.Shared.Prototypes;

namespace Content.Server._DarkestHour.Rastar;

[RegisterComponent, AutoGenerateComponentPause]
public sealed partial class DHRastarGuardComponent : Component
{
    [AutoPausedField]
    public TimeSpan Until;
}

[RegisterComponent, AutoGenerateComponentPause]
public sealed partial class DHRastarBreachComponent : Component
{
    [AutoPausedField]
    public TimeSpan Until;
}

public sealed partial class DHRastarSystem
{
    private readonly HashSet<Entity<MobStateComponent>> _subclassTargets = new();
    private readonly HashSet<Entity<DHRastarSourceComponent>> _subclassSources = new();
    private static readonly EntProtoId ParalyzingSpitAction = "DHActionRastarSpitParalyzing";
    private static readonly EntProtoId CausticSpitAction = "DHActionRastarSpitCaustic";
    private static readonly EntProtoId HunterMarkAction = "DHActionRastarHunterMark";
    private static readonly EntProtoId BreachAction = "DHActionRastarBreach";

    private void InitializeSubclasses()
    {
        SubscribeLocalEvent<DHRastarGuardComponent, DamageModifyEvent>(OnGuardDamage);
        SubscribeLocalEvent<DHRastarPheromoneBuffComponent, DamageModifyEvent>(OnPheromoneDamage);
        SubscribeLocalEvent<MeleeWeaponComponent, MeleeHitEvent>(OnPheromoneMeleeHit);
        SubscribeLocalEvent<DHRastarPheromoneBuffComponent, RefreshMovementSpeedModifiersEvent>(OnPheromoneSpeed);
        SubscribeLocalEvent<DHRastarBreachComponent, StartCollideEvent>(OnBreachCollision);
    }

    private void AddSubclassAction(Entity<DHRastarEvolutionComponent> ent)
    {
        EntProtoId? action = (ent.Comp.Form, ent.Comp.Upgrade) switch
        {
            (DHRastarForm.Ram, DHRastarUpgrade.Power) => "DHActionRastarBrute",
            (DHRastarForm.Ram, DHRastarUpgrade.Resilience) => "DHActionRastarGuardian",
            (DHRastarForm.Hunter, DHRastarUpgrade.Power) => "DHActionRastarTrapper",
            (DHRastarForm.Hunter, DHRastarUpgrade.Resilience) => "DHActionRastarTracker",
            (DHRastarForm.Sprayer, DHRastarUpgrade.Power) => "DHActionRastarArtillery",
            (DHRastarForm.Sprayer, DHRastarUpgrade.Resilience) => "DHActionRastarPoisoner",
            (DHRastarForm.Sporebearer, DHRastarUpgrade.Power) => "DHActionRastarHealer",
            (DHRastarForm.Sporebearer, DHRastarUpgrade.Resilience) => "DHActionRastarGardener",
            _ => null,
        };
        if (action is { } id)
            _actions.AddAction(ent, id);

        switch ((ent.Comp.Form, ent.Comp.Upgrade))
        {
            case (DHRastarForm.Ram, DHRastarUpgrade.Power):
                _actions.AddAction(ent, BreachAction);
                break;
            case (DHRastarForm.Hunter, DHRastarUpgrade.Power):
                _actions.AddAction(ent, ParalyzingSpitAction);
                break;
            case (DHRastarForm.Hunter, DHRastarUpgrade.Resilience):
                _actions.AddAction(ent, CausticSpitAction);
                _actions.AddAction(ent, HunterMarkAction);
                break;
            case (DHRastarForm.Sprayer, DHRastarUpgrade.Power):
                ReplaceSpitAction(ent.Owner, "DHActionRastarSpitInfective", "DHActionRastarSpitCaustic");
                break;
            case (DHRastarForm.Sprayer, DHRastarUpgrade.Resilience):
                ReplaceSpitAction(ent.Owner, "DHActionRastarSpitInfective", "DHActionRastarSpitParalyzing");
                break;
        }
    }

    private void OnBreach(Entity<DHRastarEvolutionComponent> ent, ref DHRastarBreachActionEvent args)
    {
        if (args.Handled || !_mobState.IsAlive(ent) ||
            ent.Comp.Form != DHRastarForm.Ram || ent.Comp.Stage != DHRastarEvolutionStage.Upgraded ||
            ent.Comp.Upgrade != DHRastarUpgrade.Power || HasComp<DHRastarComponent>(args.Target) ||
            !_mobState.IsAlive(args.Target) ||
            !_interaction.InRangeUnobstructed(ent.Owner, args.Target, 5f, popup: true) ||
            !HasPersonalBiomass(ent, 30f))
            return;

        var direction = _transform.GetWorldPosition(args.Target) - _transform.GetWorldPosition(ent);
        if (direction.LengthSquared() < 1f ||
            !_throwing.TryThrow(ent.Owner, direction, 8f, recoil: false, playSound: false, doSpin: false))
            return;

        EnsureComp<DHRastarBreachComponent>(ent).Until = _timing.CurTime + TimeSpan.FromSeconds(1);
        SpendPersonalBiomass(ent, 30f);
        args.Handled = true;
    }

    private void OnBreachCollision(Entity<DHRastarBreachComponent> ent, ref StartCollideEvent args)
    {
        if (!args.OtherFixture.Hard || _timing.CurTime >= ent.Comp.Until)
            return;

        RemCompDeferred<DHRastarBreachComponent>(ent);
        var target = args.OtherEntity;
        if (HasComp<DHRastarComponent>(target) || !_mobState.IsAlive(target))
            return;

        _damageable.TryChangeDamage(target, new DamageSpecifier { DamageDict = { ["Blunt"] = 10 } }, origin: ent.Owner);
        _stun.TryKnockdown(target, TimeSpan.FromSeconds(1));
        var direction = _transform.GetWorldPosition(target) - _transform.GetWorldPosition(ent);
        if (direction.LengthSquared() > 0.0001f)
            _throwing.TryThrow(target, Vector2.Normalize(direction) * 2f, 5f, ent.Owner,
                recoil: false, playSound: false, doSpin: false);
    }

    private void ExpireBreaches(TimeSpan now)
    {
        var query = EntityQueryEnumerator<DHRastarBreachComponent>();
        while (query.MoveNext(out var uid, out var charge))
        {
            if (charge.Until <= now)
                RemCompDeferred<DHRastarBreachComponent>(uid);
        }
    }

    private void OnSporePulse(Entity<DHRastarEvolutionComponent> ent, ref DHRastarSporePulseActionEvent args)
    {
        if (args.Handled || !_mobState.IsAlive(ent))
            return;

        _subclassTargets.Clear();
        _lookup.GetEntitiesInRange(Transform(ent).Coordinates, 3f, _subclassTargets);
        var targets = _subclassTargets.Where(target => target.Owner != ent.Owner &&
            !HasComp<DHRastarComponent>(target) && _mobState.IsAlive(target) &&
            _interaction.InRangeUnobstructed(ent.Owner, target.Owner, 3f)).ToArray();
        if (targets.Length == 0)
        {
            _popup.PopupEntity(Loc.GetString("dh-rastar-subclass-no-target"), ent, ent);
            return;
        }

        if (!SpendPersonalBiomass(ent, 15f))
            return;

        var slow = EntityManager.System<DHTimedSlowSystem>();
        foreach (var target in targets)
            slow.Slow(target.Owner, 0.75f, TimeSpan.FromSeconds(3));
        args.Handled = true;
        _popup.PopupEntity(Loc.GetString("dh-rastar-spore-pulse-used"), ent, PopupType.Medium);
    }

    private void OnHunterMark(Entity<DHRastarEvolutionComponent> ent, ref DHRastarHunterMarkActionEvent args)
    {
        if (args.Handled || !_mobState.IsAlive(ent) ||
            ent.Comp.Form != DHRastarForm.Hunter || ent.Comp.Stage != DHRastarEvolutionStage.Upgraded ||
            ent.Comp.Upgrade != DHRastarUpgrade.Resilience ||
            HasComp<DHRastarComponent>(args.Target) || !_mobState.IsAlive(args.Target) ||
            !_interaction.InRangeUnobstructed(ent.Owner, args.Target, 8f, popup: true) ||
            !SpendPersonalBiomass(ent, 10f))
            return;

        Spawn("DHRastarHuntMark", new EntityCoordinates(args.Target, Vector2.Zero));
        args.Handled = true;
        _popup.PopupEntity(Loc.GetString("dh-rastar-hunter-mark-used"), ent, PopupType.Medium);
    }

    private void ReplaceSpitAction(EntityUid user, EntProtoId oldAction, EntProtoId newAction)
    {
        foreach (var action in _actions.GetActions(user).ToArray())
        {
            if (MetaData(action.Owner).EntityPrototype?.ID == oldAction.Id)
                _actions.RemoveAction(user, action.Owner);
        }

        _actions.AddAction(user, newAction);
    }

    private void OnGuardDamage(Entity<DHRastarGuardComponent> ent, ref DamageModifyEvent args)
    {
        if (_timing.CurTime >= ent.Comp.Until)
            return;

        args.Damage = args.Damage.Clone();
        foreach (var type in args.Damage.DamageDict.Keys.ToArray())
        {
            if (args.Damage.DamageDict[type] > 0)
                args.Damage.DamageDict[type] *= 0.6f;
        }

    }

    private void OnPheromoneDamage(Entity<DHRastarPheromoneBuffComponent> ent, ref DamageModifyEvent args)
    {
        if (ent.Comp.Mode != DHRastarPheromoneMode.Ward || _timing.CurTime >= ent.Comp.Until)
            return;

        args.Damage = args.Damage.Clone();
        foreach (var type in args.Damage.DamageDict.Keys.ToArray())
        {
            if (args.Damage.DamageDict[type] > 0)
                args.Damage.DamageDict[type] *= 0.85f;
        }
    }

    private void OnPheromoneMeleeHit(Entity<MeleeWeaponComponent> ent, ref MeleeHitEvent args)
    {
        if (!args.IsHit ||
            !TryComp<DHRastarPheromoneBuffComponent>(args.User, out var buff) ||
            buff.Mode != DHRastarPheromoneMode.Frenzy || _timing.CurTime >= buff.Until)
            return;

        args.BonusDamage.DamageDict["Slash"] =
            args.BonusDamage.DamageDict.GetValueOrDefault("Slash") + 2;
    }

    private void OnPheromoneSpeed(Entity<DHRastarPheromoneBuffComponent> ent, ref RefreshMovementSpeedModifiersEvent args)
    {
        if (ent.Comp.Mode == DHRastarPheromoneMode.Frenzy && _timing.CurTime < ent.Comp.Until)
            args.ModifySpeed(1.1f, 1.1f);
    }

    private void ExpirePheromones(TimeSpan now)
    {
        var query = EntityQueryEnumerator<DHRastarPheromoneBuffComponent>();
        while (query.MoveNext(out var uid, out var buff))
        {
            if (now < buff.Until)
                continue;

            RemCompDeferred<DHRastarPheromoneBuffComponent>(uid);
            _speed.RefreshMovementSpeedModifiers(uid);
        }
    }

    private void OnSubclassAction(Entity<DHRastarEvolutionComponent> ent, ref DHRastarSubclassActionEvent args)
    {
        if (args.Handled || !_mobState.IsAlive(ent) ||
            ent.Comp.Stage is not (DHRastarEvolutionStage.Upgraded or DHRastarEvolutionStage.TierThreeUpgraded))
            return;

        const float cost = 35f;
        var variant = (ent.Comp.Form, ent.Comp.Upgrade);
        if (variant is (DHRastarForm.Ram, DHRastarUpgrade.Resilience))
        {
            if (!SpendPersonalBiomass(ent, cost))
                return;
            EnsureComp<DHRastarGuardComponent>(ent).Until = _timing.CurTime + TimeSpan.FromSeconds(6);
        }
        else if (variant is (DHRastarForm.Hunter, DHRastarUpgrade.Resilience))
        {
            if (!SpendPersonalBiomass(ent, cost))
                return;
            var stance = EnsureComp<DHCombatStanceComponent>(ent);
            stance.SpeedMultiplier = 1.5f;
            stance.End = _timing.CurTime + TimeSpan.FromSeconds(6);
            Dirty(ent.Owner, stance);
            _speed.RefreshMovementSpeedModifiers(ent.Owner);
        }
        else if (variant is (DHRastarForm.Ram, DHRastarUpgrade.Power) or
                 (DHRastarForm.Hunter, DHRastarUpgrade.Power) or
                 (DHRastarForm.Sprayer, DHRastarUpgrade.Resilience))
        {
            _subclassTargets.Clear();
            _lookup.GetEntitiesInRange(Transform(ent).Coordinates, 2f, _subclassTargets);
            var targets = _subclassTargets.Where(target => target.Owner != ent.Owner &&
                !HasComp<DHRastarComponent>(target) && _mobState.IsAlive(target) &&
                _interaction.InRangeUnobstructed(ent.Owner, target.Owner, 2f) &&
                (ent.Comp.Form == DHRastarForm.Sprayer ||
                 CanSubclassKnockdown(target.Owner, ent.Comp.Form == DHRastarForm.Ram ? 3 : 2))).ToArray();
            if (targets.Length == 0)
            {
                _popup.PopupEntity(Loc.GetString("dh-rastar-subclass-no-target"), ent, ent);
                return;
            }
            if (!SpendPersonalBiomass(ent, cost))
                return;
            foreach (var target in targets)
            {
                if (ent.Comp.Form == DHRastarForm.Sprayer)
                {
                    var damage = new DamageSpecifier { DamageDict = { ["Caustic"] = 10 * (1f - SporeProtection(target)) } };
                    _damageable.TryChangeDamage(target.Owner, damage, origin: ent.Owner);
                    Expose(target);
                }
                else if (ent.Comp.Form == DHRastarForm.Hunter)
                {
                    _stun.TryUpdateParalyzeDuration(target.Owner, TimeSpan.FromSeconds(2));
                }
                else
                {
                    _stun.TryKnockdown(target.Owner, TimeSpan.FromSeconds(3));
                }
            }
        }
        else if (variant is (DHRastarForm.Sporebearer, DHRastarUpgrade.Power))
        {
            if (!SpendPersonalBiomass(ent, cost))
                return;
            var heal = new DamageSpecifier
            {
                DamageDict = { ["Blunt"] = -10, ["Slash"] = -10, ["Piercing"] = -10, ["Heat"] = -10, ["Caustic"] = -10 },
            };
            _mendTargets.Clear();
            _lookup.GetEntitiesInRange(Transform(ent).Coordinates, 3f, _mendTargets);
            foreach (var target in _mendTargets)
            {
                if (HasComp<MobStateComponent>(target) && !_mobState.IsDead(target) &&
                    _interaction.InRangeUnobstructed(ent.Owner, target.Owner, 3f))
                    _damageable.TryChangeDamage(target.Owner, heal, ignoreResistances: true);
            }
        }
        else if (variant is (DHRastarForm.Sporebearer, DHRastarUpgrade.Resilience))
        {
            _subclassSources.Clear();
            _lookup.GetEntitiesInRange(Transform(ent).Coordinates, 3f, _subclassSources);
            var position = _transform.GetWorldPosition(ent);
            var source = _subclassSources
                .Where(candidate => Transform(candidate).Anchored &&
                    candidate.Comp.BoostUntil <= _timing.CurTime &&
                    _interaction.InRangeUnobstructed(ent.Owner, candidate.Owner, 3f))
                .OrderBy(candidate => Vector2.DistanceSquared(position, _transform.GetWorldPosition(candidate)))
                .FirstOrDefault();
            if (source == default)
            {
                _popup.PopupEntity(Loc.GetString("dh-rastar-subclass-no-source"), ent, ent);
                return;
            }
            if (!SpendPersonalBiomass(ent, cost))
                return;
            source.Comp.BoostUntil = _timing.CurTime + TimeSpan.FromSeconds(20);
        }
        else
            return;

        args.Handled = true;
        _popup.PopupEntity(Loc.GetString("dh-rastar-subclass-used"), ent, PopupType.Medium);
    }

    private bool CanSubclassKnockdown(EntityUid target, int seconds)
    {
        TimeSpan? duration = TimeSpan.FromSeconds(seconds);
        var autoStand = true;
        var drop = true;
        return _stun.CanKnockdown(target, ref duration, ref autoStand, ref drop);
    }

    private void OnSubclassShot(Entity<DHRastarEvolutionComponent> ent, ref DHRastarSubclassShotActionEvent args)
    {
        if (args.Handled || !_mobState.IsAlive(ent) ||
            ent.Comp.Stage is not (DHRastarEvolutionStage.Upgraded or DHRastarEvolutionStage.TierThreeUpgraded) ||
            ent.Comp.Form != DHRastarForm.Sprayer || ent.Comp.Upgrade != DHRastarUpgrade.Power ||
            !_interaction.InRangeUnobstructed(ent.Owner, args.Target, 8f, popup: true) ||
            !SpendPersonalBiomass(ent, 35f))
            return;

        args.Handled = true;
        SporeCloud(args.Target, 2f);
        _popup.PopupEntity(Loc.GetString("dh-rastar-subclass-used"), ent, PopupType.Medium);
    }
}
