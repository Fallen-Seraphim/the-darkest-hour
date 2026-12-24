using System.Linq;
using System.Numerics;
using Content.Client._DarkestHour.UI;
using Content.Shared._DarkestHour.Squads;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Client.UserInterface.CustomControls;

namespace Content.Client._DarkestHour.Squads;

/// <summary>Консоль отрядов: состав каждого отряда и бойцы без отряда; кнопки — перевести бойца в отряд.</summary>
public sealed class DHSquadConsoleWindow : DefaultWindow
{
    public event Action<NetEntity, string?>? OnAssign;
    public event Action<NetEntity>? OnSetLeader;

    private static readonly Color Dim = Color.FromHex("#8A8A8A");
    private static readonly Color Dead = Color.FromHex("#a05050");
    private static readonly Color Header = Color.FromHex("#E8B04A");

    private DHSquadConsoleState? _state;
    private readonly LineEdit _search = new() { HorizontalExpand = true };
    private readonly Button _unassigned = new() { ToggleMode = true };
    private readonly Label _count = new() { FontColorOverride = DHNavalPlot.Cyan };
    private readonly BoxContainer _list = new()
    {
        Orientation = BoxContainer.LayoutOrientation.Vertical,
        SeparationOverride = 4,
        Margin = new Thickness(8),
    };

    public DHSquadConsoleWindow()
    {
        DHFonts.RegisterTerminal(this); // DarkestHour: терминальный шрифт
        Title = Loc.GetString("dh-squad-console-title");
        MinSize = new Vector2(640, 480);

        var scroll = new ScrollContainer { HScrollEnabled = false, VerticalExpand = true };
        scroll.AddChild(_list);
        var filters = new BoxContainer { Margin = new Thickness(8), SeparationOverride = 6 };
        _search.PlaceHolder = Loc.GetString("dh-combat-search");
        _unassigned.Text = Loc.GetString("dh-combat-free");
        _search.OnTextChanged += _ => Refresh();
        _unassigned.OnToggled += _ => Refresh();
        filters.AddChild(_search);
        filters.AddChild(_unassigned);
        filters.AddChild(_count);
        var root = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Vertical };
        root.AddChild(filters);
        root.AddChild(scroll);
        Contents.AddChild(root);
    }

    public void UpdateState(DHSquadConsoleState state)
    {
        _state = state;
        Refresh();
    }

    private void Refresh()
    {
        if (_state is not { } state)
            return;

        _list.RemoveAllChildren();
        var query = _search.Text.Trim();
        var shown = 0;
        bool Matches(DHSquadFighterEntry fighter) =>
            fighter.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
            fighter.Job.Contains(query, StringComparison.OrdinalIgnoreCase);

        // Сначала отряды (с составом), потом — бойцы без отряда.
        foreach (var squad in state.Squads)
        {
            if (_unassigned.Pressed)
                break;
            // Командир отряда — первым.
            var members = state.Fighters.Where(f => f.Squad == squad.Id).OrderByDescending(f => f.Leader).ToList();
            var matches = squad.Name.Contains(query, StringComparison.OrdinalIgnoreCase)
                ? members : members.Where(Matches).ToList();
            if (matches.Count == 0 && query.Length > 0)
                continue;
            shown += matches.Count;
            _list.AddChild(new Label
            {
                Text = Loc.GetString("dh-squad-console-squad", ("squad", squad.Name), ("count", members.Count)),
                FontColorOverride = squad.Color,
            });

            foreach (var fighter in matches)
            {
                _list.AddChild(Row(fighter, state.Squads));
            }
        }

        var free = state.Fighters.Where(f => f.Squad == null || state.Squads.All(s => s.Id != f.Squad)).ToList();
        var available = free.Where(Matches).ToList();
        shown += available.Count;
        _count.Text = $"{shown} / {state.Fighters.Count}";
        if (available.Count == 0 && query.Length > 0 && shown > 0)
            return;
        _list.AddChild(new Label
        {
            Text = Loc.GetString("dh-squad-console-unassigned", ("count", free.Count)),
            FontColorOverride = Header,
        });

        foreach (var fighter in available)
        {
            _list.AddChild(Row(fighter, state.Squads));
        }

        if (shown == 0)
            _list.AddChild(new Label { Text = Loc.GetString(state.Fighters.Count == 0 ? "dh-squad-console-empty" : "dh-watch-no-match"), FontColorOverride = Dim });
    }

    private Control Row(DHSquadFighterEntry fighter, List<DHSquadInfo> squads)
    {
        var row = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            SeparationOverride = 4,
            Margin = new Thickness(12, 0, 0, 0),
        };

        var text = string.IsNullOrEmpty(fighter.Job) ? fighter.Name : $"{fighter.Name} — {fighter.Job}";
        if (fighter.Leader)
            text = Loc.GetString("dh-squad-console-leader-mark", ("text", text));

        row.AddChild(new Label
        {
            Text = text,
            HorizontalExpand = true,
            ClipText = true,
            FontColorOverride = fighter.Alive ? null : Dead,
        });

        var entity = fighter.Entity;
        var leader = new Button
        {
            Text = Loc.GetString("dh-squad-console-make-leader"),
            ToolTip = Loc.GetString("dh-squad-console-make-leader-tooltip"),
            Disabled = fighter.Squad == null || fighter.Leader,
            MinWidth = 40,
        };
        leader.OnPressed += _ => OnSetLeader?.Invoke(entity);
        row.AddChild(leader);

        foreach (var squad in squads)
        {
            var button = new Button
            {
                Text = squad.Name,
                Disabled = fighter.Squad == squad.Id,
                ModulateSelfOverride = squad.Color,
                MinWidth = 70,
            };
            var id = squad.Id;
            button.OnPressed += _ => OnAssign?.Invoke(entity, id);
            row.AddChild(button);
        }

        var remove = new Button
        {
            Text = Loc.GetString("dh-squad-console-remove"),
            Disabled = fighter.Squad == null,
            MinWidth = 40,
        };
        remove.OnPressed += _ => OnAssign?.Invoke(entity, null);
        row.AddChild(remove);
        return row;
    }
}
