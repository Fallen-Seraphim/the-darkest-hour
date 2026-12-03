using Content.Shared._DarkestHour.Levels;
using Content.Shared._DarkestHour.Recon;
using Robust.Client.GameObjects;
using Robust.Client.Player;
using Robust.Shared.Timing;

namespace Content.Client._DarkestHour.Recon;

/// <summary>
/// Скрытые от приборов (маскировочное поле, модуль маскировки брони; решение автора 2026-12-03):
/// <list type="bullet">
/// <item>глазами — мерцающий полупрозрачный силуэт: издалека почти не виден, вблизи (2–3 м) заметен;</item>
/// <item>сверху (пилот на бреющем, челнок над полем боя) — не видны совсем;</item>
/// <item>сам скрытый видит себя полупрозрачным — чтобы знать, что маскировка держится.</item>
/// </list>
/// Клиент не знает, кто «свой», поэтому мерцание видят все.
/// </summary>
public sealed partial class DHCamoHiddenVisualsSystem : EntitySystem
{
    [Dependency] private IPlayerManager _player = default!;
    [Dependency] private SpriteSystem _sprite = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private DHZLevelSystem _zLevels = default!;

    /// <summary>Ближе этого силуэт почти не прячется.</summary>
    private const float NearRange = 1.5f;

    /// <summary>Дальше этого — едва заметная рябь.</summary>
    private const float FarRange = 7f;

    private const float NearAlpha = 0.75f;
    private const float FarAlpha = 0.1f;
    private const float SelfAlpha = 0.5f;

    /// <summary>Что спрятали или сделали полупрозрачным мы (чтобы вернуть только своё).</summary>
    private readonly HashSet<EntityUid> _hidden = new();
    private readonly HashSet<EntityUid> _faded = new();

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<DHCamoHiddenComponent, ComponentShutdown>(OnShutdown);
    }

    private void OnShutdown(Entity<DHCamoHiddenComponent> ent, ref ComponentShutdown args)
    {
        Restore(ent.Owner);
    }

    private void Restore(EntityUid uid)
    {
        if (!TryComp<SpriteComponent>(uid, out var sprite))
        {
            _hidden.Remove(uid);
            _faded.Remove(uid);
            return;
        }

        if (_hidden.Remove(uid))
            _sprite.SetVisible((uid, sprite), true);

        if (_faded.Remove(uid))
            _sprite.SetColor((uid, sprite), sprite.Color.WithAlpha(1f));
    }

    public override void FrameUpdate(float frameTime)
    {
        base.FrameUpdate(frameTime);

        var local = _player.LocalEntity;
        var localXform = local is { } l ? Transform(l) : null;
        var fromAbove = localXform != null && _zLevels.IsAirLevel(localXform.MapID);
        var localPosition = localXform != null ? _transform.GetWorldPosition(localXform) : default;
        var time = (float) _timing.RealTime.TotalSeconds;

        var query = EntityQueryEnumerator<DHCamoHiddenComponent, SpriteComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out _, out var sprite, out var xform))
        {
            if (fromAbove)
            {
                if (!sprite.Visible)
                    continue;

                _sprite.SetVisible((uid, sprite), false);
                _hidden.Add(uid);
                continue;
            }

            if (_hidden.Remove(uid))
                _sprite.SetVisible((uid, sprite), true);

            float alpha;
            if (uid == local)
            {
                alpha = SelfAlpha;
            }
            else if (localXform == null || xform.MapID != localXform.MapID)
            {
                alpha = FarAlpha;
            }
            else
            {
                var distance = (_transform.GetWorldPosition(xform) - localPosition).Length();
                var t = Math.Clamp((distance - NearRange) / (FarRange - NearRange), 0f, 1f);
                alpha = NearAlpha + (FarAlpha - NearAlpha) * t;

                // Рябь: у каждого своя фаза.
                alpha += 0.06f * MathF.Sin(time * 6f + uid.Id * 1.7f);
            }

            _sprite.SetColor((uid, sprite), sprite.Color.WithAlpha(Math.Clamp(alpha, 0.03f, 1f)));
            _faded.Add(uid);
        }
    }
}
