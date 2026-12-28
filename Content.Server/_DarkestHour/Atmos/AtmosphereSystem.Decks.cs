using Content.Server._DarkestHour.Carrier;
using Content.Shared._DarkestHour.Levels;
using Content.Shared.Atmos;
using Content.Shared.Atmos.Components;
using Content.Shared.Maps;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;

namespace Content.Server.Atmos.EntitySystems;

public sealed partial class AtmosphereSystem
{
    [Dependency] private DHZLevelSystem _deckLevels = default!;

    // Only actual removed floors qualify. SSair also creates empty halo cells along every
    // exterior wall; backing those with a wider lower deck would seal the entire ship.
    private readonly Dictionary<(EntityUid Grid, Vector2i Index), bool> _deckOpenings = new();
    private TimeSpan _nextDeckExchange;

    private void TrackDeckOpening(EntityUid grid, TileChangedEntry change)
    {
        var key = (grid, change.GridIndices);
        if (!change.NewTile.IsEmpty && !((ContentTileDefinition)_tileDefinitionManager[change.NewTile.TypeId]).MapAtmosphere)
        {
            _deckOpenings.Remove(key);
            return;
        }
        if (TerminatingOrDeleted(grid) ||
            !_deckLevels.TryGetLevel(Transform(grid).MapUid, out var level) || level.Stack <= 0)
            return;

        _deckOpenings[key] = FindLowerFloor(grid, change.GridIndices, out _, out _);
    }

    private bool FindLowerFloor(EntityUid grid, Vector2i index, out EntityUid lower, out Vector2i below)
    {
        lower = default;
        below = default;
        if (!TryComp<MapGridComponent>(grid, out var upper))
            return false;

        if (TryComp<DHCarrierDeckComponent>(grid, out var deck))
        {
            // These grids share hull-local coordinates, including during map transfers.
            if (!TryComp<DHCarrierDecksComponent>(deck.Hull, out var decks))
                return false;
            below = index;
            if (deck.Level == 1)
            {
                lower = deck.Hull;
                return SolidFloor(lower, index);
            }
            foreach (var (other, height) in decks.Decks)
            {
                if (height != deck.Level - 1 || !SolidFloor(other, index))
                    continue;
                lower = other;
                return true;
            }
            return false;
        }

        if (HasComp<DHCarrierDecksComponent>(grid) || Transform(grid).MapUid is not { } map ||
            !_deckLevels.TryGetAdjacentMap(map, -1, out var down))
            return false;
        var point = new MapCoordinates(_map.GridTileToWorldPos(grid, upper, index), Transform(down).MapID);
        if (!_map.TryFindGridAt(point, out lower, out var lowerGrid))
            return false;
        below = _map.TileIndicesFor(lower, lowerGrid, point);
        return SolidFloor(lower, below);
    }

    private bool SolidFloor(EntityUid grid, Vector2i index) =>
        TryComp<MapGridComponent>(grid, out var component) &&
        _map.TryGetTile(component, index, out var tile) && !tile.IsEmpty &&
        !((ContentTileDefinition)_tileDefinitionManager[tile.TypeId]).MapAtmosphere;

    private void ExchangeDeckAir()
    {
        if (_deckOpenings.Count == 0 || _gameTiming.CurTime < _nextDeckExchange)
            return;
        _nextDeckExchange = _gameTiming.CurTime + TimeSpan.FromSeconds(0.5);
        foreach (var (key, wasBacked) in _deckOpenings)
        {
            var (grid, index) = key;
            if (TerminatingOrDeleted(grid) || !TryComp<MapGridComponent>(grid, out var upper) ||
                _map.TryGetTile(upper, index, out var tile) && !tile.IsEmpty &&
                !((ContentTileDefinition)_tileDefinitionManager[tile.TypeId]).MapAtmosphere)
            {
                _deckOpenings.Remove(key);
                continue;
            }
            if (MetaData(grid).EntityPaused)
                continue;
            var backed = FindLowerFloor(grid, index, out var lower, out var below);
            if (backed != wasBacked)
            {
                _deckOpenings[key] = backed;
                InvalidateTile(grid, index);
                continue;
            }
            if (!backed || MetaData(lower).EntityPaused ||
                GetTileMixture(grid, null, index) is not { Immutable: false } a ||
                GetTileMixture(lower, null, below) is not { Immutable: false } b)
                continue;

            if (!MixDeckAir(a, b)) continue;
            GetTileMixture(grid, null, index, excite: true);
            GetTileMixture(lower, null, below, excite: true);
        }
    }

    internal bool MixDeckAir(GasMixture upper, GasMixture lower)
    {
        if (upper.Immutable || lower.Immutable || upper == lower)
            return false;
        var changed = Math.Abs(upper.Temperature - lower.Temperature) > 0.1f;
        for (var i = 0; !changed && i < Atmospherics.TotalNumberOfGases; i++)
            changed = Math.Abs(upper.GetMoles(i) - lower.GetMoles(i)) > 0.001f;
        if (!changed) return false;
        var down = upper.RemoveRatio(0.25f);
        var up = lower.RemoveRatio(0.25f);
        Merge(upper, up);
        Merge(lower, down);
        return true;
    }

    // Seed newly simulated outdoor roof tiles once. Existing mutable gas (including an
    // evacuated room) must never be replaced on ordinary atmosphere revalidation.
    private GasMixture? InitialRoofAir(EntityUid grid, MapGridComponent component, TransformComponent transform,
        Vector2i index)
    {
        if (transform.MapUid is not { } map || !TryComp<MapAtmosphereComponent>(map, out var air) ||
            air.Space || !_deckLevels.TryGetLevel(map, out var level) || level.Level <= 0 ||
            HasComp<DHCarrierDeckComponent>(grid) || HasComp<DHGridMapAtmosphereComponent>(grid) ||
            !SolidFloor(grid, index))
            return null;
        var point = new MapCoordinates(_map.GridTileToWorldPos(grid, component, index), transform.MapID);
        return _deckLevels.IsCovered(point) ? null : new GasMixture(air.Mixture);
    }
}
