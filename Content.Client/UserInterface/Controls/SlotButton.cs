using Content.Client._DarkestHour.UI;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using static Content.Client.Inventory.ClientInventorySystem;

namespace Content.Client.UserInterface.Controls
{
    public sealed class SlotButton : SlotControl
    {
        // DarkestHour: keep the original slot hit area and theme icons.
        public SlotButton()
        {
            AddChild(new SlotFrame(this));
        }

        private sealed class SlotFrame : Control
        {
            private readonly SlotButton _slot;

            public SlotFrame(SlotButton slot)
            {
                _slot = slot;
                MouseFilter = MouseFilterMode.Ignore;
            }

            protected override void Draw(DrawingHandleScreen handle)
            {
                if (PixelWidth < 8 || PixelHeight < 8)
                    return;

                var active = _slot.MouseIsHovering || _slot.Highlight;
                var color = _slot.Blocked ? DHNavalPlot.Caution :
                    active ? DHNavalPlot.Amber :
                    _slot.Entity != null ? DHNavalPlot.Cyan : DHNavalPlot.Dim;
                handle.DrawRect(PixelSizeBox, color.WithAlpha(active ? 1f : 0.6f), false);
                var width = _slot.Entity != null ? PixelWidth / 2 : PixelWidth / 6;
                handle.DrawRect(new UIBox2(1, 1, 1 + width, 3), color);
            }
        }

        public SlotButton(SlotData slotData) : this()
        {
            ButtonTexturePath = slotData.TextureName;
            FullButtonTexturePath = slotData.FullTextureName;
            Blocked = slotData.Blocked;
            Highlight = slotData.Highlighted;
            StorageTexturePath = "Slots/back";
            SlotName = slotData.SlotName;
        }
    }
}
