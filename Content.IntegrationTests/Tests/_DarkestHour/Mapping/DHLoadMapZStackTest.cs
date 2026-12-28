using System.Linq;
using Content.Server._DarkestHour.Levels;
using Content.Server._DarkestHour.Mapping;
using Content.IntegrationTests.Fixtures;
using Content.Shared._DarkestHour.Levels;
using Content.Shared.Atmos;
using Content.Shared.Atmos.Components;
using Robust.Shared.Console;
using Robust.Shared.ContentPack;
using Robust.Shared.EntitySerialization;
using Robust.Shared.EntitySerialization.Systems;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Utility;

namespace Content.IntegrationTests.Tests._DarkestHour.Mapping;

[TestFixture]
public sealed class DHLoadMapZStackTest : GameTest
{
    // Optional external mapping fixture. Do not ship a mapper's work in progress with the tests.
    [Test]
    public async Task LocalColonyHasAirAfterMapInit()
    {
        var source = System.Environment.GetEnvironmentVariable("TDH_TEST_COLONY_STEM");
        if (string.IsNullOrWhiteSpace(source))
            Assert.Ignore("Set TDH_TEST_COLONY_STEM to a local three-floor map stem.");
        var server = Pair.Server;
        var maps = server.System<SharedMapSystem>();
        var resources = server.ResolveDependency<IResourceManager>();
        var primary = new ResPath("/Maps/Test/LocalColony.yml");
        var id = new MapId(103);
        await server.WaitAssertion(() =>
        {
            resources.UserData.CreateDir(primary.Directory);
            foreach (var suffix in new[] { "", "_p1", "_p2" })
                resources.UserData.WriteAllBytes(new ResPath($"/Maps/Test/LocalColony{suffix}.yml"),
                    System.IO.File.ReadAllBytes($"{source}{suffix}.yml"));
            Assert.That(server.System<MapLoaderSystem>().TryLoadMapWithId(id, primary, out _, out _,
                new DeserializationOptions { StoreYamlUids = true }), Is.True);
            Assert.That(server.System<DHMapSaveSystem>().TryRestoreLinkedMaps(id, primary), Is.True);
            if (!maps.IsInitialized(id))
                server.ResolveDependency<IConsoleHost>().ExecuteCommand($"mapinit {id}");
        });
        await Pair.RunTicksSync(90);
        await server.WaitAssertion(() =>
        {
            var z = server.System<DHZLevelSystem>();
            Assert.That(z.TryGetLevel(id, out var ground), Is.True);
            var levels = z.Levels(ground.Stack);
            Assert.That(levels.Select(entry => entry.Level), Is.EqualTo(new[] { 0, 1, 2 }));
            foreach (var (map, level) in levels)
            {
                var outside = server.EntMan.GetComponent<MapAtmosphereComponent>(map);
                Assert.That(outside.Space, Is.False);
                Assert.That(outside.Mixture.Pressure, Is.EqualTo(Atmospherics.OneAtmosphere).Within(1f), $"Z {level}");
                var sample = server.System<Content.Server.Atmos.EntitySystems.AtmosphereSystem>()
                    .GetTileMixture(null, map, Robust.Shared.Maths.Vector2i.Zero);
                Assert.That(sample.GetMoles(Gas.Oxygen), Is.GreaterThan(20f), $"Z {level}");
                if (level <= 0)
                    continue;
                var checkedTiles = 0;
                var grids = server.EntMan.AllEntityQueryEnumerator<MapGridComponent, TransformComponent>();
                while (grids.MoveNext(out var uid, out var grid, out var xform))
                {
                    if (xform.MapUid != map) continue;
                    foreach (var tile in maps.GetAllTiles(uid, grid))
                    {
                        if (tile.Tile.IsEmpty) continue;
                        var center = maps.GridTileToWorldPos(uid, grid, tile.GridIndices);
                        if (z.IsCovered(new MapCoordinates(center, xform.MapID))) continue;
                        var gas = server.System<Content.Server.Atmos.EntitySystems.AtmosphereSystem>()
                            .GetTileMixture(uid, map, tile.GridIndices);
                        if (gas == null || gas.Immutable) continue;
                        var position = $"Roof Z {level}, tile {tile.GridIndices}";
                        Assert.That(gas.Pressure, Is.InRange(90f, 110f), position);
                        Assert.That(gas.GetMoles(Gas.Oxygen), Is.GreaterThan(18f), position);
                        checkedTiles++;
                    }
                }
                Assert.That(checkedTiles, Is.Positive, $"No outdoor floor sampled on +{level}");
                TestContext.Out.WriteLine($"Z +{level}: {checkedTiles} outdoor tiles");
            }
        });
    }

