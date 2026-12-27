using System.Linq;
using System.Numerics;
using Content.Client._DarkestHour.TacticalMap;
using Content.Client._DarkestHour.UI;
using Content.Shared._DarkestHour.Recon;
using Robust.Client.Graphics;
using Robust.Client.UserInterface.Controls;
using Robust.Client.UserInterface.CustomControls;
using Robust.Shared.Utility;

namespace Content.Client._DarkestHour.Recon;

/// <summary>
/// EW officer console in Naval Plot chrome: status strip, side rail (power / modes / log),
/// Void Black tactical plot, footer target readout. Right-click plot sets the action point.
/// </summary>
public sealed partial class DHEWConsoleWindow : DefaultWindow
{
    // Overlay ranges: amber scan / cyan sector / caution jam (no purple neon).
    private static readonly Color PointColor = DHNavalPlot.Amber;
    private static readonly Color SectorColor = DHNavalPlot.Cyan;
    private static readonly Color JamColor = DHNavalPlot.Caution;

    public event Action<DHEWAbility, Vector2>? OnAction;
    public event Action? OnStopPoint;
    public event Action<bool>? OnPassive;
    public event Action? OnJamTier;
    public event Action<NetEntity?>? OnLevelSelected;

    private readonly PanelContainer _statusStrip = new() { HorizontalExpand = true };
    private readonly Label _status = new() { HorizontalExpand = true };
    private readonly ProgressBar _power = new() { MinValue = 0, MaxValue = 100, MinHeight = 14, HorizontalExpand = true };
    private readonly Label _powerText = new();
    private readonly Label _target = new() { HorizontalExpand = true };
    private readonly Label _footerHint = new();
    private readonly Button _air = new() { Text = "Атмосфера", ToggleMode = true, HorizontalExpand = true };
    private readonly Button _wide = new() { HorizontalExpand = true };
    private readonly Button _sector = new() { HorizontalExpand = true };
    private readonly Button _point = new() { HorizontalExpand = true };
    private readonly Button _stopPoint = new() { HorizontalExpand = true };
    private readonly Label _breach = new() { FontColorOverride = DHNavalPlot.Caution };
    private readonly Button _passive = new() { HorizontalExpand = true, ToggleMode = true };
    private readonly Button _designate = new() { HorizontalExpand = true };
    private readonly Button _jamTier = new() { HorizontalExpand = true };
    private readonly Button _jam = new() { HorizontalExpand = true };
    private readonly Button _decoy = new() { HorizontalExpand = true };
    private readonly BoxContainer _log = new() { Orientation = BoxContainer.LayoutOrientation.Vertical, SeparationOverride = 2 };
    private readonly BoxContainer _levels = new()
    {
        Orientation = BoxContainer.LayoutOrientation.Horizontal,
        SeparationOverride = 4,
        Visible = false,
    };

    private readonly DHTacticalMapControl _map = new()
    {
        HorizontalExpand = true,
        VerticalExpand = true,
        MinWidth = 480,
        MinHeight = 420,
    };

    private readonly Label _activeHeader = DHNavalPlot.SectionHeader(string.Empty);
    private readonly Label _supportHeader = DHNavalPlot.SectionHeader(string.Empty);

    private DHEWConsoleState? _state;
    private Vector2? _selected;
    private string _levelsKey = string.Empty;

    public DHEWConsoleWindow()
    {
        DHFonts.RegisterTerminal(this);
        MinSize = new Vector2(900, 620);
        SetSize = new Vector2(1080, 720);

        _activeHeader.Text = Loc.GetString("dh-ew-ui-active");
        _supportHeader.Text = Loc.GetString("dh-ew-ui-support");
        _footerHint.Text = Loc.GetString("dh-ew-ui-hint");
        _footerHint.FontColorOverride = DHNavalPlot.Dim;
        _stopPoint.Text = Loc.GetString("dh-ew-ui-point-stop");
        _status.FontColorOverride = DHNavalPlot.Amber;
        _powerText.FontColorOverride = DHNavalPlot.Cyan;
        _target.FontColorOverride = DHNavalPlot.Amber;

        _statusStrip.PanelOverride = DHNavalPlot.StatusStripBox(DHNavalPlot.Hairline);
        _statusStrip.AddChild(_status);

        var railInner = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            SeparationOverride = 4,
            HorizontalExpand = true,
        };

