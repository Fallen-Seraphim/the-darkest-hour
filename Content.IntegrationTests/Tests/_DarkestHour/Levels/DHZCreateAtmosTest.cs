using Content.Server._DarkestHour.Levels;
using Content.Server._DarkestHour.Carrier;
using Content.Server.Atmos.EntitySystems;
using Content.Shared.Atmos;
using Content.Shared.Atmos.Components;
using Content.IntegrationTests.Fixtures;
using Robust.Shared.Console;
using Robust.Shared.EntitySerialization;
using Robust.Shared.EntitySerialization.Systems;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Maths;
using Robust.Shared.Utility;

namespace Content.IntegrationTests.Tests._DarkestHour.Levels;

/// <summary>
/// Mapping +1 of a breathable surface must keep that surface air on empty tiles.
/// Space Z levels stay vacuum.
/// </summary>
[TestFixture]
public sealed class DHZCreateAtmosTest : GameTest
{
    [Test]
    public async Task AirCommandReplacesColdOutsideAirOnBothRoofs()
    {
        var server = Pair.Server;
        await server.WaitAssertion(() =>
        {
            var maps = server.System<SharedMapSystem>();
            var transit = server.System<DHZTransitSystem>();
            var ground = maps.CreateMap(out var id);
            var console = server.ResolveDependency<IConsoleHost>();
            console.ExecuteCommand($"setmapatmos {id} false 21 21 79");
            var first = transit.CreateEmptyLevel(ground, 1, out _)!.Value;
            var second = transit.CreateEmptyLevel(ground, 2, out _)!.Value;
            console.ExecuteCommand($"setmapatmos {id} air 21");
            foreach (var uid in new[] { ground, first, second })
            {
                var outside = server.EntMan.GetComponent<MapAtmosphereComponent>(uid);
                Assert.That(outside.Space, Is.False);
                Assert.That(outside.Mixture.Temperature, Is.EqualTo(294.15f).Within(0.01f));
                Assert.That(outside.Mixture.Pressure, Is.EqualTo(101.325f).Within(0.01f));
                var sample = server.System<AtmosphereSystem>().GetTileMixture(null, uid, Vector2i.Zero);
                Assert.That(sample.GetMoles(Gas.Oxygen) / sample.TotalMoles,
                    Is.EqualTo(0.21f).Within(0.0001f));
            }
        });
    }

    [Test]
    public async Task VerticalMixConservesBothGases()
    {
        await Pair.Server.WaitAssertion(() =>
        {
            var atmos = Pair.Server.System<AtmosphereSystem>();
            var upper = new GasMixture(2500) { Temperature = 294.15f };
            var lower = new GasMixture(2500) { Temperature = 294.15f };
            upper.SetMoles((int)Gas.Oxygen, 21);
            lower.SetMoles((int)Gas.Nitrogen, 79);
            for (var i = 0; i < 20; i++)
                atmos.MixDeckAir(upper, lower);
            foreach (var mix in new[] { upper, lower })
            {
                Assert.That(mix.GetMoles(Gas.Oxygen), Is.EqualTo(10.5f).Within(0.01f));
                Assert.That(mix.GetMoles(Gas.Nitrogen), Is.EqualTo(39.5f).Within(0.01f));
            }
            Assert.That(atmos.MixDeckAir(upper, GasMixture.SpaceGas), Is.False);
        });
    }

