using System.Linq;
using Content.Shared._DarkestHour.Rastar;
using Content.Shared._DarkestHour.Roles;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.DoAfter;
using Content.Shared.Mobs;
using Content.Shared.Popups;
using Content.Shared.Prying.Components;
using Content.Shared.Weapons.Melee;
using Robust.Shared.Prototypes;

namespace Content.Server._DarkestHour.Rastar;

public sealed partial class DHRastarSystem
{
    private static readonly EntProtoId EvolutionMenuAction = "DHActionRastarEvolutionMenu";
    private static readonly EntProtoId RushAction = "DHActionRastarRush";
    private static readonly EntProtoId SlamAction = "DHActionRastarSlam";
    private static readonly EntProtoId SporeShotAction = "DHActionRastarSporeShot";

    private void InitializeEvolution()
    {
        SubscribeLocalEvent<DHRastarEvolutionComponent, ComponentStartup>(OnEvolutionStartup);
        SubscribeLocalEvent<DHRastarEvolutionComponent, DHRastarEvolutionMenuActionEvent>(OnEvolutionMenu);
        SubscribeLocalEvent<DHRastarEvolutionComponent, DHRastarRushActionEvent>(OnRush);
        SubscribeLocalEvent<DHRastarEvolutionComponent, DHRastarSlamActionEvent>(OnSlam);
        SubscribeLocalEvent<DHRastarEvolutionComponent, DHRastarSporeShotActionEvent>(OnSporeShot);
        SubscribeLocalEvent<DHRastarEvolutionComponent, DHRastarSubclassActionEvent>(OnSubclassAction);
        SubscribeLocalEvent<DHRastarEvolutionComponent, DHRastarSubclassShotActionEvent>(OnSubclassShot);
        SubscribeLocalEvent<DHRastarEvolutionComponent, DHRastarRushDoAfterEvent>(OnRushDoAfter);
        SubscribeLocalEvent<DHRastarEvolutionComponent, DHRastarSlamDoAfterEvent>(OnSlamDoAfter);
        SubscribeLocalEvent<DHRastarEvolutionComponent, DHRastarSporeShotDoAfterEvent>(OnSporeShotDoAfter);
        Subs.BuiEvents<DHRastarEvolutionComponent>(DHRastarEvolutionUiKey.Key, subs =>
        {
            subs.Event<BoundUIOpenedEvent>(OnEvolutionOpened);
            subs.Event<DHRastarEvolutionSelectMessage>(OnEvolutionSelected);
        });
    }

    private void OnEvolutionStartup(Entity<DHRastarEvolutionComponent> ent, ref ComponentStartup args)
    {
        EnsureComp<DHRastarPersonalBiomassComponent>(ent);
        if (!_ui.HasUi(ent, DHRastarEvolutionUiKey.Key))
            _ui.SetUi((ent.Owner, null), DHRastarEvolutionUiKey.Key, new InterfaceData("DHRastarEvolutionBoundUserInterface"));

        _actions.AddAction(ent, EvolutionMenuAction);
        switch (ent.Comp.Form)
        {
            case DHRastarForm.None:
                _actions.AddAction(ent, RushAction);
                break;
            case DHRastarForm.Ram:
                _actions.AddAction(ent, SlamAction);
                break;
            case DHRastarForm.Hunter:
                _actions.AddAction(ent, RushAction);
                break;
            case DHRastarForm.Sprayer:
                _actions.AddAction(ent, SporeShotAction);
                break;
        }

        if (ent.Comp.Stage == DHRastarEvolutionStage.Upgraded)
            AddSubclassAction(ent);
    }

    private void OnEvolutionMenu(Entity<DHRastarEvolutionComponent> ent, ref DHRastarEvolutionMenuActionEvent args)
    {
        if (args.Handled || !_mobState.IsAlive(ent))
            return;

        args.Handled = true;
        _ui.OpenUi(ent.Owner, DHRastarEvolutionUiKey.Key, ent.Owner);
    }

