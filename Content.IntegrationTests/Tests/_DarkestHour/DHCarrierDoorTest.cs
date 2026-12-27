using System.Numerics;
using Content.IntegrationTests.Fixtures;
using Content.Server.Doors.Systems;
using Content.Shared.Doors.Components;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._DarkestHour;

[TestFixture, NonParallelizable]
public sealed class DHCarrierDoorTest : GameTest
{
    [TestCase("Imperial")]
    [TestCase("ONK")]
    [TestCase("Republic")]
    public async Task PairedLeaves(string faction)
    {
        var map = await Pair.CreateTestMap();
        await Pair.Server.WaitAssertion(() =>
        {
            var doors = Pair.Server.System<DoorSystem>();
            Pair.Server.System<SharedMapSystem>().SetTile(map.Grid.Owner, map.Grid.Comp,
                map.GridCoords.Offset(Vector2.UnitX), map.Tile.Tile);
            var left = SSpawnAtPosition($"DH{faction}DoorLineLeft", map.GridCoords);
            var right = SSpawnAtPosition($"DH{faction}DoorLineRight", map.GridCoords.Offset(Vector2.UnitX));
            var power = new Content.Shared.Power.PowerChangedEvent(true, 100);
            Pair.Server.EntMan.EventBus.RaiseLocalEvent(left, ref power);
            Pair.Server.EntMan.EventBus.RaiseLocalEvent(right, ref power);
            Assert.That(doors.TryOpen(left), Is.True);
            Assert.That(Pair.Server.EntMan.GetComponent<DoorComponent>(right).State, Is.EqualTo(DoorState.Opening));
        });
    }
}
