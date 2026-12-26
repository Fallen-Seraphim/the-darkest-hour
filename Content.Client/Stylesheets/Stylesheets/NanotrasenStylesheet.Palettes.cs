using Content.Client.Stylesheets.Palette;

namespace Content.Client.Stylesheets.Stylesheets;

public partial class NanotrasenStylesheet
{
    public override ColorPalette PrimaryPalette => Palettes.DHSteel; // DarkestHour: стальной фон
    public override ColorPalette SecondaryPalette => Palettes.DHGraphite; // DarkestHour (было Slate)
    public override ColorPalette PositivePalette => Palettes.Green;
    public override ColorPalette NegativePalette => Palettes.Red;
    public override ColorPalette HighlightPalette => Palettes.DHAmber; // DarkestHour (было Gold)
}
