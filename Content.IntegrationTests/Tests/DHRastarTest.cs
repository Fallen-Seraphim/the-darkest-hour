using System.Linq;
using Content.Client.UserInterface.Systems.Actions.Widgets;
using Content.IntegrationTests.Fixtures;
using Content.Server.GameTicking;
using Content.Server.Station.Systems;
using Content.Shared._DarkestHour.Rastar;
using Content.Shared.CCVar;
using Content.Shared.GameTicking;
using Content.Shared.Preferences;
using Content.Shared.Station.Components;
using Robust.Client.UserInterface;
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

public sealed class DHRastarRoundStartTest : GameTest
{
    public override PoolSettings PoolSettings => new() { Connected = true, DummyTicker = false, InLobby = true, Dirty = true };

    [Test]
    public async Task StrickenSlotsExcludeObserversAndReserveConcurrentAttempts()
    {
        Server.CfgMan.SetCVar(CCVars.GameMap, "DHDistressSaltern");
        var dummies = await Server.AddDummySessions(5);
        await Pair.RunTicksSync(5);
        var ticker = Server.System<ServerGameTicker>();
        var ready = new[] { ServerSession!, dummies[0], dummies[1] };
        foreach (var session in ready)
            await Pair.SetJobPriorities(session.UserId, ("DHDistressSurvivor", JobPriority.High));
        await Pair.WaitCommand("setgamepreset DHDistressSignal");
        await Server.WaitPost(() =>
        {
            ticker.ToggleReadyAll(true);
            ticker.ToggleReady(dummies[2], false);
            ticker.ToggleReady(dummies[3], false);
            ticker.ToggleReady(dummies[4], false);
        });
        await Pair.WaitCommand("startround");
        await Pair.RunTicksSync(20);

        var jobs = Server.System<ServerStationJobsSystem>();
        EntityUid station = default;
        await Server.WaitAssertion(() =>
        {
            station = Server.System<ServerStationSystem>().GetStations()
                .Single(uid => SEntMan.HasComponent<StationJobsComponent>(uid) &&
                    jobs.GetJobs(uid).ContainsKey("DHDistressStricken"));
            ticker.JoinAsObserver(dummies[2]);
            Assert.That(jobs.TryGetJobSlot(station, "DHDistressStricken", out var free), Is.True);
            Assert.That(free, Is.EqualTo(1));
            var first = new PlayerJobSpawnAttemptEvent(dummies[3], "DHDistressStricken", station);
            SEntMan.EventBus.RaiseEvent(EventSource.Local, first);
            Assert.That(first.Cancelled, Is.False);
            Assert.That(jobs.TryGetJobSlot(station, "DHDistressStricken", out free), Is.True);
            Assert.That(free, Is.Zero);
            ticker.MakeJoinGame(dummies[4], station, "DHDistressStricken");
            Assert.That(dummies[4].AttachedEntity, Is.Null);
            var competing = new PlayerJobSpawnAttemptEvent(dummies[2], "DHDistressStricken", station);
            SEntMan.EventBus.RaiseEvent(EventSource.Local, competing);
            Assert.That(competing.Cancelled, Is.True);
            SEntMan.EventBus.RaiseEvent(EventSource.Local, new PlayerJobSpawnAttemptFinishedEvent(competing));
            Assert.That(jobs.TryGetJobSlot(station, "DHDistressStricken", out free), Is.True);
            Assert.That(free, Is.Zero);
            SEntMan.EventBus.RaiseEvent(EventSource.Local, new PlayerJobSpawnAttemptFinishedEvent(first));
            Assert.That(jobs.TryGetJobSlot(station, "DHDistressStricken", out free), Is.True);
            Assert.That(free, Is.EqualTo(1));
            ticker.MakeJoinGame(dummies[3], station, "DHDistressStricken");
            Assert.That(dummies[3].AttachedEntity, Is.Not.Null);
            Assert.That(SEntMan.HasComponent<DHRastarStrickenComponent>(dummies[3].AttachedEntity), Is.True);
            Assert.That(jobs.TryGetJobSlot(station, "DHDistressStricken", out free), Is.True);
            Assert.That(free, Is.Zero);
            ticker.MakeJoinGame(dummies[4], station, "DHDistressRastarMind");
            Assert.That(SEntMan.HasComponent<DHRastarMindComponent>(dummies[4].AttachedEntity), Is.True);
            ticker.SpawnObserver(dummies[0]);
            ticker.SpawnObserver(dummies[1]);
            Assert.That(SEntMan.HasComponent<DHRastarStrickenComponent>(dummies[3].AttachedEntity), Is.True);
            Assert.That(jobs.TryGetJobSlot(station, "DHDistressStricken", out free), Is.True);
            Assert.That(free, Is.Zero);
        });
    }

    [Test]
    public async Task ReadyPlayerSeesActions()
    {
        Server.CfgMan.SetCVar(CCVars.GameMap, "DHDistressSaltern");
        await Pair.SetJobPriority("DHDistressRastarMind", JobPriority.High);
        await Pair.WaitCommand("setgamepreset DHDistressSignal");
        await Server.WaitPost(() => Server.System<ServerGameTicker>().ToggleReadyAll(true));
        await Pair.WaitCommand("startround");
        await Pair.RunTicksSync(20);

        await Server.WaitAssertion(() =>
        {
            var entity = ServerSession!.AttachedEntity;
            Assert.That(entity, Is.Not.Null);
            Assert.That(SEntMan.HasComponent<DHRastarMindComponent>(entity), Is.True);
        });

        var ui = Client.ResolveDependency<IUserInterfaceManager>();
        await Client.WaitAssertion(() =>
        {
            var bar = ui.GetActiveUIWidgetOrNull<ActionsBar>();
            Assert.That(bar, Is.Not.Null);
            var displayedActions = bar!.ActionsContainer.GetButtons()
                .Where(button => button.Action != null)
                .Select(button => CEntMan.GetComponent<MetaDataComponent>(button.Action!.Value.Owner)
                    .EntityPrototype?.ID)
                .ToArray();
            Assert.That(displayedActions, Is.SupersetOf(new[]
            {
                "DHActionRastarBuildMenu",
                "DHActionRastarPheromones",
                "DHActionRastarMindDegrade",
                "DHActionRastarMark",
                "DHActionRastarBoost",
                "DHActionRastarToCore",
                "DHActionRastarStatus",
            }));
            Assert.That(displayedActions, Does.Not.Contain("DHActionRastarBuildNode"));
        });
    }
}
