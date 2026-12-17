using Content.Shared._DarkestHour.Weapons.Ballistics;
using Content.Shared.Damage;
using Content.Shared.Damage.Systems;
using Content.Shared.Weapons.Hitscan.Events;

namespace Content.Shared._DarkestHour.Weapons.Hitscan;

/// <summary>
/// Applies rail hitscan damage through <see cref="DHBulletHitEvent"/> so MB-4 / vest plates keep working.
/// </summary>
public sealed class DHHitscanRailDamageSystem : EntitySystem
{
    [Dependency] private readonly DamageableSystem _damage = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<DHHitscanRailDamageComponent, HitscanRaycastFiredEvent>(OnHitscanHit);
    }

    private void OnHitscanHit(Entity<DHHitscanRailDamageComponent> ent, ref HitscanRaycastFiredEvent args)
    {
        if (args.Data.HitEntity == null)
            return;

        var dmg = ent.Comp.Damage * _damage.UniversalHitscanDamageModifier;

        if (TryComp(ent, out DHBallisticsComponent? ballistics))
        {
            var hit = new DHBulletHitEvent(ent, ballistics, dmg, args.Data.Shooter);
            RaiseLocalEvent(args.Data.HitEntity.Value, ref hit);
            ballistics.LastOutcome = hit.Outcome;
            if (hit.Handled)
                dmg = hit.Damage;
            else
                dmg = ScaleByBallistics(dmg, ballistics);
        }

        if (!_damage.TryChangeDamage(args.Data.HitEntity.Value, dmg, out var damageDealt, origin: args.Data.Gun))
            return;

        var damageEvent = new HitscanDamageDealtEvent
        {
            Target = args.Data.HitEntity.Value,
            DamageDealt = damageDealt,
        };
        RaiseLocalEvent(ent, ref damageEvent);
    }

    private static DamageSpecifier ScaleByBallistics(DamageSpecifier damage, DHBallisticsComponent ballistics)
    {
        // No modular armour: apply unarmoured multiplier (expanding / rail soft targets).
        return damage * ballistics.UnarmoredMultiplier;
    }
}
