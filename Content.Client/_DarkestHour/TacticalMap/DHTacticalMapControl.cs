using System.Numerics;
using Content.Client._DarkestHour.UI;
using Content.Shared._DarkestHour.Assault;
using Content.Shared._DarkestHour.Overwatch;
using Content.Shared._DarkestHour.Squads;
using Content.Shared._DarkestHour.Vehicles;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Shared.Input;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Client._DarkestHour.TacticalMap;

/// <summary>
/// Тактическая карта: местность поверхности, свои бойцы, зоны захвата, ЗП, РЛС, метки ЛЦУ и замеченный противник.
/// Колесо — масштаб, перетаскивание — сдвиг.
/// </summary>
public sealed class DHTacticalMapControl : Control
{
    private static readonly Color RepublicColor = Color.FromHex("#7fcf4f");
    private static readonly Color EmpireColor = Color.FromHex("#e8604a");
    private static readonly Color NeutralColor = Color.FromHex("#d0d0d0");
    private static readonly Color ZoneColor = Color.FromHex("#f2d14a");
    private static readonly Color MarkColor = Color.FromHex("#ff9a2e");
    private static readonly Color ScanColor = Color.FromHex("#ff5fd2");
    private static readonly Color RadarColor = Color.FromHex("#6fc3ff");
    private static readonly Color JamColor = Color.FromHex("#b98cff");
    private static readonly Color BeaconColor = Color.FromHex("#9fe0ff");
    private static readonly Color SelfColor = Color.FromHex("#ffe066");

    /// <summary>Где ты (приложение «Карты»): точка с кольцом; null — не показывать.</summary>
    public Vector2? Self;

    /// <summary>Ты на другом уровне, чем показанный (на этаже или под землёй) — кольцо без точки.</summary>
    public bool SelfElsewhere;

    /// <summary>Линия захода штурмовика: начало и конец (рисуется стрелкой).</summary>
    public Vector2? PathStart;

    public Vector2? PathEnd;

    /// <summary>Сигнатуры РЛС штурмовика (треугольники с подписью).</summary>
    public List<(Vector2 Position, string Label)> Signatures = new();

    /// <summary>Выбранная цель для пуска из атмосферы (перекрестие).</summary>
    public Vector2? Target;

    /// <summary>
    /// Дополнительный слой поверх всего (баллистический вычислитель штурмовика): рисует владелец, координаты переводит
    /// <see cref="WorldToPixel"/>, клеток в пикселе — <see cref="Zoom"/>.
    /// </summary>
    public Action<DrawingHandleScreen>? Overlay;

    /// <summary>Пикселей на клетку (0 — карта ещё не готова).</summary>
    public float Zoom => MathF.Max(_zoom, 0f);

    /// <summary>Правый клик по карте — точка в координатах поверхности (выбор захода штурмовика).</summary>
    public event Action<Vector2>? OnWorldClick;

    private static readonly ResPath DropshipExterior = new("/Textures/_DarkestHour/Vehicles/Dropship/exterior.rsi");
    private static readonly ResPath AttackAircraftHull = new("/Textures/_DarkestHour/Vehicles/Aircraft/attack_aircraft.rsi");

    private readonly DHTacticalMapSystem _terrain;
    private readonly IPrototypeManager _proto;
    private readonly IResourceCache _resources;
    private readonly Font _font;
    private readonly Texture? _dropshipAtmosphere;
    private readonly Texture? _dropshipSpace;
    private readonly Texture? _aircraftAtmosphere;

    private DHOverwatchState? _state;

    /// <summary>Какой Z-уровень показан (0 — земля).</summary>
    public int SelectedLevel;

    private float _zoom = -1f;
    private Vector2 _center;
    private bool _dragging;

