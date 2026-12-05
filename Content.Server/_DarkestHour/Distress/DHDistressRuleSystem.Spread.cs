using Content.Shared._DarkestHour.Rastar;
using Content.Shared._DarkestHour.Levels;

namespace Content.Server._DarkestHour.Distress;

public sealed partial class DHDistressRuleSystem
{
    private static readonly TimeSpan SpreadCheckInterval = TimeSpan.FromSeconds(10);
    [Dependency] private DHZLevelSystem _spreadLevels = default!;

    private void UpdateSpread(Entity<DHDistressRuleComponent> rule, TimeSpan now)
    {
        var comp = rule.Comp;
        if (now < comp.NextSpreadCheck)
            return;

        comp.NextSpreadCheck = now + SpreadCheckInterval;
        var colonyMaps = new HashSet<EntityUid>();
        if (_map.TryGetMap(comp.ColonyMap, out var surface))
        {
            colonyMaps.Add(surface.Value);
            if (_spreadLevels.TryGetLevel(surface.Value, out var level) && level.Stack > 0)
            {
                foreach (var (map, _) in _spreadLevels.Levels(level.Stack))
                    colonyMaps.Add(map);
            }
        }

        var nodes = 0;
        var sources = EntityQueryEnumerator<DHRastarSourceComponent, TransformComponent>();
        while (sources.MoveNext(out var uid, out var source, out var xform))
        {
            if (!source.Core && xform.Anchored && xform.MapUid is { } map && colonyMaps.Contains(map) &&
                !TerminatingOrDeleted(uid))
                nodes++;
        }

        var coverCount = 0;
        var covers = EntityQueryEnumerator<DHRastarCoverComponent, TransformComponent>();
        while (covers.MoveNext(out var uid, out _, out var xform))
        {
            if (xform.MapUid is { } map && colonyMaps.Contains(map) && !TerminatingOrDeleted(uid))
                coverCount++;
        }

        var candidate = nodes >= comp.CriticalNodes && coverCount >= comp.CriticalCover
            ? DHDistressSpreadStage.Critical
            : nodes >= comp.SpreadNodes && coverCount >= comp.SpreadCover
                ? DHDistressSpreadStage.Spreading
                : DHDistressSpreadStage.Local;

        if (candidate == comp.SpreadStage)
        {
            comp.SpreadCandidateSince = null;
            return;
        }

        if (comp.SpreadCandidateSince == null || comp.PendingSpreadStage != candidate)
        {
            comp.PendingSpreadStage = candidate;
            comp.SpreadCandidateSince = now;
            return;
        }

        var delay = candidate > comp.SpreadStage ? comp.SpreadRiseDelay : comp.SpreadFallDelay;
        if (now - comp.SpreadCandidateSince.Value < delay)
            return;

        comp.SpreadStage = candidate;
        comp.SpreadCandidateSince = null;
        _rastar.Broadcast(Loc.GetString(candidate switch
        {
            DHDistressSpreadStage.Local => "dh-distress-spread-local",
            DHDistressSpreadStage.Spreading => "dh-distress-spread-spreading",
            _ => "dh-distress-spread-critical",
        }));
    }
}
