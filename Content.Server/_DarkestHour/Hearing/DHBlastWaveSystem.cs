using System.Numerics;
using Content.Shared._DarkestHour.Aviation;
using Content.Shared.Buckle.Components;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.Stunnable;
using Content.Shared.Throwing;
using Robust.Shared.Map;
using Robust.Shared.Physics.Components;
using Robust.Shared.Random;

namespace Content.Server._DarkestHour.Hearing;

/// <summary>
/// Ударная волна (решение автора 2026-12-04): любой взрыв отбрасывает людей, заражённых и прочих существ от центра —
/// чем ближе и мощнее, тем дальше. Совсем рядом с разрывом сбивает с ног на несколько секунд (муть в глазах и звон —
/// <see cref="DHConcussionSystem"/>). Пристёгнутых не отбрасывает, тяжёлых — меньше.
/// </summary>
public sealed partial class DHBlastWaveSystem : EntitySystem
{
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private SharedStunSystem _stun = default!;
    [Dependency] private ThrowingSystem _throwing = default!;
    [Dependency] private SharedTransformSystem _transform = default!;

    /// <summary>Масса обычного человека: тяжелее — отбрасывает меньше.</summary>
    private const float HumanMass = 70f;

    private readonly HashSet<Entity<MobStateComponent>> _mobs = new();

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<DHExplosionSpawnedEvent>(OnExplosion);
    }

    private void OnExplosion(ref DHExplosionSpawnedEvent args)
    {
        if (args.Epicenter.MapId == MapId.Nullspace || args.TotalIntensity <= 0f)
            return;

        // Отбрасывает в зоне поражения и чуть дальше; сбивает с ног в ближней трети.
        var range = Math.Clamp(args.Radius * 1.3f + 1f, 2f, 14f);
        var knockRange = Math.Clamp(args.Radius * 0.45f + 0.75f, 1.25f, 6f);
        // Мощность как у контузии: граната ~0,6–0,8, снаряд ~1, большая бомба — до 1,5.
        var power = Math.Clamp(MathF.Sqrt(args.TotalIntensity) / 10f, 0.25f, 1.5f);

        _mobs.Clear();
        _lookup.GetEntitiesInRange(args.Epicenter, range, _mobs);
        foreach (var mob in _mobs)
        {
            if (TerminatingOrDeleted(mob) || HasComp<DHAirborneComponent>(mob))
                continue;

            var xform = Transform(mob);
            if (xform.Anchored)
                continue;

            var position = _transform.GetWorldPosition(xform);
            var offset = position - args.Epicenter.Position;
            var distance = offset.Length();
            var k = 1f - distance / range;
            if (k <= 0f)
                continue;

            var close = distance <= knockRange;
            if (close && !_mobState.IsDead(mob, mob.Comp))
            {
                var seconds = Math.Clamp(1.5f + 3.5f * power * (1f - distance / knockRange), 1.5f, 6f);
                _stun.TryKnockdown(mob.Owner, TimeSpan.FromSeconds(seconds), true);
            }

            if (TryComp<BuckleComponent>(mob, out var buckle) && buckle.Buckled)
                continue;

            var massFactor = 1f;
            if (TryComp<PhysicsComponent>(mob, out var physics) && physics.Mass > HumanMass)
                massFactor = Math.Clamp(HumanMass / physics.Mass, 0.15f, 1f);

            var tiles = power * 3.5f * k * massFactor;
            if (tiles < 0.5f)
                continue;

            var direction = distance < 0.05f ? _random.NextAngle().ToVec() : offset / distance;
            _throwing.TryThrow(mob.Owner, direction * tiles, 6f + 4f * power, recoil: false, playSound: false,
                doSpin: close);
        }

        _mobs.Clear();
    }
}
