using Content.Shared._DarkestHour.Rastar;
using Content.Shared.Eye;

namespace Content.Server._DarkestHour.Rastar;

public sealed partial class DHRastarSystem
{
    private void InitializeVisibility()
    {
        SubscribeLocalEvent<DHRastarStrickenComponent, ComponentStartup>(OnStrickenVisibilityChanged);
        SubscribeLocalEvent<DHRastarStrickenComponent, ComponentShutdown>(OnStrickenVisibilityChanged);
        SubscribeLocalEvent<DHRastarStrickenComponent, GetVisMaskEvent>(OnStrickenVisMask);
        SubscribeLocalEvent<DHRastarMindComponent, ComponentShutdown>(OnMindVisibilityShutdown);
        SubscribeLocalEvent<DHRastarMindComponent, GetVisMaskEvent>(OnMindVisMask);
    }

    private void OnStrickenVisibilityChanged(Entity<DHRastarStrickenComponent> ent, ref ComponentStartup args)
        => _eye.RefreshVisibilityMask(ent.Owner);

    private void OnStrickenVisibilityChanged(Entity<DHRastarStrickenComponent> ent, ref ComponentShutdown args)
        => _eye.RefreshVisibilityMask(ent.Owner);

    private void OnMindVisibilityShutdown(Entity<DHRastarMindComponent> ent, ref ComponentShutdown args)
    {
        _pendingBuildTargets.Remove(ent.Owner);
        _eye.RefreshVisibilityMask(ent.Owner);
    }

    private void OnStrickenVisMask(Entity<DHRastarStrickenComponent> ent, ref GetVisMaskEvent args)
    {
        if (ent.Comp.LifeStage <= ComponentLifeStage.Running)
            args.VisibilityMask |= (int) VisibilityFlags.RastarMind;
    }

    private void OnMindVisMask(Entity<DHRastarMindComponent> ent, ref GetVisMaskEvent args)
    {
        if (ent.Comp.LifeStage <= ComponentLifeStage.Running)
            args.VisibilityMask |= (int) VisibilityFlags.RastarMind;
    }
}
