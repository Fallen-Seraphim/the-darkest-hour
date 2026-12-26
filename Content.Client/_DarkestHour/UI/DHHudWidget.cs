using Content.Shared._DarkestHour.Movement;
using Content.Shared._DarkestHour.Squads;
using Content.Shared._DarkestHour.Weight;
using Content.Shared.Damage.Components;
using Content.Shared._DarkestHour.Levels;
using Content.Shared.Inventory;
using Content.Shared.DamageOverlay;
using Content.Shared.Mobs;
using Content.Shared._DarkestHour.Vehicles;
using Content.Shared.Radio;
using Content.Shared.Radio.Components;
using Robust.Client.Graphics;
using Robust.Client.Player;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Client._DarkestHour.UI;

/// <summary>Bottom-right instrument panel shared by both game layouts. Medical data stays on visors.</summary>
public sealed partial class DHHudWidget : PanelContainer
{
    [Dependency] private IEntityManager _entMan = default!;
    [Dependency] private IPlayerManager _player = default!;
    [Dependency] private IEyeManager _eye = default!;
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private IResourceCache _res = default!;

    private readonly DHCompass _compass = new();
    private readonly DHReadoutBar _effort = new();
    private readonly DHReadoutBar _weight = new();
    private readonly Label _level;
    private readonly Label _heading;
    private readonly Label _wound;
    private readonly Label _vehicle;
    private readonly Label _squad;
    private readonly Label _radio;
    private readonly Label _stamina;
    private readonly Label _load;
    private readonly BoxContainer _radioRow;
    private readonly BoxContainer _instruments;
    private float _accum;
    private int _lastHeading = -1;

    public DHHudWidget()
    {
        IoCManager.InjectDependencies(this);
        MouseFilter = MouseFilterMode.Ignore;
        var panel = DHNavalPlot.Well();
        panel.BackgroundColor = DHNavalPlot.VoidBlack.WithAlpha(0.82f);
        PanelOverride = panel;

        var mono = DHFonts.Terminal(_res, 11);
        Label Readout(string text = "") => new()
        {
            FontOverride = mono, Text = text, FontColorOverride = DHNavalPlot.Cyan,
            MouseFilter = MouseFilterMode.Ignore, VAlign = Label.VAlignMode.Center,
        };

        BoxContainer Row() => new()
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            SeparationOverride = 6, MouseFilter = MouseFilterMode.Ignore,
        };

        _level = Readout();
        _level.FontColorOverride = DHNavalPlot.Amber;
        _level.FontOverride = DHFonts.Header(_res, 16);
        _heading = Readout();
        _heading.ToolTip = Loc.GetString("dh-hud-bearing");
        var navigation = Row();
        navigation.AddChild(_compass);
        navigation.AddChild(_heading);
        navigation.AddChild(new Control { HorizontalExpand = true, MouseFilter = MouseFilterMode.Ignore });
        navigation.AddChild(Readout(Loc.GetString("dh-hud-level")));
        navigation.AddChild(_level);

        _wound = Readout();
        _wound.Visible = false;
        _wound.FontColorOverride = DHNavalPlot.Caution;
        _vehicle = Readout();
        _vehicle.Visible = false;
        _squad = Readout();
        _squad.ClipText = true;
        _radio = Readout();
        _radio.ClipText = true;
        _radio.HorizontalExpand = true;
        _radioRow = Row();
        _radioRow.AddChild(Readout(Loc.GetString("dh-hud-radio")));
        _radioRow.AddChild(_radio);

