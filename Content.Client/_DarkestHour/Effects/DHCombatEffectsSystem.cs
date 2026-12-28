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
    private readonly List<(EntityUid Uid, float Age, float Strength)> _flashes = new();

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
        return type.StartsWith("SR") || type.StartsWith("Guard") || type.StartsWith("Rifle") || type.StartsWith("SMG") || type.StartsWith("Pistol") ||
               type.StartsWith("LMG") || type.StartsWith("Sniper") || type.StartsWith("Shotgun");
    }

    public void Muzzle(EntityUid gun, Angle angle, bool compact)
    {
        var transform = Transform(gun);
        if (transform.MapUid is not { } map)
            return;
        var pos = _transform.GetWorldPosition(transform) + angle.ToVec() * (compact ? 0.27f : 0.36f);
        var coords = _transform.ToCoordinates(transform.GridUid ?? map, new MapCoordinates(pos, transform.MapID));
        var id = MetaData(gun).EntityPrototype?.ID ?? string.Empty;
        var heavy = id.StartsWith("DHWeaponSniper", StringComparison.Ordinal) ||
                    id.StartsWith("DHWeaponLMG", StringComparison.Ordinal) ||
                    id is "DHWeaponSR3S" or "DHWeaponSR4" or "DHWeaponGuard17T";
        Flash(coords, angle, compact ? 0.68f : heavy ? 1.24f : 1f);
    }

    public void Flash(EntityCoordinates coords, Angle angle, float strength = 1f)
    {
        if (_flashes.Count < 12)
        {
            var id = Burst("DHFXFlash", coords, angle);
            var light = Comp<PointLightComponent>(id);
            _lights.SetRadius(id, 4.5f * strength, light);
            _lights.SetEnergy(id, 5.6f * strength, light);
            _flashes.Add((id, 0, strength));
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
            var (id, age, strength) = _flashes[i];
            if (!TryComp<PointLightComponent>(id, out var light))
            {
                _flashes.RemoveAt(i);
                continue;
            }

            // Hold the first rendered frame even at low FPS, then cool to amber.
            if (age == 0)
            {
                _flashes[i] = (id, Math.Max(frameTime, 0.001f), strength);
                continue;
            }
            var power = Math.Clamp(1f - age / 0.14f, 0f, 1f);
            if (age >= 0.035f && age - frameTime < 0.035f)
                _lights.SetColor(id, Color.FromHex("#ff9943"), light);
            _lights.SetEnergy(id, 5.6f * strength * power * power, light);
            age += frameTime;
            if (power > 0)
                _flashes[i] = (id, age, strength);
            else
                _flashes.RemoveAt(i);
        }
    }
}
