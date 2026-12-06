using Content.Shared.Preferences;
using JetBrains.Annotations;
using Robust.Shared.Player;

namespace Content.Shared.GameTicking;

/// <summary>
///     Event raised broadcast before a player is spawned by the GameTicker.
///     You can use this event to spawn a player off-station on late-join but also at round start.
///     When this event is handled, the GameTicker will not perform its own player-spawning logic.
/// </summary>
[PublicAPI]
public sealed class PlayerBeforeSpawnEvent : HandledEntityEventArgs
{
    public ICommonSession Player { get; }
    public HumanoidCharacterProfile Profile { get; }
    public string? JobId { get; }
    public bool LateJoin { get; }
    public EntityUid Station { get; }

    public PlayerBeforeSpawnEvent(ICommonSession player,
        HumanoidCharacterProfile profile,
        string? jobId,
        bool lateJoin,
        EntityUid station)
    {
        Player = player;
        Profile = profile;
        JobId = jobId;
        LateJoin = lateJoin;
        Station = station;
    }
}

/// <summary>Raised after selecting a job but before creating a late-joining player.</summary>
public sealed class PlayerJobSpawnAttemptEvent(ICommonSession player, string jobId, EntityUid station)
{
    public readonly ICommonSession Player = player;
    public readonly string JobId = jobId;
    public readonly EntityUid Station = station;
    public bool Cancelled;
}

/// <summary>Releases any temporary reservation when a spawn attempt finishes or is cancelled.</summary>
public sealed class PlayerJobSpawnAttemptFinishedEvent(PlayerJobSpawnAttemptEvent attempt)
{
    public readonly PlayerJobSpawnAttemptEvent Attempt = attempt;
}
