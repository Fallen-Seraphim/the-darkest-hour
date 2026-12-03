using Content.Server._DarkestHour.Atmos.Fire;
using Content.Shared._DarkestHour.Vehicles;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Prototypes;

namespace Content.Server._DarkestHour.Vehicles;

/// <summary>
/// Огнемёт техники (<see cref="DHVehicleFireTrailComponent"/>): снаряд поджигает клетки, над которыми пролетает (кроме
/// первых у дула), а где закончил полёт — разливает огонь вокруг.
/// </summary>
public sealed partial class DHVehicleFireTrailSystem : EntitySystem
{
    [Dependency] private DHFireSystem _fire = default!;
    [Dependency] private SharedMapSystem _map = default!;
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private SharedTransformSystem _transform = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<DHVehicleFireTrailComponent, ComponentShutdown>(OnShutdown);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var query = EntityQueryEnumerator<DHVehicleFireTrailComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var trail, out var xform))
        {
            var position = _transform.GetWorldPosition(xform);
            trail.Start ??= position;
            if ((position - trail.Start.Value).Length() < trail.SafeDistance)
                continue;

            if (!TryGetTile(xform, out var grid, out var gridComp, out var tile) || trail.LastTile == tile)
                continue;

            trail.LastTile = tile;
            Burn(trail, grid, tile);
        }
    }

    private void OnShutdown(Entity<DHVehicleFireTrailComponent> ent, ref ComponentShutdown args)
    {
        var xform = Transform(ent);
        if (TerminatingOrDeleted(xform.MapUid) || !TryGetTile(xform, out var grid, out _, out var center))
            return;

        var position = _transform.GetWorldPosition(xform);
        if (ent.Comp.Start is { } start && (position - start).Length() < ent.Comp.SafeDistance)
            return;

        var r = ent.Comp.BurstRadius;
        for (var dx = -r; dx <= r; dx++)
        {
            for (var dy = -r; dy <= r; dy++)
            {
                if (dx * dx + dy * dy <= r * r + r)
                    Burn(ent.Comp, grid, center + new Vector2i(dx, dy));
            }
        }
    }

    private bool TryGetTile(TransformComponent xform, out EntityUid grid, out MapGridComponent gridComp, out Vector2i tile)
    {
        grid = default;
        gridComp = default!;
        tile = default;
        var coords = _transform.GetMapCoordinates(xform);
        if (!_map.TryFindGridAt(coords, out grid, out var found))
            return false;

        gridComp = found;
        tile = _map.TileIndicesFor(grid, gridComp, coords);
        return true;
    }

    private void Burn(DHVehicleFireTrailComponent trail, EntityUid grid, Vector2i tile)
    {
        if (_proto.TryIndex(trail.Fuel, out var fuel))
            _fire.SpawnFire(grid, tile, fuel, trail.Duration);
    }
}
