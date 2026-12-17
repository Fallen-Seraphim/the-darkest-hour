using Robust.Client.Graphics;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._DarkestHour.UI;

/// <summary>
/// Shared Naval Plot Console chrome (docs/rift-engine-ui-redesign.md): amber/cyan on Void Black.
/// Used by rift/cruise/maneuver family and EW officer console.
/// </summary>
public static class DHNavalPlot
{
    public static readonly Color Chassis = Color.FromHex("#0A0C10");
    public static readonly Color PanelWell = Color.FromHex("#12161C");
    public static readonly Color VoidBlack = Color.FromHex("#05080D");
    public static readonly Color Amber = Color.FromHex("#E3A440");
    public static readonly Color Cyan = Color.FromHex("#8FA6C8");
    public static readonly Color Caution = Color.FromHex("#F07860");
    public static readonly Color Ready = Color.FromHex("#7CF0A0");
    public static readonly Color Dim = Color.FromHex("#5A6570");
    public static readonly Color Hairline = Color.FromHex("#2A3340");

    public static StyleBoxFlat Well(bool voidBackdrop = false)
    {
        return new StyleBoxFlat
        {
            BackgroundColor = voidBackdrop ? VoidBlack : PanelWell,
            BorderColor = Hairline,
            BorderThickness = new Thickness(1),
            ContentMarginLeftOverride = 8,
            ContentMarginRightOverride = 8,
            ContentMarginTopOverride = 6,
            ContentMarginBottomOverride = 6,
        };
    }

    public static StyleBoxFlat StatusStripBox(Color border)
    {
        return new StyleBoxFlat
        {
            BackgroundColor = PanelWell,
            BorderColor = border,
            BorderThickness = new Thickness(1),
            ContentMarginLeftOverride = 10,
            ContentMarginRightOverride = 10,
            ContentMarginTopOverride = 4,
            ContentMarginBottomOverride = 4,
        };
    }

    public static Label SectionHeader(string text)
    {
        return new Label
        {
            Text = text,
            FontColorOverride = Cyan,
            Margin = new Thickness(0, 8, 0, 2),
        };
    }

    public static Label Readout(string text, Color? color = null)
    {
        return new Label
        {
            Text = text,
            FontColorOverride = color ?? Cyan,
            HorizontalExpand = true,
        };
    }

    public static PanelContainer Frame(Control child, bool voidBackdrop = false)
    {
        var panel = new PanelContainer
        {
            PanelOverride = Well(voidBackdrop),
            HorizontalExpand = true,
            VerticalExpand = child.VerticalExpand,
        };
        panel.AddChild(child);
        return panel;
    }

    /// <summary>Color for READY / BUSY / silenced-style status lines.</summary>
    public static Color StatusColor(bool working, bool busy = false)
    {
        if (!working)
            return Caution;
        return busy ? Amber : Ready;
    }
}
