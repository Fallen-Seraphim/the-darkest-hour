using Content.Client._DarkestHour.UI;
using Content.Client._DarkestHour.Lobby;
using System.Numerics;
using Content.Shared._DarkestHour.Shuttles.Rift;
using Robust.Client.UserInterface.Controls;
using Robust.Client.UserInterface.CustomControls;
using Robust.Shared.Prototypes;

namespace Content.Client._DarkestHour.Shuttles.Rift;

/// <summary>
/// Naval Plot — rift navigation: systems rail, plot table, exit readout + Jump.
/// </summary>
public sealed partial class DHRiftNavWindow : DefaultWindow
{
    [Dependency] private IPrototypeManager _proto = default!;

    public event Action<string>? OnViewSystem;
    public event Action<string, Vector2>? OnJump;

    private readonly BoxContainer _systems = new()
    {
        Orientation = BoxContainer.LayoutOrientation.Vertical,
        SeparationOverride = 4,
    };
    private readonly Label _route = DHNavalPlot.AmberLabel();
    private readonly Label _nearest = DHNavalPlot.Readout("");
    private readonly DHAtlasGlobe _preview = new() { MinHeight = 104, MaxHeight = 130, Visible = false };
    private DHCelestialBody? _previewBody;
    private readonly Label _jumpClass = new() { FontColorOverride = DHNavalPlot.Steel };
    private readonly Label _carrierSnap = new() { FontColorOverride = DHNavalPlot.Steel };
    private readonly DHSystemMapControl _map = new()
    {
        HorizontalExpand = true,
        VerticalExpand = true,
        MinSize = new Vector2(520, 420),
    };
    private readonly Label _status = DHNavalPlot.AmberLabel();
    private readonly RichTextLabel _target = new() { HorizontalExpand = true };
    private readonly Button _jump = new() { HorizontalExpand = true, MinWidth = 160f };
    private readonly Button _fit = new() { MinWidth = 64f };

    private DHRiftNavState? _state;

    public DHRiftNavWindow()
    {
        DHFonts.RegisterTerminal(this);
        IoCManager.InjectDependencies(this);

        Title = Loc.GetString("dh-rift-nav-title");
        MinSize = new Vector2(860, 620);

        var root = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            SeparationOverride = 6,
            Margin = new Thickness(6),
        };

        var route = new BoxContainer { SeparationOverride = 16 };
        route.AddChild(_route);
        route.AddChild(_jumpClass);
        root.AddChild(DHNavalPlot.Frame(route, true));

