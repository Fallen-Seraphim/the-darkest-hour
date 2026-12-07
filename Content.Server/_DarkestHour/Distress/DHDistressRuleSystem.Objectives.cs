using Content.Server._DarkestHour.Assault;
using Content.Server._DarkestHour.Atmos.Fire;
using Content.Shared.Atmos;
using Content.Shared._DarkestHour.Assault;
using Content.Shared._DarkestHour.Distress;
using Content.Shared._DarkestHour.Rastar;
using Content.Shared.Damage.Systems;
using Content.Shared.Destructible;
using Content.Shared.Examine;
using Content.Shared.GameTicking;
using Content.Shared.Mobs.Components;
using Content.Shared.UserInterface;
using Robust.Server.GameObjects;

namespace Content.Server._DarkestHour.Distress;

public sealed partial class DHDistressRuleSystem
{
    [Dependency] private DHExpeditionPointsSystem _expeditionPoints = default!;
    [Dependency] private UserInterfaceSystem _objectiveUi = default!;
    private readonly Dictionary<EntityUid, bool> _expeditionDamage = new();

    private void InitializeObjectives()
    {
        SubscribeLocalEvent<DHRastarSourceComponent, ExaminedEvent>(OnSourceExamined);
        SubscribeLocalEvent<DHRastarSourceComponent, BeforeDamageChangedEvent>(OnSourceDamage);
        SubscribeLocalEvent<DHRastarSourceComponent, DestructionEventArgs>(OnSourceDestroyed);
        SubscribeLocalEvent<DHRastarSourceComponent, ExtinguishedEvent>(OnSourceExtinguished);
        SubscribeLocalEvent<DHRastarSourceComponent, ComponentShutdown>(OnSourceShutdown);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(_ => _expeditionDamage.Clear());
        SubscribeLocalEvent<DHExpeditionObjectivesConsoleComponent, ActivatableUIOpenAttemptEvent>(OnObjectivesOpenAttempt);
        SubscribeLocalEvent<DHExpeditionSupplyConsoleComponent, ActivatableUIOpenAttemptEvent>(OnSupplyOpenAttempt);
        Subs.BuiEvents<DHExpeditionObjectivesConsoleComponent>(DHExpeditionObjectivesUiKey.Key, subs =>
        {
            subs.Event<BoundUIOpenedEvent>(OnObjectivesOpened);
        });
    }

    private bool ExpeditionFighter(EntityUid uid)
    {
        return TryComp<DHAssaultFighterComponent>(uid, out var fighter) &&
               fighter.Faction == DHAssaultFaction.Expedition &&
               !_mobState.IsDead(uid) && !HasComp<DHRastarComponent>(uid);
    }

    private bool OnColony(DHDistressRuleComponent rule, TransformComponent xform)
    {
        if (xform.MapID == rule.ColonyMap)
            return true;

        return _spreadLevels.TryGetLevel(rule.ColonyMap, out var colony) && colony.Stack > 0 &&
               _spreadLevels.TryGetLevel(xform.MapUid, out var map) && colony.Stack == map.Stack;
    }

    private void OnSourceExamined(Entity<DHRastarSourceComponent> ent, ref ExaminedEvent args)
    {
        if (!args.IsInDetailsRange || !ExpeditionFighter(args.Examiner))
            return;

        var rules = QueryActiveRules();
        while (rules.MoveNext(out _, out var rule, out _, out _))
        {
            if (!OnColony(rule, Transform(ent)))
                continue;

            if (ent.Comp.Core)
            {
                rule.KnownCores.Add(ent);
            }
            else
                rule.KnownNodes.Add(ent);
        }
    }

    private void OnSourceDamage(Entity<DHRastarSourceComponent> ent, ref BeforeDamageChangedEvent args)
    {
        if (args.Damage.GetTotal() <= 0)
            return;

        var origin = args.Origin;
        if (origin is { } fire && TryComp<DHFireInstigatorComponent>(fire, out var instigator))
            origin = instigator.Instigator;
        _expeditionDamage[ent] = origin is { } attacker &&
                                 TryComp<DHAssaultFighterComponent>(attacker, out var fighter) &&
                                 fighter.Faction == DHAssaultFaction.Expedition &&
                                 !HasComp<DHRastarComponent>(attacker);
    }

    private void OnSourceExtinguished(Entity<DHRastarSourceComponent> ent, ref ExtinguishedEvent args)
    {
        RemComp<DHFireInstigatorComponent>(ent);
    }

    private void OnSourceShutdown(Entity<DHRastarSourceComponent> ent, ref ComponentShutdown args)
    {
        _expeditionDamage.Remove(ent);
    }

    private void OnSourceDestroyed(Entity<DHRastarSourceComponent> ent, ref DestructionEventArgs args)
    {
        var credited = _expeditionDamage.Remove(ent, out var wasExpedition) && wasExpedition;
        var rules = QueryActiveRules();
        while (rules.MoveNext(out _, out var rule, out _, out _))
        {
            var wasKnown = ent.Comp.Core ? rule.KnownCores.Remove(ent) : rule.KnownNodes.Remove(ent);
            if (!wasKnown || !credited || !OnColony(rule, Transform(ent)))
                continue;

            if (ent.Comp.Core && !rule.CoreComplete && Award(rule, rule.CoreReward))
                rule.CoreComplete = true;
            else if (!ent.Comp.Core && !rule.NodeComplete && Award(rule, rule.NodeReward))
                rule.NodeComplete = true;
        }
    }

