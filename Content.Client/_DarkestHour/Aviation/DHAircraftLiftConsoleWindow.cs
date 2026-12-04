using System.Numerics;
using Content.Client._DarkestHour.UI;
using Content.Shared._DarkestHour.Aviation;
using Robust.Client.UserInterface.Controls;
using Robust.Client.UserInterface.CustomControls;

namespace Content.Client._DarkestHour.Aviation;

/// <summary>
/// Компьютер лифта: машины ангара (штурмовик, истребитель, тяжёлый истребитель) — состояние, прочность, подвески; «Поднять»
/// выбранную, «Опустить» стоящую на лифте. Пока одна машина на палубе или в воздухе, другую не поднять.
/// </summary>
public sealed class DHAircraftLiftConsoleWindow : DefaultWindow
{
    public event Action<NetEntity>? OnRaise;
    public event Action? OnLower;

    private readonly Label _status = new();
    private readonly BoxContainer _fleet = new() { Orientation = BoxContainer.LayoutOrientation.Vertical, SeparationOverride = 6 };
    private readonly Button _lower = new() { HorizontalExpand = true };

    public DHAircraftLiftConsoleWindow()
    {
        DHFonts.RegisterTerminal(this);
        MinSize = new Vector2(460, 300);
        SetSize = new Vector2(520, 380);

        var root = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Vertical, SeparationOverride = 6, Margin = new Thickness(8) };
        root.AddChild(_status);
        root.AddChild(new Label { Text = Loc.GetString("dh-aircraft-lift-ui-hangar"), FontColorOverride = Color.FromHex("#c9a26b") });
        root.AddChild(_fleet);
        root.AddChild(_lower);
        Contents.AddChild(root);

        _lower.Text = Loc.GetString("dh-aircraft-lift-ui-lower");
        _lower.OnPressed += _ => OnLower?.Invoke();
    }

    public void UpdateState(DHAircraftLiftConsoleState state)
    {
        _status.Text = !state.Powered
            ? Loc.GetString("dh-aircraft-lift-console-unpowered")
            : !state.HasLift
                ? Loc.GetString("dh-aircraft-lift-console-no-lift")
                : Loc.GetString("dh-aircraft-lift-examine-" + state.Mode.ToString().ToLowerInvariant());

        var ready = state.Powered && state.HasLift && state.Mode == DHAircraftLiftMode.Lowered;
        _lower.Disabled = !state.Powered || !state.HasLift || state.Mode != DHAircraftLiftMode.Raised;

        _fleet.RemoveAllChildren();
        if (state.Fleet.Count == 0)
            _fleet.AddChild(new Label { Text = Loc.GetString("dh-aircraft-lift-ui-empty"), FontColorOverride = Color.Gray });

        foreach (var entry in state.Fleet)
        {
            var row = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Horizontal, SeparationOverride = 8 };
            var info = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Vertical, HorizontalExpand = true };
            info.AddChild(new Label { Text = entry.Name });
            info.AddChild(new Label
            {
                Text = Loc.GetString("dh-aircraft-lift-ui-entry",
                    ("state", Loc.GetString("dh-aircraft-state-" + entry.State.ToString().ToLowerInvariant())),
                    ("integrity", (int) entry.Integrity), ("max", (int) entry.MaxIntegrity),
                    ("hardpoints", entry.Hardpoints),
                    ("role", Loc.GetString(entry.CanPass ? "dh-aircraft-lift-ui-role-pass" : "dh-aircraft-lift-ui-role-high"))),
                FontColorOverride = Color.Gray,
            });
            if (entry.LockedBy is { } lockedBy)
            {
                info.AddChild(new Label
                {
                    Text = Loc.GetString("dh-equipment-locked", ("node", Loc.GetString(lockedBy))),
                    FontColorOverride = Color.FromHex("#E8B04A"),
                });
            }

            row.AddChild(info);

            var aircraft = entry.Aircraft;
            var blocked = state.Out is { } outside && outside != aircraft;
            var raise = new Button
            {
                Text = Loc.GetString("dh-aircraft-lift-ui-raise"),
                Disabled = !ready || blocked || entry.State != DHAircraftState.Stowed || entry.LockedBy != null,
                MinWidth = 110,
            };
            raise.OnPressed += _ => OnRaise?.Invoke(aircraft);
            row.AddChild(raise);
            _fleet.AddChild(row);
        }
    }
}
