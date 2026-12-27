using System.Numerics;
using Content.Shared.Doors.Components;
using Robust.Shared.Map.Components;
using Robust.Shared.Prototypes;

namespace Content.Shared.Doors.Systems;

[RegisterComponent]
public sealed partial class DHCarrierLeafComponent : Component
{
    [DataField(required: true)] public EntProtoId Partner;
    [DataField] public bool Left;
}

public abstract partial class SharedDoorSystem
{
    // Both halves retain their own collision, pressure, power and access checks.
    private void SyncCarrierLeaf(EntityUid uid, EntityUid? user, bool predicted, bool opening)
    {
        if (!TryComp<DHCarrierLeafComponent>(uid, out var leaf))
            return;

        var transform = Transform(uid);
        if (!transform.Anchored || transform.GridUid is not { } grid ||
            !TryComp<MapGridComponent>(grid, out var map))
            return;

        var offset = transform.LocalRotation.RotateVec(leaf.Left ? Vector2.UnitX : -Vector2.UnitX);
        var tile = _mapSystem.TileIndicesFor(grid, map, transform.Coordinates.Offset(offset));
        foreach (var other in _mapSystem.GetAnchoredEntities(grid, map, tile))
        {
            if (MetaData(other).EntityPrototype?.ID != leaf.Partner.Id ||
                Transform(other).LocalRotation != transform.LocalRotation ||
                !TryComp<DoorComponent>(other, out var door))
                continue;

            // The initiating leaf has already changed state, so the partner never echoes back.
            if (opening && door.State is DoorState.Closed or DoorState.Closing)
                TryOpen(other, door, user, predicted);
            else if (!opening && door.State is DoorState.Open or DoorState.Opening)
                TryClose(other, door, user, predicted);
            return;
        }
    }
}
