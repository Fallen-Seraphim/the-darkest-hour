using System.Linq;
using Content.Client._DarkestHour.Walden;
using Content.Client._DarkestHour.Shuttles.Rift;
using Content.Shared._DarkestHour.Shuttles.Rift;
using Content.Shared._DarkestHour.Walden;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Prototypes;

namespace Content.Client._DarkestHour.Lobby;

/// <summary>Public astronomical data only. No live ship positions or faction intelligence.</summary>
public sealed class DHWaldenAtlas : BoxContainer
{
    private static readonly ProtoId<DHWaldenSectorPrototype> Sector = "DHWaldenSector";
    private readonly DHWaldenSectorMapControl _map = new()
    {
        AtlasMode = true, CanDraw = false, CanIntel = false, HorizontalExpand = true, VerticalExpand = true,
    };
    private readonly DHSystemMapControl _orbits = new() { HorizontalExpand = true, VerticalExpand = true };
    public event Action<bool>? ExpandedChanged;
    private readonly Button _expand = new() { ToggleMode = true };
    private readonly Button _toggle = new();
    private readonly DHAtlasGlobe _globe = new();
    private readonly BoxContainer _view = new() { VerticalExpand = true, Visible = false };
    private readonly RichTextLabel _report = new() { HorizontalExpand = true };
    private readonly OptionButton _bodies = new() { HorizontalExpand = true };
    private readonly Button _back = new() { Text = Loc.GetString("dh-walden-sector-name") };
    private readonly IPrototypeManager _proto = IoCManager.Resolve<IPrototypeManager>();
    private readonly DHUniverseMap _chart = new();
    private readonly OptionButton _catalogue = new() { HorizontalExpand = true };
    private readonly OptionButton _layers = new() { HorizontalExpand = true };
    private readonly BoxContainer _systems = new() { HorizontalExpand = true };
    private readonly Button _home = new() { Text = Loc.GetString("dh-chart-universe") };
    private readonly Button _waves = new() { Text = Loc.GetString("dh-chart-waves"), ToggleMode = true };
    private readonly Label _hint = new() { Text = Loc.GetString("dh-chart-hint"), ClipText = true };
    private readonly Label _key = new() { ClipText = true };
    private DHAtlasEntry[] _archive = [];
    private string? _systemName;

    public DHWaldenAtlas()
    {
        Orientation = LayoutOrientation.Vertical;
        var sector = _proto.Index(Sector);
        _map.SetLayout(sector.Systems, sector.Links);
        _map.SetIntel(sector.Systems.Select(s => s.Id).ToHashSet(), new());
        _map.OnSystemSelected += OpenSystem;
        var header = new BoxContainer { SeparationOverride = 6 };
        _home.OnPressed += _ => ShowUniverse();
        header.AddChild(_home);
        _catalogue.AddItem(Loc.GetString("dh-chart-pick"), 0);
        _catalogue.SetItemDisabled(0, true);
        foreach (var w in DHUniverseMap.Systems.OrderBy(w => w.SystemName))
        {
            var title = w.Code == "SOL" || w.SystemName == w.Code ? w.SystemName : w.Code + " / " + w.SystemName;
            if (w.Code != "SOL" && w.SystemName != w.Name)
                title += " / " + w.Name;
            _catalogue.AddItem(title, w.Index + 1);
        }
        _catalogue.OnItemSelected += args =>
        {
            if (args.Id > 0)
                OpenArchive(DHUniverseMap.Worlds[args.Id - 1]);
        };
        _chart.Open = OpenArchive;
        _chart.EnterSector = ShowSector;
        _waves.OnToggled += _ => _chart.Waves = _waves.Pressed;
        header.AddChild(_catalogue);
        header.AddChild(_waves);
        header.AddChild(_systems);
        _back.OnPressed += _ => ShowSector();
        header.AddChild(_back);
        foreach (var system in sector.Systems)
        {
            var button = new Button { Text = system.Id, HorizontalExpand = true };
            button.OnPressed += _ => OpenSystem(system.Id);
            _systems.AddChild(button);
        }

        var reset = new Button { Text = "1:1", ToolTip = Loc.GetString("dh-atlas-reset") };
        reset.OnPressed += _ =>
        {
            _chart.ResetView();
            _map.ResetView();
            _orbits.Fit();
            _globe.ResetView();
        };
        header.AddChild(reset);
        _expand.Text = Loc.GetString("dh-atlas-expand");
        _expand.OnToggled += _ => SetExpanded(_expand.Pressed);
        header.AddChild(_expand);
        AddChild(header);

        AddChild(_chart);
        AddChild(_hint);
        AddChild(_map);
        AddChild(_view);
        _view.AddChild(_orbits);
        _orbits.OnBodySelected += SelectBody;
        _view.AddChild(_globe);
        var side = new BoxContainer
        {
            Orientation = LayoutOrientation.Vertical, HorizontalExpand = true,
            MaxWidth = 340, MinWidth = 250, SeparationOverride = 8,
        };
        _view.AddChild(side);
        side.AddChild(_bodies);
        side.AddChild(_toggle);
        foreach (var layer in new[] { "surface", "height", "weather", "grid" })
            _layers.AddItem(Loc.GetString("dh-chart-" + layer));
        _layers.OnItemSelected += args => SetLayer(args.Id);
        side.AddChild(_layers);
        side.AddChild(_key);
        _toggle.OnPressed += _ => ShowOrbits(!_orbits.Visible);
        _bodies.OnItemSelected += args => SelectBody(args.Id);
        var scroll = new ScrollContainer { VerticalExpand = true, HScrollEnabled = false };
        scroll.AddChild(_report);
        side.AddChild(scroll);
        _globe.ToolTip = Loc.GetString("dh-atlas-drag");
        ShowUniverse();
    }

