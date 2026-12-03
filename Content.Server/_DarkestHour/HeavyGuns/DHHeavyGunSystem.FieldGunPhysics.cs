using System.Linq;
using System.Numerics;
using Content.Shared._DarkestHour.Fortifications;
using Content.Shared._DarkestHour.HeavyGuns;
using Content.Shared._DarkestHour.Structures;
using Content.Shared.Damage.Systems;
using Content.Shared.DoAfter;
using Content.Shared.Interaction;
using Content.Shared.Mobs.Components;
using Content.Shared.Movement.Pulling.Components;
using Content.Shared.Movement.Pulling.Systems;
using Content.Shared.Physics;
using Content.Shared.Popups;
using Content.Shared.Storage.Components;
using Content.Shared.Tools;
using Content.Shared.Tools.Systems;
using Robust.Shared.Audio;
using Robust.Shared.Map;
using Robust.Shared.Physics.Components;
using Robust.Shared.Physics.Events;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;

namespace Content.Server._DarkestHour.HeavyGuns;

/// <summary>
/// Физика пехотных пушек (решение автора 2026-12-03): откат при стрельбе без закрепления, взрывы толкают пушку,
/// стрельба поверх мешков и баррикад у самой пушки, рикошет подкалиберного от брони, поломки узлов и ремонт сваркой,
/// заряжание из ящика рядом, гильзы, дымовой и кумулятивный снаряды.
/// </summary>
public sealed partial class DHHeavyGunSystem
{
    [Dependency] private SharedToolSystem _tool = default!;
    [Dependency] private SharedPhysicsSystem _physics = default!;
    [Dependency] private PullingSystem _pulling = default!;
    [Dependency] private Content.Server._DarkestHour.ControlPoints.DHTacticalMapSystem _tacmap = default!;

    private static readonly ProtoId<ToolQualityPrototype> FieldGunWelding = "Welding";
    private static readonly SoundSpecifier RicochetSound = new SoundPathSpecifier("/Audio/_DarkestHour/Impacts/impact_metal_strike.ogg");
    private static readonly SoundSpecifier PartBreakSound = new SoundPathSpecifier("/Audio/_DarkestHour/Impacts/impact_metal_thud.ogg");
    private static readonly SoundSpecifier CasingSound = new SoundPathSpecifier("/Audio/Weapons/Guns/Casings/shotgun_fall.ogg");
    private const string FieldSmokeCharge = "DHVehicleSmokeCharge";

    /// <summary>Подкалиберный рикошетит, если угол встречи с бронёй (от нормали) больше этого, градусы.</summary>
    private const float RicochetAngle = 68f;

    private void InitializeFieldGunPhysics()
    {
        SubscribeLocalEvent<DHFieldGunComponent, DamageDealtEvent>(OnFieldGunDamaged);
        SubscribeLocalEvent<DHFieldGunComponent, DHFieldGunRepairDoAfterEvent>(OnFieldGunRepaired);
        SubscribeLocalEvent<DHFieldShellProjectileComponent, PreventCollideEvent>(OnFieldShellPreventCollide);
    }

    #region Поломки и ремонт

    private void OnFieldGunDamaged(Entity<DHFieldGunComponent> ent, ref DamageDealtEvent args)
    {
        if (args.Damage.GetTotal() < ent.Comp.PartBreakDamage || !_random.Prob(ent.Comp.PartBreakChance))
            return;

        var intact = new List<DHFieldGunPart>();
        if (!ent.Comp.SightBroken)
            intact.Add(DHFieldGunPart.Sight);
        if (!ent.Comp.WheelBroken)
            intact.Add(DHFieldGunPart.Wheel);
        if (!ent.Comp.BarrelBroken)
            intact.Add(DHFieldGunPart.Barrel);
        if (intact.Count == 0)
            return;

        var part = _random.Pick(intact);
        SetFieldGunPart(ent, part, true);
        _audio.PlayPvs(PartBreakSound, ent);
        _popup.PopupEntity(Loc.GetString("dh-field-gun-part-broken", ("gun", ent.Owner), ("part", PartName(part))), ent,
            PopupType.MediumCaution);

        // Разбитое колесо: кто катил — отпускает.
        if (part == DHFieldGunPart.Wheel && TryComp<PullableComponent>(ent, out var pullable) && pullable.BeingPulled)
            _pulling.TryStopPull(ent, pullable);

        UpdateFieldGunUi(ent);
    }

