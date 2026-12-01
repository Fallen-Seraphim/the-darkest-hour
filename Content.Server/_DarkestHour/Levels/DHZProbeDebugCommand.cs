using JetBrains.Annotations;
using Robust.Shared.Console;

namespace Content.Server._DarkestHour.Levels;

[UsedImplicitly]
public sealed partial class DHZProbeDebugCommand : LocalizedEntityCommands
{
    [Dependency] private DHZRenderSystem _render = default!;

    public override string Command => "dhzprobedebug";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length != 0)
        {
            shell.WriteLine(Help);
            return;
        }

        if (!_render.HasProbeUpdateStats)
        {
            shell.WriteLine(Loc.GetString("cmd-dhzprobedebug-not-measured"));
            return;
        }

        shell.WriteLine(Loc.GetString("cmd-dhzprobedebug-stats",
            ("actors", _render.LastActorCount),
            ("viewers", _render.LastZLevelViewerCount),
            ("probes", _render.LastProbeCount),
            ("los-checks", _render.LastLosChecks),
            ("time", _render.LastUpdateMilliseconds)));
    }
}
