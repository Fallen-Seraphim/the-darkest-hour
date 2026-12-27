#if DEBUG
using System.Diagnostics;
using Robust.Client.Player;
using Robust.Shared.Console;

namespace Content.Client.Commands;

/// <summary>Opt-in, wall-clock frame intervals for local map smoke tests.</summary>
public sealed partial class TDHFrameProbeSystem : EntitySystem
{
    [Dependency] private IPlayerManager _players = default!;
    private readonly List<double> _frames = new();
    private long _last;
    private double _elapsed;
    private EntityUid? _actor;

    public override void FrameUpdate(float frameTime)
    {
        if (!TDHFrameProbeCommand.Enabled)
            return;

        var now = Stopwatch.GetTimestamp();
        var actor = _players.LocalEntity;
        if (actor != _actor || _last == 0)
        {
            _actor = actor;
            _last = now;
            _frames.Clear();
            _elapsed = 0;
            return;
        }

        var ms = Stopwatch.GetElapsedTime(_last, now).TotalMilliseconds;
        _last = now;
        _frames.Add(ms);
        _elapsed += ms;
        if (_elapsed < 10000)
            return;

        _frames.Sort();
        Log.Info($"TDH frames actor={actor} count={_frames.Count} fps={1000 * _frames.Count / _elapsed:F1} p95_ms={_frames[(_frames.Count - 1) * 95 / 100]:F2} max_ms={_frames[^1]:F2}");
        _frames.Clear();
        _elapsed = 0;
    }
}

public sealed class TDHFrameProbeCommand : IConsoleCommand
{
    internal static bool Enabled { get; private set; }
    public string Command => "tdhframes";
    public string Description => "Log local frame intervals every ten seconds";
    public string Help => "tdhframes";
    public void Execute(IConsoleShell shell, string argStr, string[] args) => Enabled = true;
}
#endif
