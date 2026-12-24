using Content.Server._DarkestHour.ThirdParty;
using Content.Server._DarkestHour.Supply;
using Content.Shared._DarkestHour.Supply;
using Content.Shared.GameTicking.Components;
using Content.Server._DarkestHour.Assault;
using Content.Shared._DarkestHour.Assault;
using Content.IntegrationTests.Fixtures;
using Content.Server.Humanoid.Systems;
using Content.Shared._DarkestHour.Clothing.ModularArmor;
using Content.Shared._RMC14.Marines.Roles.Ranks;
using Content.Shared.Inventory;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._DarkestHour;

[TestFixture, NonParallelizable]
public sealed class DHReserveTest : GameTest
{
    public override PoolSettings PoolSettings => new() { InLobby = true, Dirty = true };

    [Test]
    public async Task QuartermasterOrdersStockAndRestocks()
    {
        var map = await Pair.CreateTestMap();
        await Pair.Server.WaitAssertion(() =>
        {
            var console = SSpawnAtPosition("DHEKComputerCargoOrders", map.GridCoords);
            var lift = SSpawnAtPosition("DHEKCargoLift", map.GridCoords);
            var tags = SSpawnAtPosition("DHEKDogtagsQuartermaster", map.GridCoords);
            var points = Server.System<DHCommandPointsSystem>();
            points.Set(DHAssaultFaction.Expedition, 150);
            SEntMan.EventBus.RaiseLocalEvent(console, new DHSupplyOrderMessage("ras") { Actor = tags });
            Assert.That(SEntMan.GetComponent<DHSupplyElevatorComponent>(lift).Orders, Has.Count.EqualTo(1));
            Assert.That(points.Points(DHAssaultFaction.Expedition), Is.EqualTo(150));
            SEntMan.EventBus.RaiseLocalEvent(console, new DHSupplyRestockMessage("dh-supply-category-ammo") { Actor = tags });
            Assert.That(points.Points(DHAssaultFaction.Expedition), Is.EqualTo(110));
        });
    }

    [Test]
    public async Task ReservePurchasesAreAtomic()
    {
        var map = await Pair.CreateTestMap();
        await Pair.Server.WaitAssertion(() =>
        {
            var rule = SSpawnAtPosition("DHAssaultRule", map.GridCoords);
            SEntMan.EnsureComponent<ActiveGameRuleComponent>(rule);
            var conflict = SEntMan.GetComponent<DHWaldenConflictRuleComponent>(rule);
            var points = Server.System<DHCommandPointsSystem>();
            var recruitment = Server.System<DHThirdPartySystem>();
            foreach (var side in new[] { DHAssaultFaction.Empire, DHAssaultFaction.Republic, DHAssaultFaction.Expedition })
            {
                conflict.Conflict = side == DHAssaultFaction.Expedition ? "DHWaldenVAL24" : "DHWaldenVAL7";
                var console = SSpawnAtPosition("DHComputerCommandTree" + side, map.GridCoords);
                var tickets = SEntMan.GetComponent<DHAssaultRuleComponent>(rule).Tickets;
                var start = tickets[side];
                points.Set(side, 500);
                void Buy(string suffix) => SEntMan.EventBus.RaiseLocalEvent(console,
                    new DHCommandTreeUnlockMessage($"DHNode{side}{suffix}") { Actor = console });
                Buy("Special");
                Assert.That(points.Points(side), Is.EqualTo(500));
                Buy("WaveReserve");
                Buy("WaveReserve");
                Buy("Mobilize");
                Assert.That(tickets[side], Is.EqualTo(start + 15));
                Buy("Special");
                Buy("Special");
                Assert.That(points.Points(side), Is.EqualTo(30));
                Assert.That(recruitment.IsOpen("reserve-" + side));
                recruitment.Close("reserve-" + side);
                Assert.That(points.Points(side), Is.EqualTo(270));
                Buy("Special");
                Assert.That(recruitment.IsOpen("reserve-" + side));
            }
        });
    }

    [Test]
    public async Task MidwayArrivesInAtmosphereWithTenSeats()
    {
        var ground = await Pair.CreateTestMap();
        var sky = await Pair.CreateTestMap();
        await Pair.Server.WaitAssertion(() =>
        {
            var entities = Pair.Server.ResolveDependency<IEntityManager>();
            var surface = entities.GetComponent<TransformComponent>(ground.GridCoords.EntityId).MapUid!.Value;
            var atmosphere = entities.GetComponent<TransformComponent>(sky.GridCoords.EntityId).MapUid!.Value;
            var ships = entities.System<DHDropshipSystem>();
            Assert.That(ships.TryDeployReserve(surface, atmosphere, DHAssaultFaction.Expedition, "Test", 10, out var seats));
            Assert.That(seats.Count, Is.GreaterThanOrEqualTo(10));
            var grid = seats[0].EntityId;
            Assert.That(entities.GetComponent<TransformComponent>(grid).MapUid, Is.EqualTo(atmosphere));
            Assert.That(entities.GetComponent<DHDropshipComponent>(grid).State, Is.EqualTo(DHDropshipState.InFlight));
        });
    }

    [Test]
    public async Task ContractEquipment()
    {
        var map = await Pair.CreateTestMap();
        await Pair.Server.WaitAssertion(() =>
        {
            var entities = Pair.Server.ResolveDependency<IEntityManager>();
            var inventory = entities.System<InventorySystem>();
            foreach (var unit in new[] { "Guard", "Lav", "Raid" })
            foreach (var job in new[] { "Commander", "Technician", "Rifleman", "Gunner", "Specialist", "Medic" })
            {
                if (unit == "Lav" && job == "Gunner" || unit == "Guard" && job == "Technician")
                    continue;
                var id = $"DHReserve{unit}{job}";
                var mob = entities.System<RandomHumanoidSystem>().SpawnRandomHumanoid(id, map.GridCoords, id);
                foreach (var slot in new[] { "id", "ears", "jumpsuit", "head", "outerClothing", "suitstorage", "back", "belt" })
                {
                    Assert.That(inventory.TryGetSlotEntity(mob, slot, out var item), Is.True, id + " " + slot);
                    if (slot == "outerClothing")
                        Assert.That(entities.HasComponent<DHModularArmorComponent>(item), Is.EqualTo(unit == "Guard"), id);
                }
                Assert.That(entities.HasComponent<RankComponent>(mob), Is.True, id);
                entities.DeleteEntity(mob);
            }
        });
    }
}