    [Test]
    public async Task LoadmapRestoresOnlyTheSavedStackAndIgnoresLeftoverMaps()
    {
        var pair = Pair;
        var server = pair.Server;
        var entityManager = server.ResolveDependency<IEntityManager>();
        var mapSystem = entityManager.System<SharedMapSystem>();
        var resources = server.ResolveDependency<IResourceManager>();
        var console = server.ResolveDependency<IConsoleHost>();
        var primary = new ResPath("/Maps/Test/DHLoadStack.yml");
        var upperPath = new ResPath("/Maps/Test/DHLoadStack_p1.yml");
        var lowerPath = new ResPath("/Maps/Test/DHLoadStack_m1.yml");

        await server.WaitAssertion(() =>
        {
            resources.UserData.CreateDir(primary.Directory);

            var oldGround = CreatePausedLevel(mapSystem, entityManager, 42, 0, "ground", "level-1", "underground-1");
            var oldUpper = CreatePausedLevel(mapSystem, entityManager, 42, 1, "level-1", string.Empty, "ground");
            var oldLower = CreatePausedLevel(mapSystem, entityManager, 42, -1, "underground-1", "ground", string.Empty);
            var z = server.System<DHZLevelSystem>();
            z.RebuildMapLinks(42);

            var oldGroundId = entityManager.GetComponent<TransformComponent>(oldGround).MapID;
            Assert.That(server.System<DHMapSaveSystem>().TrySaveWithLinked(oldGroundId, primary), Is.True);
            Assert.That(resources.UserData.Exists(primary), Is.True);
            Assert.That(resources.UserData.Exists(upperPath), Is.True);
            Assert.That(resources.UserData.Exists(lowerPath), Is.True);

            var loadId = new MapId(101);
            console.ExecuteCommand($"loadmap 101 {primary}");
            Assert.That(mapSystem.TryGetMap(loadId, out var loadedUid) && loadedUid != null, Is.True);

            var loaded = loadedUid.Value;
            Assert.That(entityManager.TryGetComponent(loaded, out DHZLevelComponent loadedLevel), Is.True);
            Assert.That(loadedLevel.Stack, Is.Not.EqualTo(42));

            var stack = z.Levels(loadedLevel.Stack);
            Assert.That(stack.Select(entry => entry.Level), Is.EqualTo(new[] { -1, 0, 1 }));
            Assert.That(stack.Select(entry => entry.Map), Does.Not.Contain(oldGround));
            Assert.That(stack.Select(entry => entry.Map), Does.Not.Contain(oldUpper));
            Assert.That(stack.Select(entry => entry.Map), Does.Not.Contain(oldLower));
            Assert.That(stack.Single(entry => entry.Level == 0).Map, Is.EqualTo(loaded));

            Assert.That(z.TryGetAdjacentMap(loaded, 1, out var up), Is.True);
            Assert.That(z.TryGetAdjacentMap(loaded, -1, out var down), Is.True);
            Assert.That(up, Is.Not.EqualTo(oldUpper));
            Assert.That(down, Is.Not.EqualTo(oldLower));
            Assert.That(entityManager.GetComponent<TransformComponent>(up).MapID, Is.Not.EqualTo(oldGroundId));

            Assert.That(entityManager.GetComponent<DHZLevelComponent>(oldGround).Stack, Is.EqualTo(42));
            var leftover = z.Levels(42);
            Assert.That(leftover.Select(entry => entry.Map), Is.EquivalentTo(new[] { oldLower, oldGround, oldUpper }));
        });
    }