    private void SetLayer(int id)
    {
        _layers.SelectId(id);
        _globe.Layer = id;
        _key.Visible = _globe.Visible && id is 1 or 2;
        _key.Text = Loc.GetString(id == 1 ? "dh-chart-relief" : "dh-chart-cloud");
        _key.ToolTip = _key.Text;
    }

    internal void ShowUniverse()
    {
        _systemName = null;
        _archive = [];
        _home.Disabled = true;
        _back.Disabled = false;
        _waves.Visible = _catalogue.Visible = _chart.Visible = _hint.Visible = true;
        _systems.Visible = _map.Visible = _view.Visible = false;
        _catalogue.SelectId(0);
    }

    private void HideChart()
    {
        _home.Disabled = false;
        _chart.Visible = _hint.Visible = _waves.Visible = false;
    }

    private void OpenArchive(DHChartWorld world)
    {
        HideChart();
        _archive = DHAtlasSurvey.Build(world);
        var primary = DHUniverseMap.Systems.First(w => w.Position == world.Position);
        _catalogue.SelectId(primary.Index + 1);
        // Temporary diagram only. Never register the archival orbits as jump destinations.
        _systemName = primary.SystemName;
        _orbits.SetDiagram(_archive.Select(e => e.Body).ToList());
        _back.Disabled = _map.Visible = _systems.Visible = false;
        _toggle.Visible = _view.Visible = true;
        BindBodies(Array.FindIndex(_archive, e => e.World == world));
    }

    public void Collapse()
    {
        if (_expand.Pressed)
            SetExpanded(false);
    }

    private void SetExpanded(bool expanded)
    {
        _expand.Pressed = expanded;
        _expand.Text = Loc.GetString(expanded ? "dh-atlas-collapse" : "dh-atlas-expand");
        ExpandedChanged?.Invoke(expanded);
    }

    internal void ShowSector()
    {
        HideChart();
        _archive = [];
        _catalogue.Visible = false;
        _systems.Visible = true;
        _back.Disabled = true;
        _map.Visible = true;
        _view.Visible = false;
        _chart.ResetView();
    }

    internal void OpenSystem(string id)
    {
        if (!_proto.TryIndex<DHStarSystemPrototype>("DHSystem" + id.Replace("-", ""), out var system)
            || system.Bodies.Count == 0)
            return;
        _archive = [];
        _toggle.Visible = true;
        _systemName = Loc.GetString(system.Name);
        _orbits.SetSystem(system);
        _map.Visible = false;
        _back.Disabled = false;
        _view.Visible = true;
        _archive = system.Bodies.Select(DHAtlasSurvey.Walden).ToArray();
        BindBodies(Math.Max(0, system.Bodies.FindIndex(b => b.Landable)));
    }

