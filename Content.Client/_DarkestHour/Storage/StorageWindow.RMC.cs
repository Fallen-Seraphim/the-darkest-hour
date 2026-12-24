using Content.Shared._DarkestHour.Storage;
using Content.Client._DarkestHour.UI;
using Content.Client.Storage.Systems;
using Content.Shared.Storage;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;

// ReSharper disable CheckNamespace

namespace Content.Client.UserInterface.Systems.Storage.Controls;

/// <summary>
/// RMC/CMU storage chrome helpers.
/// Slot cell borders (WrapBorders) are intentionally disabled so FixedItemSize
/// boards read as a continuous ribbed strip/grid without boxed cells.
/// </summary>
public sealed partial class StorageWindow
{
    // Stay inside the existing slot bounds, including bags with hidden title bars.
    private readonly DHReadoutBar _capacityBar = new()
    {
        VerticalAlignment = VAlignment.Bottom,
        MinHeight = 3,
    };

    private void UpdateCapacity(EntityUid uid, StorageComponent storage)
    {
        var capacity = storage.Grid.GetArea();
        var used = _entity.System<StorageSystem>().GetCumulativeItemAreas((uid, storage));
        _capacityBar.Visible = capacity > 0;
        _capacityBar.Fraction = capacity > 0 ? (float) used / capacity : 0f;
        _capacityBar.Fill = used >= capacity ? DHNavalPlot.Amber : DHNavalPlot.Cyan;
        _titleLabel.ToolTip = Loc.GetString("dh-bag-usage", ("used", used), ("total", capacity),
            ("count", storage.Container.ContainedEntities.Count));
    }

    /// <summary>
    /// Previously drew 1px black hairlines between FixedItemSize cells (RMC port).
    /// Disabled to match the ideal CMU open-bag look without visible cell/grid lines.
    /// Hit targets and slot sizes are unchanged — only the separator chrome is omitted.
    /// </summary>
    private PanelContainer? WrapBorders(Control control, int? fixedSizeX, int x, int right)
    {
        return null;
    }

    private int? GetFixedSlotWidth()
    {
        return _entity.GetComponentOrNull<DHFixedItemSizeStorageComponent>(StorageEntity)?.Size.X;
    }
}
