using Content.Client._DarkestHour.UI;
using Content.Shared._DarkestHour.Supply;
using Robust.Client.UserInterface.Controls;
using Robust.Client.UserInterface.CustomControls;
using Robust.Shared.Prototypes;

namespace Content.Client._DarkestHour.Supply;

/// <summary>Окно компьютера снабжения: запас по разделам, заказ и управление лифтом. Собрано кодом, без XAML.</summary>
public sealed partial class DHSupplyWindow : DefaultWindow
{
    [Dependency] private IPrototypeManager _proto = default!;

    public event Action<string>? OnOrder;
    public event Action? OnToggleElevator;
    public event Action<string>? OnRestock;

    private readonly Label _elevator = new();
    private readonly RichTextLabel _refill = new() { HorizontalExpand = true };
    private readonly LineEdit _search = new() { HorizontalExpand = true };
    private readonly Button _available = new() { ToggleMode = true };
    private DHSupplyBuiState? _state;
    private readonly Button _toggle = new() { HorizontalExpand = true };
    private readonly BoxContainer _restocks = new() { Orientation = BoxContainer.LayoutOrientation.Vertical, SeparationOverride = 2 };
    private readonly BoxContainer _list = new() { Orientation = BoxContainer.LayoutOrientation.Vertical, SeparationOverride = 2 };

    public DHSupplyWindow()
    {
        IoCManager.InjectDependencies(this);
        DHFonts.RegisterTerminal(this);
        Title = Loc.GetString("dh-supply-ui-title");
        MinSize = new System.Numerics.Vector2(540, 550);

        var root = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            SeparationOverride = 6,
            Margin = new Thickness(6),
        };

        root.AddChild(DHNavalPlot.StatusStrip(_elevator));
        root.AddChild(DHNavalPlot.Frame(_refill, true));
        _toggle.OnPressed += _ => OnToggleElevator?.Invoke();
        root.AddChild(_toggle);
        root.AddChild(_restocks);

        _search.PlaceHolder = Loc.GetString("dh-requisition-ui-search");
        _search.OnTextChanged += _ => RefreshCatalog();
        _available.Text = Loc.GetString("dh-supply-available");
        _available.OnToggled += _ => RefreshCatalog();
        root.AddChild(new BoxContainer { SeparationOverride = 6, Children = { _search, _available } });

        var scroll = new ScrollContainer { VerticalExpand = true, HScrollEnabled = false };
        scroll.AddChild(_list);
        root.AddChild(DHNavalPlot.Frame(scroll));

        Contents.AddChild(root);
    }

    public void UpdateState(DHSupplyBuiState state)
    {
        _state = state;
        _elevator.FontColorOverride = state.HasElevator ? DHNavalPlot.Amber : DHNavalPlot.Caution;
        _elevator.Text = state.HasElevator
            ? Loc.GetString("dh-supply-ui-elevator", ("mode", Loc.GetString("dh-supply-mode-" + state.Mode.ToString().ToLowerInvariant())),
                ("pending", state.Pending))
            : Loc.GetString("dh-supply-ui-no-elevator");
        _refill.SetMessage(state.Paid
            ? Loc.GetString("dh-supply-ui-balance", ("account", state.Account), ("balance", state.Balance))
            : Loc.GetString("dh-supply-ui-points", ("points", state.Points)), DHNavalPlot.Cyan);

        // Пополнение разделов за очки командования.
        _restocks.RemoveAllChildren();
        _restocks.Visible = !state.Paid && state.Restocks.Count > 0;
        if (_restocks.Visible)
            _restocks.AddChild(new Label { Text = Loc.GetString("dh-supply-ui-restocks"), FontColorOverride = Color.FromHex("#9fd6a0") });

        var grid = new GridContainer { Columns = 2, HorizontalExpand = true };
        foreach (var restock in state.Restocks)
        {
            var restockCategory = restock.Category;
            var button = new Button
            {
                Text = Loc.GetString("dh-supply-ui-restock", ("category", Loc.GetString(restockCategory)),
                    ("price", restock.Price)),
                HorizontalExpand = true,
                Disabled = restock.Price > state.Points,
            };
            button.OnPressed += _ => OnRestock?.Invoke(restockCategory);
            grid.AddChild(button);
        }

        _restocks.AddChild(grid);

        _toggle.Disabled = !state.HasElevator ||
                           state.Mode is DHSupplyElevatorMode.Raising or DHSupplyElevatorMode.Lowering;
        _toggle.Text = Loc.GetString(state.Mode == DHSupplyElevatorMode.Raised
            ? "dh-supply-ui-lower"
            : "dh-supply-ui-raise");

        RefreshCatalog();
    }

    private void RefreshCatalog()
    {
        if (_state is not { } state)
            return;
        var query = _search.Text.Trim();
        _list.RemoveAllChildren();
        string? category = null;
        foreach (var row in state.Rows)
        {
            var unavailable = state.Paid ? row.Price > state.Balance : row.Count <= 0;
            if (_available.Pressed && unavailable)
                continue;
            var name = _proto.TryIndex<EntityPrototype>(row.Proto, out var proto) ? proto.Name : row.Proto;
            var categoryName = Loc.GetString(row.Category);
            if (query.Length > 0 && !name.Contains(query, StringComparison.CurrentCultureIgnoreCase)
                && !categoryName.Contains(query, StringComparison.CurrentCultureIgnoreCase))
                continue;
            if (row.Category != category)
            {
                category = row.Category;
                _list.AddChild(DHNavalPlot.SectionHeader(categoryName));
            }

            var line = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Horizontal, SeparationOverride = 6 };
            if (proto != null)
                line.AddChild(DHCatalogIcon.Create(proto, 32));
            line.AddChild(new Label { Text = name, ToolTip = name, HorizontalExpand = true, ClipText = true });
            line.AddChild(new Label
            {
                Text = state.Paid
                    ? Loc.GetString("dh-supply-ui-price", ("price", row.Price))
                    : Loc.GetString("dh-supply-ui-count-max", ("count", row.Count), ("max", row.Max)),
                MinWidth = 70,
                FontColorOverride = unavailable ? DHNavalPlot.Caution : DHNavalPlot.Ready,
            });

            var id = row.Id;
            var order = new Button { Text = Loc.GetString("dh-supply-ui-order"), Disabled = unavailable || !state.HasElevator };
            order.OnPressed += _ => OnOrder?.Invoke(id);
            line.AddChild(order);
            _list.AddChild(line);
        }

        if (_list.ChildCount == 0)
            _list.AddChild(DHNavalPlot.Readout(Loc.GetString("dh-requisition-ui-nothing")));
    }
}
