using Content.Shared._DarkestHour.Aviation;
using Content.Shared._DarkestHour.Supply;
using Content.Shared.Examine;

namespace Content.Server._DarkestHour.Aviation;

/// <summary>
/// Компьютер лифта авиации (план осады п. 4; выбор машины — решение автора 2026-12-03): список машин ангара — штурмовик,
/// истребитель, тяжёлый истребитель — с состоянием; «Поднять» выбранную, «Опустить» стоящую на лифте. В воздухе
/// одновременно — одна машина.
/// </summary>
public sealed partial class DHAircraftSystem
{
    [Dependency] private Content.Server.Power.EntitySystems.PowerReceiverSystem _liftPower = default!;
    [Dependency] private Content.Server._DarkestHour.Supply.DHCommandPointsSystem _commandPoints = default!;

    private void InitializeLiftConsole()
    {
        SubscribeLocalEvent<DHAircraftLiftConsoleComponent, ExaminedEvent>(OnLiftConsoleExamined);
        Subs.BuiEvents<DHAircraftLiftConsoleComponent>(DHAircraftLiftUiKey.Key, subs =>
        {
            subs.Event<BoundUIOpenedEvent>(OnLiftConsoleOpened);
            subs.Event<DHAircraftLiftRaiseMessage>(OnLiftConsoleRaise);
            subs.Event<DHAircraftLiftLowerMessage>(OnLiftConsoleLower);
        });
    }

    private Entity<DHAircraftLiftComponent>? ConsoleLift(Entity<DHAircraftLiftConsoleComponent> console)
    {
        var xform = Transform(console);
        Entity<DHAircraftLiftComponent>? best = null;
        var bestDistance = console.Comp.LiftRange;
        var query = EntityQueryEnumerator<DHAircraftLiftComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var lift, out var liftXform))
        {
            if (liftXform.GridUid != xform.GridUid || liftXform.GridUid == null)
                continue;

            var distance = (liftXform.LocalPosition - xform.LocalPosition).Length();
            if (distance > bestDistance)
                continue;

            best = (uid, lift);
            bestDistance = distance;
        }

        return best;
    }

    private void OnLiftConsoleOpened(Entity<DHAircraftLiftConsoleComponent> ent, ref BoundUIOpenedEvent args)
    {
        UpdateLiftConsoleUi(ent);
    }

    /// <summary>Пульт можно нажать: запитан и рядом есть лифт (иначе — подсказка тому, кто нажал).</summary>
    private Entity<DHAircraftLiftComponent>? UsableLift(Entity<DHAircraftLiftConsoleComponent> ent, EntityUid user)
    {
        if (!_liftPower.IsPowered(ent.Owner))
        {
            _popup.PopupEntity(Loc.GetString("dh-aircraft-lift-console-unpowered"), ent, user);
            return null;
        }

        if (ConsoleLift(ent) is not { } lift)
        {
            _popup.PopupEntity(Loc.GetString("dh-aircraft-lift-console-no-lift"), ent, user);
            return null;
        }

        SyncLift(lift);
        return lift;
    }

    private void OnLiftConsoleRaise(Entity<DHAircraftLiftConsoleComponent> ent, ref DHAircraftLiftRaiseMessage args)
    {
        if (UsableLift(ent, args.Actor) is { } lift && TryGetEntity(args.Aircraft, out var aircraft))
        {
            if (lift.Comp.Mode == DHAircraftLiftMode.Lowered)
            {
                TryRaise(lift, args.Actor, aircraft);
                if (lift.Comp.Mode == DHAircraftLiftMode.Raising)
                    _popup.PopupEntity(Loc.GetString("dh-aircraft-lift-console-raising"), ent, args.Actor);
            }
            else
            {
                _popup.PopupEntity(Loc.GetString(lift.Comp.Mode == DHAircraftLiftMode.Raised
                    ? "dh-aircraft-lift-console-raised"
                    : "dh-aircraft-lift-console-moving"), ent, args.Actor);
            }
        }

        UpdateLiftConsoleUi(ent);
    }

    private void OnLiftConsoleLower(Entity<DHAircraftLiftConsoleComponent> ent, ref DHAircraftLiftLowerMessage args)
    {
        if (UsableLift(ent, args.Actor) is { } lift)
            TryLower(lift, args.Actor);

        UpdateLiftConsoleUi(ent);
    }

    private void UpdateLiftConsoleUi(Entity<DHAircraftLiftConsoleComponent> ent)
    {
        var state = new DHAircraftLiftConsoleState { Powered = _liftPower.IsPowered(ent.Owner) };
        if (ConsoleLift(ent) is { } lift)
        {
            state.HasLift = true;
            state.Mode = lift.Comp.Mode;
            state.Out = FleetOut(lift) is { } outside ? GetNetEntity(outside) : null;
            foreach (var aircraft in Fleet(lift))
            {
                state.Fleet.Add(new DHAircraftHangarEntry
                {
                    Aircraft = GetNetEntity(aircraft),
                    Name = Name(aircraft),
                    State = aircraft.Comp.State,
                    Integrity = aircraft.Comp.Integrity,
                    MaxIntegrity = aircraft.Comp.MaxIntegrity,
                    Hardpoints = aircraft.Comp.Hardpoints.Count,
                    CanPass = aircraft.Comp.CanPass,
                    LockedBy = MetaData(aircraft).EntityPrototype is { } proto &&
                               _commandPoints.EquipmentNode(proto.ID) is { } node
                        ? node.Name.Id
                        : null,
                });
            }
        }

        _ui.SetUiState(ent.Owner, DHAircraftLiftUiKey.Key, state);
    }

    /// <summary>Открытые пульты лифта — обновить (лифт едет, машина взлетела или села).</summary>
    private void UpdateLiftConsoles()
    {
        var query = EntityQueryEnumerator<DHAircraftLiftConsoleComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            if (_ui.IsUiOpen(uid, DHAircraftLiftUiKey.Key))
                UpdateLiftConsoleUi((uid, comp));
        }
    }

    private void OnLiftConsoleExamined(Entity<DHAircraftLiftConsoleComponent> ent, ref ExaminedEvent args)
    {
        if (ConsoleLift(ent) is { } lift)
            args.PushMarkup(Loc.GetString("dh-aircraft-lift-examine-" + lift.Comp.Mode.ToString().ToLowerInvariant()));
    }
}