    private void SetFieldGunPart(Entity<DHFieldGunComponent> ent, DHFieldGunPart part, bool broken)
    {
        switch (part)
        {
            case DHFieldGunPart.Sight:
                ent.Comp.SightBroken = broken;
                break;
            case DHFieldGunPart.Wheel:
                ent.Comp.WheelBroken = broken;
                break;
            case DHFieldGunPart.Barrel:
                ent.Comp.BarrelBroken = broken;
                break;
        }

        Dirty(ent);
    }

    private static IEnumerable<DHFieldGunPart> BrokenParts(DHFieldGunComponent gun)
    {
        // Порядок ремонта: сначала то, без чего не стрелять.
        if (gun.BarrelBroken)
            yield return DHFieldGunPart.Barrel;
        if (gun.SightBroken)
            yield return DHFieldGunPart.Sight;
        if (gun.WheelBroken)
            yield return DHFieldGunPart.Wheel;
    }

    private string PartName(DHFieldGunPart part)
    {
        return Loc.GetString(part switch
        {
            DHFieldGunPart.Sight => "dh-field-gun-part-sight",
            DHFieldGunPart.Wheel => "dh-field-gun-part-wheel",
            _ => "dh-field-gun-part-barrel",
        });
    }

    private List<string> FieldGunFaults(DHFieldGunComponent gun)
    {
        return BrokenParts(gun).Select(PartName).ToList();
    }

    /// <summary>Сварка по пушке: чинит один узел за раз.</summary>
    private bool TryStartFieldGunRepair(Entity<DHFieldGunComponent> ent, InteractUsingEvent args)
    {
        if (!_tool.HasQuality(args.Used, FieldGunWelding))
            return false;

        if (!BrokenParts(ent.Comp).Any())
        {
            _popup.PopupEntity(Loc.GetString("dh-field-gun-repair-nothing"), ent, args.User);
            return true;
        }

        _tool.UseTool(args.Used, args.User, ent, ent.Comp.RepairTime, new[] { FieldGunWelding },
            new DHFieldGunRepairDoAfterEvent(), 5f);
        return true;
    }

    private void OnFieldGunRepaired(Entity<DHFieldGunComponent> ent, ref DHFieldGunRepairDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled)
            return;

        args.Handled = true;
        var broken = BrokenParts(ent.Comp).ToList();
        if (broken.Count == 0)
            return;