    public DHTacticalMapControl()
    {
        _terrain = IoCManager.Resolve<IEntityManager>().System<DHTacticalMapSystem>();
        _proto = IoCManager.Resolve<IPrototypeManager>();
        _resources = IoCManager.Resolve<IResourceCache>();
        _font = DHFonts.Terminal(_resources, 10);
        if (_resources.TryGetResource(DropshipExterior, out RSIResource? dropship))
        {
            if (dropship.RSI.TryGetState("atmosphere", out var atmo))
                _dropshipAtmosphere = atmo.Frame0;
            if (dropship.RSI.TryGetState("space", out var space))
                _dropshipSpace = space.Frame0;
        }

        if (_resources.TryGetResource(AttackAircraftHull, out RSIResource? aircraft) &&
            aircraft.RSI.TryGetState("base", out var hull))
            _aircraftAtmosphere = hull.Frame0;

        RectClipContent = true;
        MouseFilter = MouseFilterMode.Stop;
    }

    public void SetState(DHOverwatchState state)
    {
        _state = state;
    }

    /// <summary>Подсвечен ЛЦУ: ромб цвета метки вокруг отметки.</summary>
    private static void DrawLased(DrawingHandleScreen handle, Vector2 p, float r)
    {
        handle.DrawLine(p + new Vector2(0, -r), p + new Vector2(r, 0), MarkColor);
        handle.DrawLine(p + new Vector2(r, 0), p + new Vector2(0, r), MarkColor);
        handle.DrawLine(p + new Vector2(0, r), p + new Vector2(-r, 0), MarkColor);
        handle.DrawLine(p + new Vector2(-r, 0), p + new Vector2(0, -r), MarkColor);
    }

    /// <summary>Своя техника: рамка цвета стороны, внутри — знак типа (гусеницы, колёса, лодка).</summary>
    private void DrawOwnVehicle(DrawingHandleScreen handle, Vector2 p, DHTacticalMarker marker)
    {
        var color = FactionColor(marker.Owner);
        var half = (DHVehicleMapIcon) marker.Icon == DHVehicleMapIcon.Light ? new Vector2(6, 4) : new Vector2(8, 5);
        var box = new UIBox2(p - half, p + half);
        handle.DrawRect(box, Color.Black.WithAlpha(0.55f));
        handle.DrawRect(box, color, false);

        switch ((DHVehicleMapIcon) marker.Icon)
        {
            case DHVehicleMapIcon.Tank:
                // Гусеницы: вытянутый овал; ствол вперёд.
                handle.DrawLine(p + new Vector2(-5, -2), p + new Vector2(5, -2), color);
                handle.DrawLine(p + new Vector2(-5, 2), p + new Vector2(5, 2), color);
                handle.DrawLine(p + new Vector2(-5, -2), p + new Vector2(-6, 0), color);
                handle.DrawLine(p + new Vector2(-6, 0), p + new Vector2(-5, 2), color);
                handle.DrawLine(p + new Vector2(5, -2), p + new Vector2(6, 0), color);
                handle.DrawLine(p + new Vector2(6, 0), p + new Vector2(5, 2), color);
                handle.DrawLine(p + new Vector2(0, -5), p + new Vector2(0, -9), color);
                break;
            case DHVehicleMapIcon.Apc:
                // БТР: гусеницы/колёса и диагональ пехоты.
                handle.DrawLine(p + new Vector2(-5, 2), p + new Vector2(5, 2), color);
                handle.DrawLine(p + new Vector2(-7, -4), p + new Vector2(7, 4), color);
                break;
            case DHVehicleMapIcon.Truck:
            case DHVehicleMapIcon.Light:
                // Колёсная: две точки-колеса.
                handle.DrawCircle(p + new Vector2(-3, 1), 1.6f, color);
                handle.DrawCircle(p + new Vector2(3, 1), 1.6f, color);
                break;
            case DHVehicleMapIcon.Boat:
                handle.DrawLine(p + new Vector2(-5, -1), p + new Vector2(0, 3), color);
                handle.DrawLine(p + new Vector2(0, 3), p + new Vector2(5, -1), color);
                break;
        }

        if (_zoom >= 1.5f)
            handle.DrawString(_font, p + new Vector2(half.X + 3, -6), marker.Name, color);
    }

