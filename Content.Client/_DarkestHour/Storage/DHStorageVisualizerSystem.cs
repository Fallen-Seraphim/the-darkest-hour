using Content.Shared._DarkestHour.Storage;
using Content.Shared.Storage;
using Robust.Client.GameObjects;

namespace Content.Client._DarkestHour.Storage;

/// <summary>
/// Open/closed/empty layer visibility for bags. Port of RMC14 <c>CMStorageVisualizerSystem</c>.
/// </summary>
public sealed class DHStorageVisualizerSystem : VisualizerSystem<DHStorageVisualizerComponent>
{
    protected override void OnAppearanceChange(EntityUid uid,
        DHStorageVisualizerComponent component,
        ref AppearanceChangeEvent args)
    {
        if (args.Sprite == null)
            return;

        if (!AppearanceSystem.TryGetData<int>(uid, StorageVisuals.StorageUsed, out var used, args.Component))
            return;

        if (used == 0)
        {
            if (!component.ShowOpenClosedWhenEmpty)
            {
                if (component.StorageOpen != null)
                    args.Sprite.LayerSetVisible(component.StorageOpen, false);
                if (component.StorageClosed != null)
                    args.Sprite.LayerSetVisible(component.StorageClosed, false);
                if (component.StorageEmpty != null)
                    args.Sprite.LayerSetVisible(component.StorageEmpty, true);
                return;
            }

            if (component.StorageEmpty != null)
                args.Sprite.LayerSetVisible(component.StorageEmpty, false);
        }
        else if (component.StorageEmpty != null)
        {
            args.Sprite.LayerSetVisible(component.StorageEmpty, false);
        }

        if (!AppearanceSystem.TryGetData<bool>(uid, StorageVisuals.Open, out var open, args.Component))
            return;

        if (component.StorageOpen != null)
            args.Sprite.LayerSetVisible(component.StorageOpen, open);
        if (component.StorageClosed != null)
            args.Sprite.LayerSetVisible(component.StorageClosed, !open);
    }
}
