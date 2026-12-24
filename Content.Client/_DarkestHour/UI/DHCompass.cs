using System.Numerics;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;

namespace Content.Client._DarkestHour.UI;

public sealed class DHCompass : Control
{
    public Angle Rotation;

    public DHCompass()
    {
        MinSize = new Vector2(32, 32);
        MouseFilter = MouseFilterMode.Ignore;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        var center = PixelSize / 2f;
        var radius = Math.Min(center.X, center.Y) - UIScale;
        if (radius < 2)
            return;

        handle.DrawCircle(center, radius, DHNavalPlot.Cyan.WithAlpha(0.5f), false);
        var (sin, cos) = MathF.SinCos((float) Rotation.Theta);
        var north = new Vector2(-sin, -cos);
        var side = new Vector2(cos, -sin);
        var tip = center + north * radius;
        var basePoint = center - north * radius * 0.24f;
        handle.DrawLine(center - north * radius, center, DHNavalPlot.Steel);
        handle.DrawLine(basePoint + side * radius * 0.38f, tip, DHNavalPlot.Amber);
        handle.DrawLine(basePoint - side * radius * 0.38f, tip, DHNavalPlot.Amber);
        handle.DrawLine(center, tip, DHNavalPlot.Amber);
        handle.DrawCircle(center, UIScale * 1.8f, Color.White);
    }
}
