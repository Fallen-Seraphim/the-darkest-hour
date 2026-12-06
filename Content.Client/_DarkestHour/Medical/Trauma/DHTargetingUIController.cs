using Content.Client.UserInterface.Systems.Gameplay;
using Content.Shared._DarkestHour.Medical.Trauma;
using Content.Shared._DarkestHour.Rastar;
using Content.Shared.Damage.Systems;
using Content.Shared.Damage.Components;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using System.Numerics;
using Robust.Client.Graphics;
using Robust.Client.Player;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controllers;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Timing;

namespace Content.Client._DarkestHour.Medical.Trauma;

/// <summary>
/// Клиентская часть выбора зоны: запрос серверу + мгновенная смена у себя.
/// </summary>
public sealed partial class DHTargetingClientSystem : EntitySystem
{
    public void RequestTarget(EntityUid player, string category)
    {
        if (TryComp<DHTargetingComponent>(player, out var targeting))
            targeting.Target = category;

        RaiseNetworkEvent(new DHSetTargetRequestEvent(category));
    }
}

/// <summary>
/// Кукла выбора зоны попадания в правом нижнем углу экрана. Добавляется на игровой экран без правки ванильных XAML;
/// также показывает здоровье и личную биомассу тел Растара.
/// </summary>
public sealed partial class DHTargetingUIController : UIController
{
    [Dependency] private IPlayerManager _player = default!;

    [UISystemDependency] private readonly DHTargetingClientSystem? _system = default;

    private PanelContainer? _panel;
    private DHTargetingDoll? _doll;
    private Label? _title;
    private SpriteView? _body;
    private BoxContainer? _vitals;
    private Label? _health;
    private Label? _biomass;
    private ProgressBar? _healthBar;
    private DHRastarBiomassMeter? _biomassMeter;
    private Control? _hud;
    private float _vitalsTimer;
    private EntityUid? _lastPlayer;

    /// <summary>Отступ куклы от правого края экрана и от плашки HUD.</summary>
    private const float Gap = 10f;

    public override void Initialize()
    {
        base.Initialize();

        var gameplayStateLoad = UIManager.GetUIController<GameplayStateLoadController>();
        gameplayStateLoad.OnScreenLoad += OnScreenLoad;
        gameplayStateLoad.OnScreenUnload += OnScreenUnload;
    }