    [Test]
    public async Task MappingLoadmapRestoresLinkedZLevels()
    {
        var pair = Pair;
        var server = pair.Server;
        var entityManager = server.ResolveDependency<IEntityManager>();
        var mapSystem = entityManager.System<SharedMapSystem>();
        var resources = server.ResolveDependency<IResourceManager>();
        var primary = new ResPath("/Maps/Test/DHMappingLoad.yml");

        await server.WaitAssertion(() =>
        {
            resources.UserData.CreateDir(primary.Directory);
            var ground = CreatePausedLevel(mapSystem, entityManager, 7, 0, "ground", "level-1", string.Empty);
            CreatePausedLevel(mapSystem, entityManager, 7, 1, "level-1", string.Empty, "ground");
            server.System<DHZLevelSystem>().RebuildMapLinks(7);

            var groundId = entityManager.GetComponent<TransformComponent>(ground).MapID;
            Assert.That(server.System<DHMapSaveSystem>().TrySaveWithLinked(groundId, primary), Is.True);

            var loadId = new MapId(102);
            var opts = new DeserializationOptions { StoreYamlUids = true };
            Assert.That(server.System<MapLoaderSystem>().TryLoadMapWithId(loadId, primary, out _, out _, opts), Is.True);
            server.System<DHMapSaveSystem>().TryRestoreLinkedMaps(loadId, primary);

            Assert.That(mapSystem.TryGetMap(loadId, out var loaded) && loaded != null, Is.True);
            var z = server.System<DHZLevelSystem>();
            Assert.That(z.TryGetLevel(loaded.Value, out var level), Is.True);
            Assert.That(z.Levels(level.Stack).Select(entry => entry.Level), Is.EqualTo(new[] { 0, 1 }));
            Assert.That(z.TryGetAdjacentMap(loaded.Value, 1, out _), Is.True);
        });
    }

    [Test]
    public async Task MapinitOnSurfaceInitializesCreatedUpperLevel()
    {
        var pair = Pair;
        var server = pair.Server;
        var entityManager = server.ResolveDependency<IEntityManager>();
        var mapSystem = entityManager.System<SharedMapSystem>();
        var console = server.ResolveDependency<IConsoleHost>();

        await server.WaitAssertion(() =>
        {
            var ground = mapSystem.CreateMap(out var groundMapId, runMapInit: false);
            mapSystem.SetPaused(groundMapId, true);
            mapSystem.CreateGridEntity(groundMapId);

            var created = server.System<DHZTransitSystem>().CreateEmptyLevel(ground, 1, out var error);
            Assert.That(created, Is.Not.Null, error);
            var upper = created.Value;
            var upperId = entityManager.GetComponent<TransformComponent>(upper).MapID;

            Assert.That(mapSystem.IsInitialized(upperId), Is.False);
            Assert.That(mapSystem.IsPaused(upperId), Is.True);

            console.ExecuteCommand($"mapinit {groundMapId}");
            Assert.That(mapSystem.IsInitialized(groundMapId), Is.True);
            Assert.That(mapSystem.IsPaused(groundMapId), Is.False);
            Assert.That(mapSystem.IsInitialized(upperId), Is.True);
            Assert.That(mapSystem.IsPaused(upperId), Is.False);
        });
    }

    [Test]
    public async Task SavemapPausedMappingStackWritesCompanionFiles()
    {
        var pair = Pair;
        var server = pair.Server;
        var entityManager = server.ResolveDependency<IEntityManager>();
        var mapSystem = entityManager.System<SharedMapSystem>();
        var resources = server.ResolveDependency<IResourceManager>();
        var primary = new ResPath("/Maps/Test/DHPausedSave.yml");
        var upperPath = new ResPath("/Maps/Test/DHPausedSave_p1.yml");

        await server.WaitAssertion(() =>
        {
            resources.UserData.CreateDir(primary.Directory);
            var ground = CreatePausedLevel(mapSystem, entityManager, 9, 0, "ground", "level-1", string.Empty);
            CreatePausedLevel(mapSystem, entityManager, 9, 1, "level-1", string.Empty, "ground");
            server.System<DHZLevelSystem>().RebuildMapLinks(9);

            var groundId = entityManager.GetComponent<TransformComponent>(ground).MapID;
            Assert.That(server.System<DHMapSaveSystem>().TrySaveWithLinked(groundId, primary), Is.True);
            Assert.That(resources.UserData.Exists(upperPath), Is.True);
        });
    }

    private static EntityUid CreatePausedLevel(SharedMapSystem mapSystem, IEntityManager entityManager, int stack,
        int level, string key, string above, string below)
    {
        var map = mapSystem.CreateMap(out var mapId, runMapInit: false);
        mapSystem.SetPaused(mapId, true);
        mapSystem.CreateGridEntity(mapId);

        var comp = entityManager.AddComponent<DHZLevelComponent>(map);
        comp.Stack = stack;
        comp.Level = level;
        comp.MapKey = key;
        comp.MapAboveKey = above;
        comp.MapBelowKey = below;
        return map;
    }
}
