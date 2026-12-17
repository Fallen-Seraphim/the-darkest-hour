using Content.Shared._DarkestHour.Assault;
using Content.Shared.Popups;
using Robust.Shared.Utility;

namespace Content.Server._DarkestHour.Assault;

/// <summary>Выбор корпуса челнока (Mohawk / Midway) с отдельной консоли вторжения.</summary>
public sealed partial class DHDropshipSystem
{
    private void InitializePick()
    {
        Subs.BuiEvents<DHDropshipPickConsoleComponent>(DHDropshipPickUiKey.Key, subs =>
        {
            subs.Event<BoundUIOpenedEvent>(OnPickOpened);
            subs.Event<DHDropshipPickMessage>(OnPickMessage);
        });
    }

    private void OnPickOpened(Entity<DHDropshipPickConsoleComponent> ent, ref BoundUIOpenedEvent args)
    {
        UpdatePickUi(ent);
    }

    private void UpdatePickUi(Entity<DHDropshipPickConsoleComponent> ent)
    {
        var hangar = FindHangarNear(ent);
        var selected = DHDropshipHull.Midway;
        var canSwap = false;
        string? status = null;

        if (hangar == null)
        {
            status = Loc.GetString("dh-dropship-pick-no-hangar");
        }
        else
        {
            selected = DHDropshipHullMaps.FromPath(hangar.Value.Comp.Map);
            if (hangar.Value.Comp.Ship is not { } ship || !Exists(ship) || !TryComp<DHDropshipComponent>(ship, out var drop))
            {
                status = Loc.GetString("dh-dropship-pick-no-ship");
            }
            else if (drop.State != DHDropshipState.Docked)
            {
                status = Loc.GetString("dh-dropship-pick-busy");
            }
            else
            {
                canSwap = true;
                status = Loc.GetString("dh-dropship-pick-ready");
            }
        }

        _ui.SetUiState(ent.Owner, DHDropshipPickUiKey.Key, new DHDropshipPickState(selected, canSwap, status));
    }

    private void OnPickMessage(Entity<DHDropshipPickConsoleComponent> ent, ref DHDropshipPickMessage args)
    {
        if (args.Actor is not { Valid: true })
            return;

        if (!TrySwapHull(ent, args.Hull, out var error))
        {
            if (error != null)
                _popup.PopupEntity(error, ent, args.Actor, PopupType.MediumCaution);
            UpdatePickUi(ent);
            return;
        }

        _popup.PopupEntity(Loc.GetString("dh-dropship-pick-swapped",
                ("hull", Loc.GetString(args.Hull == DHDropshipHull.Mohawk
                    ? "dh-dropship-hull-mohawk"
                    : "dh-dropship-hull-midway"))),
            ent, args.Actor, PopupType.Medium);
        UpdatePickUi(ent);
    }

    /// <summary>Сменить карту ангара и перезагрузить челнок, если он стоит в доке.</summary>
    public bool TrySwapHull(EntityUid console, DHDropshipHull hull, out string? error)
    {
        error = null;
        var hangar = FindHangarNear(console);
        if (hangar == null)
        {
            error = Loc.GetString("dh-dropship-pick-no-hangar");
            return false;
        }

        var path = DHDropshipHullMaps.Path(hull);
        if (hangar.Value.Comp.Map.ToString() == path.ToString() &&
            hangar.Value.Comp.Ship is { } existing && Exists(existing) &&
            TryComp<DHDropshipComponent>(existing, out var existingDrop) &&
            existingDrop.State == DHDropshipState.Docked)
        {
            error = Loc.GetString("dh-dropship-pick-already");
            return false;
        }

        if (hangar.Value.Comp.Ship is { } ship && Exists(ship))
        {
            if (!TryComp<DHDropshipComponent>(ship, out var drop) || drop.State != DHDropshipState.Docked)
            {
                error = Loc.GetString("dh-dropship-pick-busy");
                return false;
            }

            DespawnHangarShip(hangar.Value);
        }

        hangar.Value.Comp.Map = path;

        var name = Loc.GetString(hull == DHDropshipHull.Mohawk
            ? "dh-dropship-hull-mohawk"
            : "dh-dropship-hull-midway");
        if (!RespawnHangarShip(hangar.Value, name))
        {
            error = Loc.GetString("dh-dropship-pick-load-failed");
            return false;
        }

        return true;
    }

    private Entity<DHDropshipHangarComponent>? FindHangarNear(EntityUid console)
    {
        var xform = Transform(console);
        if (xform.GridUid is not { } consoleGrid)
            return null;

        var hull = _carrierDecks.HullOf(consoleGrid);
        Entity<DHDropshipHangarComponent>? best = null;
        var bestDist = float.MaxValue;
        var consolePos = _transform.GetWorldPosition(xform);

        var query = EntityQueryEnumerator<DHDropshipHangarComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var hangar, out var hx))
        {
            if (!_carrierDecks.OnCarrier(hx.GridUid, hull))
                continue;

            var dist = (_transform.GetWorldPosition(hx) - consolePos).LengthSquared();
            if (dist >= bestDist)
                continue;

            bestDist = dist;
            best = (uid, hangar);
        }

        return best;
    }

    private void DespawnHangarShip(Entity<DHDropshipHangarComponent> hangar)
    {
        if (hangar.Comp.Ship is not { } ship || !Exists(ship))
        {
            hangar.Comp.Ship = null;
            return;
        }

        if (TryComp<DHDropshipComponent>(ship, out var drop))
        {
            if (drop.Roof is { } roof && Exists(roof))
                QueueDel(roof);
            if (drop.Underside is { } underside && Exists(underside))
                QueueDel(underside);
            drop.Roof = null;
            drop.Underside = null;
        }

        hangar.Comp.Ship = null;
        QueueDel(ship);
    }

    private bool RespawnHangarShip(Entity<DHDropshipHangarComponent> hangar, string name)
    {
        var hangarGrid = Transform(hangar).GridUid;
        if (hangarGrid == null)
            return false;

        var carrier = _carrierDecks.HullOf(hangarGrid.Value);
        var station = _station.GetOwningStation(carrier);

        var (origin, rotation) = HangarPlacement(hangar);
        if (!_loader.TryLoadGrid(Transform(hangar).MapID, hangar.Comp.Map, out var grid, offset: origin, rot: rotation))
        {
            Log.Error($"Failed to load dropship {hangar.Comp.Map}");
            return false;
        }

        hangar.Comp.Ship = grid.Value.Owner;
        var setup = SetupDropship(grid.Value, carrier, station, name);
        setup.Hangar = hangar.Owner;
        LoadDecks((grid.Value.Owner, setup), hangar.Comp.Map);
        SyncDecks((grid.Value.Owner, setup));
        return true;
    }
}
