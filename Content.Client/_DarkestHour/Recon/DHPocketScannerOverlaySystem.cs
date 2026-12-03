using System.Numerics;
using Content.Client._DarkestHour.UI;
using Content.Shared._DarkestHour.Recon;
using Robust.Client.Graphics;
using Robust.Client.Player;
using Robust.Client.ResourceManagement;
using Robust.Shared.Enums;
using Robust.Shared.Timing;

namespace Content.Client._DarkestHour.Recon;

/// <summary>
/// Показание карманного сканера: стрелка у бойца в сторону ближайшего контакта, яркость — сила сигнала, подпись —
/// ~расстояние. Гаснет за пару секунд, до следующего показания.
/// </summary>
public sealed partial class DHPocketScannerOverlaySystem : EntitySystem
{
    [Dependency] private IEyeManager _eye = default!;
    [Dependency] private IOverlayManager _overlays = default!;
    [Dependency] private IPlayerManager _player = default!;
    [Dependency] private IResourceCache _cache = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private SharedTransformSystem _transform = default!;

    private DHPocketScannerOverlay _overlay = default!;

    public override void Initialize()
    {
        base.Initialize();

        _overlay = new DHPocketScannerOverlay(this, DHFonts.Terminal(_cache, 11));
        _overlays.AddOverlay(_overlay);
        SubscribeNetworkEvent<DHPocketScanEvent>(OnScan);
    }

    public override void Shutdown()
    {
        base.Shutdown();
        _overlays.RemoveOverlay(_overlay);
    }

    private void OnScan(DHPocketScanEvent ev)
    {
        _overlay.Reading = ev;
        _overlay.Shown = _timing.RealTime;
    }

    /// <summary>Где на экране свой боец и куда (на экране) смотрит направление.</summary>
    public bool TryGetScreen(Vector2 worldDirection, out Vector2 origin, out Vector2 direction)
    {
        origin = default;
        direction = default;
        if (_player.LocalEntity is not { } local)
            return false;

        var map = _transform.GetMapCoordinates(local);
        var dir = worldDirection.LengthSquared() > 0.0001f ? Vector2.Normalize(worldDirection) : Vector2.UnitY;
        origin = _eye.MapToScreen(map).Position;
        var ahead = _eye.MapToScreen(new Robust.Shared.Map.MapCoordinates(map.Position + dir, map.MapId)).Position;
        direction = ahead - origin;
        if (direction.LengthSquared() < 0.0001f)
            return false;

        direction = Vector2.Normalize(direction);
        return true;
    }

    public TimeSpan Now => _timing.RealTime;
}

public sealed class DHPocketScannerOverlay(DHPocketScannerOverlaySystem system, Font font) : Overlay
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromSeconds(2.5);
    private static readonly Color ContactColor = Color.FromHex("#7fdc6f");
    private static readonly Color AnomalyColor = Color.FromHex("#b98cff");

    public override OverlaySpace Space => OverlaySpace.ScreenSpace;

    public DHPocketScanEvent? Reading;
    public TimeSpan Shown;

    protected override bool BeforeDraw(in OverlayDrawArgs args)
    {
        return Reading != null && system.Now - Shown < Lifetime;
    }

    protected override void Draw(in OverlayDrawArgs args)
    {
        if (Reading is not { } reading || !system.TryGetScreen(reading.Direction, out var origin, out var dir))
            return;

        var fade = 1f - (float) ((system.Now - Shown) / Lifetime);
        var color = (reading.Anomaly ? AnomalyColor : ContactColor)
            .WithAlpha(Math.Clamp(fade * (0.35f + 0.65f * reading.Strength), 0f, 1f));

        var handle = args.ScreenHandle;
        var side = new Vector2(-dir.Y, dir.X);
        var start = origin + dir * 42f;
        var tip = origin + dir * (58f + 14f * reading.Strength);
        handle.DrawLine(start, tip, color);
        handle.DrawLine(tip, tip - dir * 9f + side * 6f, color);
        handle.DrawLine(tip, tip - dir * 9f - side * 6f, color);

        // Сила сигнала — штрихи поперёк стрелки.
        var bars = 1 + (int) MathF.Round(reading.Strength * 3f);
        for (var i = 0; i < bars; i++)
        {
            var at = start + dir * (4f + i * 4f);
            handle.DrawLine(at - side * 3f, at + side * 3f, color);
        }

        var label = reading.Anomaly
            ? Loc.GetString("dh-pocket-scanner-anomaly", ("distance", reading.Distance))
            : Loc.GetString("dh-pocket-scanner-contact", ("distance", reading.Distance));
        handle.DrawString(font, tip + dir * 8f + new Vector2(-12f, -6f), label, color);
    }
}
