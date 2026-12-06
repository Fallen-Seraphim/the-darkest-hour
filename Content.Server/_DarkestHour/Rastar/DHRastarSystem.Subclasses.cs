using System.Linq;
using System.Numerics;
using Content.Shared._DarkestHour.Rastar;
using Content.Shared._DarkestHour.Roles;
using Content.Shared.Damage;
using Content.Shared.Damage.Systems;
using Content.Shared.Mobs.Components;
using Content.Shared.Popups;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Server._DarkestHour.Rastar;

[RegisterComponent, AutoGenerateComponentPause]
public sealed partial class DHRastarGuardComponent : Component
{
    [AutoPausedField]
    public TimeSpan Until;
}

public sealed partial class DHRastarSystem
{
    private readonly HashSet<Entity<MobStateComponent>> _subclassTargets = new();
    private readonly HashSet<Entity<DHRastarSourceComponent>> _subclassSources = new();

    private void InitializeSubclasses()
    {
        SubscribeLocalEvent<DHRastarGuardComponent, DamageModifyEvent>(OnGuardDamage);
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

    private void OnSubclassAction(Entity<DHRastarEvolutionComponent> ent, ref DHRastarSubclassActionEvent args)
    {
        if (args.Handled || !_mobState.IsAlive(ent) || ent.Comp.Stage != DHRastarEvolutionStage.Upgraded)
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
        if (args.Handled || !_mobState.IsAlive(ent) || ent.Comp.Stage != DHRastarEvolutionStage.Upgraded ||
            ent.Comp.Form != DHRastarForm.Sprayer || ent.Comp.Upgrade != DHRastarUpgrade.Power ||
            !_interaction.InRangeUnobstructed(ent.Owner, args.Target, 8f, popup: true) ||
            !SpendPersonalBiomass(ent, 35f))
            return;

        args.Handled = true;
        SporeCloud(args.Target, 2f);
        _popup.PopupEntity(Loc.GetString("dh-rastar-subclass-used"), ent, PopupType.Medium);
    }
}
