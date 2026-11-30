using System.Linq;
using JetBrains.Annotations;
using Robust.Shared.Console;

namespace Content.Client._DarkestHour.Levels;

[UsedImplicitly]
public sealed partial class DHZRenderDebugCommand : LocalizedEntityCommands
{
    [Dependency] private DHZLevelRenderSystem _render = default!;

    public override string Command => "dhzrenderdebug";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length != 0)
        {
            shell.WriteLine(Help);
            return;
        }

        if (!_render.HasDebugEvaluation)
        {
            shell.WriteLine(Loc.GetString("cmd-dhzrenderdebug-not-evaluated"));
            return;
        }

        var level = _render.DebugLevel?.ToString() ?? Loc.GetString("cmd-dhzrenderdebug-unknown");
        var passes = _render.DebugPlannedLowerPasses == 0
            ? Loc.GetString("cmd-dhzrenderdebug-none")
            : string.Join(", ", _render.DebugPasses.Select(pass => pass.Depth));
        var reason = _render.DebugReason switch
        {
            DHZRenderDebugReason.Nullspace => "cmd-dhzrenderdebug-reason-nullspace",
            DHZRenderDebugReason.NotZLevel => "cmd-dhzrenderdebug-reason-not-z-level",
            DHZRenderDebugReason.GroundLevel => "cmd-dhzrenderdebug-reason-ground",
            DHZRenderDebugReason.NoVisibleOpening => "cmd-dhzrenderdebug-reason-no-opening",
            DHZRenderDebugReason.LowerLevels => "cmd-dhzrenderdebug-reason-lower-levels",
            DHZRenderDebugReason.FogOnly => "cmd-dhzrenderdebug-reason-fog-only",
            _ => "cmd-dhzrenderdebug-reason-not-evaluated",
        };

        shell.WriteLine(Loc.GetString("cmd-dhzrenderdebug-map",
            ("map", _render.DebugMap.ToString()), ("level", level)));
        shell.WriteLine(Loc.GetString("cmd-dhzrenderdebug-reason", ("reason", Loc.GetString(reason))));
        shell.WriteLine(Loc.GetString("cmd-dhzrenderdebug-passes",
            ("depths", passes),
            ("planned", _render.DebugPlannedLowerPasses),
            ("rendered", _render.DebugRenderedLowerPasses),
            ("main", Loc.GetString(_render.DebugMainViewportRendered
                ? "cmd-dhzrenderdebug-yes"
                : "cmd-dhzrenderdebug-no"))));
        shell.WriteLine(Loc.GetString("cmd-dhzrenderdebug-visibility",
            ("fog", Loc.GetString(_render.DebugFog ? "cmd-dhzrenderdebug-yes" : "cmd-dhzrenderdebug-no")),
            ("los-checks", _render.DebugLosChecks)));

        if (_render.HasCachedVisibility)
        {
            shell.WriteLine(Loc.GetString("cmd-dhzrenderdebug-cache",
                ("age", _render.DebugCacheAgeMilliseconds)));
        }
        else
        {
            shell.WriteLine(Loc.GetString("cmd-dhzrenderdebug-no-cache"));
        }
    }
}
