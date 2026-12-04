using System.Numerics;
using Content.Server._DarkestHour.Assault;
using Content.Server._DarkestHour.Carrier;
using Content.Server._DarkestHour.HeavyGuns;
using Content.Shared._DarkestHour.Assault;
using Content.Shared._DarkestHour.Carrier;
using Content.Shared._DarkestHour.HeavyGuns;
using Content.Shared._DarkestHour.Recon;
using Content.Shared._DarkestHour.Levels;
using Content.Shared._DarkestHour.Vehicles;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.Weapons.Ranged.Components;
using Content.Shared.Weapons.Ranged.Systems;
using Robust.Shared.Map;
using Robust.Shared.Physics.Components;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Server._DarkestHour.Recon;

/// <summary>Выстрел миномёта или полевого орудия (для контрбатарейной засечки и маскировочного поля).</summary>
public sealed class DHArtilleryFiredEvent : EntityEventArgs
{
    public readonly EntityUid Gun;
    public readonly DHAssaultFaction? Faction;

    public DHArtilleryFiredEvent(EntityUid gun, DHAssaultFaction? faction)
    {
        Gun = gun;
        Faction = faction;
    }
}

/// <summary>
/// Персональная маскировка (модуль маскировки брони): пока висит, носитель скрыт от приборов. Ставит и снимает система
/// модуля; выстрел раскрывает на <see cref="RevealTime"/>.
/// </summary>
[RegisterComponent]
public sealed partial class DHCamoCloakedComponent : Component
{
    [DataField]
    public TimeSpan RevealTime = TimeSpan.FromSeconds(5);
}

/// <summary>
/// Скрытность от приборов и контрбатарейная засечка (решения автора 2026-11-19 и 2026-12-03).
/// <list type="bullet">
/// <item>в работающем маскировочном поле (своего и соседних Z-уровней) бойцы, техника и орудия скрыты от приборов
/// (<see cref="DHCamoHiddenComponent"/>); пехота внутри ходит свободно, а выстрел выдаёт стрелка на ~15 с, движение
/// техники — пока едет и ~15 с после; пробитое поле не прячет;</item>
/// <item>модуль маскировки брони (<see cref="DHCamoCloakedComponent"/>) прячет носителя; выстрел раскрывает на ~5 с;</item>
/// <item>огонь миномёта или полевого орудия засекается противником: вне поля — с первого выстрела, в поле — со
/// второго подряд. Отметка — круг радиусом ~5 клеток, где-то в нём орудие; держится 30 с, новые выстрелы её
/// обновляют. Республика засекает через РЛС (пока та работает), Империя — штабом авианосца (пока мостик цел).</item>
/// </list>
/// </summary>
public sealed partial class DHConcealmentSystem : EntitySystem
{
    [Dependency] private DHAssaultRuleSystem _assault = default!;
    [Dependency] private DHCarrierDamageSystem _carrierDamage = default!;
    [Dependency] private DHCamoFieldSystem _fields = default!;
    [Dependency] private DHElectronicWarfareSystem _ew = default!;
    [Dependency] private DHHeavyGunSystem _guns = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private Content.Shared.Hands.EntitySystems.SharedHandsSystem _hands = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private DHZLevelSystem _zLevels = default!;

    /// <summary>Радиус круга засечки, клеток.</summary>
    public const float CounterBatteryRadius = 5f;

    private static readonly TimeSpan CounterBatteryLifetime = TimeSpan.FromSeconds(30);

    /// <summary>Выстрелы одного орудия считаются серией, если между ними не больше этого.</summary>
    private static readonly TimeSpan SeriesGap = TimeSpan.FromSeconds(60);

    /// <summary>Сколько выдаёт выстрел или движение техники в поле.</summary>
    private static readonly TimeSpan RevealTime = TimeSpan.FromSeconds(15);

    /// <summary>Скорость, с которой орудие или машина считаются движущимися, м/с.</summary>
    private const float MovingSpeed = 0.2f;

    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(1);
    private TimeSpan _nextUpdate;

    private readonly Dictionary<EntityUid, (int Shots, TimeSpan Last)> _series = new();
    private readonly Dictionary<EntityUid, TimeSpan> _revealedUntil = new();
    private readonly List<CounterBatteryMark> _marks = new();
    private readonly HashSet<EntityUid> _hidden = new();

    /// <summary>С какого момента боец с пассивом снайпера стоит неподвижно и не стреляет.</summary>
    private readonly Dictionary<EntityUid, TimeSpan> _stillSince = new();
    private readonly List<EntityUid> _toRemove = new();

    public sealed class CounterBatteryMark
    {
        /// <summary>Сторона, которая засекла (ей и показывается).</summary>
        public DHAssaultFaction Detector;

