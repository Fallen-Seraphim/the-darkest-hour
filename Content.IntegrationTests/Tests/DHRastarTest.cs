using Content.IntegrationTests.Fixtures;
using Content.Shared._DarkestHour.Rastar;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests;

public sealed class DHRastarTest : GameTest
{
    [Test]
    public async Task MindSpawnGrantsActions()
    {
        await Pair.CreateTestMap();
        var coordinates = Pair.TestMap!.GridCoords;
        var entManager = Pair.Server.ResolveDependency<IEntityManager>();

        await Pair.Server.WaitAssertion(() =>
        {
            var mind = SSpawnAtPosition("DHRastarMindPlayer", coordinates);
            var component = entManager.GetComponent<DHRastarMindComponent>(mind);

            Assert.That(component.Actions, Is.Not.Empty);
            Assert.That(component.ActionEntities, Has.Count.EqualTo(component.Actions.Count));
            Assert.That(component.ActionEntities, Has.None.Null);

            SDeleteNow(mind);
        });
    }
}
