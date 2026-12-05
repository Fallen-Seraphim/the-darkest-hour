using System.Linq;
using System.Numerics;
using Content.Client._DarkestHour.Rastar;
using Content.Client.UserInterface.Systems.Actions.Widgets;
using Content.IntegrationTests.Fixtures;
using Content.Server._DarkestHour.Rastar;
using Content.Server.Mind;
using Content.Shared._DarkestHour.Rastar;
using Content.Shared._DarkestHour.Roles;
using Content.Shared.Actions;
using Content.Shared.Damage;
using Content.Shared.Damage.Systems;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Systems;
using Robust.Client.UserInterface;
using Robust.Server.GameObjects;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests;

public sealed class DHRastarEvolutionTest : GameTest
{
    public override PoolSettings PoolSettings => new() { Connected = true, DummyTicker = false, Dirty = true };

    [TestCase(DHRastarEvolutionChoice.Ram, DHRastarForm.Ram, 150, "DHActionRastarSlam", DHRastarEvolutionChoice.Resilience)]
    [TestCase(DHRastarEvolutionChoice.Hunter, DHRastarForm.Hunter, 100, "DHActionRastarRush", DHRastarEvolutionChoice.Power)]
    [TestCase(DHRastarEvolutionChoice.Sprayer, DHRastarForm.Sprayer, 120, "DHActionRastarSporeShot", DHRastarEvolutionChoice.Power)]
    [TestCase(DHRastarEvolutionChoice.Sporebearer, DHRastarForm.Sporebearer, 120, "DHActionRastarMend", DHRastarEvolutionChoice.Power)]
    public async Task EvolutionRequiresStagesAndSpendsBiomass(
        DHRastarEvolutionChoice specialization, DHRastarForm form, int cost, string ability,
        DHRastarEvolutionChoice upgrade)
    {
        await Pair.CreateTestMap();
        var coords = Pair.TestMap!.GridCoords;
        var rastar = Server.System<DHRastarSystem>();
        var minds = Server.System<MindSystem>();
        var actions = Server.System<SharedActionsSystem>();
        var ui = Server.System<UserInterfaceSystem>();
        EntityUid body = default;
        EntityUid processor = default;
        DHRastarMindComponent biomass = default!;

        await Server.WaitAssertion(() =>
        {
            var biomassEntity = SSpawnAtPosition("DHRastarMindPlayer", coords);
            biomass = SEntMan.GetComponent<DHRastarMindComponent>(biomassEntity);
            biomass.Points = 400;
            biomass.Regen = 0;
            body = SSpawnAtPosition("MobHuman", coords);
            minds.MakeSentient(body);
            var mind = minds.CreateMind(ServerSession!.UserId, "Rastar test");
            minds.TransferTo(mind, body);
            rastar.MakeStricken(body);
            Assert.That(actions.GetActions(body).Count(action =>
                SEntMan.GetComponent<MetaDataComponent>(action.Owner).EntityPrototype?.ID == "DHActionRastarEvolutionMenu"),
                Is.EqualTo(1));
            Assert.That(actions.GetActions(body).Any(action =>
                SEntMan.GetComponent<MetaDataComponent>(action.Owner).EntityPrototype?.ID == "DHActionRastarRush"),
                Is.False);
            ui.OpenUi(body, DHRastarEvolutionUiKey.Key, body);
        });

        await Pair.RunTicksSync(15);
        await AssertVisibleActions("DHActionRastarEvolutionMenu");
        await SendChoice(body, DHRastarEvolutionChoice.Mature);
        await Server.WaitAssertion(() =>
        {
            Assert.That(SEntMan.GetComponent<DHRastarEvolutionComponent>(body).Stage,
                Is.EqualTo(DHRastarEvolutionStage.Stricken));
            Assert.That(biomass.Points, Is.EqualTo(400));
            processor = SSpawnAtPosition("DHRastarProcessor", coords);
        });

        await SendChoice(body, DHRastarEvolutionChoice.Hunter);
        await Server.WaitAssertion(() =>
        {
            Assert.That(SEntMan.GetComponent<DHRastarEvolutionComponent>(body).Stage,
                Is.EqualTo(DHRastarEvolutionStage.Stricken));
            Assert.That(biomass.Points, Is.EqualTo(400));
            biomass.Points = 0;
        });

        await SendChoice(body, DHRastarEvolutionChoice.Mature);
        await Server.WaitAssertion(() =>
        {
            Assert.That(SEntMan.GetComponent<DHRastarEvolutionComponent>(body).Stage,
                Is.EqualTo(DHRastarEvolutionStage.Stricken));
            Assert.That(biomass.Points, Is.Zero);
            biomass.Points = 400;
        });

        await SendChoice(body, DHRastarEvolutionChoice.Mature);
        await Server.WaitAssertion(() =>
        {
            Assert.That(SEntMan.GetComponent<DHRastarEvolutionComponent>(body).Stage,
                Is.EqualTo(DHRastarEvolutionStage.Mature));
            Assert.That(actions.GetActions(body).Count(action =>
                SEntMan.GetComponent<MetaDataComponent>(action.Owner).EntityPrototype?.ID == "DHActionRastarRush"),
                Is.EqualTo(1));
            Assert.That(biomass.Points, Is.EqualTo(340));
        });

        if (form == DHRastarForm.Hunter)
        {
            await Server.WaitPost(() =>
            {
                var rush = actions.GetActions(body).Single(action =>
                    SEntMan.GetComponent<MetaDataComponent>(action.Owner).EntityPrototype?.ID == "DHActionRastarRush");
                actions.PerformAction(body, rush);
                Assert.That(SEntMan.HasComponent<DHCombatStanceComponent>(body), Is.False);
            });
            await Pair.RunTicksSync(40);
            await Server.WaitAssertion(() =>
                Assert.That(SEntMan.HasComponent<DHCombatStanceComponent>(body), Is.True));
        }

        await SendChoice(body, specialization);
        await Server.WaitAssertion(() =>
        {
            Assert.That(ServerSession!.AttachedEntity, Is.Not.Null);
            body = ServerSession.AttachedEntity!.Value;
            var evolution = SEntMan.GetComponent<DHRastarEvolutionComponent>(body);
            Assert.That(evolution.Stage, Is.EqualTo(DHRastarEvolutionStage.Specialized));
            Assert.That(evolution.Form, Is.EqualTo(form));
            Assert.That(actions.GetActions(body).Any(action =>
                SEntMan.GetComponent<MetaDataComponent>(action.Owner).EntityPrototype?.ID == ability), Is.True);
            Assert.That(biomass.Points, Is.EqualTo(340 - cost));
            ui.OpenUi(body, DHRastarEvolutionUiKey.Key, body);
        });

        if (form is DHRastarForm.Ram or DHRastarForm.Sprayer or DHRastarForm.Sporebearer)
        {
            EntityUid target = default;
            var damage = Server.System<DamageableSystem>();
            var before = 0f;
            await Server.WaitPost(() =>
            {
                var action = actions.GetActions(body).Single(candidate =>
                    SEntMan.GetComponent<MetaDataComponent>(candidate.Owner).EntityPrototype?.ID == ability);
                if (form == DHRastarForm.Ram)
                {
                    target = SSpawnAtPosition("MobHuman", coords.Offset(new Vector2(1f, 0f)));
                    actions.PerformAction(body, action, new DHRastarSlamActionEvent { Target = target });
                    Assert.That(damage.GetTotalDamage(target).Float(), Is.Zero);
                }
                else if (form == DHRastarForm.Sprayer)
                {
                    actions.PerformAction(body, action, new DHRastarSporeShotActionEvent { Target = coords });
                    Assert.That(SEntMan.EntityQuery<MetaDataComponent>().Any(meta =>
                        meta.EntityPrototype?.ID == "DHRastarSporeCloud"), Is.False);
                }
                else
                {
                    damage.TryChangeDamage(body, new DamageSpecifier { DamageDict = { ["Blunt"] = 30 } });
                    before = damage.GetTotalDamage(body).Float();
                    actions.PerformAction(body, action);
                    Assert.That(damage.GetTotalDamage(body).Float(), Is.EqualTo(before));
                }
            });
            await Pair.RunTicksSync(40);
            await Server.WaitAssertion(() =>
            {
                if (form == DHRastarForm.Ram)
                    Assert.That(damage.GetTotalDamage(target).Float(), Is.GreaterThan(0));
                else if (form == DHRastarForm.Sprayer)
                    Assert.That(SEntMan.EntityQuery<MetaDataComponent>().Any(meta =>
                        meta.EntityPrototype?.ID == "DHRastarSporeCloud"), Is.True);
                else
                    Assert.That(damage.GetTotalDamage(body).Float(), Is.LessThan(before));
            });
        }

        await Pair.RunTicksSync(15);
        await AssertVisibleActions("DHActionRastarEvolutionMenu", ability);
        var thresholds = Server.System<MobThresholdSystem>();
        var previousThreshold = 0f;
        if (upgrade == DHRastarEvolutionChoice.Resilience)
            await Server.WaitPost(() => previousThreshold = thresholds.GetThresholdForState(body, MobState.Dead).Float());
        await SendChoice(body, upgrade);
        await SendChoice(body, upgrade == DHRastarEvolutionChoice.Power
            ? DHRastarEvolutionChoice.Resilience
            : DHRastarEvolutionChoice.Power);
        await Server.WaitAssertion(() =>
        {
            var evolution = SEntMan.GetComponent<DHRastarEvolutionComponent>(body);
            Assert.That(evolution.Stage, Is.EqualTo(DHRastarEvolutionStage.Upgraded));
            Assert.That(evolution.Upgrade, Is.EqualTo(upgrade == DHRastarEvolutionChoice.Power
                ? DHRastarUpgrade.Power
                : DHRastarUpgrade.Resilience));
            if (form == DHRastarForm.Hunter)
                Assert.That(SEntMan.GetComponent<DHRastarInfectiveMeleeComponent>(body).Chance, Is.EqualTo(0.5f));
            if (upgrade == DHRastarEvolutionChoice.Resilience)
                Assert.That(thresholds.GetThresholdForState(body, MobState.Dead).Float(),
                    Is.EqualTo(previousThreshold * 1.25f));
            Assert.That(biomass.Points, Is.EqualTo(240 - cost));
            SDeleteNow(processor);
        });
    }

