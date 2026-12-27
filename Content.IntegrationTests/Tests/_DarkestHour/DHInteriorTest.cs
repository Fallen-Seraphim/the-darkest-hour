using Content.IntegrationTests.Fixtures;

namespace Content.IntegrationTests.Tests._DarkestHour;

[TestFixture, NonParallelizable]
public sealed class DHInteriorTest : GameTest
{
    [Test]
    public async Task SpawnInteriorKits()
    {
        var map = await Pair.CreateTestMap();
        await Pair.Server.WaitAssertion(() =>
        {
            foreach (var faction in new[] { "Imperial", "ONK", "Republic" })
            foreach (var item in new[] { "Desk", "Seat", "Captain", "Bunk", "Helm", "Orbit", "Hull",
                         "Medical", "Power", "Atmos", "Tube", "LED", "Sodium" })
            {
                var id = $"DH{faction}Interior{item}";
                var uid = SSpawnAtPosition(id, map.GridCoords);
                Assert.That(Pair.Server.EntMan.EntityExists(uid), Is.True, id);
                Pair.Server.EntMan.DeleteEntity(uid);
            }
        });
    }
}
