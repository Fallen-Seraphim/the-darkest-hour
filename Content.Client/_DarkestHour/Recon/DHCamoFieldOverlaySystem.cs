using System.Numerics;
using Content.Shared._DarkestHour.Recon;
using Robust.Client.Graphics;
using Robust.Client.Player;
using Robust.Shared.Enums;
using Robust.Shared.Timing;

namespace Content.Client._DarkestHour.Recon;

/// <summary>
/// Граница работающего маскировочного поля (решение 2026-12-03): вблизи видна рябь воздуха — дрожащие кольца по
/// радиусу поля. Издалека (дальше ~6 м от границы) не видна. Глушилка ряби не даёт.
/// </summary>
public sealed partial class DHCamoFieldOverlaySystem : EntitySystem
{
    [Dependency] private IOverlayManager _overlays = default!;
    [Dependency] private IPlayerManager _player = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private SharedTransformSystem _transform = default!;

    private DHCamoFieldOverlay _overlay = default!;

    public override void Initialize()
    {
        base.Initialize();
        _overlay = new DHCamoFieldOverlay(this);
        _overlays.AddOverlay(_overlay);
    }

    public override void Shutdown()
    {
        base.Shutdown();
        _overlays.RemoveOverlay(_overlay);
    }

    /// <summary>Видимость границы с расстояния до неё.</summary>
    private const float VisibleRange = 6f;

    public void Draw(DrawingHandleWorld handle, Robust.Shared.Map.MapId map)
    {
        if (_player.LocalEntity is not { } local)
            return;

        var localXform = Transform(local);
        if (localXform.MapID != map)
            return;

        var me = _transform.GetWorldPosition(localXform);
        var time = (float) _timing.RealTime.TotalSeconds;

        var query = EntityQueryEnumerator<DHCamoFieldGeneratorComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var field, out var xform))
        {
            if (!field.Active || !field.Deployed || field.Jammer || field.BreachedUntil != null || xform.MapID != map)
                continue;

            var center = _transform.GetWorldPosition(xform);
            var edge = MathF.Abs(Vector2.Distance(center, me) - field.Radius);
            if (edge > VisibleRange)
                continue;

            var fade = 1f - edge / VisibleRange;
            var phase = uid.Id * 0.7f;
            for (var i = 0; i < 3; i++)
            {
                var wobble = 0.12f * MathF.Sin(time * (2.3f + i * 0.9f) + phase + i * 2.1f);
                var alpha = fade * (0.10f + 0.05f * MathF.Sin(time * 3.1f + phase + i));
                handle.DrawCircle(center, field.Radius + wobble - i * 0.15f,
                    Color.FromHex("#d8e8c8").WithAlpha(Math.Clamp(alpha, 0f, 1f)), false);
            }
        }
    }
}

public sealed class DHCamoFieldOverlay(DHCamoFieldOverlaySystem system) : Overlay
{
    public override OverlaySpace Space => OverlaySpace.WorldSpace;

    protected override void Draw(in OverlayDrawArgs args)
    {
        system.Draw(args.WorldHandle, args.MapId);
    }
}
