using System.Numerics;
using Content.Shared._DarkestHour.Overwatch;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._DarkestHour.TacticalMap;

public sealed partial class DHTacticalMapWindow
{
    public event Action<DHTacticalInkRequest>? OnInk;
    private readonly BoxContainer _tools = new() { Visible = false, SeparationOverride = 4 };
    private readonly BoxContainer _actions = new() { Visible = false, SeparationOverride = 4 };
    private readonly Label _counter = new() { HorizontalExpand = true };
    private readonly Button _publishInk = new() { Text = Loc.GetString("dh-ink-publish") };
    private readonly Button _clearInk = new() { Text = Loc.GetString("dh-ink-clear") };
    private readonly Button _undoInk = new() { Text = Loc.GetString("dh-ink-undo") };
    private readonly Button _pan = new() { Text = Loc.GetString("dh-ink-pan") };
    private readonly LineEdit _caption = new() { HorizontalExpand = true, PlaceHolder = Loc.GetString("dh-ink-caption") };
    private readonly Dictionary<NetEntity, (List<DHTacticalMark> Draft, int[] Undo)> _drafts = new();
    private NetEntity? _board;
    private int _revision;
    private int _pending;
    private bool _confirm;

    private void BuildInkTools(BoxContainer parent)
    {
        var group = new ButtonGroup();
        foreach (var tool in Enum.GetValues<InkTool>())
        {
            var button = tool == InkTool.Pan ? _pan : new Button
            {
                Text = Loc.GetString(tool switch
                {
                    InkTool.Pen => "dh-ink-pen",
                    InkTool.Line => "dh-ink-line",
                    _ => "dh-ink-text",
                }),
            };
            button.ToggleMode = true;
            button.Group = group;
            button.Pressed = tool == InkTool.Pan;
            button.OnPressed += _ =>
            {
                _map.CancelStroke();
                _map.Tool = tool;
                _caption.Visible = tool == InkTool.Text;
                if (_caption.Visible) _caption.GrabKeyboardFocus();
                UpdateInkTools();
            };
            _tools.AddChild(button);
        }
        var palette = new ButtonGroup();
        for (byte i = 0; i < DHTacticalMapControl.InkColors.Length; i++)
        {
            var index = i;
            var color = DHTacticalMapControl.InkColors[i];
            var swatch = new Button
            {
                MinSize = new Vector2(22,22), MaxSize = new Vector2(22,22),
                ModulateSelfOverride = color, ToggleMode = true, Group = palette, Pressed = i == 0,
                ToolTip = color.ToHex(),
            };
            swatch.OnPressed += _ => _map.InkColor = index;
            _tools.AddChild(swatch);
        }
        _caption.OnTextChanged += _ => _map.Caption = _caption.Text;
        _caption.Visible = false;
        _actions.AddChild(_counter);
        _actions.AddChild(_undoInk);
        _actions.AddChild(_publishInk);
        _actions.AddChild(_clearInk);
        _map.InkChanged = UpdateInkTools;
        _undoInk.OnPressed += _ =>
        {
            _map.CancelStroke();
            if (_map.Undo.TryPop(out var start))
                _map.Draft.RemoveRange(start, _map.Draft.Count - start);
            UpdateInkTools();
        };
        _publishInk.OnPressed += _ => SendInk(DHTacticalInkAction.Append);
        _clearInk.OnPressed += _ =>
        {
            if (_confirm) SendInk(DHTacticalInkAction.Clear);
            else
            {
                _confirm = true;
                _clearInk.Text = Loc.GetString("dh-ink-confirm");
            }
        };
        parent.AddChild(_tools);
        parent.AddChild(_caption);
        parent.AddChild(_actions);
    }

    private void UpdateInkTools()
    {
        _confirm = false;
        _clearInk.Text = Loc.GetString("dh-ink-clear");
        _counter.Text = Loc.GetString("dh-ink-count", ("draft", _map.Draft.Count), ("total", _map.Published.Count));
        _undoInk.Disabled = _pending != 0 || _map.Undo.Count == 0;
        _publishInk.Disabled = _pending != 0 || _map.Draft.Count == 0 || _map.Draft.Count + _map.Published.Count > 512;
        _clearInk.Disabled = _pending != 0 || _map.Published.Count == 0;
    }

    private void SendInk(DHTacticalInkAction action)
    {
        if (_board is not { } map) return;
        _map.CancelStroke();
        _pending = action == DHTacticalInkAction.Append ? _map.Draft.Count : -1;
        UpdateInkTools();
        OnInk?.Invoke(new(map, action, _pending > 0 ? new(_map.Draft) : new(), _revision));
    }

    private void SelectBoard()
    {
        var selected = SelectedMap;
        if (selected == _board) return;
        if (_board is { } old)
            _drafts[old] = (_map.Draft, _map.Undo.ToArray());
        _map.CancelStroke();
        _map.Tool = InkTool.Pan;
        _pan.Pressed = true;
        _tools.Visible = _actions.Visible = _caption.Visible = false;
        _map.Published = new();
        _map.Draft = new();
        _map.Undo.Clear();
        _pending = 0;
        _board = selected;
        if (selected is not { } map) return;
        if (_drafts.Remove(map,out var saved))
        {
            _map.Draft = saved.Draft;
            for (var i = saved.Undo.Length - 1; i >= 0; i--) _map.Undo.Push(saved.Undo[i]);
        }
        OnInk?.Invoke(new(map, DHTacticalInkAction.Read, new(), 0));
    }

    public void ApplyInk(DHTacticalInkReply reply)
    {
        if (reply.Map != _board) return;
        _revision = reply.Revision;
        _map.Published = reply.Marks;
        _tools.Visible = _actions.Visible = reply.CanEdit;
        if (!reply.CanEdit)
        {
            _map.CancelStroke();
            _map.Tool = InkTool.Pan;
            _caption.Visible = false;
        }
        if (reply.Accepted && _pending > 0)
        {
            _map.CancelStroke();
            _map.Draft.RemoveRange(0, _pending);
            var undo = _map.Undo.ToArray();
            _map.Undo.Clear();
            for (var i = undo.Length - 1; i >= 0; i--)
                if (undo[i] >= _pending) _map.Undo.Push(undo[i] - _pending);
        }
        _pending = 0;
        UpdateInkTools();
    }
}
