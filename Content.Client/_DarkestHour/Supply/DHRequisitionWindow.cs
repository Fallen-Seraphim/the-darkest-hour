using System.Linq;
using System.Numerics;
using Content.Client._DarkestHour.UI;
using Content.Shared._DarkestHour.Supply;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Client.UserInterface.CustomControls;
using Robust.Shared.Prototypes;

namespace Content.Client._DarkestHour.Supply;

/// <summary>
/// Терминал заявок (решение автора 2026-12-04): слева каталог стороны — готовые ящики со склада и предметы поштучно
/// за очки командования, по разделам и с поиском; справа корзина: количество, стоимость, вес и сколько ящиков займёт
/// поштучное, кому доставить и зачем. «Печать» — бланк, который офицер с доступом вкладывает в компьютер склада.
/// </summary>
public sealed partial class DHRequisitionWindow : DefaultWindow
{
    [Dependency] private IPrototypeManager _proto = default!;

    private static readonly Color Dim = Color.FromHex("#9a9a9a");
    private static readonly Color Ok = Color.FromHex("#7fd890");
    private static readonly Color Warn = Color.FromHex("#e8c35a");
    private static readonly Color Bad = Color.FromHex("#e06060");

    public event Action<List<DHRequisitionLine>, string, string>? OnPrint;

    private readonly Label _points = DHNavalPlot.AmberLabel();
    private readonly DHReadoutBar _budget = new();
    private readonly LineEdit _search = new() { HorizontalExpand = true };
    private readonly OptionButton _category = new() { MinWidth = 220 };
    private readonly Button _modeCrates = new() { ToggleMode = true };
    private readonly Button _modeItems = new() { ToggleMode = true };
    private readonly BoxContainer _catalog = new() { Orientation = BoxContainer.LayoutOrientation.Vertical, SeparationOverride = 2 };
    private readonly BoxContainer _cart = new() { Orientation = BoxContainer.LayoutOrientation.Vertical, SeparationOverride = 2 };
    private readonly Label _summary = new();
    private readonly LineEdit _deliverTo = new() { HorizontalExpand = true };
    private readonly LineEdit _reason = new() { HorizontalExpand = true };
    private readonly Button _print = new() { MinHeight = 34 };
    private readonly Label _requester = new() { FontColorOverride = Dim };

    private DHRequisitionTerminalState? _state;
    private readonly Dictionary<string, int> _lines = new();
    private readonly List<string> _categories = new();
    private bool _items = true;

    public DHRequisitionWindow()
    {
        IoCManager.InjectDependencies(this);
        DHFonts.RegisterTerminal(this);
        Title = Loc.GetString("dh-requisition-ui-title");
        MinSize = new Vector2(980, 620);

        var root = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Horizontal, SeparationOverride = 8, Margin = new Thickness(6) };