        railInner.AddChild(DHNavalPlot.SectionHeader(Loc.GetString("dh-ew-ui-power")));
        railInner.AddChild(_power);
        railInner.AddChild(_powerText);

        railInner.AddChild(_activeHeader);
        railInner.AddChild(_air);
        _air.OnToggled += _ =>
        {
            _selected = null;
            _map.Target = null;
            _map.SelectedLevel = 0;
            if (_state != null)
                UpdateState(_state);
        };
        railInner.AddChild(_wide);
        railInner.AddChild(_sector);
        var point = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Horizontal, SeparationOverride = 4 };
        point.AddChild(_point);
        point.AddChild(_stopPoint);
        railInner.AddChild(point);
        railInner.AddChild(_breach);
        railInner.AddChild(_passive);

        railInner.AddChild(_supportHeader);
        railInner.AddChild(_designate);
        railInner.AddChild(_jamTier);
        railInner.AddChild(_jam);
        railInner.AddChild(_decoy);

        railInner.AddChild(DHNavalPlot.SectionHeader(Loc.GetString("dh-ew-ui-log")));
        railInner.AddChild(_log);

        var railScroll = new ScrollContainer
        {
            HScrollEnabled = false,
            VerticalExpand = true,
            HorizontalExpand = true,
        };
        railScroll.AddChild(railInner);

        var rail = new PanelContainer
        {
            MinWidth = 240,
            MaxWidth = 280,
            HorizontalExpand = false,
            VerticalExpand = true,
            PanelOverride = DHNavalPlot.Well(),
        };
        rail.AddChild(railScroll);

        var plotInner = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            SeparationOverride = 4,
            HorizontalExpand = true,
            VerticalExpand = true,
        };
        plotInner.AddChild(_levels);
        plotInner.AddChild(_map);

        var plot = new PanelContainer
        {
            HorizontalExpand = true,
            VerticalExpand = true,
            PanelOverride = DHNavalPlot.Well(voidBackdrop: true),
        };
        plot.AddChild(plotInner);

        var body = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            SeparationOverride = 8,
            VerticalExpand = true,
            HorizontalExpand = true,
        };
        body.AddChild(rail);
        body.AddChild(plot);

        var footer = new PanelContainer
        {
            HorizontalExpand = true,
            PanelOverride = DHNavalPlot.Well(),
        };
        var footerRow = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            SeparationOverride = 12,
            HorizontalExpand = true,
        };
        var targetHeader = DHNavalPlot.SectionHeader(Loc.GetString("dh-ew-ui-target"));
        targetHeader.Margin = new Thickness(0);
        footerRow.AddChild(targetHeader);
        footerRow.AddChild(_target);
        footerRow.AddChild(_footerHint);
        footer.AddChild(footerRow);

        var root = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            SeparationOverride = 6,
            Margin = new Thickness(8),
            HorizontalExpand = true,
            VerticalExpand = true,
        };
        root.AddChild(_statusStrip);
        root.AddChild(body);
        root.AddChild(footer);
        Contents.AddChild(root);

        _map.OnWorldClick += world =>
        {
            if (_air.Pressed) return;
            _selected = world;
            _map.Target = world;
            Refresh();
        };
        _map.Overlay = DrawOverlay;

        _wide.OnPressed += _ => OnAction?.Invoke(DHEWAbility.Wide, Vector2.Zero);
        _sector.OnPressed += _ => Act(DHEWAbility.Sector);
        _point.OnPressed += _ => Act(DHEWAbility.Point);
        _stopPoint.OnPressed += _ => OnStopPoint?.Invoke();
        _passive.OnToggled += args => OnPassive?.Invoke(args.Pressed);
        _designate.OnPressed += _ => Act(DHEWAbility.Designate);
        _jamTier.OnPressed += _ => OnJamTier?.Invoke();
        _jam.OnPressed += _ => Act(DHEWAbility.Jam);
        _decoy.OnPressed += _ => Act(DHEWAbility.Decoy);
    }

    private void Act(DHEWAbility action)
    {
        if (_selected is { } point)
            OnAction?.Invoke(action, point);
    }

    private static string JamTierLoc(DHJamTier tier) => tier switch
    {
        DHJamTier.RadioOnly => "dh-ew-tier-radio",
        DHJamTier.RadarNoise => "dh-ew-tier-noise",
        _ => "dh-ew-tier-hard",
    };

    public void UpdateState(DHEWConsoleState state)
    {
        _state = state;
        _air.Disabled = state.AirMap == null;
        _map.Visible = state.Working && state.Map != null && (!_air.Pressed || state.AirMap != null);
        if (_air.Pressed && state.AirMap != null)
        {
            _map.SetState(state.AirMap);
            _levels.Visible = false;
            _levelsKey = "#air";
            _air.Text = $"Атмосфера  •  {state.AirMap.Markers.Count}";
        }
        else if (state.Map != null)
        {
            _air.Text = "Атмосфера";
            _map.SetState(state.Map);
            RebuildLevels(state);
        }

        Refresh();
    }

    private void Refresh()
    {
        if (_state is not { } state)
            return;

        bool Has(DHEWAbility ability) => (state.Abilities & ability) != 0;
        var hasPoint = _selected != null;
        var busy = state.Point != null || state.Passive;

        _status.Text = state.Status;
        _status.FontColorOverride = DHNavalPlot.StatusColor(state.Working, busy);
        _statusStrip.PanelOverride = DHNavalPlot.StatusStripBox(
            state.Working ? (busy ? DHNavalPlot.Amber : DHNavalPlot.Ready) : DHNavalPlot.Caution);

        _power.MaxValue = state.MaxPower;
        _power.Value = state.Power;
        _powerText.Text = Loc.GetString("dh-ew-ui-power-value", ("power", (int) state.Power),
            ("max", (int) state.MaxPower), ("regen", state.Regen.ToString("0.#")));
        _target.Text = _selected is { } selected
            ? Loc.GetString("dh-ew-ui-target-point", ("x", (int) MathF.Round(selected.X)), ("y", (int) MathF.Round(selected.Y)))
            : Loc.GetString("dh-ew-ui-target-none");
        _target.FontColorOverride = hasPoint ? DHNavalPlot.Amber : DHNavalPlot.Dim;

        _activeHeader.Visible = Has(DHEWAbility.Wide) || Has(DHEWAbility.Sector) || Has(DHEWAbility.Point) ||
                                Has(DHEWAbility.Passive);
        _supportHeader.Visible = Has(DHEWAbility.Designate) || Has(DHEWAbility.Jam) || Has(DHEWAbility.Decoy);

        Setup(_wide, DHEWAbility.Wide, "dh-ew-ui-wide", state.WideCost, true);
        Setup(_sector, DHEWAbility.Sector, "dh-ew-ui-sector", state.SectorCost, hasPoint);
        Setup(_point, DHEWAbility.Point, state.Point != null ? "dh-ew-ui-point-move" : "dh-ew-ui-point",
            state.Point != null ? 0f : state.PointStartCost, hasPoint);
        _stopPoint.Visible = Has(DHEWAbility.Point);
        _stopPoint.Disabled = state.Point == null;
        _breach.Visible = state.Breach != null;
        _breach.Text = state.Breach ?? string.Empty;

        _passive.Visible = Has(DHEWAbility.Passive);
        _passive.Disabled = !state.Working;
        _passive.Pressed = state.Passive;
        _passive.Text = Loc.GetString(state.Passive ? "dh-ew-ui-passive-on" : "dh-ew-ui-passive-off");

        Setup(_designate, DHEWAbility.Designate, "dh-ew-ui-designate", state.DesignateCost, hasPoint);
        var hasJam = Has(DHEWAbility.Jam);
        _jamTier.Visible = hasJam;
        _jamTier.Disabled = !state.Working;
        _jamTier.Text = Loc.GetString("dh-ew-ui-jam-tier",
            ("tier", Loc.GetString(JamTierLoc(state.SelectedJamTier))));
        Setup(_jam, DHEWAbility.Jam, "dh-ew-ui-jam", state.JamCost, hasPoint);
        Setup(_decoy, DHEWAbility.Decoy, "dh-ew-ui-decoy", state.DecoyCost, hasPoint);

        _log.RemoveAllChildren();
        if (state.Log.Count == 0)
        {
            _log.AddChild(new Label
            {
                Text = Loc.GetString("dh-ew-ui-log-empty"),
                FontColorOverride = DHNavalPlot.Dim,
            });
        }

        foreach (var line in state.Log)
        {
            var label = new RichTextLabel { HorizontalExpand = true };
            var msg = new FormattedMessage();
            msg.AddText(line);
            label.SetMessage(msg);
            _log.AddChild(label);
        }

        void Setup(Button button, DHEWAbility ability, string loc, float cost, bool ready)
        {
            button.Visible = Has(ability);
            button.Text = cost > 0f ? Loc.GetString(loc, ("cost", (int) cost)) : Loc.GetString(loc, ("cost", 0));
            button.Disabled = !state.Working || !ready || state.Power < cost;
        }
    }

    private void RebuildLevels(DHEWConsoleState state)
    {
        var levels = state.Map!.Levels;
        var key = string.Join(",", levels.Select(l => l.Level));
        if (key == _levelsKey)
            return;

        _levelsKey = key;
        _levels.RemoveAllChildren();
        _levels.Visible = levels.Count > 1;
        if (!_levels.Visible)
        {
            _map.SelectedLevel = 0;
            return;
        }

        if (levels.All(l => l.Level != _map.SelectedLevel))
            _map.SelectedLevel = 0;

        _levels.AddChild(new Label
        {
            Text = Loc.GetString("dh-tacmap-level"),
            FontColorOverride = DHNavalPlot.Cyan,
        });
        var group = new ButtonGroup();
        foreach (var level in levels.OrderByDescending(l => l.Level))
        {
            var number = level.Level;
            var button = new Button
            {
                Text = number switch
                {
                    0 => Loc.GetString("dh-tacmap-level-ground"),
                    > 0 => $"+{number}",
                    _ => number.ToString(),
                },
                ToggleMode = true,
                Group = group,
                Pressed = number == _map.SelectedLevel,
            };
            var map = level.Map;
            button.OnPressed += _ =>
            {
                _map.SelectedLevel = number;
                OnLevelSelected?.Invoke(map);
            };
            _levels.AddChild(button);
        }
    }

    /// <summary>Circles over the plot: active pinpoint scan and range rings at the selected point.</summary>
    private void DrawOverlay(DrawingHandleScreen handle)
    {
        if (_state is not { } state)
            return;

        var zoom = _map.Zoom;
        if (state.Point is { } active)
        {
            var p = _map.WorldToPixel(active);
            handle.DrawCircle(p, state.PointRadius * zoom, PointColor.WithAlpha(0.15f));
            handle.DrawCircle(p, state.PointRadius * zoom, PointColor, false);
        }

        if (_selected is not { } selected)
            return;

        var s = _map.WorldToPixel(selected);
        if ((state.Abilities & DHEWAbility.Sector) != 0)
            handle.DrawCircle(s, state.SectorRadius * zoom, SectorColor.WithAlpha(0.5f), false);
        if ((state.Abilities & DHEWAbility.Point) != 0)
            handle.DrawCircle(s, state.PointRadius * zoom, PointColor.WithAlpha(0.5f), false);
        if ((state.Abilities & DHEWAbility.Jam) != 0)
            handle.DrawCircle(s, state.JamRadius * zoom, JamColor.WithAlpha(0.35f), false);
    }
}