    /// <summary>Свой штурмовик: корпус (атмосферная текстура) по курсу в кольце.</summary>
    private void DrawAircraft(DrawingHandleScreen handle, Vector2 p, DHTacticalMarker marker)
    {
        var color = FactionColor(marker.Owner);
        handle.DrawCircle(p, 11f, color.WithAlpha(0.45f), false);
        if (_aircraftAtmosphere != null)
        {
            var half = new Vector2(10f, 10f);
            handle.DrawTextureRect(_aircraftAtmosphere, new UIBox2(p - half, p + half), color);
        }
        else
        {
            // Курс в мировых координатах (Y вверх) → экран (Y вниз).
            var dir = new Vector2(MathF.Cos(marker.Rotation), -MathF.Sin(marker.Rotation));
            var side = new Vector2(-dir.Y, dir.X);
            var nose = p + dir * 9f;
            var left = p - dir * 6f + side * 6f;
            var right = p - dir * 6f - side * 6f;
            handle.DrawLine(nose, left, color);
            handle.DrawLine(left, p - dir * 2f, color);
            handle.DrawLine(p - dir * 2f, right, color);
            handle.DrawLine(right, nose, color);
        }

        handle.DrawString(_font, p + new Vector2(13, -6), marker.Name, color);
    }

    private Color FactionColor(DHAssaultFaction? faction)
    {
        return faction switch
        {
            DHAssaultFaction.Republic => RepublicColor,
            DHAssaultFaction.Empire => EmpireColor,
            _ => NeutralColor,
        };
    }

    /// <summary>Карта показанного уровня.</summary>
    public NetEntity? SelectedMap()
    {
        if (_state == null)
            return null;

        foreach (var level in _state.Levels)
        {
            if (level.Level == SelectedLevel)
                return level.Map;
        }

        return _state.TacticalMap;
    }

    private void EnsureView(DHTacticalLayer ground)
    {
        if (_zoom > 0f || PixelSize.X <= 0)
            return;

        _zoom = MathF.Min(PixelSize.X / (float) ground.Width, PixelSize.Y / (float) ground.Height);
        _center = new Vector2(ground.Left + ground.Width / 2f, ground.Bottom + ground.Height / 2f);
    }

    private void DrawLayer(DrawingHandleScreen handle, DHTacticalLayer layer, Color modulate)
    {
        var topLeft = ToPixel(new Vector2(layer.Left, layer.Bottom + layer.Height));
        var size = new Vector2(layer.Width, layer.Height) * _zoom;
        handle.DrawTextureRect(layer.Texture, new UIBox2(topLeft, topLeft + size), modulate);
    }

    public Vector2 WorldToPixel(Vector2 world) => ToPixel(world);

    /// <summary>Сдвинуть центр карты, не меняя масштаба (слежение за самолётом).</summary>
    public void SetCenter(Vector2 world)
    {
        if (_zoom > 0f && !_dragging)
            _center = world;
    }

    private Vector2 ToPixel(Vector2 world)
    {
        var d = (world - _center) * _zoom;
        return new Vector2(PixelSize.X, PixelSize.Y) / 2f + new Vector2(d.X, -d.Y);
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);
        handle.DrawRect(PixelSizeBox, Color.FromHex("#0b0d0f"));

        var ground = _terrain.Get(_state?.TacticalMap);
        if (ground != null)
            EnsureView(ground);

        if (_pendingCenter is { } pending && _zoom > 0f)
        {
            _center = pending;
            _zoom = MathF.Max(_zoom, _pendingZoom);
            _pendingCenter = null;
        }

        if (ground == null || _zoom <= 0f)
        {
            // Сервер не нашёл поверхности планеты — ждать нечего; иначе местность ещё идёт с сервера.
            var status = _state is { TacticalMap: null } ? "dh-tacmap-no-surface" : "dh-tacmap-loading";
            handle.DrawString(_font, new Vector2(10, 10), Loc.GetString(status), NeutralColor);
            return;
        }

        // Земля — всегда подложкой (на других уровнях притушена), выбранный уровень — поверх.
        if (SelectedLevel == 0)
        {
            DrawLayer(handle, ground, Color.White);
        }
        else
        {
            DrawLayer(handle, ground, Color.White.WithAlpha(0.3f));
            if (_terrain.Get(SelectedMap()) is { } layer)
                DrawLayer(handle, layer, Color.White);
        }

        if (_state == null)
            return;

