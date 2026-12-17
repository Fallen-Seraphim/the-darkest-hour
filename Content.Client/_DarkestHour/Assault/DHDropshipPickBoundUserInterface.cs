using System.Numerics;
using Content.Shared._DarkestHour.Assault;
using JetBrains.Annotations;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Client.UserInterface.CustomControls;

namespace Content.Client._DarkestHour.Assault;

[UsedImplicitly]
public sealed class DHDropshipPickBoundUserInterface(EntityUid owner, Enum uiKey) : BoundUserInterface(owner, uiKey)
{
    private DHDropshipPickWindow? _window;

    protected override void Open()
    {
        base.Open();
        _window = this.CreateWindow<DHDropshipPickWindow>();
        _window.OnPick += hull => SendMessage(new DHDropshipPickMessage(hull));
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);
        if (state is DHDropshipPickState pick)
            _window?.UpdateState(pick);
    }
}

public sealed class DHDropshipPickWindow : DefaultWindow
{
    public event Action<DHDropshipHull>? OnPick;

    private readonly Label _status = new();
    private readonly Label _selected = new();
    private readonly Button _midway = new() { HorizontalExpand = true };
    private readonly Button _mohawk = new() { HorizontalExpand = true };

    public DHDropshipPickWindow()
    {
        Title = Loc.GetString("dh-dropship-pick-title");
        MinSize = new Vector2(380, 220);
        SetSize = new Vector2(420, 240);

        var root = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            SeparationOverride = 8,
            Margin = new Thickness(12),
        };
        root.AddChild(_selected);
        root.AddChild(_status);
        root.AddChild(new Label
        {
            Text = Loc.GetString("dh-dropship-pick-hint"),
            FontColorOverride = Color.Gray,
        });
        root.AddChild(_midway);
        root.AddChild(_mohawk);
        Contents.AddChild(root);

        _midway.Text = Loc.GetString("dh-dropship-hull-midway");
        _mohawk.Text = Loc.GetString("dh-dropship-hull-mohawk");
        _midway.OnPressed += _ => OnPick?.Invoke(DHDropshipHull.Midway);
        _mohawk.OnPressed += _ => OnPick?.Invoke(DHDropshipHull.Mohawk);
    }

    public void UpdateState(DHDropshipPickState state)
    {
        _selected.Text = Loc.GetString("dh-dropship-pick-selected",
            ("hull", Loc.GetString(state.Selected == DHDropshipHull.Mohawk
                ? "dh-dropship-hull-mohawk"
                : "dh-dropship-hull-midway")));
        _status.Text = state.Status ?? string.Empty;
        _status.FontColorOverride = state.CanSwap ? Color.FromHex("#8fbf7a") : Color.FromHex("#c9a26b");

        _midway.Disabled = !state.CanSwap || state.Selected == DHDropshipHull.Midway;
        _mohawk.Disabled = !state.CanSwap || state.Selected == DHDropshipHull.Mohawk;
    }
}