    [TestCase(false, false)]
    [TestCase(true, false)]
    [TestCase(false, true)]
    [TestCase(true, true)]
    public async Task OnlyThroughBreachOpensToSpace(bool lattice, bool carrier)
    {
        var server = Pair.Server;
        var maps = server.System<SharedMapSystem>();
        var atmos = server.System<AtmosphereSystem>();
        var tiles = server.ResolveDependency<ITileDefinitionManager>();
        var center = new Vector2i(0, 0);
        Entity<MapGridComponent> top = default, bottom = default;
        await server.WaitAssertion(() =>
        {
            var ground = maps.CreateMap(out var groundId);
            var roof = server.System<DHZTransitSystem>().CreateEmptyLevel(ground, 1, out _)!.Value;
            var lower = maps.CreateGridEntity(groundId);
            var upper = maps.CreateGridEntity(server.EntMan.GetComponent<TransformComponent>(roof).MapID);
            top = upper;
            bottom = lower;
            if (carrier)
            {
                var decks = server.EntMan.EnsureComponent<DHCarrierDecksComponent>(bottom.Owner);
                var deck = server.EntMan.EnsureComponent<DHCarrierDeckComponent>(top.Owner);
                deck.Hull = bottom.Owner;
                deck.Level = 1;
                decks.Decks.Add((top.Owner, 1));
            }
            var floor = new Tile(tiles["Plating"].TileId);
            for (var x = -1; x <= 1; x++)
            for (var y = -1; y <= 1; y++)
            {
                maps.SetTile(lower, new Vector2i(x,y), floor);
                maps.SetTile(upper, new Vector2i(x,y), floor);
            }
        });
        await Pair.RunTicksSync(60);
        await server.WaitAssertion(() =>
            maps.SetTile(top, center, lattice ? new Tile(tiles["Lattice"].TileId) : Tile.Empty));
        await Pair.RunTicksSync(90);
        await server.WaitAssertion(() =>
        {
            Assert.That(atmos.GetTileMixture(top.Owner, null, center)?.Immutable, Is.False);
            maps.SetTile(bottom, center, Tile.Empty);
        });
        await Pair.RunTicksSync(120);
        await server.WaitAssertion(() =>
            Assert.That(atmos.GetTileMixture(top.Owner, null, center)?.Immutable, Is.True));
    }

    [Test]
    public async Task MappingPlusOneCopiesBreathableSurfaceAtmosphere()
    {
        var pair = Pair;
        var server = pair.Server;
        var entityManager = server.ResolveDependency<IEntityManager>();
        var mapSystem = entityManager.System<SharedMapSystem>();
        var atmos = server.System<AtmosphereSystem>();
        var console = server.ResolveDependency<IConsoleHost>();

        EntityUid emptyMarker = default;
        MapId upperId = default;

        await server.WaitAssertion(() =>
        {
            var ground = mapSystem.CreateMap(out var groundMapId, runMapInit: false);
            mapSystem.SetPaused(groundMapId, true);
            var groundGrid = mapSystem.CreateGridEntity(groundMapId);
            mapSystem.SetTile(groundGrid, new Vector2i(0, 0), new Tile(1));

            var moles = new float[Atmospherics.AdjustedNumberOfGases];
            moles[(int) Gas.Oxygen] = 21.82f;
            moles[(int) Gas.Nitrogen] = 82.10f;
            atmos.SetMapAtmosphere(ground, false, new GasMixture(moles, Atmospherics.T20C));

            var created = server.System<DHZTransitSystem>().CreateEmptyLevel(ground, 1, out var error);
            Assert.That(created, Is.Not.Null, error);
            var upper = created.Value;
            upperId = entityManager.GetComponent<TransformComponent>(upper).MapID;
            var upperGrid = mapSystem.CreateGridEntity(upperId);
            mapSystem.SetTile(upperGrid, new Vector2i(0, 0), new Tile(1));

            Assert.That(entityManager.HasComponent<MapAtmosphereComponent>(upper), Is.True,
                "New mapping +1 of a breathable surface must receive map atmosphere.");

            emptyMarker = entityManager.Spawn("MobObserver", new MapCoordinates(1.5f, 0.5f, upperId));
            AssertBreathable(atmos, emptyMarker, "empty mapping +1 tile before mapinit");

            console.ExecuteCommand($"mapinit {groundMapId}");
            Assert.That(mapSystem.IsInitialized(upperId), Is.True);
            Assert.That(mapSystem.IsPaused(upperId), Is.False);
        });

        await pair.RunTicksSync(20);

        await server.WaitAssertion(() =>
        {
            AssertBreathable(atmos, emptyMarker, "empty mapping +1 tile after mapinit");
        });
    }