        // Зоны, РЛС и круги РЭР — под отметками. Зоны захвата и круги РЭР видны на всех уровнях, остальное — на своём.
        foreach (var marker in _state.Markers)
        {
            if (marker.Level != SelectedLevel && marker.Kind is not (DHTacticalMarkerKind.ControlPoint or
                    DHTacticalMarkerKind.ScanSector or DHTacticalMarkerKind.JamZone))
                continue;

            var p = ToPixel(new Vector2(marker.X, marker.Y));
            switch (marker.Kind)
            {
                case DHTacticalMarkerKind.ControlPoint:
                    var color = FactionColor(marker.Owner);
                    handle.DrawCircle(p, marker.Radius * _zoom, color.WithAlpha(0.18f));
                    handle.DrawCircle(p, marker.Radius * _zoom, color, false);
                    handle.DrawRect(new UIBox2(p - new Vector2(4, 4), p + new Vector2(4, 4)), color);
                    handle.DrawString(_font, p + new Vector2(7, -7), marker.Name, color);
                    break;
                case DHTacticalMarkerKind.Radar when marker.Radius > 0f:
                    handle.DrawCircle(p, marker.Radius * _zoom, RadarColor.WithAlpha(0.35f), false);
                    handle.DrawCircle(p, 3f, RadarColor);
                    break;
                case DHTacticalMarkerKind.ScanSector:
                    // Засечённый скан противника: пульсирующий круг цвета противника.
                    var sectorColor = FactionColor(marker.Owner);
                    var pulse = 0.08f + 0.06f * MathF.Sin(DateTime.Now.Millisecond / 1000f * MathF.Tau);
                    handle.DrawCircle(p, marker.Radius * _zoom, sectorColor.WithAlpha(pulse));
                    handle.DrawCircle(p, marker.Radius * _zoom, sectorColor.WithAlpha(0.7f), false);
                    handle.DrawString(_font, p + new Vector2(-20, -marker.Radius * _zoom - 14), marker.Name, sectorColor);
                    break;
                case DHTacticalMarkerKind.JamZone:
                    handle.DrawCircle(p, marker.Radius * _zoom, JamColor.WithAlpha(0.12f));
                    handle.DrawCircle(p, marker.Radius * _zoom, JamColor.WithAlpha(0.6f), false);
                    handle.DrawString(_font, p + new Vector2(-16, -6), marker.Name, JamColor);
                    break;
                case DHTacticalMarkerKind.ScanContact when marker.Radius > 0f:
                    handle.DrawCircle(p, marker.Radius * _zoom, ScanColor.WithAlpha(marker.Stale ? 0.05f : 0.12f));
                    handle.DrawCircle(p, marker.Radius * _zoom, ScanColor.WithAlpha(marker.Stale ? 0.3f : 0.6f), false);
                    break;
            }
        }

