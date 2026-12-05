using System.Linq;
using System.Collections.Generic;
using System.Numerics;
using System.Reflection;
using Content.Client._DarkestHour.Rastar;
using Content.Client.UserInterface.Systems.Actions.Widgets;
using Content.IntegrationTests.Fixtures;
using Content.Server._DarkestHour.Rastar;
using Content.Server.Mind;
using Content.Server.Gravity;
using Content.Server.NPC.HTN;
using Content.Shared._DarkestHour.Rastar;
using Content.Shared._DarkestHour.Roles;
using Content.Shared.Actions;
using Content.Shared.Body;
using Content.Shared.Damage;
using Content.Shared.Damage.Systems;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Systems;
using Content.Shared.Mobs.Components;
using Content.Shared.Stunnable;
using Content.Shared.Standing;
using Content.Shared.Interaction;
using Content.Shared.Inventory;
using Content.Shared.StatusEffect;
using Content.Shared.Gravity;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Server.GameObjects;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests;

public sealed class DHRastarEvolutionTest : GameTest
{
    public override PoolSettings PoolSettings => new() { Connected = true, DummyTicker = false, Dirty = true };

    [TestCase(DHRastarEvolutionChoice.Ram, DHRastarForm.Ram, 150, "DHActionRastarSlam", DHRastarEvolutionChoice.Resilience, "DHActionRastarGuardian")]
    [TestCase(DHRastarEvolutionChoice.Ram, DHRastarForm.Ram, 150, "DHActionRastarSlam", DHRastarEvolutionChoice.Power, "DHActionRastarBrute")]
    [TestCase(DHRastarEvolutionChoice.Hunter, DHRastarForm.Hunter, 100, "DHActionRastarRush", DHRastarEvolutionChoice.Power, "DHActionRastarTrapper")]
    [TestCase(DHRastarEvolutionChoice.Hunter, DHRastarForm.Hunter, 100, "DHActionRastarRush", DHRastarEvolutionChoice.Resilience, "DHActionRastarTracker")]
    [TestCase(DHRastarEvolutionChoice.Sprayer, DHRastarForm.Sprayer, 120, "DHActionRastarSporeShot", DHRastarEvolutionChoice.Power, "DHActionRastarArtillery")]
    [TestCase(DHRastarEvolutionChoice.Sprayer, DHRastarForm.Sprayer, 120, "DHActionRastarSporeShot", DHRastarEvolutionChoice.Resilience, "DHActionRastarPoisoner")]
    [TestCase(DHRastarEvolutionChoice.Sporebearer, DHRastarForm.Sporebearer, 120, "DHActionRastarMend", DHRastarEvolutionChoice.Power, "DHActionRastarHealer")]
    [TestCase(DHRastarEvolutionChoice.Sporebearer, DHRastarForm.Sporebearer, 120, "DHActionRastarMend", DHRastarEvolutionChoice.Resilience, "DHActionRastarGardener")]
    public async Task EvolutionRequiresStagesAndSpendsBiomass(
        DHRastarEvolutionChoice specialization, DHRastarForm form, int cost, string ability,
        DHRastarEvolutionChoice upgrade, string subclassAbility)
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
                Is.True);
            ui.OpenUi(body, DHRastarEvolutionUiKey.Key, body);
        });
        await Pair.RunTicksSync(15);
        await AssertVisibleActions("DHActionRastarEvolutionMenu");
        if (form == DHRastarForm.Hunter && upgrade == DHRastarEvolutionChoice.Power)
        {
            var net = SEntMan.GetNetEntity(body);
            await Client.WaitAssertion(() =>
            {
                var clientBody = CEntMan.GetEntity(net);
                var interfaces = CEntMan.GetComponent<UserInterfaceComponent>(clientBody);
                var bui = interfaces.ClientOpenInterfaces[DHRastarEvolutionUiKey.Key];
                var window = typeof(DHRastarEvolutionBoundUserInterface).GetField("_window", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(bui)!;
                var preview = (BoxContainer) typeof(DHRastarEvolutionWindow).GetField("_preview", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(window)!;
                var sprite = (SpriteView) preview.Children.Single();
                Assert.That(sprite.Entity, Is.Not.Null);
                var visual = Client.System<SharedVisualBodySystem>();
                Assert.That(visual.TryGatherMarkingsData(sprite.Entity!.Value.Owner, null, out var profiles, out _, out _), Is.True);
                Assert.That(profiles, Is.Not.Empty);
                Assert.That(profiles!.Values.All(profile => profile.SkinColor == DHRastarEvolution.MatureSkin), Is.True);
                var inventory = Client.System<InventorySystem>();
                Assert.That(inventory.TryGetSlotEntity(sprite.Entity.Value.Owner, "head", out var bloom), Is.True);
                Assert.That(CEntMan.GetComponent<MetaDataComponent>(bloom!.Value).EntityPrototype?.ID, Is.EqualTo("DHRastarBloom"));
            });
        }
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

        await Server.WaitPost(() =>
        {
            var personal = SEntMan.GetComponent<DHRastarPersonalBiomassComponent>(body);
            personal.Amount = 40f;
            personal.Regen = 0f;
            personal.CoverRegen = 0f;
        });
        await SendChoice(body, specialization);
        await Server.WaitAssertion(() =>
        {
            Assert.That(ServerSession!.AttachedEntity, Is.Not.Null);
            body = ServerSession.AttachedEntity!.Value;
            var evolution = SEntMan.GetComponent<DHRastarEvolutionComponent>(body);
            Assert.That(evolution.Stage, Is.EqualTo(DHRastarEvolutionStage.Specialized));
            Assert.That(evolution.Form, Is.EqualTo(form));
            Assert.That(SEntMan.GetComponent<DHRastarPersonalBiomassComponent>(body).Amount,
                Is.InRange(40f, 44f));
            Assert.That(actions.GetActions(body).Any(action =>
                SEntMan.GetComponent<MetaDataComponent>(action.Owner).EntityPrototype?.ID == ability), Is.True);
            Assert.That(biomass.Points, Is.EqualTo(340 - cost));
            ui.OpenUi(body, DHRastarEvolutionUiKey.Key, body);
        });

        var newBody = SEntMan.GetNetEntity(body);
        await Client.WaitAssertion(() =>
        {
            var clientBody = CEntMan.GetEntity(newBody);
            Assert.That(CEntMan.GetComponent<DHRastarPersonalBiomassComponent>(clientBody).Amount,
                Is.InRange(40f, 44f));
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
            Assert.That(ui.TryGetUiState<DHRastarEvolutionState>(body, DHRastarEvolutionUiKey.Key, out var state), Is.True);
            Assert.That(state!.Form, Is.EqualTo(form));
            Assert.That(state.Upgrade, Is.EqualTo(evolution.Upgrade));
            Assert.That(state.NearProcessor, Is.True);
            if (form == DHRastarForm.Hunter && upgrade == DHRastarEvolutionChoice.Power)
                Assert.That(SEntMan.GetComponent<DHRastarInfectiveMeleeComponent>(body).Chance, Is.EqualTo(0.5f));
            if (upgrade == DHRastarEvolutionChoice.Resilience)
                Assert.That(thresholds.GetThresholdForState(body, MobState.Dead).Float(),
                    Is.EqualTo(previousThreshold * 1.25f));
            Assert.That(biomass.Points, Is.EqualTo(240 - cost));
            Assert.That(actions.GetActions(body).Count(action =>
                SEntMan.GetComponent<MetaDataComponent>(action.Owner).EntityPrototype?.ID == subclassAbility),
                Is.EqualTo(1));
            SDeleteNow(processor);
        });

        EntityUid enemy = default;
        EntityUid? node = null;
        await Server.WaitPost(() =>
        {
            var gravity = SEntMan.EnsureComponent<GravityComponent>(Pair.TestMap!.Grid);
            Server.System<GravitySystem>().EnableGravity(Pair.TestMap.Grid, gravity);
            var position = SEntMan.GetComponent<TransformComponent>(body).Coordinates;
            var map = Server.System<SharedMapSystem>();
            map.SetTile(Pair.TestMap.Grid, Pair.TestMap.Grid.Comp, position.Offset(new Vector2(1f, 0f)), Pair.TestMap.Tile.Tile);
            map.SetTile(Pair.TestMap.Grid, Pair.TestMap.Grid.Comp, position.Offset(new Vector2(0f, 1f)), Pair.TestMap.Tile.Tile);
            enemy = SSpawnAtPosition("MobHuman", position.Offset(new Vector2(1f, 0f)));
            if (subclassAbility == "DHActionRastarGardener")
                node = SSpawnAtPosition("DHRastarNode", position.Offset(new Vector2(0f, 1f)));
        });
        await Pair.RunTicksSync(30);

        await Server.WaitAssertion(() =>
        {
            var personal = SEntMan.GetComponent<DHRastarPersonalBiomassComponent>(body);
            personal.Amount = 0f;
            personal.Regen = 0f;
            personal.CoverRegen = 0f;
            var action = actions.GetActions(body).Single(candidate =>
                SEntMan.GetComponent<MetaDataComponent>(candidate.Owner).EntityPrototype?.ID == subclassAbility);
            var damage = Server.System<DamageableSystem>();
            if (subclassAbility == "DHActionRastarHealer")
                damage.TryChangeDamage(body, new DamageSpecifier { DamageDict = { ["Blunt"] = 30 } });
            var before = damage.GetTotalDamage(body).Float();
            var clouds = SEntMan.EntityQuery<MetaDataComponent>().Count(meta =>
                meta.EntityPrototype?.ID == "DHRastarSporeCloud");
            if (subclassAbility is "DHActionRastarBrute" or "DHActionRastarTrapper")
            {
                Assert.That(SEntMan.HasComponent<StandingStateComponent>(enemy), Is.True, "target must be able to fall");
                Assert.That(SEntMan.HasComponent<CrawlerComponent>(enemy) ||
                    SEntMan.HasComponent<StatusEffectsComponent>(enemy), Is.True, "target must support stun");
                Assert.That(Server.System<SharedInteractionSystem>().InRangeUnobstructed(body, enemy, 2f),
                    Is.True, "target must be reachable");
                var nearby = new HashSet<Entity<MobStateComponent>>();
                Server.System<EntityLookupSystem>().GetEntitiesInRange(
                    SEntMan.GetComponent<TransformComponent>(body).Coordinates, 2f, nearby);
                Assert.That(nearby.Any(candidate => candidate.Owner == enemy), Is.True, "target must be in lookup");
                Assert.That(Server.System<MobStateSystem>().IsAlive(enemy), Is.True);
                Assert.That(SEntMan.HasComponent<DHRastarComponent>(enemy), Is.False);
                TimeSpan? duration = TimeSpan.FromSeconds(2);
                var autoStand = true;
                var drop = true;
                Assert.That(Server.System<SharedStunSystem>().CanKnockdown(enemy, ref duration, ref autoStand, ref drop), Is.True);
            }

            if (subclassAbility == "DHActionRastarArtillery")
                actions.PerformAction(body, action, new DHRastarSubclassShotActionEvent { Target = coords });
            else
                actions.PerformAction(body, action);
            Assert.That(personal.Amount, Is.Zero);

            personal.Amount = 100f;
            if (subclassAbility == "DHActionRastarArtillery")
                actions.PerformAction(body, action, new DHRastarSubclassShotActionEvent { Target = coords });
            else
                actions.PerformAction(body, action);
            Assert.That(personal.Amount, Is.EqualTo(65f));
            switch (subclassAbility)
            {
                case "DHActionRastarGuardian":
                    var guard = SEntMan.GetComponent<DHRastarGuardComponent>(body);
                    var strike = new DamageSpecifier { DamageDict = { ["Blunt"] = 10 } };
                    var damageBefore = damage.GetTotalDamage(body).Float();
                    damage.TryChangeDamage(body, strike);
                    var guardedDamage = damage.GetTotalDamage(body).Float() - damageBefore;
                    guard.Until = TimeSpan.Zero;
                    damage.TryChangeDamage(body, strike);
                    var normalDamage = damage.GetTotalDamage(body).Float() - damageBefore - guardedDamage;
                    Assert.That(normalDamage, Is.GreaterThan(0f));
                    Assert.That(guardedDamage / normalDamage, Is.EqualTo(0.6f).Within(0.02f));
                    break;
                case "DHActionRastarTracker":
                    Assert.That(SEntMan.GetComponent<DHCombatStanceComponent>(body).SpeedMultiplier, Is.EqualTo(1.5f));
                    break;
                case "DHActionRastarBrute":
                    Assert.That(SEntMan.HasComponent<KnockedDownComponent>(enemy), Is.True);
                    break;
                case "DHActionRastarTrapper":
                    Assert.That(SEntMan.HasComponent<StunnedComponent>(enemy), Is.True);
                    break;
                case "DHActionRastarArtillery":
                    Assert.That(SEntMan.EntityQuery<MetaDataComponent>().Count(meta =>
                        meta.EntityPrototype?.ID == "DHRastarSporeCloud"), Is.EqualTo(clouds + 1));
                    break;
                case "DHActionRastarPoisoner":
                    Assert.That(damage.GetTotalDamage(enemy).Float(), Is.GreaterThan(0f));
                    break;
                case "DHActionRastarHealer":
                    Assert.That(damage.GetTotalDamage(body).Float(), Is.LessThan(before));
                    break;
                case "DHActionRastarGardener":
                    Assert.That(SEntMan.GetComponent<DHRastarSourceComponent>(node!.Value).BoostUntil,
                        Is.GreaterThan(TimeSpan.Zero));
                    break;
            }
        });
        if (subclassAbility == "DHActionRastarTracker")
        {
            await Server.WaitPost(() =>
            {
                var rush = actions.GetActions(body).Single(candidate =>
                    SEntMan.GetComponent<MetaDataComponent>(candidate.Owner).EntityPrototype?.ID == "DHActionRastarRush");
                actions.PerformAction(body, rush);
            });
            await Pair.RunTicksSync(40);
            await Server.WaitAssertion(() =>
                Assert.That(SEntMan.GetComponent<DHCombatStanceComponent>(body).SpeedMultiplier, Is.EqualTo(1.5f)));
        }
        await Pair.RunTicksSync(100);
        await Server.WaitPost(() =>
        {
            if (SEntMan.HasComponent<KnockedDownComponent>(enemy))
                SEntMan.RemoveComponent<KnockedDownComponent>(enemy);
        });
    }

    [Test]
    public async Task PersonalBiomassRegeneratesAndInterruptedRushDoesNotSpend()
    {
        await Pair.CreateTestMap();
        var coords = Pair.TestMap!.GridCoords;
        var actions = Server.System<SharedActionsSystem>();
        var rastar = Server.System<DHRastarSystem>();
        EntityUid body = default;
        DHRastarPersonalBiomassComponent biomass = default!;

        await Server.WaitPost(() =>
        {
            body = SSpawnAtPosition("DHRastarHunter", coords);
            SEntMan.RemoveComponent<HTNComponent>(body);
            biomass = SEntMan.GetComponent<DHRastarPersonalBiomassComponent>(body);
            biomass.Amount = 0f;
        });
        await Pair.RunTicksSync(61);
        await Server.WaitAssertion(() =>
        {
            Assert.That(rastar.OnCover(body), Is.False);
            Assert.That(biomass.Amount, Is.InRange(2f, 6f));
            biomass.Amount = 0f;
            SSpawnAtPosition("DHRastarCover", coords);
            Assert.That(rastar.OnCover(body), Is.True);
        });
        await Pair.RunTicksSync(61);
        await Server.WaitAssertion(() =>
        {
            Assert.That(biomass.Amount, Is.InRange(4f, 12f));
            biomass.Amount = 99f;
        });
        await Pair.RunTicksSync(61);
        await Server.WaitAssertion(() =>
        {
            Assert.That(biomass.Amount, Is.EqualTo(biomass.Maximum));
            biomass.Amount = 0f;
            biomass.Regen = 0f;
            biomass.CoverRegen = 0f;
            var rush = actions.GetActions(body).Single(action =>
                SEntMan.GetComponent<MetaDataComponent>(action.Owner).EntityPrototype?.ID == "DHActionRastarRush");
            actions.PerformAction(body, rush);
            Assert.That(biomass.Amount, Is.Zero);
            biomass.Amount = 50f;
            actions.PerformAction(body, rush);
            Server.System<SharedTransformSystem>().SetCoordinates(body, coords.Offset(new Vector2(1f, 0f)));
        });
        await Pair.RunTicksSync(45);
        await Server.WaitAssertion(() =>
        {
            Assert.That(biomass.Amount, Is.EqualTo(50f));
            Assert.That(SEntMan.HasComponent<DHCombatStanceComponent>(body), Is.False);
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
