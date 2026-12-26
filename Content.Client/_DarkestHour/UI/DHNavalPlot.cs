using Content.Shared._DarkestHour.Shuttles.Rift;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._DarkestHour.UI;

/// <summary>
/// Shared Naval Plot Console chrome (docs/rift-engine-ui-redesign.md): amber/cyan on Void Black.
/// Used by rift/cruise/maneuver family and EW officer console.
/// </summary>
public static class DHNavalPlot
{
    public static Color ReserveColor(float value, float capacity) =>
        value <= 0 ? Caution : value <= capacity * 0.2f ? Amber : Cyan;

    public static readonly Color Chassis = Color.FromHex("#0A0C10");
    public static readonly Color Bezel = Chassis;
    public static readonly Color PanelWell = Color.FromHex("#151C24");
    public static readonly Color VoidBlack = Color.FromHex("#05080D");
    public static readonly Color Amber = Color.FromHex("#D99A45");
    public static readonly Color Cyan = Color.FromHex("#72B5CB");
    public static readonly Color Steel = Cyan;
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

    public static StyleBoxFlat PanelStyle(Color? border = null) => new()
    {
        BackgroundColor = PanelWell,
        BorderColor = border ?? Hairline,
        BorderThickness = new Thickness(1),
        ContentMarginLeftOverride = 8,
        ContentMarginRightOverride = 8,
        ContentMarginTopOverride = 6,
        ContentMarginBottomOverride = 6,
    };

    public static StyleBoxFlat PlotFrameStyle() => new()
    {
        BackgroundColor = VoidBlack,
        BorderColor = Hairline,
        BorderThickness = new Thickness(1),
        ContentMarginLeftOverride = 2,
        ContentMarginRightOverride = 2,
        ContentMarginTopOverride = 2,
        ContentMarginBottomOverride = 2,
    };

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

    public static Label AmberLabel(string text = "") => new()
    {
        Text = text,
        FontColorOverride = Amber,
    };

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

    public static PanelContainer StatusStrip(Label status)
    {
        return new PanelContainer
        {
            HorizontalExpand = true,
            PanelOverride = PanelStyle(Amber.WithAlpha(0.55f)),
            Children = { status },
        };
    }

    public static PanelContainer SideRail(Control content, float minWidth = 240f)
    {
        return new PanelContainer
        {
            MinWidth = minWidth,
            VerticalExpand = true,
            PanelOverride = PanelStyle(),
            Children = { content },
        };
    }

    public static PanelContainer PlotTable(Control map)
    {
        return new PanelContainer
        {
            HorizontalExpand = true,
            VerticalExpand = true,
            PanelOverride = PlotFrameStyle(),
            Children = { map },
        };
    }

    /// <summary>Color for READY / BUSY / silenced-style status lines (EW console).</summary>
    public static Color StatusColor(bool working, bool busy = false)
    {
        if (!working)
            return Caution;
        return busy ? Amber : Ready;
    }

    /// <summary>Color for cruise / maneuver status (silenced / unpowered / busy).</summary>
    public static Color StatusColor(bool silenced, bool powered, bool busy, bool readyHint = true)
    {
        if (silenced || !powered)
            return Caution;
        if (busy)
            return Amber;
        return readyHint ? Ready : Steel;
    }

    public static string KindGlyph(DHCelestialKind kind) => kind switch
    {
        DHCelestialKind.Star => "★",
        DHCelestialKind.GasGiant => "◉",
        DHCelestialKind.Moon => "·",
        DHCelestialKind.Asteroid => "✧",
        _ => "○",
    };
}