        foreach (var marker in _state.Markers)
        {
            if (marker.Level != SelectedLevel &&
                marker.Kind is not (DHTacticalMarkerKind.LandingZone or DHTacticalMarkerKind.Beacon or
                    DHTacticalMarkerKind.Dropship or DHTacticalMarkerKind.Aircraft or DHTacticalMarkerKind.CounterBattery))
                continue;

            var p = ToPixel(new Vector2(marker.X, marker.Y));
            switch (marker.Kind)
            {
                case DHTacticalMarkerKind.LandingZone:
                    handle.DrawRect(new UIBox2(p - new Vector2(5, 5), p + new Vector2(5, 5)), ZoneColor, false);
                    handle.DrawString(_font, p + new Vector2(8, -6), marker.Name, ZoneColor);
                    break;
                case DHTacticalMarkerKind.LaserMark:
                    handle.DrawLine(p - new Vector2(5, 5), p + new Vector2(5, 5), MarkColor);
                    handle.DrawLine(p + new Vector2(-5, 5), p + new Vector2(5, -5), MarkColor);
                    handle.DrawString(_font, p + new Vector2(7, -6), marker.Name, MarkColor);
                    break;
                case DHTacticalMarkerKind.Enemy:
                    // Сейчас не видно — бледный контур там, где видели последний раз.
                    if (marker.Stale)
                    {
                        handle.DrawCircle(p, 4f, FactionColor(marker.Owner).WithAlpha(0.45f), false);
                    }
                    else
                    {
                        handle.DrawCircle(p, 4f, FactionColor(marker.Owner));
                        handle.DrawCircle(p, 4f, Color.Black, false);
                    }

                    if (marker.Lased)
                        DrawLased(handle, p, 8f);
                    break;
                case DHTacticalMarkerKind.EnemyVehicle:
                    // Техника противника: квадрат цвета стороны с подписью.
                    var vehicleColor = FactionColor(marker.Owner);
                    if (marker.Stale)
                    {
                        vehicleColor = vehicleColor.WithAlpha(0.45f);
                        handle.DrawRect(new UIBox2(p - new Vector2(6, 6), p + new Vector2(6, 6)), vehicleColor, false);
                    }
                    else
                    {
                        handle.DrawRect(new UIBox2(p - new Vector2(6, 6), p + new Vector2(6, 6)), vehicleColor);
                        handle.DrawRect(new UIBox2(p - new Vector2(6, 6), p + new Vector2(6, 6)), Color.Black, false);
                    }

                    if (marker.Lased)
                        DrawLased(handle, p, 10f);
                    if (_zoom >= 1.5f)
                        handle.DrawString(_font, p + new Vector2(9, -6), marker.Name, vehicleColor);
                    break;
                case DHTacticalMarkerKind.OwnVehicle:
                    DrawOwnVehicle(handle, p, marker);
                    break;
                case DHTacticalMarkerKind.Aircraft:
                    DrawAircraft(handle, p, marker);
                    break;
                case DHTacticalMarkerKind.DropBeacon:
                    // Маяк сброса: треножник; к нему летит груз — мигающее кольцо.
                    var beaconColor = FactionColor(marker.Owner);
                    handle.DrawLine(p + new Vector2(0, -7), p + new Vector2(-5, 5), beaconColor);
                    handle.DrawLine(p + new Vector2(0, -7), p + new Vector2(5, 5), beaconColor);
                    handle.DrawLine(p + new Vector2(0, -7), p + new Vector2(0, 5), beaconColor);
                    if (marker.Lased && DateTime.Now.Millisecond < 500)
                        handle.DrawCircle(p, 11f, beaconColor, false);
                    handle.DrawString(_font, p + new Vector2(8, -8), marker.Name, beaconColor);
                    break;
                case DHTacticalMarkerKind.CounterBattery:
                    // Засечка: где-то в круге — орудие противника.
                    var batteryColor = FactionColor(marker.Owner);
                    handle.DrawCircle(p, marker.Radius * _zoom, batteryColor.WithAlpha(0.15f));
                    handle.DrawCircle(p, marker.Radius * _zoom, batteryColor, false);
                    handle.DrawLine(p + new Vector2(-5, -5), p + new Vector2(5, 5), batteryColor);
                    handle.DrawLine(p + new Vector2(-5, 5), p + new Vector2(5, -5), batteryColor);
                    handle.DrawString(_font, p + new Vector2(marker.Radius * _zoom * 0.7f + 4f, -6), marker.Name,
                        batteryColor);
                    break;
                case DHTacticalMarkerKind.ScanBlip:
                    // Одиночный боец со скана РЭР.
                    handle.DrawCircle(p, 2.5f, ScanColor.WithAlpha(marker.Stale ? 0.4f : 1f));
                    break;
                case DHTacticalMarkerKind.Bearing:
                    // Карманный сканер: луч от бойца в сторону контакта, длиной ~до него.
                    var bearingColor = FactionColor(marker.Owner);
                    var bearingDir = new Vector2(MathF.Cos(marker.Rotation), -MathF.Sin(marker.Rotation));
                    var bearingLength = MathF.Max(12f, marker.Radius * _zoom);
                    var bearingSide = new Vector2(-bearingDir.Y, bearingDir.X);
                    var bearingTip = p + bearingDir * bearingLength;
                    handle.DrawLine(p, bearingTip, bearingColor.WithAlpha(0.8f));
                    handle.DrawLine(p, bearingTip + bearingSide * bearingLength * 0.25f, bearingColor.WithAlpha(0.3f));
                    handle.DrawLine(p, bearingTip - bearingSide * bearingLength * 0.25f, bearingColor.WithAlpha(0.3f));
                    handle.DrawString(_font, bearingTip + new Vector2(4, -6), marker.Name, bearingColor);
                    break;
                case DHTacticalMarkerKind.AirSignature:
                    DrawSignature(handle, p, marker.Name, FactionColor(marker.Owner));
                    break;
                case DHTacticalMarkerKind.Dropship:
                    // Челнок в воздухе: exterior RSI (атмосфера; space — если Icon!=0 запасной).
                    var shipColor = FactionColor(marker.Owner);
                    handle.DrawCircle(p, 10f, shipColor.WithAlpha(0.5f), false);
                    var dropshipTex = marker.Icon != 0 ? _dropshipSpace : _dropshipAtmosphere;
                    if (dropshipTex != null)
                    {
                        var half = new Vector2(12f, 12f);
                        handle.DrawTextureRect(dropshipTex, new UIBox2(p - half, p + half), shipColor);
                    }
                    else
                    {
                        handle.DrawLine(p + new Vector2(0, -6), p + new Vector2(6, 5), shipColor);
                        handle.DrawLine(p + new Vector2(6, 5), p + new Vector2(-6, 5), shipColor);
                        handle.DrawLine(p + new Vector2(-6, 5), p + new Vector2(0, -6), shipColor);
                    }

                    handle.DrawString(_font, p + new Vector2(11, -6), marker.Name, shipColor);
                    break;
                case DHTacticalMarkerKind.Beacon:
                    // Городской ориентир: флажок и название.
                    handle.DrawLine(p, p + new Vector2(0, -10), BeaconColor);
                    handle.DrawRect(new UIBox2(p + new Vector2(0, -10), p + new Vector2(6, -6)), BeaconColor);
                    handle.DrawCircle(p, 2f, BeaconColor);
                    handle.DrawString(_font, p + new Vector2(8, -10), marker.Name, BeaconColor);
                    break;
                case DHTacticalMarkerKind.ScanContact:
                    // Ромб: отметка скана РЭР (бледная — «последний раз видели здесь»).
                    var contactColor = ScanColor.WithAlpha(marker.Stale ? 0.45f : 1f);
                    handle.DrawLine(p + new Vector2(0, -6), p + new Vector2(6, 0), contactColor);
                    handle.DrawLine(p + new Vector2(6, 0), p + new Vector2(0, 6), contactColor);
                    handle.DrawLine(p + new Vector2(0, 6), p + new Vector2(-6, 0), contactColor);
                    handle.DrawLine(p + new Vector2(-6, 0), p + new Vector2(0, -6), contactColor);
                    handle.DrawString(_font, p + new Vector2(8, -6), marker.Name, contactColor);
                    break;
            }
        }

