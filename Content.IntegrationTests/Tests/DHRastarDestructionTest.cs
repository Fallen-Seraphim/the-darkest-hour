using System.Collections.Generic;
using System.Numerics;
using Content.IntegrationTests.Fixtures;
using Content.Server._DarkestHour.Atmos.Fire;
using Content.Server.Atmos.EntitySystems;
using Content.Shared._DarkestHour.Atmos.Fire;
using Content.Shared._DarkestHour.Weapons.Impacts;
using Content.Shared.Atmos;
using Content.Shared.Damage;
using Content.Shared.Damage.Systems;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests;

public sealed class DHRastarDestructionTest : GameTest
{
    public override PoolSettings PoolSettings => new() { Connected = true, DummyTicker = false, Dirty = true };

    [Test]
    public async Task AllStructuresAccumulateDamageAndAreDestroyed()
    {
        await Pair.CreateTestMap();
        var coords = Pair.TestMap!.GridCoords;
        var damage = Server.System<DamageableSystem>();
        var entities = new List<EntityUid>();
        var structures = new (string Id, int Threshold)[]
        {
            ("DHRastarCover", 20),
            ("DHRastarCore", 800),
            ("DHRastarNode", 200),
            ("DHRastarSporangium", 200),
            ("DHRastarProcessor", 200),
            ("DHRastarMembrane", 150),
            ("DHRastarDoor", 150),
            ("DHRastarTrap", 40),
        };

        await Server.WaitAssertion(() =>
        {
            foreach (var (id, threshold) in structures)
            {
                foreach (var type in new[] { "Heat", "Caustic" })
                {
                    var entity = SSpawnAtPosition(id, coords.Offset(new Vector2(entities.Count * 2, 0)));
                    entities.Add(entity);
                    Assert.That(SEntMan.GetComponent<DHImpactMaterialComponent>(entity).Material,
                        Is.EqualTo(DHImpactMaterial.Flesh), id);
                    Assert.That(damage.TryChangeDamage(entity, new DamageSpecifier { DamageDict = { [type] = 1 } }), Is.True, id);
                    Assert.That(damage.GetTotalDamage(entity).Float(), Is.GreaterThan(0).And.LessThan(threshold), id);
                    Assert.That(SEntMan.EntityExists(entity), Is.True, id);
                    damage.TryChangeDamage(entity, new DamageSpecifier { DamageDict = { [type] = threshold * 2 } });
                }
            }
        });

        await Pair.RunTicksSync(3);
        await Server.WaitAssertion(() =>
        {
            foreach (var entity in entities)
                Assert.That(SEntMan.EntityExists(entity), Is.False);
        });
    }

    [Test]
    public async Task RasProjectilesHitStructures()
    {
        await Pair.CreateTestMap();
        var coords = Pair.TestMap!.GridCoords;
        var map = Server.System<SharedMapSystem>();
        var physics = Server.System<SharedPhysicsSystem>();
        var damage = Server.System<DamageableSystem>();
        var structures = new List<EntityUid>();

        await Server.WaitAssertion(() =>
        {
            var ids = new[] { "DHRastarCore", "DHRastarNode", "DHRastarSporangium",
                "DHRastarProcessor", "DHRastarMembrane", "DHRastarDoor" };
            for (var i = 0; i < ids.Length; i++)
            {
                var location = coords.Offset(new Vector2(3, i * 3));
                map.SetTile(Pair.TestMap.Grid, Pair.TestMap.Grid.Comp, location, Pair.TestMap.Tile.Tile);
                structures.Add(SSpawnAtPosition(ids[i], location));
                var bullet = SSpawnAtPosition("DHBullet558x63RAS", location.Offset(new Vector2(-2, 0)));
                physics.SetLinearVelocity(bullet, new Vector2(10, 0));
            }
        });

        await Pair.RunTicksSync(30);
        await Server.WaitAssertion(() =>
        {
            foreach (var entity in structures)
                Assert.That(damage.GetAllDamage(entity).DamageDict["Caustic"].Float(), Is.GreaterThan(0),
                    SEntMan.GetComponent<MetaDataComponent>(entity).EntityName);
        });
    }

    [Test]
    public async Task NapalmIgnitesAndDamagesStructures()
    {
        await Pair.CreateTestMap();
        var coords = Pair.TestMap!.GridCoords;
        var map = Server.System<SharedMapSystem>();
        var fire = Server.System<DHFireSystem>();
        var damage = Server.System<DamageableSystem>();
        var structures = new List<EntityUid>();

        await Server.WaitAssertion(() =>
        {
            var atmosphere = new GasMixture(2500) { Temperature = Atmospherics.T20C };
            atmosphere.AdjustMoles(Gas.Oxygen, 100);
            atmosphere.AdjustMoles(Gas.Nitrogen, 300);
            Server.System<AtmosphereSystem>().SetMapAtmosphere(Pair.TestMap.MapUid, false, atmosphere);
            ProtoId<DHFlammableReagentPrototype> napalm = "Napalm";
            var fuel = Server.ResolveDependency<IPrototypeManager>().Index(napalm);
            var ids = new[] { "DHRastarCover", "DHRastarCore", "DHRastarNode", "DHRastarSporangium",
                "DHRastarProcessor", "DHRastarMembrane", "DHRastarDoor", "DHRastarTrap" };
            for (var i = 0; i < ids.Length; i++)
            {
                var location = coords.Offset(new Vector2(i * 3 + 0.5f, 0.5f));
                map.SetTile(Pair.TestMap.Grid, Pair.TestMap.Grid.Comp, location, Pair.TestMap.Tile.Tile);
                structures.Add(SSpawnAtPosition(ids[i], location));
                var tile = map.TileIndicesFor(Pair.TestMap.Grid, Pair.TestMap.Grid.Comp, location);
                Assert.That(fire.SpawnFire(Pair.TestMap.Grid, tile, fuel, 10), Is.Not.Null, ids[i]);
            }
        });

        await Pair.RunTicksSync(90);
        await Server.WaitAssertion(() =>
        {
            foreach (var entity in structures)
            {
                if (SEntMan.EntityExists(entity))
                    Assert.That(damage.GetTotalDamage(entity).Float(), Is.GreaterThan(0),
                        SEntMan.GetComponent<MetaDataComponent>(entity).EntityName);
            }
        });
    }
}
