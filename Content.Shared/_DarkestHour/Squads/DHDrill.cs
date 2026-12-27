using Content.Shared.Actions;
using Robust.Shared.Serialization;

namespace Content.Shared._DarkestHour.Squads;

public sealed partial class DHDrillActionEvent : InstantActionEvent;

[Serializable, NetSerializable]
public enum DHDrillOrder : byte
{
    Silence,
    Salute,
    Warcry
}

[Serializable, NetSerializable]
public sealed class DHDrillMenuEvent(uint token) : EntityEventArgs
{
    public readonly uint Token = token;
}

[Serializable, NetSerializable]
public sealed class DHDrillChoiceEvent(uint token, DHDrillOrder order) : EntityEventArgs
{
    public readonly uint Token = token;
    public readonly DHDrillOrder Order = order;
}