        foreach (var (position, label) in Signatures)
        {
            DrawSignature(handle, ToPixel(position), label, RepublicColor);
        }

        if (Target is { } target)
        {
            var tp = ToPixel(target);
            handle.DrawCircle(tp, 9f, Color.White, false);
            handle.DrawLine(tp + new Vector2(-13, 0), tp + new Vector2(-5, 0), Color.White);
            handle.DrawLine(tp + new Vector2(5, 0), tp + new Vector2(13, 0), Color.White);
            handle.DrawLine(tp + new Vector2(0, -13), tp + new Vector2(0, -5), Color.White);
            handle.DrawLine(tp + new Vector2(0, 5), tp + new Vector2(0, 13), Color.White);
        }

        if (PathStart is { } pathStart)
        {
            var a = ToPixel(pathStart);
            handle.DrawCircle(a, 5f, MarkColor, false);
            if (PathEnd is { } pathEnd)
            {
                var b = ToPixel(pathEnd);
                handle.DrawLine(a, b, MarkColor);
                var dir = b - a;
                if (dir.LengthSquared() > 1f)
                {
                    dir = Vector2.Normalize(dir);
                    var side = new Vector2(-dir.Y, dir.X);
                    handle.DrawLine(b, b - dir * 10f + side * 5f, MarkColor);
                    handle.DrawLine(b, b - dir * 10f - side * 5f, MarkColor);
                }
            }
        }

        if (Self is { } self)
        {
            var p = ToPixel(self);
            handle.DrawCircle(p, 7f, SelfColor, false);
            if (!SelfElsewhere)
            {
                handle.DrawCircle(p, 4f, SelfColor);
                handle.DrawCircle(p, 4f, Color.Black, false);
            }
        }