        public EntityUid Gun;
        public EntityUid? Map;
        public Vector2 Center;
        public TimeSpan Until;
    }

    /// <summary>Действующие засечки.</summary>
    public IReadOnlyList<CounterBatteryMark> Marks => _marks;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<DHArtilleryFiredEvent>(OnArtilleryFired);
    }

    #region Поле и маскировка

    /// <summary>Раскрыть на время (выстрел, движение): поле и модуль маскировки его не прячут.</summary>
    public void Reveal(EntityUid uid, TimeSpan time)
    {
        var until = _timing.CurTime + time;
        if (!_revealedUntil.TryGetValue(uid, out var current) || current < until)
            _revealedUntil[uid] = until;

        if (HasComp<DHCamoHiddenComponent>(uid))
            RemComp<DHCamoHiddenComponent>(uid);
    }

    private bool Revealed(EntityUid uid, TimeSpan now)
    {
        return _revealedUntil.TryGetValue(uid, out var until) && until > now;
    }

    /// <summary>Стоит ли сущность в работающем (непробитом) маскировочном поле.</summary>
    public bool InField(EntityUid uid)
    {
        return InField(Transform(uid));
    }

    private bool InField(TransformComponent xform)
    {
        if (_fields.Fields.Count == 0 || _ew.Ground(xform.MapUid) is not { } ground)
            return false;

        var level = _zLevels.TryGetLevel(xform.MapUid, out var z) ? z.Level : 0;
        return _fields.Covering(ground, level, _transform.GetWorldPosition(xform)) != null;
    }

    public void HandleGunShot(Entity<GunComponent> ent, ref GunShotEvent args)
    {
        // Выстрел выдаёт стрелка: в поле — на ~15 с, с модулем маскировки — на его время.
        var user = args.User;
        if (!user.IsValid() || !Exists(user))
            return;

        if (TryComp<DHCamoCloakedComponent>(user, out var cloak) && !InField(user))
            Reveal(user, cloak.RevealTime);
        else if (HasComp<DHCamoHiddenComponent>(user) || HasComp<DHCamoCloakedComponent>(user) || InField(user))
            Reveal(user, RevealTime);
    }

    private void UpdateHidden(TimeSpan now)
    {
        _hidden.Clear();

        if (_fields.Fields.Count > 0)
        {
            var mobs = EntityQueryEnumerator<MobStateComponent, TransformComponent>();
            while (mobs.MoveNext(out var uid, out var mob, out var xform))
            {
                if (_mobState.IsAlive(uid, mob) && !Revealed(uid, now) && InField(xform))
                    _hidden.Add(uid);
            }
        }

        var vehicles = EntityQueryEnumerator<DHVehicleComponent, TransformComponent>();
        while (vehicles.MoveNext(out var uid, out var vehicle, out var xform))
        {
            var active = TryComp<DHGridDriveComponent>(uid, out var drive) && drive.IsMoving || Moving(uid);
            foreach (var weapon in vehicle.WeaponEntities.Values)
            {
                if (TryComp<GunComponent>(weapon, out var gun) && gun.NextFire > now - RevealTime)
                    active = true;
            }

            if (active)
                _revealedUntil[uid] = now + RevealTime;

            if (!Revealed(uid, now) && InField(xform))
                _hidden.Add(uid);
        }

        var guns = EntityQueryEnumerator<DHScanTargetComponent, TransformComponent>();
        while (guns.MoveNext(out var uid, out var target, out var xform))
        {
            if (target.AlwaysVisible || HasComp<DHVehicleComponent>(uid))
                continue;

            if (Moving(uid))
                _revealedUntil[uid] = now + RevealTime;

            if (!Revealed(uid, now) && InField(xform))
                _hidden.Add(uid);
        }

        // Пассив снайпера (решение автора 2026-12-04): замер на несколько секунд и не стреляет — скрыт, как под
        // маскировкой. Шаг или выстрел — отсчёт заново; после выстрела ещё и раскрыт (HandleGunShot).
        var snipers = EntityQueryEnumerator<Content.Shared._DarkestHour.Roles.DHFieldRoleComponent>();
        while (snipers.MoveNext(out var uid, out var role))
        {
            if (role.StillConcealDelay <= 0f)
                continue;

            var fired = false;
            foreach (var held in _hands.EnumerateHeld(uid))
            {
                if (TryComp<GunComponent>(held, out var heldGun) && heldGun.NextFire > now - RevealTime)
                    fired = true;
            }

            if (fired || Moving(uid) || !_mobState.IsAlive(uid) || !_stillSince.TryGetValue(uid, out var since))
            {
                _stillSince[uid] = now;
                continue;
            }

            if (now - since >= TimeSpan.FromSeconds(role.StillConcealDelay) && !Revealed(uid, now))
                _hidden.Add(uid);
        }

        _toRemove.Clear();
        foreach (var uid in _stillSince.Keys)
        {
            if (TerminatingOrDeleted(uid))
                _toRemove.Add(uid);
        }

        foreach (var uid in _toRemove)
        {
            _stillSince.Remove(uid);
        }

        var cloaked = EntityQueryEnumerator<DHCamoCloakedComponent>();
        while (cloaked.MoveNext(out var uid, out _))
        {
            if (!Revealed(uid, now) && _mobState.IsAlive(uid))
                _hidden.Add(uid);
        }

        _toRemove.Clear();
        var current = EntityQueryEnumerator<DHCamoHiddenComponent>();
        while (current.MoveNext(out var uid, out _))
        {
            if (!_hidden.Contains(uid))
                _toRemove.Add(uid);
        }

        foreach (var uid in _toRemove)
        {
            RemComp<DHCamoHiddenComponent>(uid);
        }

        foreach (var uid in _hidden)
        {
            EnsureComp<DHCamoHiddenComponent>(uid);
        }

        _toRemove.Clear();
        foreach (var (uid, until) in _revealedUntil)
        {
            if (until <= now || TerminatingOrDeleted(uid))
                _toRemove.Add(uid);
        }

        foreach (var uid in _toRemove)
        {
            _revealedUntil.Remove(uid);
        }
    }

    private bool Moving(EntityUid uid)
    {
        return TryComp<PhysicsComponent>(uid, out var physics) && physics.LinearVelocity.Length() > MovingSpeed;
    }

    #endregion

    #region Контрбатарейная засечка

    private void OnArtilleryFired(DHArtilleryFiredEvent ev)
    {
        var now = _timing.CurTime;
        var gun = ev.Gun;
        Reveal(gun, RevealTime);

        if (ev.Faction is not { } shooter)
            return;

        var shots = _series.TryGetValue(gun, out var previous) && now - previous.Last <= SeriesGap
            ? previous.Shots + 1
            : 1;
        _series[gun] = (shots, now);

        var xform = Transform(gun);
        var position = _transform.GetWorldPosition(xform);
        if (shots < (InField(xform) ? 2 : 1))
            return;

        var detector = shooter == DHAssaultFaction.Empire ? DHAssaultFaction.Republic : DHAssaultFaction.Empire;
        if (!CanDetect(detector))
            return;

        foreach (var mark in _marks)
        {
            if (mark.Gun != gun || mark.Detector != detector)
                continue;

            mark.Until = now + CounterBatteryLifetime;
            return;
        }

        // Центр круга — со сдвигом, но так, чтобы орудие оставалось внутри.
        var center = position + _random.NextAngle().ToVec() * _random.NextFloat(0f, CounterBatteryRadius * 0.8f);
        _marks.Add(new CounterBatteryMark
        {
            Detector = detector,
            Gun = gun,
            Map = xform.MapUid,
            Center = center,
            Until = now + CounterBatteryLifetime,
        });

        _assault.AnnounceToFaction(detector, Loc.GetString("dh-counter-battery-sender"),
            Loc.GetString("dh-counter-battery-announce", ("x", (int) MathF.Round(center.X)),
                ("y", (int) MathF.Round(center.Y)), ("radius", (int) CounterBatteryRadius)));
    }

    /// <summary>
    /// Может ли сторона засекать огонь: Республика — пока работает её РЛС (точка РЛС, питание), Империя — пока цел
    /// мостик и штаб авианосца.
    /// </summary>
    public bool CanDetect(DHAssaultFaction faction)
    {
        if (faction == DHAssaultFaction.Republic)
        {
            var radars = EntityQueryEnumerator<DHRadarComponent>();
            while (radars.MoveNext(out var uid, out var radar))
            {
                if (radar.Faction == DHAssaultFaction.Republic && _guns.RadarWorking(uid, radar))
                    return true;
            }

            return false;
        }

        var found = false;
        var carriers = EntityQueryEnumerator<DHCarrierCompartmentsComponent>();
        while (carriers.MoveNext(out var grid, out _))
        {
            found = true;
            if (!_carrierDamage.Damaged(grid, DHCarrierCompartmentKind.Bridge))
                return true;
        }

        return !found;
    }

    #endregion

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var now = _timing.CurTime;
        if (now < _nextUpdate)
            return;

        _nextUpdate = now + Interval;
        _marks.RemoveAll(m => m.Until <= now);

        var stale = new List<EntityUid>();
        foreach (var (gun, series) in _series)
        {
            if (now - series.Last > SeriesGap || TerminatingOrDeleted(gun))
                stale.Add(gun);
        }

        foreach (var gun in stale)
        {
            _series.Remove(gun);
        }

        UpdateHidden(now);
    }
}