    private void OnEvolutionOpened(Entity<DHRastarEvolutionComponent> ent, ref BoundUIOpenedEvent args)
    {
        if (args.Actor != ent.Owner)
        {
            _ui.CloseUi(ent.Owner, DHRastarEvolutionUiKey.Key, args.Actor);
            return;
        }

        UpdateEvolutionUi(ent);
    }

    private void UpdateEvolutionUi(Entity<DHRastarEvolutionComponent> ent)
    {
        var mind = GetMind();
        _processors.Clear();
        _lookup.GetEntitiesInRange(Transform(ent).Coordinates, EvolveRange, _processors);
        _ui.SetUiState(ent.Owner, DHRastarEvolutionUiKey.Key,
            new DHRastarEvolutionState(ent.Comp.Stage, ent.Comp.Form, ent.Comp.Upgrade,
                mind?.Comp.Points ?? 0, mind != null, _processors.Count > 0));
    }

    private void UpdateEvolutionMenus()
    {
        var query = EntityQueryEnumerator<DHRastarEvolutionComponent>();
        while (query.MoveNext(out var uid, out var evolution))
        {
            if (_ui.IsUiOpen(uid, DHRastarEvolutionUiKey.Key))
                UpdateEvolutionUi((uid, evolution));
        }
    }

    private void OnEvolutionSelected(Entity<DHRastarEvolutionComponent> ent, ref DHRastarEvolutionSelectMessage args)
    {
        if (args.Actor != ent.Owner || !_mobState.IsAlive(ent))
            return;

        var choice = args.Choice;
        if (!DHRastarEvolution.TryGetCost(ent.Comp.Stage, choice, out var cost))
            return;

        _processors.Clear();
        _lookup.GetEntitiesInRange(Transform(ent).Coordinates, EvolveRange, _processors);
        if (_processors.Count == 0)
        {
            _popup.PopupEntity(Loc.GetString("dh-rastar-evolve-no-processor"), ent, ent);
            return;
        }

        if (ent.Comp.Stage == DHRastarEvolutionStage.Mature &&
            !_mind.TryGetMind(ent, out _, out _))
        {
            _popup.PopupEntity(Loc.GetString("dh-rastar-evolution-no-player-mind"), ent, ent);
            return;
        }

        if (!TrySpend(cost, ent))
        {
            UpdateEvolutionUi(ent);
            return;
        }

        switch (ent.Comp.Stage)
        {
            case DHRastarEvolutionStage.Stricken:
                MatureStricken(ent);
                UpdateEvolutionUi(ent);
                break;
            case DHRastarEvolutionStage.Mature:
                EvolveBody(ent, choice);
                break;
            case DHRastarEvolutionStage.Specialized:
                UpgradeBody(ent, choice);
                UpdateEvolutionUi(ent);
                break;
        }
    }

    private void MatureStricken(Entity<DHRastarEvolutionComponent> ent)
    {
        ent.Comp.Stage = DHRastarEvolutionStage.Mature;
        if (_visualBody.TryGatherMarkingsData(ent.Owner, null, out var profiles, out _, out _))
        {
            var mature = profiles.ToDictionary(pair => pair.Key,
                pair => pair.Value with { SkinColor = DHRastarEvolution.MatureSkin });
            _visualBody.ApplyProfiles(ent.Owner, mature);
        }

        var melee = EnsureComp<MeleeWeaponComponent>(ent);
        melee.Damage = new DamageSpecifier { DamageDict = { ["Slash"] = 12, ["Piercing"] = 4 } };
        Dirty(ent.Owner, melee);
        EnsureComp<DHRastarInfectiveMeleeComponent>(ent).Chance = 0.25f;
        var pry = EnsureComp<PryingComponent>(ent);
        pry.SpeedModifier = 0.75f;
        pry.PryPowered = true;
        pry.Force = true;
        Dirty(ent.Owner, pry);
        _popup.PopupEntity(Loc.GetString("dh-rastar-matured"), ent, ent);
    }