    private void OnScreenLoad()
    {
        if (UIManager.ActiveScreen is not { } screen)
            return;

        _doll = new DHTargetingDoll();
        _doll.OnZoneSelected += OnZoneSelected;

        var box = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            Margin = new Thickness(4),
        };
        _title = new Label
        {
            Text = Loc.GetString("dh-targeting-title"),
            HorizontalAlignment = Control.HAlignment.Center,
            FontColorOverride = Color.FromHex("#9aa0a6"),
        };
        box.AddChild(_title);
        _body = new SpriteView { MinSize = new Vector2(64, 80), Visible = false };
        _health = new Label();
        _biomass = new Label();
        _healthBar = new ProgressBar { SetWidth = 100, SetHeight = 12, MaxValue = 1 };
        _biomassMeter = new DHRastarBiomassMeter { SetWidth = 14, SetHeight = 80, Visible = false };
        _vitals = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            SeparationOverride = 3,
            Visible = false,
            Children = { _health, _healthBar, _biomass },
        };
        box.AddChild(new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            SeparationOverride = 5,
            Children = { _biomassMeter, _doll, _body, _vitals },
        });

        _panel = new PanelContainer
        {
            PanelOverride = new Robust.Client.Graphics.StyleBoxFlat
            {
                BackgroundColor = Color.FromHex("#16181acc"),
                BorderColor = Color.FromHex("#3a3f44"),
                BorderThickness = new Thickness(1),
            },
            Visible = false,
        };
        _panel.AddChild(box);

        screen.AddChild(_panel);
        LayoutContainer.SetAnchorAndMarginPreset(_panel, LayoutContainer.LayoutPreset.BottomRight, margin: 10);
        // Прижата к правому нижнему углу — расти должна влево и вверх, иначе уходит за край экрана.
        LayoutContainer.SetGrowHorizontal(_panel, LayoutContainer.GrowDirection.Begin);
        LayoutContainer.SetGrowVertical(_panel, LayoutContainer.GrowDirection.Begin);
    }

    private void OnScreenUnload()
    {
        _panel?.Orphan();
        _panel = null;
        _doll = null;
        _title = null;
        _body = null;
        _vitals = null;
        _health = null;
        _biomass = null;
        _healthBar = null;
        _biomassMeter = null;
        _hud = null;
        _lastPlayer = null;
    }

    /// <summary>
    /// Плашка HUD TDH (уровень, компас, рация) стоит в правом нижнем углу игрового окна. В обычной раскладке это тот же
    /// угол экрана — кукла встаёт левее плашки; в раздельной плашка у края игрового окна, а кукла — у края экрана.
    /// </summary>
    private void PlaceBesideHud(Control screen)
    {
        _hud ??= FindHud(screen);
        var right = Gap;
        if (_hud is { Visible: true } hud)
        {
            var hudLeft = hud.GlobalPosition.X;
            var hudRight = hudLeft + hud.Size.X;
            // Плашка прижата к правому краю экрана — сдвигаемся за её левый край.
            if (screen.Size.X - hudRight < _panel!.Size.X + Gap)
                right = screen.Size.X - hudLeft + Gap;
        }

        if (Math.Abs(_panel!.GetValue<float>(LayoutContainer.MarginRightProperty) + right) > 0.5f)
        {
            LayoutContainer.SetMarginLeft(_panel!, -right - _panel!.Size.X);
            LayoutContainer.SetMarginRight(_panel!, -right);
        }
    }

    internal sealed class DHRastarBiomassMeter : Control
    {
        private const int Segments = 10;

        public float Value;

        protected override void Draw(DrawingHandleScreen handle)
        {
            base.Draw(handle);

            var scale = UIScale;
            var width = Size.X * scale;
            var height = Size.Y * scale;
            var gap = 2f * scale;
            var segmentHeight = (height - gap * (Segments - 1)) / Segments;
            var filled = (int) MathF.Round(Math.Clamp(Value, 0f, 1f) * Segments);
            for (var i = 0; i < Segments; i++)
            {
                var bottom = height - (i + 1) * segmentHeight - i * gap;
                var box = new UIBox2(0, bottom, width, bottom + segmentHeight);
                handle.DrawRect(box, i < filled ? Color.FromHex("#24713a") : Color.FromHex("#242a25"));
                handle.DrawRect(box, Color.FromHex("#607364"), filled: false);
            }
        }
    }

    private static Control? FindHud(Control root)
    {
        foreach (var child in root.Children)
        {
            if (child is Content.Client._DarkestHour.UI.DHHudWidget)
                return child;

            if (FindHud(child) is { } found)
                return found;
        }

        return null;
    }

    private void OnZoneSelected(string zone)
    {
        if (_player.LocalEntity is { } player)
            _system?.RequestTarget(player, zone);
    }

    public override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);

        if (_panel == null || _doll == null || _body == null || _vitals == null ||
            _health == null || _biomass == null || _healthBar == null || _biomassMeter == null)
            return;

        if (_player.LocalEntity is not { } player)
        {
            _panel.Visible = false;
            _lastPlayer = null;
            return;
        }

        if (_lastPlayer != player)
        {
            _lastPlayer = player;
            _vitalsTimer = 0.25f;
            _body.SetEntity(player);
        }

        var hasTargeting = EntityManager.TryGetComponent(player, out DHTargetingComponent? targeting);
        var hasBodyBiomass = EntityManager.TryGetComponent(player, out DHRastarPersonalBiomassComponent? biomass);
        var hasMindBiomass = EntityManager.TryGetComponent(player, out DHRastarMindComponent? mind);
        var hasBiomass = hasBodyBiomass || hasMindBiomass;
        if (!hasTargeting && !hasBiomass)
        {
            _panel.Visible = false;
            return;
        }

        _panel.Visible = true;
        _doll.Visible = hasTargeting;
        if (_title != null)
            _title.Visible = hasTargeting;
        _body.Visible = !hasTargeting && hasBiomass;
        _biomassMeter.Visible = hasBiomass;
        if (targeting != null)
            _doll.Selection = targeting.Target;
        _vitals.Visible = hasBiomass;
        _vitalsTimer += args.DeltaSeconds;
        if (hasBiomass && _vitalsTimer >= 0.25f)
        {
            _vitalsTimer = 0f;
            var amount = biomass?.Amount ?? mind!.PersonalBiomass;
            var maximum = biomass?.Maximum ?? mind!.MaxPersonalBiomass;
            _biomassMeter.Value = maximum > 0 ? Math.Clamp(amount / maximum, 0f, 1f) : 0f;
            _biomass.Text = Loc.GetString("dh-rastar-hud-biomass", ("current", (int) amount), ("max", (int) maximum));

            var thresholds = EntityManager.System<MobThresholdSystem>();
            if (EntityManager.HasComponent<MobThresholdsComponent>(player) &&
                thresholds.TryGetThresholdForState(player, MobState.Dead, out var deadThreshold) &&
                deadThreshold is { } threshold && threshold > 0 &&
                EntityManager.HasComponent<DamageableComponent>(player))
            {
                var max = threshold.Float();
                var damage = EntityManager.System<DamageableSystem>().GetTotalDamage(player).Float();
                var health = Math.Clamp(max - damage, 0f, max);
                _health.Text = Loc.GetString("dh-rastar-hud-health", ("current", (int) health), ("max", (int) max));
                _healthBar.Value = health / max;
                _healthBar.Visible = true;
            }
            else
            {
                _health.Text = Loc.GetString("dh-rastar-hud-health-unavailable");
                _healthBar.Visible = false;
            }
        }
        if (_panel.Parent is { } screen)
            PlaceBesideHud(screen);
    }
}
