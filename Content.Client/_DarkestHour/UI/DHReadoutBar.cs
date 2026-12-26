using Robust.Client.Graphics;
using Robust.Client.UserInterface;

namespace Content.Client._DarkestHour.UI;

/// <summary>Compact proportional gauge. The optional marker denotes a gameplay threshold.</summary>
public sealed class DHReadoutBar : Control
{
    private static readonly Color Track = Color.FromHex("#334653");
    public float Fraction;
    public float? Marker;
    public Color Fill = DHNavalPlot.Cyan;

    public DHReadoutBar()
    {
        MouseFilter = MouseFilterMode.Ignore;
        HorizontalExpand = true;
        MinHeight = 4;
    }

    public void SetReserve(float value, float maximum, float? threshold = null)
    {
        Visible = maximum > 0;
        Fraction = Visible ? Math.Clamp(value / maximum, 0f, 1f) : 0f;
        Marker = Visible && threshold.HasValue ? threshold.Value / maximum : null;
        Fill = value < threshold ? DHNavalPlot.Caution : DHNavalPlot.ReserveColor(value, maximum);
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        if (PixelWidth < 1 || PixelHeight < 1)
            return;

        handle.DrawRect(PixelSizeBox, Track);
        var width = Math.Clamp(Fraction, 0f, 1f) * PixelWidth;
        if (width > 0)
            handle.DrawRect(new UIBox2(0, 0, width, PixelHeight), Fill);
        if (Marker is > 0 and < 1)
        {
            var x = MathF.Floor(Marker.Value * PixelWidth);
            handle.DrawRect(new UIBox2(x, 0, x + 1, PixelHeight), Color.White);
        }
    }
}
