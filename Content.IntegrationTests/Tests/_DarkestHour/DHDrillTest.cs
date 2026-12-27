using System.Linq;
using System.Numerics;
using Content.Client._DarkestHour.Squads;
using Content.Client.UserInterface.Controls;
using Content.IntegrationTests.Fixtures;
using Content.Server._DarkestHour.Squads;
using Content.Shared._DarkestHour.Squads;
using Content.Shared._RMC14.Marines.Roles.Ranks;
using Content.Shared.ActionBlocker;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;

namespace Content.IntegrationTests.Tests._DarkestHour;

[TestFixture, NonParallelizable]
public sealed class DHDrillTest : GameTest
{
    [Test]
    public async Task WheelHasThreeOrders()
    {
        await Pair.Client.WaitAssertion(() =>
        {
            var menu = DHDrillMenuSystem.CreateMenu(_ => Assert.Fail("Opening the wheel issued an order"));
            var buttons = menu.Children.OfType<RadialContainer>().Single().Children.OfType<RadialMenuButton>().ToList();
            Assert.That(buttons, Has.Count.EqualTo(3));
            Assert.That(buttons.Select(b => b.ToolTip).Distinct().Count(), Is.EqualTo(3));
        });
    }

    [Test]
    public async Task OrdersRespectRankUnitRangeAndCooldown()
    {
        var map = await Pair.CreateTestMap();
        var em = Pair.Server.EntMan;
        var blocker = Pair.Server.System<ActionBlockerSystem>();
        EntityUid junior = default;
        await Pair.Server.WaitAssertion(() =>
        {
            var ranks = Pair.Server.System<SharedRankSystem>();
            var orders = Pair.Server.System<DHDrillSystem>();
            EntityUid SpawnRank(string rank, int distance = 0)
            {
                var uid = SSpawnAtPosition("MobHuman", new EntityCoordinates(map.GridCoords.EntityId,
                    map.GridCoords.Position + new Vector2(distance, 0)));
                ranks.SetRank(uid, rank);
                return uid;
            }
            var boss = SpawnRank("DHRankRepublicCaptain");
            junior = SpawnRank("DHRankRepublicPrivate", 2);
            var peer = SpawnRank("DHRankRepublicCaptain");
            var senior = SpawnRank("DHRankRepublicMajor");
            var far = SpawnRank("DHRankRepublicPrivate", 10);
            var enemy = SpawnRank("DHRankOncRecruit");
            var reserve = SpawnRank("DHReserveLav0");
            Assert.That(em.GetComponent<DHDrillOfficerComponent>(boss).Action, Is.Not.Null);
            Assert.That(orders.Issue(junior, DHDrillOrder.Silence), Is.False);
            Assert.That(orders.Issue(boss, DHDrillOrder.Silence), Is.True);
            Assert.That(blocker.CanSpeak(junior), Is.False);
            foreach (var other in new[] { boss, peer, senior, far, enemy, reserve })
                Assert.That(blocker.CanSpeak(other), Is.True);
            Assert.That(orders.Issue(boss, DHDrillOrder.Salute), Is.False);
            Assert.That(orders.Issue(SpawnRank("DHRankOncEnsign"), DHDrillOrder.Warcry), Is.True);
            Assert.That(orders.Issue(SpawnRank("DHRankImperialJuniorInfantryOfficer"), DHDrillOrder.Salute), Is.True);
            Assert.That(orders.Issue(SpawnRank("DHReserveLav2"), DHDrillOrder.Silence), Is.True);
            Assert.That(blocker.CanSpeak(reserve), Is.False);
            ranks.SetRank(peer, "DHRankRepublicSergeant");
            Assert.That(orders.Issue(peer, DHDrillOrder.Silence), Is.False);
        });
        await Pair.RunTicksSync(700);
        await Pair.Server.WaitAssertion(() => Assert.That(blocker.CanSpeak(junior), Is.True));
    }
}
