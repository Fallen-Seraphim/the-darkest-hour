using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._DarkestHour.Supply;

// Карго по бланкам (решение автора 2026-12-04, по образцу RuCM/RMC-14 ASRS): на терминале заявок любой собирает
// заказ — готовые ящики со склада стороны и предметы поштучно (за очки командования, раскладка по ящикам по весу) —
// и печатает бланк. Офицер с доступом (командование, интендант) вкладывает бланк в компьютер склада у стойки: заказ
// списывается, ящики уходят на грузовой лифт с надписью «Заявка №N — кому». Бланк с печатью «Отказано» склад не
// примет. Код — DHRequisitionSystem (сервер), DHSupplySystem (склад и лифт).

/// <summary>Терминал заявок: печатает бланк заказа из каталога стороны.</summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class DHRequisitionTerminalComponent : Component
{
    [DataField(required: true)]
    public ProtoId<DHSupplyCatalogPrototype> Catalog;

    [DataField]
    public EntProtoId Form = "DHRequisitionForm";

    [DataField]
    public TimeSpan PrintCooldown = TimeSpan.FromSeconds(4);

    [ViewVariables]
    public TimeSpan NextPrint;
}

/// <summary>Отпечатанный бланк заявки: что заказано и кем (данные — здесь, текст бумаги — только для чтения).</summary>
[RegisterComponent]
public sealed partial class DHRequisitionFormComponent : Component
{
    [ViewVariables]
    public string Catalog = string.Empty;

    [ViewVariables]
    public int Number;

    [ViewVariables]
    public List<DHRequisitionLine> Lines = new();

    [ViewVariables]
    public string Requester = string.Empty;

    [ViewVariables]
    public string Reason = string.Empty;

    [ViewVariables]
    public string DeliverTo = string.Empty;

    /// <summary>Уже обработан складом (одобрен или отклонён).</summary>
    [ViewVariables]
    public bool Processed;
}

/// <summary>Строка заказа: позиция каталога (ящик или предмет) и сколько.</summary>
[Serializable, NetSerializable, DataDefinition]
public sealed partial class DHRequisitionLine
{
    [DataField]
    public string Id = string.Empty;

    [DataField]
    public int Count;

    public DHRequisitionLine()
    {
    }

    public DHRequisitionLine(string id, int count)
    {
        Id = id;
        Count = count;
    }
}

/// <summary>Ящик, который поднимет лифт по бланку.</summary>
public sealed class DHRequisitionShipment
{
    public EntProtoId Crate;
    public List<EntProtoId> Contents = new();
    public string Label = string.Empty;
}

[Serializable, NetSerializable]
public enum DHRequisitionUiKey : byte
{
    Key,
}

/// <summary>Позиция каталога в терминале заявок.</summary>
[Serializable, NetSerializable]
public sealed class DHRequisitionRow
{
    public string Id = string.Empty;
    public string Proto = string.Empty;
    public string Category = string.Empty;

    /// <summary>Предмет поштучно (иначе — готовый ящик со склада).</summary>
    public bool Item;

    /// <summary>Цена штуки в очках (предметы).</summary>
    public int Cost;

    public int Weight;

    /// <summary>Ящики: сколько на складе.</summary>
    public int Stock;

    public int MaxPerOrder;

    /// <summary>Закрыто древом командования: название узла (ключ) или null.</summary>
    public string? LockedBy;
}

[Serializable, NetSerializable]
public sealed class DHRequisitionTerminalState : BoundUserInterfaceState
{
    public List<DHRequisitionRow> Rows = new();
    public int Points;
    public int CrateCapacity;
    public string Requester = string.Empty;
}

[Serializable, NetSerializable]
public sealed class DHRequisitionPrintMessage(List<DHRequisitionLine> lines, string reason, string deliverTo)
    : BoundUserInterfaceMessage
{
    public readonly List<DHRequisitionLine> Lines = lines;
    public readonly string Reason = reason;
    public readonly string DeliverTo = deliverTo;
}
