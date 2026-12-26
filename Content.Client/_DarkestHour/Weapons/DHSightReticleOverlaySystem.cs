using System.Numerics;
using Content.Shared._DarkestHour.Weapons.Optics;
using Robust.Client.Graphics;
using Robust.Client.Player;
using Robust.Shared.Enums;

namespace Content.Client._DarkestHour.Weapons;

/// <summary>
/// Прицельная сетка в режиме ПТУР / ракетной пусковой (осада P1b). Без тяжёлого scope-mask.
/// </summary>
public sealed partial class DHSightReticleOverlaySystem : EntitySystem
{
    [Dependency] private IOverlayManager _overlays = default!;
    [Dependency] private IPlayerManager _player = default!;

    private DHSightReticleOverlay _overlay = default!;

    public override void Initialize()
    {
        base.Initialize();
        _overlay = new DHSightReticleOverlay(this);
        _overlays.AddOverlay(_overlay);
    }

    public override void Shutdown()
    {
        base.Shutdown();
        _overlays.RemoveOverlay(_overlay);
    }

    public bool TryGetActive(out bool showReticle)
    {
        showReticle = false;
        if (_player.LocalEntity is not { } local ||
            !TryComp<DHSightOperatorComponent>(local, out var op))
        {
            return false;
        }

        showReticle = op.ShowReticle;
        return showReticle;
    }
}

public sealed class DHSightReticleOverlay(DHSightReticleOverlaySystem system) : Overlay
{
    private static readonly Color Cross = Color.FromHex("#c8e6a0").WithAlpha(0.85f);
    private static readonly Color Tick = Color.FromHex("#9cbc70").WithAlpha(0.7f);

    public override OverlaySpace Space => OverlaySpace.ScreenSpace;

    protected override bool BeforeDraw(in OverlayDrawArgs args)
    {
        return system.TryGetActive(out _);
    }

    protected override void Draw(in OverlayDrawArgs args)
    {
        if (!system.TryGetActive(out _))
            return;

        var handle = args.ScreenHandle;
        var center = args.ViewportBounds.Center;
        var scale = Math.Clamp(args.ViewportBounds.Height / 900f, 1f, 2f);
        var arm = 26f * scale;
        var gap = 6f * scale;

        void Stroke(Vector2 from, Vector2 to, Color color)
        {
            var offset = from.X == to.X ? Vector2.UnitX : Vector2.UnitY;
            var shadow = Color.Black.WithAlpha(0.65f);
            handle.DrawLine(center + from - offset, center + to - offset, shadow);
            handle.DrawLine(center + from + offset, center + to + offset, shadow);
            handle.DrawLine(center + from, center + to, color);
        }

        // Перекрестье с зазором у центра (как у прицела ПТУР).
        Stroke(new Vector2(-arm, 0), new Vector2(-gap, 0), Cross);
        Stroke(new Vector2(gap, 0), new Vector2(arm, 0), Cross);
        Stroke(new Vector2(0, -arm), new Vector2(0, -gap), Cross);
        Stroke(new Vector2(0, gap), new Vector2(0, arm), Cross);

        // Короткие риски по осям.
        for (var i = 1; i <= 2; i++)
        {
            var d = (6 + i * 7) * scale;
            var tick = (i == 1 ? 3f : 5f) * scale;
            Stroke(new Vector2(-d, -tick), new Vector2(-d, tick), Tick);
            Stroke(new Vector2(d, -tick), new Vector2(d, tick), Tick);
            Stroke(new Vector2(-tick, -d), new Vector2(tick, -d), Tick);
            Stroke(new Vector2(-tick, d), new Vector2(tick, d), Tick);
        }

        handle.DrawCircle(center, 2.5f * scale, Color.Black.WithAlpha(0.7f));
        handle.DrawCircle(center, 1.4f * scale, Cross);
    }
}