    private void BindBodies(int selected)
    {
        _bodies.Clear();
        for (var i = 0; i < _archive.Length; i++)
        {
            var entry = _archive[i];
            var code = entry.World?.Code ?? entry.Surface switch
            {
                "titov" => "KL-104a", "forest" => "KL-104b", "fogg" => "REP-10a",
                "eiden" => "REP-11a", "zoller" => "REP-11b", "ven" => "REP-11c",
                _ => entry.Body.Id,
            };
            _bodies.AddItem($"{code}   /   {Loc.GetString(entry.Body.Name)}", i);
        }
        SelectBody(selected);
        ShowOrbits(true);
    }

    private void ShowOrbits(bool show)
    {
        _orbits.Visible = show;
        _globe.Visible = _layers.Visible = !show;
        _key.Visible = !show && _globe.Layer is 1 or 2;
        _toggle.Text = Loc.GetString(show ? "dh-atlas-inspect" : "dh-atlas-orbits");
    }

    internal void SelectBody(int index)
    {
        if (_systemName == null || (uint)index >= _archive.Length)
            return;
        var entry = _archive[index];
        var body = entry.Body;
        var profile = entry.Survey;
        _bodies.SelectId(index);
        _orbits.AtlasSelection = index;
        _layers.SetItemDisabled(1, body.Kind is DHCelestialKind.Star or DHCelestialKind.GasGiant);
        _layers.SetItemDisabled(2, profile.Pressure == 0);
        _globe.ShowBody(body, entry.Terrain, entry.Surface, profile.Pressure > 0);
        SetLayer(0);
        ShowOrbits(false);

        var system = _systemName;
        var title = Loc.GetString(body.Name);
        var lines = new List<string> { system == title ? title : $"{system}   /   {title}" };
        if (entry.World is { } w)
        {
            var era = w.Wave < 0 ? Loc.GetString("dh-chart-argon") :
                w.Wave == 0 ? Loc.GetString("dh-chart-origin") : $"{Loc.GetString("dh-chart-wave")} {w.Wave}";
            lines.Add(system == w.Code ? era : $"{w.Code}   ·   {era}");
        }
        if (body.Description is { } description)
            lines.Add(Loc.GetString(description));
        lines.Add("");
        lines.Add(Loc.GetString("dh-survey-material-" + profile.Material));
        void Field(string key, string value) =>
            lines.Add(Loc.GetString("dh-survey-" + key, ("value", value)));
        Field("diameter", profile.Diameter.ToString("N0"));
        Field("mass", profile.Mass.ToString("0.000E+0"));
        Field("density", profile.Density.ToString("N0"));
        Field("gravity", $"{profile.Gravity:G3} m/s²   ({profile.Gravity / 9.80665:G3} g)");
        Field("temperature", $"{profile.Temperature} K   ({profile.Temperature - 273:+0;-0;0} °C)");
        if (body.Kind != DHCelestialKind.Star)
        {
            if (profile.Pressure > 0)
                Field(body.Kind == DHCelestialKind.GasGiant ? "level" : "pressure", profile.Pressure.ToString("G5"));
            else
                lines.Add(Loc.GetString("dh-atlas-vacuum"));
        }
        if (profile.Mix.Length != 0)
        {
            lines.Add(Loc.GetString(body.Kind == DHCelestialKind.Star ? "dh-survey-photosphere" : "dh-survey-mixture"));
            lines.Add(profile.Mix);
        }
        if (_archive.FirstOrDefault(e => e.Body.Id == body.OrbitParent) is { } parent)
        {
            lines.Add("");
            lines.Add(Loc.GetString("dh-atlas-parent", ("name", Loc.GetString(parent.Body.Name))));
            if (profile.Orbit > 0)
            {
                var moon = body.Kind == DHCelestialKind.Moon;
                Field(moon ? "satellite" : "axis", profile.Orbit.ToString(moon ? "N0" : "G4"));
                Field("period", profile.PeriodDays(parent.Survey.Mass, moon).ToString("G5"));
            }
        }
        lines.Add("");
        lines.Add(Loc.GetString("dh-survey-estimate"));
        _report.SetMessage(string.Join("\n", lines));
    }
}
