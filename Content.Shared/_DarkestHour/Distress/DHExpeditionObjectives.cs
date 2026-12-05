using Robust.Shared.Serialization;
using Robust.Shared.GameStates;

namespace Content.Shared._DarkestHour.Distress;

[RegisterComponent, NetworkedComponent]
public sealed partial class DHExpeditionObjectivesConsoleComponent : Component;

[Serializable, NetSerializable]
public enum DHExpeditionObjectivesUiKey : byte
{
    Key,
}

[Serializable, NetSerializable]
public sealed class DHExpeditionObjectivesState(
    int? points,
    bool recon,
    bool node,
    bool landing,
    bool core,
    bool nodeKnown,
    bool coreKnown,
    int holdSeconds,
    bool holding,
    int reconReward,
    int nodeReward,
    int landingReward,
    int coreReward) : BoundUserInterfaceState
{
    public readonly int? Points = points;
    public readonly bool Recon = recon;
    public readonly bool Node = node;
    public readonly bool Landing = landing;
    public readonly bool Core = core;
    public readonly bool NodeKnown = nodeKnown;
    public readonly bool CoreKnown = coreKnown;
    public readonly int HoldSeconds = holdSeconds;
    public readonly bool Holding = holding;
    public readonly int ReconReward = reconReward;
    public readonly int NodeReward = nodeReward;
    public readonly int LandingReward = landingReward;
    public readonly int CoreReward = coreReward;
}
