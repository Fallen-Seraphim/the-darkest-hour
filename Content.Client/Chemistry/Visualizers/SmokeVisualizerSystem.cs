using Content.Shared.Smoking;
using Robust.Client.GameObjects;

namespace Content.Client.Chemistry.Visualizers;

/// <summary>
/// Ensures entities with <see cref="SmokeVisualsComponent"/> have a color corresponding with their contained reagents.
/// </summary>
public sealed partial class SmokeVisualizerSystem : VisualizerSystem<SmokeVisualsComponent>
{
    [Dependency] private Robust.Shared.Timing.IGameTiming _timing = default!;

    /// <summary>
    /// Syncs the color of the smoke with the color of its contained reagents.
    /// </summary>
    protected override void OnAppearanceChange(EntityUid uid, SmokeVisualsComponent comp, ref AppearanceChangeEvent args)
    {
        if (args.Sprite == null)
            return;
        if (!args.TryGetData<Color>(SmokeVisuals.Color, out var color))
            return;
        SpriteSystem.SetColor((uid, args.Sprite), color);
        if (MetaData(uid).EntityPrototype?.ID is "Smoke" or "WizardSmoke")
        {
            // Adjacent cells should not breathe in lockstep. Keep phase stable on reagent changes.
            var offset = (uint) uid.GetHashCode() * 2654435761u % 3600 * 0.001f;
            SpriteSystem.LayerSetAnimationTime((uid, args.Sprite), 0, (float) (_timing.CurTime.TotalSeconds % 3.78 + offset) % 3.78f);
        }
    }
}
