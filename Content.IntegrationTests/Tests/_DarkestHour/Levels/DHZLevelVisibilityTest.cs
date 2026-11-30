using System.Collections.Generic;
using System.Numerics;
using Content.IntegrationTests.Fixtures;
using Content.Shared._DarkestHour.Levels;
using Robust.Server.GameObjects;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Maths;
using Robust.Shared.Physics;

namespace Content.IntegrationTests.Tests._DarkestHour.Levels;

[TestFixture]
public sealed class DHZLevelVisibilityTest : GameTest
{
    [TestCase(false, 1)]
    [TestCase(true, 0)]
    public async Task LowerLevelRequiresLineOfSight(bool addOccluder, int expectedVisibleLevels)
    {
        var pair = Pair;
        var server = pair.Server;
        var entityManager = server.ResolveDependency<IEntityManager>();
        var mapSystem = entityManager.System<SharedMapSystem>();
        MapId upperMapId = default;

        await server.WaitAssertion(() =>
        {
            var upperMap = mapSystem.CreateMap(out upperMapId);
            var lowerMap = mapSystem.CreateMap(out var lowerMapId);
            var upperGrid = mapSystem.CreateGridEntity(upperMapId);
            var lowerGrid = mapSystem.CreateGridEntity(lowerMapId);

            var upperLevel = entityManager.AddComponent<DHZLevelComponent>(upperMap);
            upperLevel.Stack = 1;
            upperLevel.Level = 1;
            var lowerLevel = entityManager.AddComponent<DHZLevelComponent>(lowerMap);
            lowerLevel.Stack = 1;
            lowerLevel.Level = 0;

            for (var x = -5; x <= 5; x++)
            {
                for (var y = -5; y <= 5; y++)
                {
                    if (x != 4 || y != 0)
                        mapSystem.SetTile(upperGrid, new Vector2i(x, y), new Tile(1));
                }
            }

            mapSystem.SetTile(lowerGrid, new Vector2i(4, 0), new Tile(1));

            if (!addOccluder)
                return;

            var wall = entityManager.SpawnEntity(null,
                new MapCoordinates(new Vector2(2.5f, 0.5f), upperMapId));
            var occluder = entityManager.AddComponent<OccluderComponent>(wall);
            entityManager.System<ServerOccluderSystem>().SetPolygon(wall,
            [
                new(-0.25f, -2f),
                new(0.25f, -2f),
                new(0.25f, 2f),
                new(-0.25f, 2f),
            ], occluder);
        });

        await server.WaitRunTicks(1);

        await server.WaitAssertion(() =>
        {
            var visible = new List<(EntityUid Map, int Level)>();
            server.System<DHZLevelSystem>().VisibleLowerLevels(
                new MapCoordinates(new Vector2(0.5f, 0.5f), upperMapId), 14, 2, 1, visible);

            Assert.That(visible, Has.Count.EqualTo(expectedVisibleLevels));
        });
    }
}
