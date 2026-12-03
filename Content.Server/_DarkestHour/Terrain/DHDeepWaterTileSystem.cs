using Content.Shared._DarkestHour.Terrain;
using Content.Shared.Buckle.Components;
using Content.Shared.Mobs.Components;
using Robust.Shared.Containers;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Physics.Components;
using Robust.Shared.Physics.Systems;

namespace Content.Server._DarkestHour.Terrain;

/// <summary>
/// Глубокая вода тайлом (<see cref="DHTerrainTileSystem.DeepWaterTile"/>) непроходима пешком, как и сущность
/// <c>DHWaterDeep</c> (решение автора 2026-12-03: «во второй глубокой воде можно плавать» — так быть не должно). У тайла
/// нет физики, поэтому бойца, шагнувшего с берега на такую клетку, возвращает на последнюю клетку, где он стоял.
/// Сидящих в лодке и технике не трогает; кто оказался в глубине не с берега (лодку потопили, упал с парашютом), тому
/// возвращаться некуда — он плывёт.
/// </summary>
public sealed partial class DHDeepWaterTileSystem : EntitySystem
{
    [Dependency] private SharedContainerSystem _container = default!;
    [Dependency] private SharedMapSystem _map = default!;
    [Dependency] private SharedPhysicsSystem _physics = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private DHTerrainTileSystem _terrain = default!;

    /// <summary>Последнее место на твёрдой земле (координаты на гриде).</summary>
    private readonly Dictionary<EntityUid, EntityCoordinates> _safe = new();
    private readonly HashSet<EntityUid> _seen = new();

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        _seen.Clear();
        var query = EntityQueryEnumerator<MobStateComponent, TransformComponent, PhysicsComponent>();
        while (query.MoveNext(out var uid, out _, out var xform, out var physics))
        {
            if (xform.GridUid is not { } grid || xform.ParentUid != grid ||
                !TryComp<MapGridComponent>(grid, out var gridComp) ||
                TryComp<BuckleComponent>(uid, out var buckle) && buckle.Buckled ||
                _container.IsEntityInContainer(uid))
            {
                continue;
            }

            _seen.Add(uid);
            var indices = _map.LocalToTile(grid, gridComp, xform.Coordinates);
            if (!_terrain.IsDeepWater(grid, gridComp, indices))
            {
                _safe[uid] = xform.Coordinates;
                continue;
            }

            if (!_safe.TryGetValue(uid, out var back) || back.EntityId != grid)
                continue;

            _transform.SetCoordinates(uid, xform, back);
            _physics.SetLinearVelocity(uid, System.Numerics.Vector2.Zero, body: physics);
        }

        if (_safe.Count > _seen.Count)
        {
            foreach (var uid in new List<EntityUid>(_safe.Keys))
            {
                if (!_seen.Contains(uid))
                    _safe.Remove(uid);
            }
        }
    }
}