        var body = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            SeparationOverride = 8,
            VerticalExpand = true,
        };

        var leftInner = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            SeparationOverride = 6,
        };
        leftInner.AddChild(DHNavalPlot.SectionHeader(Loc.GetString("dh-rift-nav-systems")));
        var systemScroll = new ScrollContainer { VerticalExpand = true, HScrollEnabled = false };
        systemScroll.AddChild(_systems);
        leftInner.AddChild(systemScroll);
        leftInner.AddChild(_carrierSnap);
        _preview.ToolTip = Loc.GetString("dh-atlas-drag");
        leftInner.AddChild(_preview);
        leftInner.AddChild(_nearest);
        body.AddChild(DHNavalPlot.SideRail(leftInner, 220f));
        body.AddChild(DHNavalPlot.PlotTable(_map));
        root.AddChild(body);

        var footer = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            SeparationOverride = 8,
        };
        root.AddChild(DHNavalPlot.StatusStrip(_status));
        footer.AddChild(_target);
        _jump.MinHeight = 44;
        _fit.Text = Loc.GetString("dh-rift-nav-fit");
        _fit.OnPressed += _ => _map.Fit();
        footer.AddChild(_fit);
        footer.AddChild(_jump);
        root.AddChild(DHNavalPlot.Frame(footer, true));

        Contents.AddChild(root);

        _map.OnTargetSelected += _ => UpdateTarget();
        _jump.OnPressed += _ =>
        {
            if (_state != null && _map.Target is { } target)
                OnJump?.Invoke(_state.ViewedSystem, target);
        };

        UpdateTarget();
    }

    public void UpdateState(DHRiftNavState state)
    {
        _state = state;

        var origin = state.Systems.Find(s => s.Current)?.Name;
        var destination = state.Systems.Find(s => s.Id == state.ViewedSystem)?.Name;
        _route.Text = state.Rift ? $"{origin}  →  {destination}" : destination ?? origin;
        _jumpClass.FontColorOverride = state.Rift ? DHNavalPlot.Amber : DHNavalPlot.Cyan;
        _systems.RemoveAllChildren();
        foreach (var entry in state.Systems)
        {
            var text = entry.Current
                ? Loc.GetString("dh-rift-nav-system-current", ("name", entry.Name))
                : entry.Name;
            var button = new Button
            {
                Text = text,
                ToggleMode = true,
                Pressed = entry.Id == state.ViewedSystem,
                HorizontalExpand = true,
                ModulateSelfOverride = entry.Id == state.ViewedSystem ? DHNavalPlot.Amber : null,
            };
            var id = entry.Id;
            button.OnPressed += _ => OnViewSystem?.Invoke(id);
            _systems.AddChild(button);
        }

        _jumpClass.Text = Loc.GetString(state.Rift ? "dh-rift-nav-class-rift" : "dh-rift-nav-class-local");
        if (state.Orbit is { } orbit && orbit.ShowOrbitRing)
        {
            _carrierSnap.Text = Loc.GetString("dh-rift-nav-carrier-snap",
                ("name", orbit.CarrierName),
                ("longitude", orbit.LongitudeDegrees.ToString("0.0")),
                ("rate", orbit.AngularRateDegPerSec.ToString("0.##")));
        }
        else
        {
            _carrierSnap.Text = string.Empty;
        }

        _proto.TryIndex<DHStarSystemPrototype>(state.ViewedSystem, out var system);
        _map.SetSystem(system);
        _map.Grids = state.Grids;
        _map.CarrierOrbit = state.Orbit;
        _map.Shells = state.Shells;

        _status.Text = state.Status;
        _status.FontColorOverride = state.CanJump ? DHNavalPlot.Ready : DHNavalPlot.Caution;

        UpdateTarget();
    }

    private void UpdateTarget()
    {
        _jump.Text = Loc.GetString(_state?.Rift == true ? "dh-rift-nav-jump-rift" : "dh-rift-nav-jump");
        if (_map.Target is not { } target)
        {
            SetPreview(null);
            _target.SetMessage(Loc.GetString("dh-rift-nav-no-target"), DHNavalPlot.Steel);
            _jump.Disabled = true;
            return;
        }

        string? warning = null;
        DHCelestialBody? closest = null;
        var nearestDistance = float.MaxValue;
        if (_map.StarSystem != null)
        {
            foreach (var body in _map.StarSystem.Bodies)
            {
                var distance = Vector2.Distance(target, body.Position);
                if (warning == null && DHCelestial.ExitWarning(body, distance) is { } key)
                    warning = Loc.GetString(key, ("body", Loc.GetString(body.Name)));
                var surface = distance - body.Radius;
                if (surface < nearestDistance)
                {
                    nearestDistance = surface;
                    closest = body;
                }
            }
        }

        SetPreview(closest);
        var nearest = closest == null ? string.Empty : Loc.GetString(closest.Name);
        var coordinates = nearest.Length > 0
            ? Loc.GetString("dh-rift-nav-target", ("x", (target.X / 1000f).ToString("0.0")), ("y", (target.Y / 1000f).ToString("0.0")),
                ("body", nearest), ("distance", DHCelestial.FormatDistance(nearestDistance)))
            : Loc.GetString("dh-rift-nav-target-empty", ("x", (target.X / 1000f).ToString("0.0")), ("y", (target.Y / 1000f).ToString("0.0")));

        _target.SetMessage(warning == null ? coordinates : $"{coordinates}\n{warning}",
            warning == null ? DHNavalPlot.Steel : DHNavalPlot.Caution);
        _jump.Disabled = warning != null || _state is not { CanJump: true };
    }

    private void SetPreview(DHCelestialBody? body)
    {
        if (_previewBody == body)
            return;
        _previewBody = body;
        _preview.Visible = body != null;
        _nearest.Text = body == null ? string.Empty : Loc.GetString(body.Name);
        if (body != null)
            _preview.ShowBody(body);
    }
}