    private async Task SendChoice(EntityUid body, DHRastarEvolutionChoice choice)
    {
        var net = SEntMan.GetNetEntity(body);
        await Client.WaitAssertion(() =>
        {
            var clientBody = CEntMan.GetEntity(net);
            var interfaces = CEntMan.GetComponent<UserInterfaceComponent>(clientBody);
            Assert.That(interfaces.ClientOpenInterfaces.TryGetValue(DHRastarEvolutionUiKey.Key, out var bui), Is.True);
            Assert.That(bui, Is.TypeOf<DHRastarEvolutionBoundUserInterface>());
            bui!.SendMessage(new DHRastarEvolutionSelectMessage(choice));
        });
        await Pair.RunTicksSync(15);
    }

    private async Task AssertVisibleActions(params string[] expected)
    {
        var ui = Client.ResolveDependency<IUserInterfaceManager>();
        await Client.WaitAssertion(() =>
        {
            var bar = ui.GetActiveUIWidgetOrNull<ActionsBar>();
            Assert.That(bar, Is.Not.Null);
            var displayed = bar!.ActionsContainer.GetButtons()
                .Where(button => button.Action != null)
                .Select(button => CEntMan.GetComponent<MetaDataComponent>(button.Action!.Value.Owner)
                    .EntityPrototype?.ID)
                .ToArray();
            Assert.That(displayed, Is.SupersetOf(expected));
        });
    }
}