    private void EvolveBody(Entity<DHRastarEvolutionComponent> ent, DHRastarEvolutionChoice choice)
    {
        EntProtoId proto = choice switch
        {
            DHRastarEvolutionChoice.Ram => "DHRastarRam",
            DHRastarEvolutionChoice.Hunter => "DHRastarHunter",
            DHRastarEvolutionChoice.Sprayer => "DHRastarSprayer",
            DHRastarEvolutionChoice.Sporebearer => "DHRastarSporebearer",
            _ => throw new ArgumentOutOfRangeException(nameof(choice)),
        };

        var body = Spawn(proto, Transform(ent).Coordinates);
        if (TryComp<DHRastarPersonalBiomassComponent>(ent, out var oldBiomass) &&
            TryComp<DHRastarPersonalBiomassComponent>(body, out var newBiomass))
        {
            var fraction = oldBiomass.Maximum > 0f ? Math.Clamp(oldBiomass.Amount / oldBiomass.Maximum, 0f, 1f) : 0f;
            newBiomass.Amount = fraction * newBiomass.Maximum;
            Dirty(body, newBiomass);
        }
        if (_mind.TryGetMind(ent, out var mind, out _))
            _mind.TransferTo(mind, body, ghostCheckOverride: true);

        if (HasComp<DHRastarHumanComponent>(ent))
        {
            _hands.DropAll(ent.Owner, checkActionBlocker: false);
            var slots = new List<string>();
            var enumerator = _inventory.GetSlotEnumerator(ent.Owner);
            while (enumerator.NextItem(out _, out var slot))
                slots.Add(slot.Name);
            foreach (var slot in slots)
                _inventory.TryUnequip(ent, slot, true, true);
        }

        _popup.PopupEntity(Loc.GetString("dh-rastar-evolved", ("target", body)), body, PopupType.LargeCaution);
        QueueDel(ent);
        Broadcast(Loc.GetString("dh-rastar-evolved-broadcast", ("target", body)));
    }

    private void UpgradeBody(Entity<DHRastarEvolutionComponent> ent, DHRastarEvolutionChoice choice)
    {
        ent.Comp.Stage = DHRastarEvolutionStage.Upgraded;
        if (choice == DHRastarEvolutionChoice.Resilience)
        {
            ent.Comp.Upgrade = DHRastarUpgrade.Resilience;
            var threshold = _thresholds.GetThresholdForState(ent, MobState.Dead);
            _thresholds.SetMobStateThreshold(ent, threshold + threshold / 4, MobState.Dead);
        }
        else
        {
            ent.Comp.Upgrade = DHRastarUpgrade.Power;
            if (ent.Comp.Form == DHRastarForm.Ram && TryComp<MeleeWeaponComponent>(ent, out var melee))
            {
                melee.Damage *= 1.25f;
                Dirty(ent.Owner, melee);
            }
            else if (ent.Comp.Form == DHRastarForm.Hunter &&
                     TryComp<DHRastarInfectiveMeleeComponent>(ent, out var infection))
            {
                infection.Chance = 0.5f;
            }
        }

        AddSubclassAction(ent);
        _popup.PopupEntity(Loc.GetString("dh-rastar-upgraded"), ent, ent);
    }

    private void OnRush(Entity<DHRastarEvolutionComponent> ent, ref DHRastarRushActionEvent args)
    {
        if (args.Handled || !_mobState.IsAlive(ent) || !HasPersonalBiomass(ent, 10f))
            return;

        if (!_doAfter.TryStartDoAfter(new DoAfterArgs(EntityManager, ent.Owner, TimeSpan.FromSeconds(1),
                new DHRastarRushDoAfterEvent(), ent.Owner) { BreakOnMove = true, BreakOnDamage = true }))
            return;

        args.Handled = true;
        _popup.PopupEntity(Loc.GetString("dh-rastar-rush-prepare"), ent, PopupType.MediumCaution);
    }

    private void OnRushDoAfter(Entity<DHRastarEvolutionComponent> ent, ref DHRastarRushDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled || !_mobState.IsAlive(ent) || !SpendPersonalBiomass(ent, 10f))
            return;

