using Content.Shared._DarkestHour.Weapons.Impacts;
using Robust.Client.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Maths;

namespace Content.Client._DarkestHour.Effects;

/// <summary>Client-only bursts. A sheet drives all particles of one hit, even on shotguns.</summary>
public sealed partial class DHCombatEffectsSystem : EntitySystem
{
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private PointLightSystem _lights = default!;

    private readonly Queue<EntityUid> _bursts = new();
    private readonly Queue<EntityUid> _marks = new();
    private readonly List<(EntityUid Uid, float Age)> _flashes = new();

    public override void Initialize()
    {
        base.Initialize();
        SubscribeNetworkEvent<DHImpactVisualEvent>(OnImpact);
    }

    public static bool IsBallisticWeapon(string id)
    {
        if (!id.StartsWith("DHWeapon", StringComparison.Ordinal))
            return false;

        var type = id.AsSpan(8);
        return type.StartsWith("Rifle") || type.StartsWith("SMG") || type.StartsWith("Pistol") ||
               type.StartsWith("LMG") || type.StartsWith("Sniper") || type.StartsWith("Shotgun");
    }

    public void Muzzle(EntityUid gun, Angle angle, bool compact)
    {
        var transform = Transform(gun);
        if (transform.MapUid is not { } map)
            return;
        var pos = _transform.GetWorldPosition(transform) + angle.ToVec() * (compact ? 0.27f : 0.36f);
        var coords = _transform.ToCoordinates(transform.GridUid ?? map, new MapCoordinates(pos, transform.MapID));
        Flash(coords, angle);
    }

    public void Flash(EntityCoordinates coords, Angle angle)
    {
        if (_flashes.Count < 12)
        {
            var id = Burst("DHFXFlash", coords, angle);
            _flashes.Add((id, 0));
        }
        Burst("DHFXSmoke", coords, angle);
    }

    private void OnImpact(DHImpactVisualEvent ev)
    {
        var coords = GetCoordinates(ev.Position);
        if (coords.IsValid(EntityManager))
            Impact(coords, ev.Angle, ev.Material, ev.Armor, ev.LeaveMark);
    }

    public void Impact(EntityCoordinates coords, Angle angle, DHImpactMaterial material, bool armor, bool leaveMark)
    {
        var effect = material switch
        {
            DHImpactMaterial.Metal => armor ? "DHFXArmor" : "DHFXMetal",
            DHImpactMaterial.Concrete => "DHFXConcrete",
            DHImpactMaterial.Glass => "DHFXGlass",
            DHImpactMaterial.Wood => "DHFXWood",
            _ => null
        };
        if (effect == null)
            return;

        Burst(effect, coords, angle);
        if (leaveMark && !armor && material is DHImpactMaterial.Metal or DHImpactMaterial.Concrete)
            Burst("DHFXScar", coords, angle, true);
    }

    private EntityUid Burst(string proto, EntityCoordinates coords, Angle angle, bool mark = false)
    {
        var queue = mark ? _marks : _bursts;
        while (queue.Count >= (mark ? 64 : 96))
        {
            var oldest = queue.Dequeue();
            if (!Deleted(oldest))
                QueueDel(oldest);
        }

        var uid = SpawnAttachedTo(proto, coords);
        _transform.SetWorldRotationNoLerp(uid, angle);
        queue.Enqueue(uid);
        return uid;
    }

    public override void FrameUpdate(float frameTime)
    {
        base.FrameUpdate(frameTime);
        for (var i = _flashes.Count - 1; i >= 0; i--)
        {
            var (id, age) = _flashes[i];
            if (!TryComp<PointLightComponent>(id, out var light))
            {
                _flashes.RemoveAt(i);
                continue;
            }

            age += frameTime;
            var power = Math.Clamp(1f - age / 0.10f, 0f, 1f);
            _lights.SetEnergy(id, 4.8f * power * power, light);
            if (power > 0)
                _flashes[i] = (id, age);
            else
                _flashes.RemoveAt(i);
        }
    }
}
