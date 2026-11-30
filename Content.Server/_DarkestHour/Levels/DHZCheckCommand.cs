using Content.Server.Administration;
using Content.Shared._DarkestHour.Levels;
using Content.Shared.Administration;
using Robust.Shared.Console;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;

namespace Content.Server._DarkestHour.Levels;

/// <summary>Проверяет стопку Z-уровней на ошибки маппинга, не изменяя её.</summary>
[AdminCommand(AdminFlags.Mapping)]
public sealed partial class DHZCheckCommand : LocalizedEntityCommands
{
    [Dependency] private DHZLadderSystem _ladders = default!;
    [Dependency] private DHZLevelSystem _z = default!;
    [Dependency] private DHZTransitSystem _transit = default!;
    [Dependency] private SharedTransformSystem _transform = default!;

    public override string Command => "dhzcheck";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (shell.Player?.AttachedEntity is not { } player ||
            EntityManager.GetComponent<TransformComponent>(player).MapUid is not { } map)
        {
            shell.WriteError(Loc.GetString("cmd-dhzcheck-no-map"));
            return;
        }

        if (args.Length != 0 || !_z.TryGetLevel(map, out var here))
        {
            shell.WriteError(Loc.GetString(args.Length == 0 ? "cmd-dhzlevel-no-stack" : "cmd-dhzcheck-help"));
            return;
        }

        var levels = _z.Levels(here.Stack);
        var errors = 0;
        var warnings = 0;
        var seen = new HashSet<int>();

        foreach (var (levelMap, level) in levels)
        {
            if (level < DHZLevelComponent.MinLevel || level > DHZLevelComponent.MaxLevel)
            {
                shell.WriteLine(Loc.GetString("cmd-dhzcheck-invalid-level", ("level", level)));
                errors++;
            }

            if (!seen.Add(level))
            {
                shell.WriteLine(Loc.GetString("cmd-dhzcheck-duplicate-level", ("level", level)));
                errors++;
            }

            var grids = 0;
            var gridQuery = EntityManager.EntityQueryEnumerator<MapGridComponent, TransformComponent>();
            while (gridQuery.MoveNext(out var gridUid, out _, out var gridXform))
            {
                if (gridUid != levelMap && gridXform.MapUid == levelMap)
                    grids++;
            }

            if (grids == 0 && !EntityManager.HasComponent<DHZAirLevelComponent>(levelMap))
            {
                shell.WriteLine(Loc.GetString("cmd-dhzcheck-empty-level", ("level", level)));
                warnings++;
            }
            else if (grids > 1)
            {
                shell.WriteLine(Loc.GetString("cmd-dhzcheck-many-grids", ("level", level), ("count", grids)));
                warnings++;
            }
        }

        if (!seen.Contains(0))
        {
            shell.WriteLine(Loc.GetString("cmd-dhzcheck-missing-ground"));
            errors++;
        }

        var ladderQuery = EntityManager.EntityQueryEnumerator<DHZLadderComponent, TransformComponent>();
        while (ladderQuery.MoveNext(out var uid, out _, out var xform))
        {
            if (xform.MapUid == null || !_z.TryGetLevel(xform.MapUid, out var ladderLevel) ||
                ladderLevel.Stack != here.Stack)
            {
                continue;
            }

            var above = _ladders.Neighbour(uid, 1);
            var below = _ladders.Neighbour(uid, -1);
            if (above == null && below == null)
            {
                var at = _transform.GetMapCoordinates(uid);
                shell.WriteLine(Loc.GetString("cmd-dhzcheck-disconnected-ladder",
                    ("level", ladderLevel.Level), ("x", at.Position.X), ("y", at.Position.Y)));
                warnings++;
                continue;
            }

            if (above is { } upper && !_transit.CanStand(_transform.GetMapCoordinates(upper)))
            {
                var at = _transform.GetMapCoordinates(uid);
                shell.WriteLine(Loc.GetString("cmd-dhzcheck-blocked-ladder",
                    ("direction", Loc.GetString("dh-zladder-verb-up")), ("level", ladderLevel.Level),
                    ("x", at.Position.X), ("y", at.Position.Y)));
                warnings++;
            }

            if (below is { } lower && !_transit.CanStand(_transform.GetMapCoordinates(lower)))
            {
                var at = _transform.GetMapCoordinates(uid);
                shell.WriteLine(Loc.GetString("cmd-dhzcheck-blocked-ladder",
                    ("direction", Loc.GetString("dh-zladder-verb-down")), ("level", ladderLevel.Level),
                    ("x", at.Position.X), ("y", at.Position.Y)));
                warnings++;
            }
        }

        shell.WriteLine(Loc.GetString("cmd-dhzcheck-summary", ("errors", errors), ("warnings", warnings)));
    }
}