        // Каталог
        var left = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Vertical, SeparationOverride = 4, HorizontalExpand = true };
        var modes = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Horizontal, SeparationOverride = 4 };
        _modeItems.Text = Loc.GetString("dh-requisition-ui-mode-items");
        _modeCrates.Text = Loc.GetString("dh-requisition-ui-mode-crates");
        _modeItems.Pressed = true;
        _modeItems.OnPressed += _ => SetMode(true);
        _modeCrates.OnPressed += _ => SetMode(false);
        modes.AddChild(_modeItems);
        modes.AddChild(_modeCrates);
        modes.AddChild(new Control { HorizontalExpand = true });
        modes.AddChild(_points);
        left.AddChild(DHNavalPlot.Frame(modes, true));

        var filters = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Horizontal, SeparationOverride = 4 };
        _search.PlaceHolder = Loc.GetString("dh-requisition-ui-search");
        _search.OnTextChanged += _ => FillCatalog();
        _category.OnItemSelected += args =>
        {
            _category.SelectId(args.Id);
            FillCatalog();
        };
        filters.AddChild(_search);
        filters.AddChild(_category);
        left.AddChild(filters);

        var catalogScroll = new ScrollContainer { HScrollEnabled = false, VerticalExpand = true };
        catalogScroll.AddChild(_catalog);
        left.AddChild(DHNavalPlot.Frame(catalogScroll));
        root.AddChild(left);

        // Корзина
        var right = new PanelContainer
        {
            MinWidth = 360,
            MaxWidth = 360,
            PanelOverride = DHNavalPlot.PanelStyle(),
        };
        var cartBox = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Vertical, SeparationOverride = 6, Margin = new Thickness(8) };
        cartBox.AddChild(new Label { Text = Loc.GetString("dh-requisition-ui-cart"), StyleClasses = { "LabelBig" } });
        cartBox.AddChild(_requester);
        var cartScroll = new ScrollContainer { HScrollEnabled = false, VerticalExpand = true };
        cartScroll.AddChild(_cart);
        cartBox.AddChild(cartScroll);
        cartBox.AddChild(_summary);
        cartBox.AddChild(_budget);
        cartBox.AddChild(new Label { Text = Loc.GetString("dh-requisition-ui-deliver"), FontColorOverride = Dim });
        _deliverTo.PlaceHolder = Loc.GetString("dh-requisition-ui-deliver-hint");
        cartBox.AddChild(_deliverTo);
        cartBox.AddChild(new Label { Text = Loc.GetString("dh-requisition-ui-reason"), FontColorOverride = Dim });
        _reason.PlaceHolder = Loc.GetString("dh-requisition-ui-reason-hint");
        cartBox.AddChild(_reason);
        _print.Text = Loc.GetString("dh-requisition-ui-print");
        _print.OnPressed += _ => Print();
        cartBox.AddChild(_print);
        var hint = new RichTextLabel { HorizontalExpand = true };
        hint.SetMessage(Loc.GetString("dh-requisition-ui-print-hint"), Dim);
        cartBox.AddChild(hint);
        right.AddChild(cartBox);
        root.AddChild(right);

        Contents.AddChild(root);
    }

    private void SetMode(bool items)
    {
        _items = items;
        _modeItems.Pressed = items;
        _modeCrates.Pressed = !items;
        FillCategories();
        FillCatalog();
    }

    public void UpdateState(DHRequisitionTerminalState state)
    {
        _state = state;
        _points.Text = Loc.GetString("dh-requisition-ui-points", ("points", state.Points));
        _requester.Text = state.Requester.Length > 0
            ? Loc.GetString("dh-requisition-ui-requester", ("name", state.Requester))
            : string.Empty;

        // Строки корзины, которых больше нет в каталоге, убираются.
        foreach (var id in _lines.Keys.ToList())
        {
            if (!state.Rows.Exists(r => r.Id == id))
                _lines.Remove(id);
        }

        FillCategories();
        FillCatalog();
        FillCart();
    }

    private string GetRowName(DHRequisitionRow row)
    {
        return _proto.TryIndex<EntityPrototype>(row.Proto, out var proto) ? proto.Name : row.Proto;
    }

    private string Description(DHRequisitionRow row)
    {
        return _proto.TryIndex<EntityPrototype>(row.Proto, out var proto) ? proto.Description : string.Empty;
    }

    private void FillCategories()
    {
        if (_state is not { } state)
            return;

        var selected = _category.SelectedId >= 0 && _category.SelectedId < _categories.Count
            ? _categories[_category.SelectedId]
            : null;

        _categories.Clear();
        _categories.Add(string.Empty);
        _categories.AddRange(state.Rows.Where(r => r.Item == _items).Select(r => r.Category).Distinct());

        _category.Clear();
        for (var i = 0; i < _categories.Count; i++)
        {
            _category.AddItem(i == 0 ? Loc.GetString("dh-requisition-ui-all") : Loc.GetString(_categories[i]), i);
        }

        var index = selected == null ? 0 : Math.Max(0, _categories.IndexOf(selected));
        _category.SelectId(index);
    }

    private void FillCatalog()
    {
        _catalog.RemoveAllChildren();
        if (_state is not { } state)
            return;

        var category = _category.SelectedId > 0 && _category.SelectedId < _categories.Count ? _categories[_category.SelectedId] : null;
        var search = _search.Text.Trim();

        foreach (var row in state.Rows)
        {
            if (row.Item != _items || category != null && row.Category != category)
                continue;

            var name = GetRowName(row);
            if (search.Length > 0 && !name.Contains(search, StringComparison.CurrentCultureIgnoreCase))
                continue;

            var line = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Horizontal, SeparationOverride = 6 };
            if (_proto.TryIndex<EntityPrototype>(row.Proto, out var icon))
                line.AddChild(DHCatalogIcon.Create(icon, 40));
            var info = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Vertical, HorizontalExpand = true };
            info.AddChild(new Label { Text = name, ClipText = true });

            string detail;
            Color color;
            if (row.LockedBy is { } node)
            {
                detail = Loc.GetString("dh-requisition-ui-locked", ("node", Loc.GetString(node)));
                color = Bad;
            }
            else if (row.Item)
            {
                detail = Loc.GetString("dh-requisition-ui-item-detail", ("cost", row.Cost), ("weight", row.Weight));
                color = Warn;
            }
            else
            {
                detail = Loc.GetString("dh-requisition-ui-crate-detail", ("stock", row.Stock));
                color = row.Stock > 0 ? Ok : Bad;
            }

            info.AddChild(new Label { Text = detail, FontColorOverride = color });
            info.ToolTip = Description(row);
            line.AddChild(info);

            var id = row.Id;
            var selected = _lines.GetValueOrDefault(id);
            if (selected > 0)
                line.AddChild(DHNavalPlot.AmberLabel($"×{selected}"));
            var remaining = (row.Item ? row.MaxPerOrder : row.Stock) - selected;
            var add = new Button
            {
                Text = "+1",
                MinWidth = 44,
                Disabled = row.LockedBy != null || remaining <= 0,
            };
            add.OnPressed += _ => Change(id, 1);
            line.AddChild(add);

            if (row.Item)
            {
                var five = new Button { Text = "+5", MinWidth = 44, Disabled = row.LockedBy != null || remaining < 5 };
                five.OnPressed += _ => Change(id, 5);
                line.AddChild(five);
            }

            _catalog.AddChild(line);
        }

        if (_catalog.ChildCount == 0)
            _catalog.AddChild(new Label { Text = Loc.GetString("dh-requisition-ui-nothing"), FontColorOverride = Dim });
    }

    private void Change(string id, int delta)
    {
        if (_state?.Rows.Find(r => r.Id == id) is not { } row)
            return;

        var max = row.Item ? row.MaxPerOrder : row.Stock;
        var count = Math.Clamp(_lines.GetValueOrDefault(id) + delta, 0, Math.Max(0, max));
        if (count == 0)
            _lines.Remove(id);
        else
            _lines[id] = count;

        FillCatalog();
        FillCart();
    }

    private void FillCart()
    {
        _cart.RemoveAllChildren();
        if (_state is not { } state)
            return;

        var cost = 0;
        var weights = new List<int>();
        var crates = 0;
        foreach (var (id, count) in _lines)
        {
            if (state.Rows.Find(r => r.Id == id) is not { } row)
                continue;

            var line = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Horizontal, SeparationOverride = 4 };
            line.AddChild(new Label { Text = GetRowName(row), HorizontalExpand = true, ClipText = true });
            line.AddChild(new Label { Text = $"×{count}", FontColorOverride = Warn });
            var minus = new Button { Text = "−", MinWidth = 28 };
            minus.OnPressed += _ => Change(id, -1);
            var plus = new Button
            {
                Text = "+", MinWidth = 28,
                Disabled = row.LockedBy != null || count >= (row.Item ? row.MaxPerOrder : row.Stock),
            };
            plus.OnPressed += _ => Change(id, 1);
            line.AddChild(minus);
            line.AddChild(plus);
            _cart.AddChild(line);

            if (row.Item)
            {
                cost += row.Cost * count;
                for (var i = 0; i < count; i++)
                {
                    weights.Add(Math.Max(1, row.Weight));
                }
            }
            else
            {
                crates += count;
            }
        }

        if (_lines.Count == 0)
            _cart.AddChild(new Label { Text = Loc.GetString("dh-requisition-ui-cart-empty"), FontColorOverride = Dim });

        // Та же раскладка, что на складе: тяжёлое первым, в первый ящик, где хватает места.
        var packed = new List<int>();
        foreach (var weight in weights.OrderByDescending(w => w))
        {
            var index = packed.FindIndex(free => free >= weight);
            if (index < 0)
            {
                packed.Add(state.CrateCapacity);
                index = packed.Count - 1;
            }

            packed[index] -= weight;
        }

        _summary.Text = Loc.GetString("dh-requisition-ui-summary", ("cost", cost), ("weight", weights.Sum()),
            ("crates", crates + packed.Count));
        _summary.FontColorOverride = cost > state.Points ? Bad : Color.White;
        _budget.Fraction = state.Points > 0 ? (float) cost / state.Points : cost > 0 ? 1f : 0f;
        _budget.Fill = cost > state.Points ? DHNavalPlot.Caution : DHNavalPlot.Cyan;
        _print.Disabled = _lines.Count == 0;
    }

    private void Print()
    {
        if (_lines.Count == 0)
            return;

        OnPrint?.Invoke(_lines.Select(p => new DHRequisitionLine(p.Key, p.Value)).ToList(), _reason.Text, _deliverTo.Text);
        _lines.Clear();
        _reason.Text = string.Empty;
        FillCatalog();
        FillCart();
    }
}
