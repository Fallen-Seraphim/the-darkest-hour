using Content.Shared._DarkestHour.Rastar;
using Content.Shared.Damage.Systems;
using Content.Shared.Doors;
using Content.Shared.Doors.Components;
using Content.Shared.Popups;

namespace Content.Server._DarkestHour.Rastar;

public sealed partial class DHRastarSystem
{
    private TimeSpan _nextStructureAlert;
    private TimeSpan _nextCoreAlert;

    private void InitializeMindSupport()
    {
        SubscribeLocalEvent<DHRastarMindComponent, DHRastarMarkActionEvent>(OnMark);
        SubscribeLocalEvent<DHRastarMindComponent, DHRastarBoostActionEvent>(OnBoost);
        SubscribeLocalEvent<DHRastarAlertComponent, DamageChangedEvent>(OnStructureDamaged);
        SubscribeLocalEvent<DHRastarDoorComponent, DoorStateChangedEvent>(OnDoorStateChanged);
    }

    private void OnMark(Entity<DHRastarMindComponent> ent, ref DHRastarMarkActionEvent args)
    {
        if (args.Handled || !TryTile(args.Target, out var grid, out var tile))
            return;

        Spawn("DHRastarHuntMark", _map.GridTileToLocal(grid, grid, tile));
        Broadcast(Loc.GetString("dh-rastar-mark", ("grid", Name(grid)), ("x", tile.X), ("y", tile.Y)));
        args.Handled = true;
    }

    private void OnBoost(Entity<DHRastarMindComponent> ent, ref DHRastarBoostActionEvent args)
    {
        if (args.Handled || !TryTile(args.Target, out var grid, out var tile))
            return;

        var anchored = _map.GetAnchoredEntitiesEnumerator(grid, grid, tile);
        while (anchored.MoveNext(out var candidate))
        {
            if (!TryComp<DHRastarSourceComponent>(candidate.Value, out var source) || source.Core)
                continue;

            if (source.BoostUntil > _timing.CurTime)
            {
                _popup.PopupEntity(Loc.GetString("dh-rastar-boost-active"), ent, ent);
                return;
            }

            if (!TrySpend(args.Cost, ent))
                return;

            source.BoostUntil = _timing.CurTime + TimeSpan.FromSeconds(20);
            Broadcast(Loc.GetString("dh-rastar-boost", ("grid", Name(grid)), ("x", tile.X), ("y", tile.Y)));
            args.Handled = true;
            return;
        }

        _popup.PopupEntity(Loc.GetString("dh-rastar-boost-no-node"), ent, ent);
    }

    private void OnStructureDamaged(Entity<DHRastarAlertComponent> ent, ref DamageChangedEvent args)
    {
        if (!args.DamageIncreased || !TryTile(Transform(ent).Coordinates, out var grid, out var tile))
            return;

        var core = TryComp<DHRastarSourceComponent>(ent, out var source) && source.Core;
        if (_timing.CurTime < (core ? _nextCoreAlert : _nextStructureAlert))
            return;

        if (core)
            _nextCoreAlert = _timing.CurTime + TimeSpan.FromSeconds(15);
        else
            _nextStructureAlert = _timing.CurTime + TimeSpan.FromSeconds(15);

        Broadcast(Loc.GetString("dh-rastar-structure-attacked",
            ("structure", Name(ent)), ("grid", Name(grid)), ("x", tile.X), ("y", tile.Y)), PopupType.LargeCaution);
    }

    private void OnDoorStateChanged(Entity<DHRastarDoorComponent> ent, ref DoorStateChangedEvent args)
    {
        if (args.State == DoorState.Open)
            _doors.SetNextStateChange(ent, TimeSpan.FromSeconds(4));
    }
}