        args.Handled = true;
        var stance = EnsureComp<DHCombatStanceComponent>(ent);
        var speed = ent.Comp.Form == DHRastarForm.Hunter ? 1.3f : 1.2f;
        var end = _timing.CurTime + TimeSpan.FromSeconds(3);
        if (stance.End <= _timing.CurTime)
        {
            stance.SpeedMultiplier = speed;
            stance.End = end;
        }
        else
        {
            stance.SpeedMultiplier = Math.Max(stance.SpeedMultiplier, speed);
            if (stance.End < end)
                stance.End = end;
        }
        Dirty(ent.Owner, stance);
        _speed.RefreshMovementSpeedModifiers(ent.Owner);
        _popup.PopupEntity(Loc.GetString("dh-rastar-rush"), ent, PopupType.MediumCaution);
    }

    private void OnSlam(Entity<DHRastarEvolutionComponent> ent, ref DHRastarSlamActionEvent args)
    {
        if (args.Handled || !_mobState.IsAlive(ent) || HasComp<DHRastarComponent>(args.Target) ||
            !HasComp<DamageableComponent>(args.Target) ||
            !HasPersonalBiomass(ent, 20f))
            return;

        if (!_doAfter.TryStartDoAfter(new DoAfterArgs(EntityManager, ent.Owner, TimeSpan.FromSeconds(1),
                new DHRastarSlamDoAfterEvent(), ent.Owner, target: args.Target)
            { BreakOnMove = true, BreakOnDamage = true }))
            return;

        args.Handled = true;
        _popup.PopupEntity(Loc.GetString("dh-rastar-slam-prepare"), ent, PopupType.MediumCaution);
    }

    private void OnSlamDoAfter(Entity<DHRastarEvolutionComponent> ent, ref DHRastarSlamDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled || !_mobState.IsAlive(ent) || args.Target is not { } target ||
            TerminatingOrDeleted(target) || HasComp<DHRastarComponent>(target) ||
            !HasComp<DamageableComponent>(target) ||
            !_interaction.InRangeUnobstructed(ent.Owner, target, 1.5f, popup: true) ||
            !SpendPersonalBiomass(ent, 20f))
            return;

        args.Handled = true;
        var damage = new DamageSpecifier { DamageDict = { ["Blunt"] = 25, ["Structural"] = 50 } };
        if (ent.Comp.Upgrade == DHRastarUpgrade.Power)
            damage *= 1.25f;
        _damageable.TryChangeDamage(target, damage, origin: ent.Owner);
        _popup.PopupEntity(Loc.GetString("dh-rastar-slam"), ent, PopupType.MediumCaution);
    }

    private void OnSporeShot(Entity<DHRastarEvolutionComponent> ent, ref DHRastarSporeShotActionEvent args)
    {
        if (args.Handled || !_mobState.IsAlive(ent) || !HasPersonalBiomass(ent, 25f))
            return;

        if (!_doAfter.TryStartDoAfter(new DoAfterArgs(EntityManager, ent.Owner, TimeSpan.FromSeconds(1),
                new DHRastarSporeShotDoAfterEvent(GetNetCoordinates(args.Target)), ent.Owner)
            { BreakOnMove = true, BreakOnDamage = true }))
            return;

        args.Handled = true;
        _popup.PopupEntity(Loc.GetString("dh-rastar-spore-shot-prepare"), ent, PopupType.MediumCaution);
    }

    private void OnSporeShotDoAfter(Entity<DHRastarEvolutionComponent> ent, ref DHRastarSporeShotDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled || !_mobState.IsAlive(ent))
            return;

        if (!TryGetEntity(args.Coordinates.NetEntity, out var anchor) || TerminatingOrDeleted(anchor))
            return;

        var target = GetCoordinates(args.Coordinates);
        if (!_interaction.InRangeUnobstructed(ent.Owner, target, 6f, popup: true) || !SpendPersonalBiomass(ent, 25f))
            return;

        args.Handled = true;
        SporeCloud(target, ent.Comp.Upgrade == DHRastarUpgrade.Power ? 2f : 1.5f);
        _popup.PopupEntity(Loc.GetString("dh-rastar-spore-shot"), ent, PopupType.MediumCaution);
    }
}
