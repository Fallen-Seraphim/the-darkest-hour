using System.Numerics;
using Robust.Shared.Serialization;

namespace Content.Shared._DarkestHour.Overwatch;

[Serializable, NetSerializable]
public readonly record struct DHTacticalMark(Vector2 Start, Vector2 End, byte Color, string Label);

[Serializable, NetSerializable]
public enum DHTacticalInkAction : byte { Read, Append, Clear }

[Serializable, NetSerializable]
public sealed class DHTacticalInkRequest(NetEntity map, DHTacticalInkAction action, List<DHTacticalMark> marks,
    int revision) : BoundUserInterfaceMessage
{
    public readonly NetEntity Map = map;
    public readonly DHTacticalInkAction Action = action;
    public readonly List<DHTacticalMark> Marks = marks;
    public readonly int Revision = revision;
}

[Serializable, NetSerializable]
public sealed class DHTacticalInkReply(NetEntity map, int revision, List<DHTacticalMark> marks,
    bool canEdit, bool accepted) : BoundUserInterfaceMessage
{
    public readonly NetEntity Map = map;
    public readonly int Revision = revision;
    public readonly List<DHTacticalMark> Marks = marks;
    public readonly bool CanEdit = canEdit;
    public readonly bool Accepted = accepted;
}