        // Свои бойцы.
        var own = FactionColor(_state.Faction);
        foreach (var fighter in _state.Fighters)
        {
            if (!fighter.OnSurface)
                continue;

            var p = ToPixel(new Vector2(fighter.X, fighter.Y));
            // Бойцы отрядов — цветом отряда (решение автора 2026-11-19).
            var alive = own;
            if (fighter.Squad != null && _proto.TryIndex<DHSquadPrototype>(fighter.Squad, out var squad))
                alive = squad.Color;

            var color = fighter.Status switch
            {
                DHOverwatchStatus.Alive => alive,
                DHOverwatchStatus.Critical => ZoneColor,
                _ => Color.Gray,
            };

            // Свои на других уровнях — полым кружком.
            if (fighter.Level != SelectedLevel)
            {
                handle.DrawCircle(p, 3f, color.WithAlpha(0.6f), false);
                continue;
            }

            if (fighter.SquadLeader)
            {
                handle.DrawCircle(p, 4.5f, color);
                handle.DrawCircle(p, 4.5f, Color.White, false);
            }
            else
            {
                handle.DrawCircle(p, 3.5f, color);
            }

            if (_zoom >= 3f)
                handle.DrawString(_font, p + new Vector2(6, -6), fighter.Name, color);
        }

        Overlay?.Invoke(handle);
    }

    /// <summary>Сигнатура РЛС штурмовика: треугольник с подписью.</summary>
    private void DrawSignature(DrawingHandleScreen handle, Vector2 sp, string label, Color color)
    {
        handle.DrawLine(sp + new Vector2(0, -6), sp + new Vector2(6, 5), color);
        handle.DrawLine(sp + new Vector2(6, 5), sp + new Vector2(-6, 5), color);
        handle.DrawLine(sp + new Vector2(-6, 5), sp + new Vector2(0, -6), color);
        if (_zoom >= 1.5f)
            handle.DrawString(_font, sp + new Vector2(8, -6), label, color);
    }

    private Vector2 FromPixel(Vector2 pixel)
    {
        var d = pixel - new Vector2(PixelSize.X, PixelSize.Y) / 2f;
        return _center + new Vector2(d.X, -d.Y) / _zoom;
    }

    protected override void KeyBindDown(GUIBoundKeyEventArgs args)
    {
        base.KeyBindDown(args);
        if (args.Function == EngineKeyFunctions.UIRightClick && _zoom > 0f && OnWorldClick != null)
        {
            OnWorldClick.Invoke(FromPixel(args.RelativePixelPosition));
            args.Handle();
            return;
        }

        if (args.Function == EngineKeyFunctions.UIClick || args.Function == EngineKeyFunctions.Use)
        {
            _dragging = true;
            args.Handle();
        }
    }

    protected override void KeyBindUp(GUIBoundKeyEventArgs args)
    {
        base.KeyBindUp(args);
        if (args.Function == EngineKeyFunctions.UIClick || args.Function == EngineKeyFunctions.Use)
            _dragging = false;
    }

    protected override void MouseMove(GUIMouseMoveEventArgs args)
    {
        base.MouseMove(args);
        if (!_dragging || _zoom <= 0f)
            return;

        var delta = args.Relative * UIScale / _zoom;
        _center -= new Vector2(delta.X, -delta.Y);
    }

    protected override void MouseWheel(GUIMouseWheelEventArgs args)
    {
        base.MouseWheel(args);
        if (_zoom <= 0f)
            return;

        _zoom = Math.Clamp(_zoom * (args.Delta.Y > 0 ? 1.25f : 0.8f), 0.3f, 24f);
        args.Handle();
    }

    /// <summary>Снова уместить всю карту в окно.</summary>
    public void ResetView()
    {
        _zoom = -1f;
    }

    private Vector2? _pendingCenter;

    /// <summary>Навести карту на точку с приближением (приложение «Карты»: «Где я»).</summary>
    public void CenterOn(Vector2 world, float zoom = 4f)
    {
        _pendingCenter = world;
        _pendingZoom = zoom;
    }

    private float _pendingZoom;
}
