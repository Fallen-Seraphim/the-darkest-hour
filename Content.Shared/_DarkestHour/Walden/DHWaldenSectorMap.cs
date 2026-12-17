using System.Numerics;
using Content.Shared._DarkestHour.Assault;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._DarkestHour.Walden;

/// <summary>
/// Настольная / тактическая карта сектора Вальден (порт идеи CMU tacmap canvas).
/// Отдельный компьютер — без Overwatch: нет списка бойцов, камер и приказов по отрядам.
/// Холст с линиями и подписями синхронизируется между консолями одной стороны.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class DHWaldenSectorMapComponent : Component
{
    [DataField]
    public DHAssaultFaction Faction = DHAssaultFaction.Republic;

    /// <summary>Можно ли рисовать и публиковать холст с этой консоли.</summary>
    [DataField]
    public bool CanDraw = true;

    [DataField]
    public ProtoId<DHWaldenSectorPrototype> Sector = "DHWaldenSector";

    [DataField]
    public TimeSpan PublishCooldown = TimeSpan.FromSeconds(8);

    [DataField]
    public int MaxLines = 256;

    [DataField]
    public int MaxLabels = 64;

    [DataField]
    public int MaxLabelLength = 48;

    [ViewVariables]
    public TimeSpan NextPublish;
}

/// <summary>Сектор Вальден: системы и межсистемные связи для настольной карты.</summary>
[Prototype("dhWaldenSector")]
public sealed partial class DHWaldenSectorPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public LocId Name;

    [DataField(required: true)]
    public List<DHWaldenSystemEntry> Systems = new();

    [DataField]
    public List<DHWaldenSystemLink> Links = new();
}

[DataDefinition, Serializable, NetSerializable]
public sealed partial class DHWaldenSystemEntry
{
    [DataField(required: true)]
    public string Id = string.Empty;

    [DataField(required: true)]
    public LocId Name;

    [DataField]
    public LocId? Body;

    [DataField]
    public LocId? Blurb;

    /// <summary>Положение на холсте карты (нормализовано 0…1).</summary>
    [DataField(required: true)]
    public Vector2 Position;

    [DataField]
    public Color Color = Color.FromHex("#8FA6C8");

    [DataField]
    public LocId? Attacker;

    [DataField]
    public LocId? Defender;
}

[DataDefinition, Serializable, NetSerializable]
public sealed partial class DHWaldenSystemLink
{
    [DataField(required: true)]
    public string From = string.Empty;

    [DataField(required: true)]
    public string To = string.Empty;

    [DataField]
    public LocId? Label;
}

[DataRecord, Serializable, NetSerializable]
public readonly partial record struct DHWaldenMapLine(Vector2 Start, Vector2 End, Color Color, float Thickness = 2f);

[Serializable, NetSerializable]
public enum DHWaldenSectorMapUiKey : byte
{
    Key,
}

[Serializable, NetSerializable]
public enum DHWaldenMapTool : byte
{
    Pan,
    Draw,
    Write,
}

[Serializable, NetSerializable]
public sealed class DHWaldenSectorMapState : BoundUserInterfaceState
{
    public string SectorId;
    public string SectorName;
    public List<DHWaldenSystemEntry> Systems;
    public List<DHWaldenSystemLink> Links;
    public List<DHWaldenMapLine> Lines;
    /// <summary>Подписи в координатах холста 0…1000 (как CMU tactical labels).</summary>
    public Dictionary<Vector2i, string> Labels;
    public string? ActiveConflictId;
    public string? ActiveConflictLabel;
    public bool CanDraw;
    public TimeSpan NextPublish;
    public DHAssaultFaction Faction;

    public DHWaldenSectorMapState(
        string sectorId,
        string sectorName,
        List<DHWaldenSystemEntry> systems,
        List<DHWaldenSystemLink> links,
        List<DHWaldenMapLine> lines,
        Dictionary<Vector2i, string> labels,
        string? activeConflictId,
        string? activeConflictLabel,
        bool canDraw,
        TimeSpan nextPublish,
        DHAssaultFaction faction)
    {
        SectorId = sectorId;
        SectorName = sectorName;
        Systems = systems;
        Links = links;
        Lines = lines;
        Labels = labels;
        ActiveConflictId = activeConflictId;
        ActiveConflictLabel = activeConflictLabel;
        CanDraw = canDraw;
        NextPublish = nextPublish;
        Faction = faction;
    }
}

[Serializable, NetSerializable]
public sealed class DHWaldenSectorMapPublishMessage : BoundUserInterfaceMessage
{
    public List<DHWaldenMapLine> Lines;
    public Dictionary<Vector2i, string> Labels;

    public DHWaldenSectorMapPublishMessage(List<DHWaldenMapLine> lines, Dictionary<Vector2i, string> labels)
    {
        Lines = lines;
        Labels = labels;
    }
}

[Serializable, NetSerializable]
public sealed class DHWaldenSectorMapClearMessage : BoundUserInterfaceMessage;