    [Test]
    public async Task MappingPlusOneOfSpaceMapStaysVacuum()
    {
        var pair = Pair;
        var server = pair.Server;
        var entityManager = server.ResolveDependency<IEntityManager>();
        var mapSystem = entityManager.System<SharedMapSystem>();
        var atmos = server.System<AtmosphereSystem>();
        var console = server.ResolveDependency<IConsoleHost>();

        EntityUid emptyMarker = default;

        await server.WaitAssertion(() =>
        {
            var ground = mapSystem.CreateMap(out var groundMapId, runMapInit: false);
            mapSystem.SetPaused(groundMapId, true);
            var groundGrid = mapSystem.CreateGridEntity(groundMapId);
            mapSystem.SetTile(groundGrid, new Vector2i(0, 0), new Tile(1));
            atmos.SetMapAtmosphere(ground, true, GasMixture.SpaceGas);

            var created = server.System<DHZTransitSystem>().CreateEmptyLevel(ground, 1, out var error);
            Assert.That(created, Is.Not.Null, error);
            var upper = created.Value;
            var upperId = entityManager.GetComponent<TransformComponent>(upper).MapID;
            var upperGrid = mapSystem.CreateGridEntity(upperId);
            mapSystem.SetTile(upperGrid, new Vector2i(0, 0), new Tile(1));

            emptyMarker = entityManager.Spawn("MobObserver", new MapCoordinates(1.5f, 0.5f, upperId));
            AssertVacuum(atmos, emptyMarker, "empty space +1 tile before mapinit");

            console.ExecuteCommand($"mapinit {groundMapId}");
        });

        await pair.RunTicksSync(20);

        await server.WaitAssertion(() =>
        {
            AssertVacuum(atmos, emptyMarker, "empty space +1 tile after mapinit");
        });
    }

    [Test]
    public async Task MappingLoadLostAngelsThenCreatePlusOneKeepsBreathableAir()
    {
        var pair = Pair;
        var server = pair.Server;
        var entityManager = server.ResolveDependency<IEntityManager>();
        var mapSystem = entityManager.System<SharedMapSystem>();
        var loader = entityManager.System<MapLoaderSystem>();
        var atmos = server.System<AtmosphereSystem>();
        var console = server.ResolveDependency<IConsoleHost>();

        EntityUid emptyMarker = default;

        await server.WaitAssertion(() =>
        {
            var opts = DeserializationOptions.Default with { InitializeMaps = false };
            Assert.That(loader.TryLoadMap(new ResPath("/Maps/_DarkestHour/Uprising/lost_angels.yml"),
                out var loaded, out _, opts), Is.True);
            var surface = loaded.Value.Owner;
            var surfaceId = entityManager.GetComponent<TransformComponent>(surface).MapID;
            Assert.That(mapSystem.IsPaused(surfaceId), Is.True);
            Assert.That(entityManager.HasComponent<MapAtmosphereComponent>(surface), Is.True,
                "Lost Angels mapping map should load with MapAtmosphere.");

            var created = server.System<DHZTransitSystem>().CreateEmptyLevel(surface, 1, out var error);
            Assert.That(created, Is.Not.Null, error);
            var upper = created.Value;
            var upperId = entityManager.GetComponent<TransformComponent>(upper).MapID;
            var upperGrid = mapSystem.CreateGridEntity(upperId);
            mapSystem.SetTile(upperGrid, new Vector2i(0, 0), new Tile(1));

            emptyMarker = entityManager.Spawn("MobObserver", new MapCoordinates(1.5f, 0.5f, upperId));
            AssertBreathable(atmos, emptyMarker, "empty Lost Angels +1 tile before mapinit");

            console.ExecuteCommand($"mapinit {surfaceId}");
        });

        await pair.RunTicksSync(20);

        await server.WaitAssertion(() =>
        {
            AssertBreathable(atmos, emptyMarker, "empty Lost Angels +1 tile after mapinit");
        });
    }

