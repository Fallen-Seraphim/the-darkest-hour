using System.Numerics;
using Content.Shared._DarkestHour.Levels;
using Content.Shared.Buckle.Components;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.Movement.Pulling.Components;
using Robust.Server.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Maths;
using Robust.Shared.Physics.Components;
using Robust.Shared.Timing;

namespace Content.Server._DarkestHour.Levels;

/// <summary>
/// Односторонние лестничные марши Z-уровней (DHMarchStairsUp / DHMarchStairsDown): боец, идущий по маршу Up в
/// сторону подъёма, выходит на уровень выше на клетку дальше марша; идущий по маршу Down против подъёма —
/// спускается. Направление движения берётся по скорости, поэтому стоять на марше и развернуться можно в любую
/// сторону. Тащимого бойца переносит вместе с тобой. Двунаправленного марша нет — маппер ставит пару Up+Down.
/// </summary>
public sealed partial class DHZStairsSystem : EntitySystem
{
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private SharedMapSystem _map = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private DHZLevelSystem _z = default!;
    [Dependency] private DHZTransitSystem _zTransit = default!;

    private static readonly TimeSpan CheckInterval = TimeSpan.FromSeconds(0.1);

    /// <summary>После перехода марш не трогает бойца столько времени (чтобы не прыгать туда-обратно).</summary>
    private static readonly TimeSpan Cooldown = TimeSpan.FromSeconds(0.6);

    /// <summary>Насколько близко к центру клетки марша нужно быть.</summary>
    private const float Reach = 0.45f;

    /// <summary>Минимальная скорость вдоль марша, м/с: стоящего на марше никуда не переносит.</summary>
    private const float MinSpeed = 0.5f;

    private TimeSpan _nextCheck;
    private readonly Dictionary<EntityUid, TimeSpan> _recent = new();
    private readonly HashSet<Entity<MobStateComponent>> _walkers = new();
    private readonly List<(EntityUid Walker, MapCoordinates To)> _moves = new();

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var now = _timing.CurTime;
        if (now < _nextCheck)
            return;

        _nextCheck = now + CheckInterval;
        if (_recent.Count > 0)
        {
            foreach (var (uid, until) in new List<KeyValuePair<EntityUid, TimeSpan>>(_recent))
            {
                if (now >= until)
                    _recent.Remove(uid);
            }
        }

        _moves.Clear();
        var query = EntityQueryEnumerator<DHZStairsComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var stairs, out var xform))
        {
            if (!xform.Anchored || xform.MapUid is not { } map || !_z.TryGetLevel(map, out _))
                continue;

            var at = _transform.GetMapCoordinates(uid, xform);
            var up = _transform.GetWorldRotation(xform).GetCardinalDir().ToVec();
            var along = stairs.Down ? -up : up;

            _walkers.Clear();
            _lookup.GetEntitiesInRange(at, Reach, _walkers, LookupFlags.Dynamic);
            foreach (var walker in _walkers)
            {
                if (_recent.ContainsKey(walker) || !CanWalk(walker) ||
                    !TryComp<PhysicsComponent>(walker, out var physics) ||
                    Vector2.Dot(physics.LinearVelocity, along) < MinSpeed)
                {
                    continue;
                }

                if (Destination((uid, stairs), at, up) is { } to)
                    _moves.Add((walker, to));
            }
        }

        foreach (var (walker, to) in _moves)
        {
            if (_recent.ContainsKey(walker))
                continue;

            _recent[walker] = now + Cooldown;
            if (TryComp<PullerComponent>(walker, out var puller) && puller.Pulling is { } pulled)
                _recent[pulled] = now + Cooldown;

            _zTransit.MoveTo(walker, to);
        }
    }

    /// <summary>Идёт сам: живой (или в крите не идёт — скорости нет), не пристёгнут и не тащится кем-то.</summary>
    private bool CanWalk(Entity<MobStateComponent> walker)
    {
        if (_mobState.IsDead(walker, walker.Comp))
            return false;

        if (TryComp<BuckleComponent>(walker, out var buckle) && buckle.Buckled)
            return false;

        return !(TryComp<PullableComponent>(walker, out var pullable) && pullable.BeingPulled);
    }

    /// <summary>Куда выводит марш: низ — на уровень выше на клетку дальше; верх — на марш внизу.</summary>
    public MapCoordinates? Destination(Entity<DHZStairsComponent> stairs, MapCoordinates at, Vector2 up)
    {
        var step = stairs.Comp.Down ? -1 : 1;
        if (!_z.TryGetAdjacentMap(_map.GetMapOrInvalid(at.MapId), step, out var adjacent))
            return null;

        var target = Transform(adjacent).MapID;
        var candidates = stairs.Comp.Down
            ? new[] { at.Position - up, at.Position }
            : new[] { at.Position + up, at.Position };

        foreach (var position in candidates)
        {
            var point = new MapCoordinates(position, target);
            if (_zTransit.CanStand(point))
                return point;
        }

        return null;
    }
}
