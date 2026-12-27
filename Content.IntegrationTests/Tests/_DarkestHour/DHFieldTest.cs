using System.Linq;
using Content.Shared.Verbs;
using Content.Server.Verbs;
using Content.Server._DarkestHour.Assault;
using Content.Shared._DarkestHour.Assault;
using Robust.Shared.GameObjects;
using Content.IntegrationTests.Fixtures;
using Content.Server._DarkestHour.HeavyGuns;
using Content.Shared._DarkestHour.Comms;
using Content.Shared._DarkestHour.HeavyGuns;

namespace Content.IntegrationTests.Tests._DarkestHour;

[TestFixture, NonParallelizable]
public sealed class DHFieldTest : GameTest
{
    [Test]
    public async Task ShipBatteryManualCommands()
    {
        var map = await Pair.CreateTestMap();
        await Pair.Server.WaitAssertion(() =>
        {
            var em = Pair.Server.EntMan;
            var verbs = Pair.Server.System<VerbSystem>();
            var shipGun = SSpawnAtPosition("DHMissileLauncher", map.GridCoords);
            var user = SSpawnAtPosition("MobHuman", map.GridCoords);
            var soldier = em.EnsureComponent<DHAssaultFighterComponent>(user);
            var battery = em.GetComponent<DHInterceptorComponent>(shipGun);
            Verb[] Menu() => verbs.GetLocalVerbs(shipGun, user, typeof(Verb), true)
                .Where(v => v.Text.StartsWith("ПВО")).ToArray();
            soldier.Faction = DHAssaultFaction.Republic;
            Assert.That(Menu(), Is.Empty);
            soldier.Faction = DHAssaultFaction.Empire;
            Menu().Single().Act!();
            Assert.That(battery.Automatic, Is.False);
            var target = SSpawnAtPosition("MobHuman", map.GridCoords);
            em.EnsureComponent<DHAssaultFighterComponent>(target).Faction = DHAssaultFaction.Republic;
            var shuttle = em.EnsureComponent<DHDropshipComponent>(target);
            shuttle.State = DHDropshipState.InFlight;
            Menu().Single(v => v.Text.Contains("Отметить")).Act!();
            Assert.That(battery.Designated, Is.EqualTo(target));
            Menu().Single(v => v.Text.Contains("Огонь")).Act!();
            Assert.That(battery.FireUntil, Is.GreaterThan(TimeSpan.Zero));
            Menu().Single(v => v.Text.Contains("Автомат")).Act!();
            Assert.That(battery.Automatic, Is.True);
            Assert.That(battery.FireUntil, Is.EqualTo(TimeSpan.Zero));
            em.DeleteEntity(target);
        });
    }

    [Test]
    public async Task FieldEquipment()
    {
        var map = await Pair.CreateTestMap();
        await Pair.Server.WaitAssertion(() =>
        {
            var em = Pair.Server.EntMan;
            foreach (var id in new[] { "DHSakura", "DHOak", "DHFir", "DHAmbientLeaves", "DHAmbientWind",
                         "DHAmbientEngine", "DHAmbientGrid", "DHAmbientSiege1", "DHAmbientSiege2",
                         "DHAmbientSiege3", "DHAmbientSiege4", "DHAmbientSiege5", "DHCommsRelayPortableONKFolded" })
            {
                var obj = SSpawnAtPosition(id, map.GridCoords);
                Assert.That(em.EntityExists(obj), Is.True, id);
                em.DeleteEntity(obj);
            }
            foreach (var id in new[] { "DHCommsRelayONK", "DHCommsRelayCarrierONK", "DHCommsRelayPortableONK" })
            {
                var obj = SSpawnAtPosition(id, map.GridCoords);
                var relay = em.GetComponent<DHCommsRelayComponent>(obj);
                Assert.That(relay.Channels.Contains("DHExpeditionCorps"), Is.True);
                Assert.That(relay.Channels.Contains("Syndicate") || relay.Channels.Contains("DHRepublic"), Is.False);
                em.DeleteEntity(obj);
            }
            var guns = Pair.Server.System<DHHeavyGunSystem>();
            var silo = SSpawnAtPosition("DHMissileSilo", map.GridCoords);
            var gun = em.GetComponent<DHInterceptorComponent>(silo);
            Assert.That(guns.CanIntercept(silo, gun, TimeSpan.Zero), Is.False);
            var radar = SSpawnAtPosition("DHRadarRepublic", map.GridCoords);
            Assert.That(guns.CanIntercept(silo, gun, TimeSpan.Zero), Is.True);
            em.GetComponent<DHRadarComponent>(radar).Active = false;
            Assert.That(guns.CanIntercept(silo, gun, TimeSpan.Zero), Is.False);
            gun.Automatic = false;
            gun.InterceptUntil = TimeSpan.FromSeconds(10);
            Assert.That(guns.CanIntercept(silo, gun, TimeSpan.Zero), Is.True);
            Assert.That(guns.CanIntercept(silo, gun, TimeSpan.FromSeconds(11)), Is.False);
        });
    }
}
