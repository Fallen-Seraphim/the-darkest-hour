using System.Numerics;
using Robust.Client.GameObjects;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Graphics.RSI;
using Robust.Shared.Prototypes;

namespace Content.Client._DarkestHour.Supply;

internal static class DHCatalogIcon
{
    // Use prototype icons directly. Catalog entries should never spawn preview entities.
    public static TextureRect Create(EntityPrototype prototype, float size)
    {
        var sprites = IoCManager.Resolve<IEntityManager>().System<SpriteSystem>();
        return new TextureRect
        {
            Texture = sprites.GetPrototypeIcon(prototype).GetFrame(RsiDirection.South, 0),
            Stretch = TextureRect.StretchMode.KeepAspectCentered,
            CanShrink = true,
            MinSize = new Vector2(size),
            MaxSize = new Vector2(size),
            ToolTip = prototype.Description,
        };
    }
}