        _load = Readout();
        _stamina = Readout();
        _instruments = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            MouseFilter = MouseFilterMode.Ignore,
            MinWidth = 188,
            MaxWidth = 188,
            SeparationOverride = 3,
            Children = { navigation, _wound, _vehicle, _squad, _radioRow, _stamina, _effort, _load, _weight },
        };
        AddChild(_instruments);
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);
        _compass.Rotation = _eye.CurrentEye.Rotation;
        var degrees = (int) Math.Round(_compass.Rotation.Degrees) % 360;
        var heading = (degrees + 360) % 360;
        if (heading != _lastHeading)
        {
            _lastHeading = heading;
            _heading.Text = $"{heading:000}°";
        }

        _accum += args.DeltaSeconds;
        if (_accum < 0.2f)
            return;
        _accum = 0;

        if (_player.LocalEntity is not { } mob || !_entMan.TryGetComponent(mob, out TransformComponent? xform))
        {
            // Keep the widget updating when the player switches bodies.
            _instruments.Visible = false;
            return;
        }

        _instruments.Visible = true;
        var level = xform.MapUid is { } map && _entMan.TryGetComponent(map, out DHZLevelComponent? z) ? z.Level : 0;
        _level.Text = level > 0 ? $"+{level}" : level.ToString();

        if (_entMan.TryGetComponent<DHSquadMemberComponent>(mob, out var member) &&
            _proto.TryIndex(member.Squad, out var squad))
        {
            _squad.Visible = true;
            _squad.Text = Loc.GetString(member.Leader ? "dh-hud-leader" : "dh-hud-squad",
                ("name", Loc.GetString(squad.Name)));
            _squad.FontColorOverride = squad.Color;
        }
        else
            _squad.Visible = false;

        UpdateCombat(mob);
        UpdateRadio(mob);
        UpdateExertion(mob);
    }

    private void UpdateCombat(EntityUid mob)
    {
        _wound.Visible = false;
        if (_entMan.TryGetComponent<DamageOverlayComponent>(mob, out var damage))
        {
            var critical = damage.CurrentState == MobState.Critical;
            if (critical || damage.CurrentState == MobState.Alive &&
                damage.PainLevel >= Content.Client.DamageOverlay.DamageOverlay.SevereWoundThreshold)
            {
                _wound.Visible = true;
                _wound.Text = Loc.GetString(critical ? "dh-combat-critical" : "dh-combat-wound");
            }
        }

        _vehicle.Visible = false;
        if (!_entMan.TryGetComponent<DHVehicleCrewComponent>(mob, out var crew) ||
            !_entMan.TryGetComponent(crew.Station, out DHVehicleStationComponent? station) ||
            station.User != mob ||
            !_entMan.TryGetComponent(station.Vehicle, out DHVehicleComponent? vehicle))
            return;

        _vehicle.Visible = true;
        _vehicle.Text = Loc.GetString(vehicle.EngineRunning ? "dh-combat-running" : "dh-combat-stopped");
        _vehicle.FontColorOverride = vehicle.EngineRunning ? DHNavalPlot.Ready : DHNavalPlot.Amber;
    }

    private void UpdateExertion(EntityUid mob)
    {
        var blocked = false;
        if (_entMan.TryGetComponent<DHEncumbranceComponent>(mob, out var load) && load.Max > 0)
        {
            blocked = load.NoSprint;
            _weight.Visible = _load.Visible = true;
            _weight.Fraction = load.Load / load.Max;
            _weight.Marker = load.Free / load.Max;
            _weight.Fill = blocked ? DHNavalPlot.Caution :
                load.Excess > 0 ? DHNavalPlot.Amber : DHNavalPlot.Cyan;
            _load.FontColorOverride = _weight.Fill;
            _load.Text = Loc.GetString(blocked ? "dh-hud-overloaded" : "dh-hud-load",
                ("kg", load.Load.ToString("0.0")));
        }
        else
            _weight.Visible = _load.Visible = false;

        if (!_entMan.TryGetComponent<StaminaComponent>(mob, out var stamina) || stamina.CritThreshold <= 0)
        {
            _effort.Visible = _stamina.Visible = false;
            return;
        }

        _effort.Visible = _stamina.Visible = true;
        var exhausted = _entMan.HasComponent<DHSprintExhaustedComponent>(mob);
        _effort.Fraction = Math.Clamp(1 - stamina.StaminaDamage / stamina.CritThreshold, 0, 1);
        _effort.Fill = exhausted ? DHNavalPlot.Caution : DHNavalPlot.Cyan;
        _stamina.FontColorOverride = _effort.Fill;
        _stamina.Text = Loc.GetString(exhausted ? "dh-hud-exhausted" : "dh-hud-stamina",
            ("value", (int) MathF.Round(_effort.Fraction * 100)));
    }

    private void UpdateRadio(EntityUid mob)
    {
        var inv = _entMan.System<InventorySystem>();
        if (!inv.TryGetSlotEntity(mob, "ears", out var headset) ||
            !_entMan.TryGetComponent(headset, out EncryptionKeyHolderComponent? keys) ||
            keys.Channels.Count == 0)
        {
            _radioRow.Visible = false;
            return;
        }

        string? channel = keys.DefaultChannel;
        if (channel == null)
        {
            foreach (var c in keys.Channels)
            {
                channel = c;
                break;
            }
        }

        if (channel == null || !_proto.TryIndex<RadioChannelPrototype>(channel, out var proto))
        {
            _radioRow.Visible = false;
            return;
        }

        _radioRow.Visible = true;
        _radio.Text = "● " + proto.LocalizedName;
        _radio.FontColorOverride = proto.Color;
    }
}
