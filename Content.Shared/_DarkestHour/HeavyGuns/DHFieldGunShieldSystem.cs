using System.Numerics;
using Content.Shared._DarkestHour.Levels;
using Content.Shared.Physics;
using Content.Shared.Projectiles;
using Robust.Shared.Physics.Events;

namespace Content.Shared._DarkestHour.HeavyGuns;

/// <summary>
/// Щит пехотной пушки (решение автора 2026-12-03): отдельная тонкая фикстура перед осью, в которую попадают пули.
/// Пули и осколки, летящие спереди (в пределах <see cref="DHFieldGunComponent.ShieldArc"/> от направления лафета),
/// щит держит с шансом — расчёт за ним прикрыт; летящие сбоку и сзади, а также огонь сверху проходят мимо.
/// Общая система, как укрытие за баррикадой: клиент предсказывает так же. Шанс детерминирован по паре сущностей.
/// </summary>
public sealed partial class DHFieldGunShieldSystem : EntitySystem
{
    [Dependency] private DHHeightCoverSystem _height = default!;
    [Dependency] private SharedTransformSystem _transform = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<DHFieldGunComponent, PreventCollideEvent>(OnPreventCollide);
    }

    private void OnPreventCollide(Entity<DHFieldGunComponent> ent, ref PreventCollideEvent args)
    {
        // Только фикстура щита (слой пуль); корпус пушки пули и так не задевают.
        if (args.Cancelled || (args.OurFixture.CollisionLayer & (int) CollisionGroup.BulletImpassable) == 0 ||
            !TryComp<ProjectileComponent>(args.OtherEntity, out var projectile))
        {
            return;
        }

        // Свои снаряды пушки щит не держит.
        if (projectile.Shooter == ent.Owner || projectile.Weapon == ent.Owner || _height.FromAbove(args.OtherEntity))
        {
            args.Cancelled = true;
            return;
        }

        var velocity = args.OtherBody.LinearVelocity;
        if (velocity.LengthSquared() < 0.01f)
        {
            args.Cancelled = true;
            return;
        }

        // Перед лафета — юг при повороте 0 (туда смотрит ствол). Пуля летит навстречу ему.
        var front = _transform.GetWorldRotation(ent).ToWorldVec();
        var incoming = -Vector2.Normalize(velocity);
        if (Vector2.Dot(incoming, front) < MathF.Cos(MathHelper.DegreesToRadians(ent.Comp.ShieldArc)))
        {
            args.Cancelled = true;
            return;
        }

        var roll = (int) ((uint) (ent.Owner.Id * 7919 + args.OtherEntity.Id * 104729) % 100u);
        if (roll >= (int) (ent.Comp.ShieldBlockChance * 100f))
            args.Cancelled = true;
    }
}