        var part = broken[0];
        SetFieldGunPart(ent, part, false);
        _popup.PopupEntity(Loc.GetString("dh-field-gun-part-repaired", ("part", PartName(part))), ent, args.User);
        UpdateFieldGunUi(ent);
    }

    #endregion

    #region Откат, взрывы, гильзы

    /// <summary>Выстрел без закрепления: пушку откатывает назад по стволу.</summary>
    private void FieldGunRecoil(Entity<DHFieldGunComponent> ent, Vector2 direction)
    {
        if (!TryComp<PhysicsComponent>(ent, out var body) || body.Mass <= 0f)
            return;

        // Скорость под трение колёсного лафета: прокатится примерно на RecoilDistance клеток.
        _physics.ApplyLinearImpulse(ent, -direction * body.Mass * ent.Comp.RecoilDistance * 1.2f, body: body);
    }

    /// <summary>Взрыв толкает незакреплённые пушки вокруг.</summary>
    private void PushFieldGuns(MapCoordinates center, float radius, float speed)
    {
        foreach (var gun in _lookup.GetEntitiesInRange<DHFieldGunComponent>(center, radius))
        {
            var xform = Transform(gun);
            if (xform.Anchored || !TryComp<PhysicsComponent>(gun, out var body) || body.Mass <= 0f)
                continue;

            var offset = _transform.GetWorldPosition(xform) - center.Position;
            var distance = offset.Length();
            var dir = distance > 0.05f ? offset / distance : _random.NextAngle().ToVec();
            var falloff = 1f - Math.Clamp(distance / radius, 0f, 1f);
            _physics.ApplyLinearImpulse(gun, dir * body.Mass * speed * falloff, body: body);
        }
    }

    /// <summary>Стреляная гильза: падает у казённика, сбоку.</summary>
    private void DropCasing(Entity<DHFieldGunComponent> ent, Vector2 origin, Vector2 direction, MapId map)
    {
        if (ent.Comp.Casing is not { } casing)
            return;

        var side = new Vector2(-direction.Y, direction.X) * _random.NextFloat(-0.5f, 0.5f);
        var at = origin - direction * _random.NextFloat(0.5f, 0.9f) + side;
        var spawned = Spawn(casing, new MapCoordinates(at, map));
        _transform.SetWorldRotation(spawned, _random.NextAngle());
        _audio.PlayPvs(CasingSound, spawned);
    }

    /// <summary>Дымовой снаряд: завеса в точке падения.</summary>
    private void SmokeScreen(MapCoordinates target, int caliber)
    {
        Spawn(FieldSmokeCharge, target);
        var count = caliber >= 90 ? 4 : 3;
        for (var i = 0; i < count; i++)
        {
            var offset = (_random.NextAngle().ToVec()) * _random.NextFloat(1.5f, 2.5f);
            Spawn(FieldSmokeCharge, new MapCoordinates(target.Position + offset, target.MapId));
        }
    }

    #endregion

    #region Полёт снаряда: мешки у пушки, рикошет

    private void OnFieldShellPreventCollide(Entity<DHFieldShellProjectileComponent> ent, ref PreventCollideEvent args)
    {
        if (args.Cancelled || ent.Comp.Done || !args.OurFixture.Hard)
            return;

        // После рикошета от этой машины снаряд её больше не задевает.
        if (ent.Comp.RicochetFrom == args.OtherEntity)
        {
            args.Cancelled = true;
            return;
        }

        var position = _transform.GetWorldPosition(ent);

        // Ствол выше мешков и баррикад: у самой пушки снаряд проходит над ними.
        if (ent.Comp.Clearance > 0f && Vector2.Distance(position, ent.Comp.Origin) < ent.Comp.Clearance &&
            IsLowObstacle(args.OtherEntity, args.OtherBody, args.OtherFixture.CollisionLayer))
        {
            args.Cancelled = true;
            return;
        }

        if (ent.Comp.Warhead == DHWarhead.ArmorPiercing && !ent.Comp.Ricocheted &&
            TryComp<DHFortifiedComponent>(args.OtherEntity, out var fortified) && fortified.VehicleClass != null &&
            TryRicochet(ent, args.OtherEntity, args.OurBody, position))
        {
            args.Cancelled = true;
        }
    }

    private bool IsLowObstacle(EntityUid other, PhysicsComponent body, int layer)
    {
        if (HasComp<DHBarricadeComponent>(other))
            return true;

        if (HasComp<MobStateComponent>(other) || body.BodyType != Robust.Shared.Physics.BodyType.Static)
            return false;

        // Стены и всё в рост человека — не низкое.
        return (layer & (int) (CollisionGroup.Impassable | CollisionGroup.HighImpassable)) == 0;
    }

    /// <summary>
    /// Угол встречи с бронёй: грань машины — та ось корпуса, вдоль которой снаряд дальше всего от центра. Если снаряд
    /// идёт почти вдоль грани (угол от нормали больше <see cref="RicochetAngle"/>), он отскакивает и теряет скорость.
    /// </summary>
    private bool TryRicochet(Entity<DHFieldShellProjectileComponent> ent, EntityUid vehicle, PhysicsComponent body,
        Vector2 position)
    {
        var velocity = body.LinearVelocity;
        var speed = velocity.Length();
        if (speed < 0.5f)
            return false;

        var (vehiclePos, vehicleRot) = _transform.GetWorldPositionRotation(vehicle);
        var local = (-vehicleRot).RotateVec(position - vehiclePos);
        var normalLocal = MathF.Abs(local.X) > MathF.Abs(local.Y)
            ? new Vector2(MathF.Sign(local.X), 0f)
            : new Vector2(0f, MathF.Sign(local.Y));
        if (normalLocal == Vector2.Zero)
            return false;

        var normal = vehicleRot.RotateVec(normalLocal);
        var flight = velocity / speed;
        var cos = Vector2.Dot(-flight, normal);
        if (cos <= 0f || cos >= MathF.Cos(MathHelper.DegreesToRadians(RicochetAngle)))
            return false;

        var reflected = (flight - 2f * Vector2.Dot(flight, normal) * normal) * speed * 0.6f;
        _physics.SetLinearVelocity(ent, reflected, body: body);
        _transform.SetWorldRotation(ent, reflected.ToWorldAngle());

        ent.Comp.Ricocheted = true;
        ent.Comp.RicochetFrom = vehicle;
        ent.Comp.Origin = position;
        ent.Comp.MaxDistance = 8f;
        ent.Comp.Clearance = 0f;

        _audio.PlayPvs(RicochetSound, vehicle);
        _popup.PopupEntity(Loc.GetString("dh-field-gun-ricochet"), vehicle, PopupType.Medium);
        return true;
    }

    #endregion

    #region Заряжание из ящика

    /// <summary>Снаряды этого калибра в ящиках рядом с пушкой: прототип → снаряды.</summary>
    private Dictionary<string, List<EntityUid>> CrateShells(Entity<DHFieldGunComponent> ent)
    {
        var result = new Dictionary<string, List<EntityUid>>();
        var coords = _transform.GetMapCoordinates(ent);
        foreach (var crate in _lookup.GetEntitiesInRange<EntityStorageComponent>(coords, ent.Comp.CrateRange))
        {
            if (crate.Comp.Contents == null)
                continue;

            foreach (var item in crate.Comp.Contents.ContainedEntities)
            {
                if (!TryComp<DHFieldGunShellComponent>(item, out var shell) || shell.Caliber != ent.Comp.Caliber ||
                    MetaData(item).EntityPrototype is not { } proto)
                {
                    continue;
                }

                if (!result.TryGetValue(proto.ID, out var list))
                    result[proto.ID] = list = new List<EntityUid>();
                list.Add(item);
            }
        }

        return result;
    }

    private List<DHFieldGunCrateEntry> CrateEntries(Entity<DHFieldGunComponent> ent)
    {
        var entries = new List<DHFieldGunCrateEntry>();
        foreach (var (proto, shells) in CrateShells(ent))
        {
            var name = _protoManager.TryIndex<EntityPrototype>(proto, out var p) ? p.Name : proto;
            entries.Add(new DHFieldGunCrateEntry(proto, name, shells.Count));
        }

        entries.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCulture));
        return entries;
    }

    private void OnFieldGunLoadCrate(Entity<DHFieldGunComponent> ent, ref DHFieldGunLoadCrateMessage args)
    {
        var user = args.Actor;
        if (ent.Comp.Loaded != null)
        {
            _popup.PopupEntity(Loc.GetString("dh-field-gun-already-loaded"), ent, user);
            return;
        }

        if (_timing.CurTime < ent.Comp.NextLoad)
        {
            _popup.PopupEntity(Loc.GetString("dh-field-gun-recoiling"), ent, user);
            return;
        }

        if (!CrateShells(ent).TryGetValue(args.Proto, out var shells) || shells.Count == 0)
        {
            _popup.PopupEntity(Loc.GetString("dh-field-gun-crate-empty"), ent, user);
            return;
        }

        // Ящик под рукой: быстрее, чем ходить за снарядом; с помощником у прицела — как обычно.
        var crew = _ui.GetActors(ent.Owner, DHFieldGunUiKey.Key).Any(a => a != user);
        var delay = crew ? ent.Comp.LoadTime : (ent.Comp.LoadTime + ent.Comp.SoloLoadTime) / 2;

        _doAfter.TryStartDoAfter(new DoAfterArgs(EntityManager, user, delay, new DHFieldGunLoadDoAfterEvent(), ent,
            target: ent, used: shells[0])
        {
            BreakOnMove = true,
            NeedHand = false,
            BreakOnHandChange = false,
        });
    }

    #endregion
}