    private bool Award(DHDistressRuleComponent rule, int amount)
    {
        if (rule.CarrierStationUid is not { } station ||
            !TryComp<DHExpeditionPointsComponent>(station, out var points))
        {
            Log.Error("Distress: cannot award an expedition objective: command points account is missing.");
            return false;
        }

        _expeditionPoints.Award((station, points), amount);
        return true;
    }

    private void UpdateObjectives(Entity<DHDistressRuleComponent> rule, TimeSpan now)
    {
        var comp = rule.Comp;
        comp.KnownNodes.RemoveWhere(uid => TerminatingOrDeleted(uid));
        comp.KnownCores.RemoveWhere(uid => TerminatingOrDeleted(uid));
        if (!comp.ReconComplete)
        {
            var fighters = EntityQueryEnumerator<DHExpeditionMemberComponent, MobStateComponent, TransformComponent>();
            while (fighters.MoveNext(out var uid, out _, out _, out var xform))
            {
                if (!ExpeditionFighter(uid) || !OnColony(comp, xform) ||
                    xform.GridUid is { } grid && HasComp<Content.Server._DarkestHour.Assault.DHDropshipComponent>(grid))
                    continue;

                if (Award(comp, comp.ReconReward))
                    comp.ReconComplete = true;
                break;
            }
        }

        if (comp.ReconComplete && !comp.LandingComplete)
            UpdateLandingObjective(comp, now);

        var consoles = EntityQueryEnumerator<DHExpeditionObjectivesConsoleComponent>();
        while (consoles.MoveNext(out var uid, out _))
        {
            if (_station.GetOwningStation(uid) == comp.CarrierStationUid &&
                _objectiveUi.IsUiOpen(uid, DHExpeditionObjectivesUiKey.Key))
                UpdateObjectivesUi(uid, comp, now);
        }
    }

    private void UpdateLandingObjective(DHDistressRuleComponent rule, TimeSpan now)
    {
        EntityUid? heldZone = null;
        var zones = EntityQueryEnumerator<DHLandingZoneComponent, TransformComponent>();
        while (zones.MoveNext(out var zone, out var landing, out var xform))
        {
            if (landing.Temporary || !OnColony(rule, xform))
                continue;

            var friendly = false;
            var enemy = false;
            var nearby = new HashSet<Entity<MobStateComponent>>();
            _lookup.GetEntitiesInRange(xform.Coordinates, 12f, nearby);
            foreach (var (uid, _) in nearby)
            {
                if (_mobState.IsDead(uid))
                    continue;
                if (ExpeditionFighter(uid))
                    friendly = true;
                else if (HasComp<DHRastarComponent>(uid))
                    enemy = true;
            }

            if (!friendly || enemy)
                continue;

            heldZone ??= zone;
            if (zone == rule.LandingHeldZone)
            {
                heldZone = zone;
                break;
            }
        }

        if (heldZone == null)
        {
            rule.LandingHeldSince = null;
            rule.LandingHeldZone = null;
            return;
        }

        if (heldZone != rule.LandingHeldZone)
        {
            rule.LandingHeldZone = heldZone;
            rule.LandingHeldSince = now;
        }

        rule.LandingHeldSince ??= now;
        if (now - rule.LandingHeldSince.Value >= rule.LandingHoldTime && Award(rule, rule.LandingReward))
            rule.LandingComplete = true;
    }

    private void OnObjectivesOpened(Entity<DHExpeditionObjectivesConsoleComponent> ent, ref BoundUIOpenedEvent args)
    {
        var rules = QueryActiveRules();
        while (rules.MoveNext(out _, out var rule, out _, out _))
        {
            if (_station.GetOwningStation(ent) == rule.CarrierStationUid)
                UpdateObjectivesUi(ent, rule, Timing.CurTime);
        }
    }

    private void OnObjectivesOpenAttempt(Entity<DHExpeditionObjectivesConsoleComponent> ent,
        ref ActivatableUIOpenAttemptEvent args)
    {
        if (HasComp<DHRastarComponent>(args.User))
            args.Cancel();
    }

    private void OnSupplyOpenAttempt(Entity<DHExpeditionSupplyConsoleComponent> ent,
        ref ActivatableUIOpenAttemptEvent args)
    {
        if (HasComp<DHRastarComponent>(args.User))
            args.Cancel();
    }

    private void UpdateObjectivesUi(EntityUid console, DHDistressRuleComponent rule, TimeSpan now)
    {
        int? points = rule.CarrierStationUid is { } station &&
                      TryComp<DHExpeditionPointsComponent>(station, out var account) ? account.Points : null;
        var seconds = rule.LandingHeldSince is { } since
            ? Math.Max(0, (int) Math.Ceiling((rule.LandingHoldTime - (now - since)).TotalSeconds))
            : (int) rule.LandingHoldTime.TotalSeconds;
        _objectiveUi.SetUiState(console, DHExpeditionObjectivesUiKey.Key,
            new DHExpeditionObjectivesState(points, rule.ReconComplete, rule.NodeComplete, rule.LandingComplete,
                rule.CoreComplete, rule.KnownNodes.Count > 0, rule.KnownCores.Count > 0, seconds, rule.LandingHeldSince != null,
                rule.ReconReward, rule.NodeReward, rule.LandingReward, rule.CoreReward));
    }
}
