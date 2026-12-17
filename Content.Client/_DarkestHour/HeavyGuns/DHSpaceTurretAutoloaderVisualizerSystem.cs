using Content.Shared._DarkestHour.HeavyGuns;
using Robust.Client.Animations;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;

namespace Content.Client._DarkestHour.HeavyGuns;

/// <summary>
/// Turret autoloader: fill level from ammo count; banal RSI loading flick on load/fire.
/// </summary>
public sealed partial class DHSpaceTurretAutoloaderVisualizerSystem : VisualizerSystem<DHSpaceTurretAmmoCrateComponent>
{
    [Dependency] private AnimationPlayerSystem _animation = default!;

    private const string AnimationKey = "dh-space-turret-autoloader";

    protected override void OnAppearanceChange(
        EntityUid uid,
        DHSpaceTurretAmmoCrateComponent component,
        ref AppearanceChangeEvent args)
    {
        if (args.Sprite is not { } sprite)
            return;

        AppearanceSystem.TryGetData<int>(uid, DHSpaceTurretAutoloaderVisuals.Fill, out var fill, args.Component);
        fill = Math.Clamp(fill, 0, Math.Max(0, component.FillSteps - 1));
        var rest = $"fill_{fill}";

        AppearanceSystem.TryGetData<int>(uid, DHSpaceTurretAutoloaderVisuals.LoadingCycle, out var cycle, args.Component);
        if (cycle > 0)
        {
            PlayLoading(uid, component, rest);
            return;
        }

        if (_animation.HasRunningAnimation(uid, AnimationKey))
            return;

        Entity<SpriteComponent?> ent = (uid, sprite);
        if (SpriteSystem.LayerMapTryGet(ent, component.Layer, out var layer, false))
            SpriteSystem.LayerSetRsiState(ent, layer, rest);
    }

    private void PlayLoading(EntityUid uid, DHSpaceTurretAmmoCrateComponent component, string rest)
    {
        _animation.Stop(uid, AnimationKey);
        var seconds = (float) component.LoadingAnimTime.TotalSeconds;
        var animation = new Animation
        {
            Length = component.LoadingAnimTime + TimeSpan.FromSeconds(0.05),
            AnimationTracks =
            {
                new AnimationTrackSpriteFlick
                {
                    LayerKey = component.Layer,
                    KeyFrames =
                    {
                        new AnimationTrackSpriteFlick.KeyFrame(new RSI.StateId(component.LoadingState), 0f),
                        new AnimationTrackSpriteFlick.KeyFrame(new RSI.StateId(rest), seconds),
                    },
                },
            },
        };

        _animation.Play(uid, animation, AnimationKey);
    }
}
