using System.Linq;
using Content.Client.UserInterface.Systems.Actions.Widgets;
using Content.IntegrationTests.Fixtures;
using Content.Server.GameTicking;
using Content.Shared._DarkestHour.Rastar;
using Content.Shared.CCVar;
using Content.Shared.Preferences;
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
                "DHActionRastarBuildNode",
                "DHActionRastarBuildSporangium",
                "DHActionRastarBuildProcessor",
                "DHActionRastarBuildMembrane",
                "DHActionRastarBuildCore",
                "DHActionRastarBuildDoor",
                "DHActionRastarBuildTrap",
                "DHActionRastarMark",
                "DHActionRastarBoost",
                "DHActionRastarToCore",
                "DHActionRastarStatus",
            }));
        });
    }
}
