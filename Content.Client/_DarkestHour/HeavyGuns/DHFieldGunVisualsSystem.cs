using System.Numerics;
using Content.Shared._DarkestHour.HeavyGuns;
using Robust.Client.GameObjects;
using Robust.Shared.Timing;

namespace Content.Client._DarkestHour.HeavyGuns;

/// <summary>
/// Вид пехотной пушки (решение автора 2026-12-03): ствол — отдельный слой, поворачивается по горизонтальной наводке
/// и укорачивается с углом возвышения (вид сверху); при выстреле — вспышка у дульного тормоза и откат ствола.
/// Лафет: боевое положение (станины разведены), походное (сведены), разбитое колесо. Разбитый ствол — свой спрайт.
/// </summary>
public sealed partial class DHFieldGunVisualsSystem : EntitySystem
{
    [Dependency] private SpriteSystem _sprite = default!;
    [Dependency] private IGameTiming _timing = default!;

    /// <summary>Откат ствола и его возврат, с.</summary>
    private const float RecoilTime = 0.4f;

    /// <summary>На сколько ствол уходит назад при выстреле, клеток.</summary>
    private const float RecoilLength = 0.28f;

    private const float FlashTime = 0.24f;

    public override void FrameUpdate(float frameTime)
    {
        base.FrameUpdate(frameTime);

        var now = _timing.CurTime;
        var query = EntityQueryEnumerator<DHFieldGunComponent, SpriteComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var gun, out var sprite, out var xform))
        {
            Entity<SpriteComponent?> ent = (uid, sprite);

            // Первый показ — без вспышки; дальше каждый новый выстрел перезапускает анимацию.
            if (gun.SeenShots < 0)
            {
                gun.SeenShots = gun.Shots;
            }
            else if (gun.Shots != gun.SeenShots)
            {
                gun.SeenShots = gun.Shots;
                gun.ShotAt = now;
                _sprite.LayerSetAnimationTime(ent, DHFieldGunLayers.Flash, 0f);
            }

            var carriage = gun.WheelBroken ? "broken" : xform.Anchored ? "deployed" : "folded";
            _sprite.LayerSetRsiState(ent, DHFieldGunLayers.Carriage, carriage);
            _sprite.LayerSetRsiState(ent, DHFieldGunLayers.Barrel, gun.BarrelBroken ? "barrel_broken" : "barrel");

            // Вид сверху: чем круче ствол, тем он короче.
            var rotation = Angle.FromDegrees(-gun.Azimuth);
            var foreshorten = MathF.Max(MathF.Cos(MathHelper.DegreesToRadians(gun.Elevation)), 0.35f);
            var scale = new Vector2(1f, foreshorten);

            var since = (float) (now - gun.ShotAt).TotalSeconds;
            var kick = since < RecoilTime ? MathF.Pow(1f - since / RecoilTime, 2f) * RecoilLength * foreshorten : 0f;
            var muzzle = rotation.RotateVec(new Vector2(0f, -1f));

            _sprite.LayerSetRotation(ent, DHFieldGunLayers.Barrel, rotation);
            _sprite.LayerSetScale(ent, DHFieldGunLayers.Barrel, scale);
            _sprite.LayerSetOffset(ent, DHFieldGunLayers.Barrel, -muzzle * kick);

            _sprite.LayerSetRotation(ent, DHFieldGunLayers.Flash, rotation);
            _sprite.LayerSetScale(ent, DHFieldGunLayers.Flash, scale);
            _sprite.LayerSetVisible(ent, DHFieldGunLayers.Flash, since < FlashTime && !gun.BarrelBroken);
        }
    }
}
