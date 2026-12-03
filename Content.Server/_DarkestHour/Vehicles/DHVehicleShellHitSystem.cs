using Content.Shared._DarkestHour.Vehicles;
using Content.Shared.Projectiles;
using Robust.Server.Audio;
using Robust.Shared.Audio;
using Robust.Shared.Map;
using Robust.Shared.Timing;

namespace Content.Server._DarkestHour.Vehicles;

/// <summary>
/// Звук попадания по технике — снаружи и в отсеке: тяжёлый снаряд — свой звук (<see cref="DHVehicleShellHitComponent"/>),
/// пули и осколки — звон металла (решение автора 2026-12-03).
/// </summary>
public sealed partial class DHVehicleShellHitSystem : EntitySystem
{
    [Dependency] private AudioSystem _audio = default!;
    [Dependency] private IGameTiming _timing = default!;

    /// <summary>Не чаще раза в полсекунды на машину: очередь не сливается в кашу.</summary>
    private static readonly TimeSpan Cooldown = TimeSpan.FromSeconds(0.5);

    private readonly Dictionary<EntityUid, TimeSpan> _next = new();

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<DHVehicleShellHitComponent, ProjectileHitEvent>(OnHit);
        SubscribeLocalEvent<DHVehicleComponent, Content.Server._DarkestHour.Weapons.DHHitByProjectileEvent>(OnHitByProjectile);
    }

    private static readonly SoundSpecifier MetalSound = new SoundCollectionSpecifier("DHImpactMetal",
        AudioParams.Default.WithVariation(0.08f));

    /// <summary>Пули по одной машине не чаще: очередь звенит, но не сливается.</summary>
    private static readonly TimeSpan MetalCooldown = TimeSpan.FromSeconds(0.12);

    private readonly Dictionary<EntityUid, TimeSpan> _nextMetal = new();

    /// <summary>Пуля или осколок по технике: звон металла снаружи (если его ещё не было) и глухой — в отсеке.</summary>
    private void OnHitByProjectile(Entity<DHVehicleComponent> ent, ref Content.Server._DarkestHour.Weapons.DHHitByProjectileEvent args)
    {
        // Тяжёлый снаряд звучит своим звуком (OnHit).
        if (HasComp<DHVehicleShellHitComponent>(args.Projectile))
        {
            args.Handled = true;
            return;
        }

        var now = _timing.CurTime;
        if (_nextMetal.TryGetValue(ent, out var next) && now < next)
        {
            args.Handled = true;
            return;
        }

        if (_nextMetal.Count > 64)
            _nextMetal.Clear();

        _nextMetal[ent] = now + MetalCooldown;
        if (!args.SoundPlayed)
            _audio.PlayPvs(MetalSound, ent, AudioParams.Default.WithVariation(0.08f).WithMaxDistance(20f));

        if (ent.Comp.InteriorGrid is { } grid && Exists(grid))
        {
            _audio.PlayPvs(MetalSound, new EntityCoordinates(grid, ent.Comp.InteriorEntry),
                AudioParams.Default.WithVariation(0.08f).WithVolume(-4f).WithMaxDistance(15f));
        }

        args.Handled = true;
    }

    private void OnHit(Entity<DHVehicleShellHitComponent> ent, ref ProjectileHitEvent args)
    {
        if (!TryComp<DHVehicleComponent>(args.Target, out var vehicle))
            return;

        var now = _timing.CurTime;
        if (_next.TryGetValue(args.Target, out var next) && now < next)
            return;

        if (_next.Count > 64) // старые машины не копим
            _next.Clear();

        _next[args.Target] = now + Cooldown;
        _audio.PlayPvs(ent.Comp.Sound, args.Target, AudioParams.Default.WithMaxDistance(40f).WithVolume(4f));

        if (vehicle.InteriorGrid is { } grid && Exists(grid))
        {
            _audio.PlayPvs(ent.Comp.Sound, new EntityCoordinates(grid, vehicle.InteriorEntry),
                AudioParams.Default.WithMaxDistance(20f).WithVolume(4f));
        }
    }
}
