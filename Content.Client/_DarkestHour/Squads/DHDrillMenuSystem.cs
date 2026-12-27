using Content.Client.UserInterface.Controls;
using Content.Shared._DarkestHour.Squads;
using Robust.Shared.Utility;

namespace Content.Client._DarkestHour.Squads;

public sealed partial class DHDrillMenuSystem : EntitySystem
{
    private SimpleRadialMenu? _menu;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeNetworkEvent<DHDrillMenuEvent>(Open);
    }

    private void Open(DHDrillMenuEvent ev)
    {
        _menu?.Close();
        _menu = CreateMenu(order => RaiseNetworkEvent(new DHDrillChoiceEvent(ev.Token, order)));
        _menu.OpenOverMouseScreenPosition();
    }

    public static SimpleRadialMenu CreateMenu(Action<DHDrillOrder> choose)
    {
        var menu = new SimpleRadialMenu();
        RadialMenuOptionBase Option(DHDrillOrder order, string icon, string label, string color) =>
            new RadialMenuActionOption<DHDrillOrder>(choose, order)
            {
                IconSpecifier = RadialMenuIconSpecifier.With(new SpriteSpecifier.Texture(new("/Textures/" + icon))),
                ToolTip = Robust.Shared.Localization.Loc.GetString(label),
                BackgroundColor = Color.FromHex(color),
                Order = (int) order
            };

        menu.SetButtons([
            Option(DHDrillOrder.Silence, "Interface/Alerts/Abilities/silenced.png", "dh-drill-quiet", "#753b3bcc"),
            Option(DHDrillOrder.Salute, "Interface/Emotes/salute.png", "dh-drill-salute", "#304969cc"),
            Option(DHDrillOrder.Warcry, "_DarkestHour/Interface/Emotes/warcry.png", "dh-drill-cry", "#845423cc")
        ]);
        return menu;
    }

    public override void Shutdown()
    {
        _menu?.Close();
        _menu = null;
        base.Shutdown();
    }
}
