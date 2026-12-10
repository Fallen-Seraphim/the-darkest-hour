using System.Linq;
using Content.Client.UserInterface.Controls;
using Content.Shared._DarkestHour.Rastar;
using JetBrains.Annotations;
using Robust.Client.UserInterface;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Client._DarkestHour.Rastar;

[UsedImplicitly]
public sealed class DHRastarBuildMenuBoundUserInterface(EntityUid owner, Enum uiKey) : BoundUserInterface(owner, uiKey)
{
    private SimpleRadialMenu? _menu;
    private DHRastarBuildMenuState? _state;

    protected override void Open()
    {
        base.Open();
        _menu = this.CreateWindow<SimpleRadialMenu>();
        _menu.Track(Owner);
        RefreshOptions();
        _menu.OpenOverMouseScreenPosition();
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);
        if (state is not DHRastarBuildMenuState build)
            return;

        _state = build;
        RefreshOptions();
    }

    private void RefreshOptions()
    {
        if (_menu == null)
            return;

        _menu.SetButtons(BuildOptions.Select(option =>
            (RadialMenuOptionBase) new RadialMenuActionOption<DHRastarBuildChoice>(Select, option.Choice)
            {
                IconSpecifier = RadialMenuIconSpecifier.With(new EntProtoId(option.Prototype)),
                ToolTip = BuildTooltip(option.Choice, option.Tooltip),
                BackgroundColor = _state?.Unavailable.ContainsKey(option.Choice) == true
                    ? Color.FromHex("#753b3bcc")
                    : null,
                Order = option.Order,
            }));
    }

    private string BuildTooltip(DHRastarBuildChoice choice, string tooltip)
    {
        var status = _state == null
            ? Loc.GetString("dh-rastar-build-checking")
            : _state.Unavailable.TryGetValue(choice, out var error)
                ? Loc.GetString(error)
                : Loc.GetString("dh-rastar-build-available");
        return $"{Loc.GetString(tooltip)}\n{status}";
    }

    private void Select(DHRastarBuildChoice choice) => SendMessage(new DHRastarBuildSelectMessage(choice));

    private static readonly (DHRastarBuildChoice Choice, string Prototype, string Tooltip, int Order)[] BuildOptions =
    [
        (DHRastarBuildChoice.Node, "DHRastarNode", "dh-rastar-build-menu-node", 0),
        (DHRastarBuildChoice.Sporangium, "DHRastarSporangium", "dh-rastar-build-menu-sporangium", 1),
        (DHRastarBuildChoice.Processor, "DHRastarProcessor", "dh-rastar-build-menu-processor", 2),
        (DHRastarBuildChoice.Membrane, "DHRastarMembrane", "dh-rastar-build-menu-membrane", 3),
        (DHRastarBuildChoice.Core, "DHRastarCore", "dh-rastar-build-menu-core", 4),
        (DHRastarBuildChoice.Door, "DHRastarDoor", "dh-rastar-build-menu-door", 5),
        (DHRastarBuildChoice.Trap, "DHRastarTrap", "dh-rastar-build-menu-trap", 6),
        (DHRastarBuildChoice.WallGrowth, "DHRastarWallGrowth", "dh-rastar-build-menu-wall-growth", 7),
    ];
}

[UsedImplicitly]
public sealed class DHRastarPheromoneMenuBoundUserInterface(EntityUid owner, Enum uiKey) : BoundUserInterface(owner, uiKey)
{
    private SimpleRadialMenu? _menu;

    protected override void Open()
    {
        base.Open();
        _menu = this.CreateWindow<SimpleRadialMenu>();
        _menu.Track(Owner);
        _menu.SetButtons(PheromoneOptions.Select(option =>
            (RadialMenuOptionBase) new RadialMenuActionOption<DHRastarPheromoneMode>(Select, option.Mode)
            {
                IconSpecifier = RadialMenuIconSpecifier.With(option.Icon),
                ToolTip = Loc.GetString(option.Tooltip),
                Order = option.Order,
            }));
        _menu.OpenOverMouseScreenPosition();
    }

    private void Select(DHRastarPheromoneMode mode) => SendMessage(new DHRastarPheromoneSelectMessage(mode));

    private static readonly (DHRastarPheromoneMode Mode, EntProtoId Icon, string Tooltip, int Order)[] PheromoneOptions =
    [
        (DHRastarPheromoneMode.None, "DHActionRastarStatus", "dh-rastar-pheromone-option-none", 0),
        (DHRastarPheromoneMode.Frenzy, "DHActionRastarRush", "dh-rastar-pheromone-option-frenzy", 1),
        (DHRastarPheromoneMode.Ward, "DHActionRastarGuardian", "dh-rastar-pheromone-option-ward", 2),
        (DHRastarPheromoneMode.Recovery, "DHActionRastarMend", "dh-rastar-pheromone-option-recovery", 3),
    ];
}
