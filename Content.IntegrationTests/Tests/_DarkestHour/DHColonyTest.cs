using Content.IntegrationTests.Fixtures;
using Content.Server._DarkestHour.Assault;
using Content.Server._DarkestHour.ControlPoints;
using Content.Server.Power.Components;
using Content.Shared._DarkestHour.Assault;
using Content.Shared._DarkestHour.ControlPoints;
using Content.Shared.Interaction;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._DarkestHour;

[TestFixture, NonParallelizable]
public sealed class DHColonyTest : GameTest
{
    [Test]
    public async Task FlagCaptureAwardsOnce()
    {
        var map = await Pair.CreateTestMap();
        var em = Pair.Server.EntMan;
        var supply = Pair.Server.System<Content.Server._DarkestHour.Supply.DHCommandPointsSystem>();
        const DHAssaultFaction side = DHAssaultFaction.Expedition;
        EntityUid uid = default;
        var initial = 0;
        await Pair.Server.WaitAssertion(() =>
        {
            uid = SSpawnAtPosition("DHControlPointCustom", map.GridCoords);
            var p = em.GetComponent<DHControlPointComponent>(uid);
            p.CaptureTime = System.TimeSpan.Zero;
            p.PointId = "test-outpost";
            p.DisplayName = "Рубеж";
            p.PointsPerMinute = 7;
            p.CaptureBonus = 23;
            initial = supply.Points(side);
            SSpawnAtPosition("DHFlagONKPlanted", map.GridCoords);
        });
        await Pair.RunTicksSync(240);
        await Pair.Server.WaitAssertion(() =>
        {
            var p = em.GetComponent<DHControlPointComponent>(uid);
            Assert.That(p.Holder, Is.EqualTo(side));
            Assert.That(p.Label, Is.EqualTo("Рубеж"));
            Assert.That(supply.Income(side), Is.EqualTo(7));
            Assert.That(supply.Points(side), Is.EqualTo(initial + 23));
            supply.Captured(p, side);
            Assert.That(supply.Points(side), Is.EqualTo(initial + 23));
        });
    }

    [Test]
    public async Task PowerFollowsSwitchAndControl()
    {
        var map = await Pair.CreateTestMap();
        await Pair.Server.WaitAssertion(() =>
        {
            var em = Pair.Server.EntMan;
            var points = Pair.Server.System<DHControlPointSystem>();
            var pole = SSpawnAtPosition("DHControlPointGenerators", map.GridCoords);
            var point = em.GetComponent<DHControlPointComponent>(pole);
            var console = SSpawnAtPosition("DHGeneratorConsole", map.GridCoords);
            var supply = em.GetComponent<PowerSupplierComponent>(SSpawnAtPosition("DHGridIntake", map.GridCoords));
            var user = SSpawnAtPosition("MobHuman", map.GridCoords);
            var soldier = em.EnsureComponent<DHAssaultFighterComponent>(user);
            soldier.Faction = DHAssaultFaction.Republic;
            void Toggle() => em.EventBus.RaiseLocalEvent(console, new ActivateInWorldEvent(user, console, true));
            points.SetOwner((pole, point), DHAssaultFaction.Republic);
            Assert.That(supply.Enabled);
            Toggle();
            Assert.That(supply.Enabled, Is.False);
            points.SetOwner((pole, point), DHAssaultFaction.Expedition);
            Toggle();
            Assert.That(supply.Enabled, Is.False);
            soldier.Faction = DHAssaultFaction.Expedition;
            Toggle();
            Assert.That(supply.Enabled);
            point.Contested = true;
            Toggle();
            Assert.That(supply.Enabled);
            point.Jammed = true;
            points.RefreshPoint(point.PointId);
            Assert.That(supply.Enabled, Is.False);
            foreach (var side in new[]{"Empire", "Republic", "ONK"})
                SSpawnAtPosition("DHWaveSpawn" + side, map.GridCoords);
        });
    }
}