    [Test]
    public async Task MappingPlusOneCreatedBeforeSurfaceAtmosInheritsAirOnMapInit()
    {
        var pair = Pair;
        var server = pair.Server;
        var entityManager = server.ResolveDependency<IEntityManager>();
        var mapSystem = entityManager.System<SharedMapSystem>();
        var atmos = server.System<AtmosphereSystem>();
        var console = server.ResolveDependency<IConsoleHost>();

        EntityUid emptyMarker = default;

        await server.WaitAssertion(() =>
        {
            var ground = mapSystem.CreateMap(out var groundMapId, runMapInit: false);
            mapSystem.SetPaused(groundMapId, true);
            var groundGrid = mapSystem.CreateGridEntity(groundMapId);
            mapSystem.SetTile(groundGrid, new Vector2i(0, 0), new Tile(1));

            var created = server.System<DHZTransitSystem>().CreateEmptyLevel(ground, 1, out var error);
            Assert.That(created, Is.Not.Null, error);
            var upper = created.Value;
            var upperId = entityManager.GetComponent<TransformComponent>(upper).MapID;

            var moles = new float[Atmospherics.AdjustedNumberOfGases];
            moles[(int) Gas.Oxygen] = 21.82f;
            moles[(int) Gas.Nitrogen] = 82.10f;
            atmos.SetMapAtmosphere(ground, false, new GasMixture(moles, Atmospherics.T20C));

            var upperGrid = mapSystem.CreateGridEntity(upperId);
            mapSystem.SetTile(upperGrid, new Vector2i(0, 0), new Tile(1));
            emptyMarker = entityManager.Spawn("MobObserver", new MapCoordinates(1.5f, 0.5f, upperId));

            console.ExecuteCommand($"mapinit {groundMapId}");
        });

        await pair.RunTicksSync(20);

        await server.WaitAssertion(() =>
        {
            AssertBreathable(atmos, emptyMarker,
                "mapping +1 created before surface setmapatmos must inherit breathable air");
        });
    }

    [Test]
    public async Task MappingLoadVal18ePlusOneStaysVacuum()
    {
        var pair = Pair;
        var server = pair.Server;
        var entityManager = server.ResolveDependency<IEntityManager>();
        var mapSystem = entityManager.System<SharedMapSystem>();
        var loader = entityManager.System<MapLoaderSystem>();
        var atmos = server.System<AtmosphereSystem>();
        var console = server.ResolveDependency<IConsoleHost>();

        EntityUid emptyMarker = default;

        await server.WaitAssertion(() =>
        {
            var opts = DeserializationOptions.Default with { InitializeMaps = false };
            Assert.That(loader.TryLoadMap(new ResPath("/Maps/_DarkestHour/Walden/val18e_hermetic.yml"),
                out var loaded, out _, opts), Is.True);
            var surface = loaded.Value.Owner;
            var surfaceId = entityManager.GetComponent<TransformComponent>(surface).MapID;
            Assert.That(entityManager.HasComponent<MapAtmosphereComponent>(surface), Is.False);

            var created = server.System<DHZTransitSystem>().CreateEmptyLevel(surface, 1, out var error);
            Assert.That(created, Is.Not.Null, error);
            var upper = created.Value;
            var upperId = entityManager.GetComponent<TransformComponent>(upper).MapID;
            var upperGrid = mapSystem.CreateGridEntity(upperId);
            mapSystem.SetTile(upperGrid, new Vector2i(0, 0), new Tile(1));
            emptyMarker = entityManager.Spawn("MobObserver", new MapCoordinates(1.5f, 0.5f, upperId));

            console.ExecuteCommand($"mapinit {surfaceId}");
        });

        await pair.RunTicksSync(20);

        await server.WaitAssertion(() =>
        {
            AssertVacuum(atmos, emptyMarker, "val18e +1 empty tile stays vacuum like the surface");
        });
    }

    private static void AssertBreathable(AtmosphereSystem atmos, EntityUid marker, string because)
    {
        var mix = atmos.GetTileMixture(marker, excite: false);
        Assert.That(mix, Is.Not.Null, because);
        Assert.That(mix.Pressure, Is.GreaterThan(Atmospherics.WarningLowPressure), because);
        Assert.That(mix.GetMoles(Gas.Oxygen), Is.GreaterThan(1f), because);
    }

    private static void AssertVacuum(AtmosphereSystem atmos, EntityUid marker, string because)
    {
        var mix = atmos.GetTileMixture(marker, excite: false);
        Assert.That(mix, Is.Not.Null, because);
        Assert.That(mix.GetMoles(Gas.Oxygen), Is.EqualTo(0f), because);
        Assert.That(mix.Pressure, Is.LessThan(Atmospherics.WarningLowPressure), because);
    }
}
