using System.Linq;
using System.Numerics;
using Content.Server._DarkestHour.Assault;
using Content.Server._DarkestHour.Atmos.Fire;
using Content.Server.Atmos.EntitySystems;
using Content.Server.Explosion.EntitySystems;
using Content.Server.Power.Components;
using Content.Shared._DarkestHour.Assault;
using Content.Shared._DarkestHour.Atmos.Fire;
using Content.Shared._DarkestHour.Carrier;
using Content.Shared.Camera;
using Content.Shared.Examine;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction;
using Content.Shared.Light.Components;
using Content.Shared.Mind.Components;
using Content.Shared.Popups;
using Content.Shared.Power.EntitySystems;
using Content.Shared.Stacks;
using Content.Shared.Tools;
using Content.Shared.Tools.Systems;
using Robust.Server.GameObjects;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Map;
using Robust.Server.Physics;
using Robust.Shared.Map.Components;
using Robust.Shared.Physics;
using Robust.Shared.Physics.Components;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Server._DarkestHour.Carrier;

/// <summary>
/// Живучесть авианосца (план осады п. 19, решения автора 2026-11-19; переделка 2026-12-04):
/// <list type="bullet">
/// <item>попадание ПКО (и ПВО) — настоящий взрыв в точке корпуса (его даёт стрелявшая система), плюс здесь: пожар
/// (зажигательные — всегда), иногда вторичные взрывы, выбитые машины и консоли рядом, в энергетике — утечка
/// реактора; корабль трясёт, по кораблю — тревога с названием отсека и что случилось;</item>
/// <item>выбитая машина обесточена и искрит, пока её не починят сваркой (~8 с); утечка реактора фонит и
/// заваривается сваркой с листом стали в руках;</item>
/// <item>пока в энергетике что-то выбито или течёт, по кораблю гаснет свет (аварийный горит);</item>
/// <item>ангар попадания не блокируют: челноки, штурмовик и лифты работают;</item>
/// <item>прочность съедают непотушенные пожары, выбитые машины и утечки.</item>
/// </list>
/// Дыры в корпусе — от самого взрыва; их закрывают надувными стенками с аварийных постов.
/// </summary>
public sealed partial class DHCarrierDamageSystem : EntitySystem
{
    [Dependency] private DHAssaultRuleSystem _assault = default!;
    [Dependency] private AtmosphereSystem _atmos = default!;
    [Dependency] private DHCarrierDecksSystem _decks = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private ExplosionSystem _explosion = default!;
    [Dependency] private DHFireSystem _fire = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private SharedMapSystem _map = default!;
    [Dependency] private SharedPhysicsSystem _physics = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedPowerReceiverSystem _power = default!;
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private SharedCameraRecoilSystem _recoil = default!;
    [Dependency] private SharedStackSystem _stack = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private SharedToolSystem _tool = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private UserInterfaceSystem _ui = default!;

    private const string LeakProto = "DHCarrierBreachReactor";
    private static readonly EntProtoId SparksProto = "EffectSparks";
    private static readonly EntProtoId DebrisProto = "DHRubble";
    private static readonly EntProtoId GirderProto = "Girder";
    private static readonly ProtoId<ToolQualityPrototype> WeldingQuality = "Welding";
    private static readonly ProtoId<StackPrototype> SteelStack = "Steel";
    private static readonly ProtoId<DHFlammableReagentPrototype> ShipFireFuel = "WeldingFuel";
    private static readonly SoundSpecifier AlarmSound = new SoundPathSpecifier("/Audio/Machines/Nuke/angry_beep.ogg");
    private static readonly SoundSpecifier CreakSound = new SoundCollectionSpecifier("MetalSlam");

    /// <summary>Прочность в минуту: выбитая машина, утечка реактора, клетка огня.</summary>
    private const float DamagedDrainPerMinute = 0.25f;
    private const float LeakDrainPerMinute = 0.5f;
    private const float FireDrainPerMinute = 0.2f;

    /// <summary>Пожар от обычного попадания (зажигательное — всегда), утечка в энергетике, вторичный взрыв.</summary>
    private const float FireChance = 0.6f;
    private const float ReactorLeakChance = 0.35f;
    private const float SecondaryChance = 0.35f;

    /// <summary>Машины в таком радиусе от попадания выбивает с таким шансом, не больше стольких.</summary>
    private const float MachineRadius = 3.5f;
    private const float MachineChance = 0.65f;
    private const int MaxMachines = 4;

    /// <summary>Тряска корабля: сколько длится, сила у места попадания и по всему кораблю.</summary>
    private static readonly TimeSpan ShakeTime = TimeSpan.FromSeconds(1.6);
    private const float ShakeNear = 2.2f;
    private const float ShakeFar = 0.8f;
    private const float ShakeNearRange = 20f;

    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(1);
    private TimeSpan _nextUpdate;

    /// <summary>Свет, погашенный из-за энергетики: корпус → лампы, которым вернуть питание.</summary>
    private readonly Dictionary<EntityUid, List<EntityUid>> _darkened = new();

    /// <summary>Отложенные вторичные взрывы.</summary>
    private readonly List<(TimeSpan At, MapCoordinates Point)> _secondary = new();

    /// <summary>Падающие авианосцы: до какого времени и когда следующий взрыв на борту.</summary>
    private readonly Dictionary<EntityUid, (TimeSpan Until, TimeSpan Next)> _falling = new();

    /// <summary>Корпуса, которые раскалываются при падении (их куски расходятся).</summary>
    private readonly HashSet<EntityUid> _wrecking = new();

    /// <summary>Идущая тряска: корабль, до какого времени, точка и сила попадания.</summary>
    private readonly List<(EntityUid Hull, TimeSpan Until, MapCoordinates Point)> _shakes = new();

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<DHCarrierDamagedComponent, InteractUsingEvent>(OnDamagedInteract);
        SubscribeLocalEvent<DHCarrierDamagedComponent, DHCarrierRepairDoAfterEvent>(OnRepaired);
        SubscribeLocalEvent<DHCarrierDamagedComponent, ExaminedEvent>(OnDamagedExamined);
        SubscribeLocalEvent<DHCarrierBreachComponent, InteractUsingEvent>(OnBreachInteract);
        SubscribeLocalEvent<DHCarrierBreachComponent, DHCarrierBreachWeldDoAfterEvent>(OnBreachWelded);
        SubscribeLocalEvent<DHCarrierDamageConsoleComponent, BoundUIOpenedEvent>(OnConsoleOpened);
        SubscribeLocalEvent<GridSplitEvent>(OnGridSplit);
        SubscribeLocalEvent<Content.Shared.GameTicking.RoundRestartCleanupEvent>(_ =>
        {
            _darkened.Clear();
            _secondary.Clear();
            _shakes.Clear();
            _falling.Clear();
            _wrecking.Clear();
        });
    }

    #region Отсеки

    private DHCarrierLayoutPrototype? Layout(EntityUid grid)
    {
        return TryComp<DHCarrierCompartmentsComponent>(grid, out var comp) && _proto.TryIndex(comp.Layout, out var layout)
            ? layout
            : null;
    }

    /// <summary>Отсек, в котором точка грида (локальные координаты).</summary>
    private static DHCarrierCompartment? CompartmentAt(DHCarrierLayoutPrototype layout, Vector2 local)
    {
        foreach (var compartment in layout.Compartments)
        {
            foreach (var box in compartment.Boxes)
            {
                if (box.Contains(local))
                    return compartment;
            }
        }

        return null;
    }

    private DHCarrierCompartmentKind KindOf(EntityUid grid, string compartment)
    {
        if (Layout(grid) is not { } layout)
            return DHCarrierCompartmentKind.None;

        foreach (var c in layout.Compartments)
        {
            if (c.Id == compartment)
                return c.Kind;
        }

        return DHCarrierCompartmentKind.None;
    }

    /// <summary>
    /// В отсеке такого вида на корабле сейчас выбито оборудование или течёт реактор. Смотрятся все уровни
    /// авианосца, к которому относится грид. Ангар — всегда нет: с 2026-12-04 попадания вылеты не блокируют.
    /// </summary>
    public bool Damaged(EntityUid? grid, DHCarrierCompartmentKind kind)
    {
        if (grid == null || kind is DHCarrierCompartmentKind.Hangar or DHCarrierCompartmentKind.None)
            return false;

        var hull = _decks.HullOf(grid.Value);
        var damaged = EntityQueryEnumerator<DHCarrierDamagedComponent>();
        while (damaged.MoveNext(out var uid, out var comp))
        {
            if (!TerminatingOrDeleted(uid) && Exists(comp.Grid) && _decks.HullOf(comp.Grid) == hull &&
                KindOf(comp.Grid, comp.Compartment) == kind)
            {
                return true;
            }
        }

        var leaks = EntityQueryEnumerator<DHCarrierBreachComponent>();
        while (leaks.MoveNext(out var uid, out var comp))
        {
            if (!TerminatingOrDeleted(uid) && Exists(comp.Grid) && _decks.HullOf(comp.Grid) == hull &&
                KindOf(comp.Grid, comp.Compartment) == kind)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Куда пришлось попадание по авианосцу: случайный уровень, вероятность — по числу клеток.</summary>
    public EntityUid PickHitGrid(EntityUid hull)
    {
        var parts = new List<(EntityUid Grid, int Tiles)>();
        var total = 0;
        foreach (var part in _decks.Group(hull))
        {
            // Крыша (без отсеков) не в счёт: попадания идут в палубы с отсеками.
            if (!HasComp<DHCarrierCompartmentsComponent>(part) || !TryComp<MapGridComponent>(part, out var gridComp))
                continue;

            var count = _map.GetAllTiles(part, gridComp).Count();
            parts.Add((part, count));
            total += count;
        }

        if (total <= 0)
            return hull;

        var roll = _random.Next(total);
        foreach (var (part, count) in parts)
        {
            if (roll < count)
                return part;

            roll -= count;
        }

        return hull;
    }

    #endregion

    #region Попадание

    /// <summary>
    /// Попадание по кораблю в мировой точке (сам взрыв даёт стрелявшая система): тряска, пожар, выбитые машины,
    /// утечка реактора, вторичные взрывы, тревога.
    /// </summary>
    public void Hit(EntityUid grid, MapCoordinates point, bool incendiary)
    {
        Shake(_decks.HullOf(grid), point);

        if (!TryComp<MapGridComponent>(grid, out var gridComp))
            return;

        var tile = _map.TileIndicesFor(grid, gridComp, point);
        var spot = FreeTile(grid, gridComp, tile) ?? tile;

        // Пожар: от точки попадания расходится по соседним клеткам.
        var fire = incendiary || _random.Prob(FireChance);
        if (fire)
            SpreadFire(grid, spot, incendiary ? 3 : 2, incendiary ? 0.55f : 0.4f, 60f, 150f);

        // Вторичные взрывы: рвутся баллоны, проводка, боезапас рядом.
        if (_random.Prob(SecondaryChance))
        {
            var count = _random.Next(1, 3);
            for (var i = 0; i < count; i++)
            {
                var offset = _random.NextAngle().ToVec() * _random.NextFloat(1.5f, 4f);
                _secondary.Add((_timing.CurTime + TimeSpan.FromSeconds(_random.NextFloat(1.5f, 5f)),
                    new MapCoordinates(point.Position + offset, point.MapId)));
            }
        }

        var layout = Layout(grid);
        var local = Vector2.Transform(point.Position, _transform.GetInvWorldMatrix(grid));
        var compartment = layout != null ? CompartmentAt(layout, local) : null;

        var machines = compartment != null ? KnockOutMachines(grid, point, compartment.Id) : 0;

        var leak = false;
        if (compartment?.Kind == DHCarrierCompartmentKind.Engineering && _random.Prob(ReactorLeakChance))
        {
            var leakEnt = Spawn(LeakProto, _map.GridTileToLocal(grid, gridComp, spot));
            var leakComp = EnsureComp<DHCarrierBreachComponent>(leakEnt);
            leakComp.Grid = grid;
            leakComp.Compartment = compartment.Id;
            leak = true;
        }

        _audio.PlayPvs(AlarmSound, new EntityCoordinates(grid, local), AudioParams.Default.WithMaxDistance(20f));

        if (compartment == null)
        {
            RefreshLights(_decks.HullOf(grid));
            return;
        }

        var parts = new List<string> { Loc.GetString("dh-carrier-damage-hit", ("compartment", Loc.GetString(compartment.Name))) };
        if (machines > 0)
            parts.Add(Loc.GetString("dh-carrier-damage-hit-machines", ("count", machines)));
        if (leak)
            parts.Add(Loc.GetString("dh-carrier-damage-hit-leak"));
        if (fire)
            parts.Add(Loc.GetString("dh-carrier-damage-hit-fire"));

        _assault.AnnounceToFaction(DHAssaultFaction.Empire, Loc.GetString("dh-carrier-damage-sender"),
            string.Join(" ", parts), AlarmSound);
        RefreshLights(_decks.HullOf(grid));
    }

    /// <summary>Выбить машины и консоли рядом с попаданием: обесточить, пусть искрят до ремонта.</summary>
    private int KnockOutMachines(EntityUid grid, MapCoordinates point, string compartment)
    {
        var candidates = new List<(EntityUid Uid, ApcPowerReceiverComponent Receiver)>();
        foreach (var uid in _lookup.GetEntitiesInRange(point, MachineRadius, LookupFlags.Static))
        {
            if (!TryComp<ApcPowerReceiverComponent>(uid, out var receiver) || HasComp<PoweredLightComponent>(uid) ||
                HasComp<DHCarrierDamagedComponent>(uid) || HasComp<DHCarrierDamageConsoleComponent>(uid))
            {
                continue;
            }

            var xform = Transform(uid);
            if (!xform.Anchored || xform.GridUid != grid)
                continue;

            candidates.Add((uid, receiver));
        }

        _random.Shuffle(candidates);
        var count = 0;
        foreach (var (uid, receiver) in candidates)
        {
            if (count >= MaxMachines)
                break;

            if (!_random.Prob(MachineChance))
                continue;

            var damaged = EnsureComp<DHCarrierDamagedComponent>(uid);
            damaged.Grid = grid;
            damaged.Compartment = compartment;
            damaged.WasDisabled = receiver.PowerDisabled;
            damaged.NextSpark = _timing.CurTime + TimeSpan.FromSeconds(_random.NextFloat(0.5f, 3f));
            _power.SetPowerDisabled(uid, true, receiver);
            Spawn(SparksProto, Transform(uid).Coordinates);
            count++;
        }

        return count;
    }

    /// <summary>Клетка без стены рядом с местом попадания.</summary>
    private Vector2i? FreeTile(EntityUid grid, MapGridComponent gridComp, Vector2i around)
    {
        for (var radius = 0; radius <= 2; radius++)
        {
            for (var dx = -radius; dx <= radius; dx++)
            {
                for (var dy = -radius; dy <= radius; dy++)
                {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != radius)
                        continue;

                    var tile = around + new Vector2i(dx, dy);
                    if (!_map.TryGetTileRef(grid, gridComp, tile, out var tileRef) || tileRef.Tile.IsEmpty)
                        continue;

                    var blocked = false;
                    var anchored = _map.GetAnchoredEntitiesEnumerator(grid, gridComp, tile);
                    while (anchored.MoveNext(out var uid))
                    {
                        if (HasComp<Content.Server.Atmos.Components.AirtightComponent>(uid))
                        {
                            blocked = true;
                            break;
                        }
                    }

                    if (!blocked)
                        return tile;
                }
            }
        }

        return null;
    }

    /// <summary>Корабль трясёт: у места попадания сильнее, по всему кораблю — слабее.</summary>
    public void Shake(EntityUid hull, MapCoordinates point)
    {
        _shakes.Add((hull, _timing.CurTime + ShakeTime, point));
        // Скрежет корпуса слышен по всему кораблю.
        var filter = Filter.Empty().AddWhereAttachedEntity(uid => _decks.OnCarrier(Transform(uid).GridUid, hull));
        _audio.PlayGlobal(CreakSound, filter, true, AudioParams.Default.WithVolume(-4f));
    }

    private void UpdateShakes(TimeSpan now)
    {
        for (var i = _shakes.Count - 1; i >= 0; i--)
        {
            var (hull, until, point) = _shakes[i];
            if (now >= until || !Exists(hull))
            {
                _shakes.RemoveAt(i);
                continue;
            }

            // Затухает к концу.
            var left = (float) ((until - now) / ShakeTime);
            var mobs = EntityQueryEnumerator<MindContainerComponent, TransformComponent>();
            while (mobs.MoveNext(out var uid, out var mind, out var xform))
            {
                if (!mind.HasMind || !_decks.OnCarrier(xform.GridUid, hull))
                    continue;

                var strength = ShakeFar;
                var position = _transform.GetMapCoordinates(uid, xform);
                if (position.MapId == point.MapId)
                {
                    var k = 1f - Vector2.Distance(position.Position, point.Position) / ShakeNearRange;
                    if (k > 0f)
                        strength += (ShakeNear - ShakeFar) * k;
                }

                _recoil.KickCamera(uid, _random.NextAngle().ToVec() * strength * left);
            }
        }
    }

    #endregion

    #region Падение

    /// <summary>
    /// Авианосец сбит и падает: до удара о землю корабль непрерывно трясёт, по палубам рвутся взрывы и вспыхивают
    /// пожары (решение автора 2026-12-04).
    /// </summary>
    public void StartFalling(EntityUid hull, TimeSpan until)
    {
        _falling[hull] = (until, _timing.CurTime);
    }

    private void UpdateFalling(TimeSpan now)
    {
        foreach (var (hull, (until, next)) in _falling.ToList())
        {
            if (now >= until || !Exists(hull))
            {
                _falling.Remove(hull);
                continue;
            }

            if (now < next)
                continue;

            _falling[hull] = (until, now + TimeSpan.FromSeconds(_random.NextFloat(1.2f, 2.8f)));
            if (RandomTileOf(hull) is not { } hit)
                continue;

            Shake(hull, hit.Point);
            _explosion.QueueExplosion(hit.Point, "Default", _random.NextFloat(40f, 90f), 3f, 12f, null,
                canCreateVacuum: false);
            SpreadFire(hit.Grid, hit.Tile, 1, 0.5f, 90f, 240f);
        }
    }

    /// <summary>
    /// Удар о землю: корпус раскалывается на обломки (по нему проходят рваные разломы, части расходятся), по всем
    /// палубам пожары и взрывы, вокруг — завалы.
    /// </summary>
    public void Wreck(EntityUid hull)
    {
        _falling.Remove(hull);
        Shake(hull, _transform.GetMapCoordinates(hull));

        // Пожары и взрывы по всем уровням.
        foreach (var part in _decks.Group(hull).ToList())
        {
            if (!TryComp<MapGridComponent>(part, out var partGrid))
                continue;

            var tiles = _map.GetAllTiles(part, partGrid).ToList();
            if (tiles.Count == 0)
                continue;

            var fires = Math.Clamp(tiles.Count / 250, 6, 30);
            for (var i = 0; i < fires; i++)
            {
                SpreadFire(part, _random.Pick(tiles).GridIndices, 2, 0.45f, 180f, 420f);
            }

            var blasts = Math.Clamp(tiles.Count / 1500, 2, 6);
            for (var i = 0; i < blasts; i++)
            {
                var at = _map.GridTileToWorld(part, partGrid, _random.Pick(tiles).GridIndices);
                _secondary.Add((_timing.CurTime + TimeSpan.FromSeconds(_random.NextFloat(0.5f, 12f)), at));
            }
        }

        if (TryComp<MapGridComponent>(hull, out var grid))
            Break(hull, grid);
    }

    /// <summary>Рваные разломы поперёк корпуса: тайлы и всё на них выбиты, грид делится на куски.</summary>
    private void Break(EntityUid hull, MapGridComponent grid)
    {
        var tiles = _map.GetAllTiles(hull, grid).Select(t => t.GridIndices).ToHashSet();
        if (tiles.Count < 200)
            return;

        var minX = tiles.Min(t => t.X);
        var maxX = tiles.Max(t => t.X);
        var minY = tiles.Min(t => t.Y);
        var maxY = tiles.Max(t => t.Y);
        // Ломается поперёк длинной оси.
        var alongX = maxX - minX >= maxY - minY;
        var length = alongX ? maxX - minX : maxY - minY;
        var cuts = length > 120 ? 3 : 2;

        var removed = new List<(Vector2i GridIndices, Tile Tile)>();
        var edges = new List<Vector2i>();
        for (var c = 0; c < cuts; c++)
        {
            // Разломы делят корпус примерно поровну, с разбросом.
            var center = (alongX ? minX : minY) + (int) (length * (c + 1f) / (cuts + 1f)) + _random.Next(-6, 7);
            var drift = 0;
            var from = alongX ? minY : minX;
            var to = alongX ? maxY : maxX;
            for (var s = from - 1; s <= to + 1; s++)
            {
                drift = Math.Clamp(drift + _random.Next(-1, 2), -5, 5);
                var width = _random.Next(1, 4);
                for (var w = 0; w < width; w++)
                {
                    var along = center + drift + w;
                    var idx = alongX ? new Vector2i(along, s) : new Vector2i(s, along);
                    if (!tiles.Remove(idx))
                        continue;

                    removed.Add((idx, Tile.Empty));
                    if (w == 0 || w == width - 1)
                        edges.Add(idx);
                }
            }
        }

        // Всё, что стояло на месте разлома, — в обломки.
        foreach (var (idx, _) in removed)
        {
            var anchored = _map.GetAnchoredEntitiesEnumerator(hull, grid, idx);
            while (anchored.MoveNext(out var uid))
            {
                QueueDel(uid.Value);
            }
        }

        // Завалы и обломки по краям разломов (падают на землю под кораблём).
        var debris = new List<MapCoordinates>();
        foreach (var idx in edges)
        {
            if (_random.Prob(0.3f))
                debris.Add(_map.GridTileToWorld(hull, grid, idx));
        }

        _wrecking.Add(hull);
        grid.CanSplit = true;
        _map.SetTiles(hull, grid, removed);

        foreach (var at in debris)
        {
            Spawn(_random.Prob(0.5f) ? DebrisProto : GirderProto, at);
        }
    }

    /// <summary>Куски расколотого корпуса расходятся и замирают на земле.</summary>
    private void OnGridSplit(ref GridSplitEvent args)
    {
        if (!_wrecking.Contains(args.Grid))
            return;

        var center = _transform.GetWorldPosition(args.Grid);
        foreach (var piece in args.NewGrids)
        {
            if (TryComp<PhysicsComponent>(piece, out var body))
            {
                _physics.SetLinearVelocity(piece, Vector2.Zero, body: body);
                _physics.SetAngularVelocity(piece, 0f, body: body);
                _physics.SetBodyType(piece, BodyType.Static, body: body);
            }

            var xform = Transform(piece);
            var position = _transform.GetWorldPosition(xform);
            var away = position - center;
            away = away.LengthSquared() > 0.01f ? Vector2.Normalize(away) : _random.NextAngle().ToVec();
            _transform.SetWorldPositionRotation(piece, position + away * _random.NextFloat(2f, 5f),
                _transform.GetWorldRotation(xform) + Angle.FromDegrees(_random.NextFloat(-8f, 8f)));
        }
    }

    private (EntityUid Grid, Vector2i Tile, MapCoordinates Point)? RandomTileOf(EntityUid hull)
    {
        var grid = PickHitGrid(hull);
        if (!TryComp<MapGridComponent>(grid, out var gridComp))
            return null;

        var tiles = _map.GetAllTiles(grid, gridComp).ToList();
        if (tiles.Count == 0)
            return null;

        var tile = _random.Pick(tiles).GridIndices;
        return (grid, tile, _map.GridTileToWorld(grid, gridComp, tile));
    }

    /// <summary>Пожар в клетке и вокруг неё (радиус по манхэттену) с таким шансом на соседние клетки.</summary>
    private void SpreadFire(EntityUid grid, Vector2i center, int radius, float chance, float minTime, float maxTime)
    {
        if (!_proto.TryIndex(ShipFireFuel, out var fuel))
            return;

        for (var dx = -radius; dx <= radius; dx++)
        {
            for (var dy = -radius; dy <= radius; dy++)
            {
                var d = Math.Abs(dx) + Math.Abs(dy);
                if (d > radius || d > 0 && !_random.Prob(chance))
                    continue;

                _fire.SpawnFire(grid, center + new Vector2i(dx, dy), fuel, _random.NextFloat(minTime, maxTime));
            }
        }
    }

    #endregion

    #region Ремонт

    private void OnDamagedExamined(Entity<DHCarrierDamagedComponent> ent, ref ExaminedEvent args)
    {
        args.PushMarkup(Loc.GetString("dh-carrier-machine-damaged-examine"));
    }

    private void OnDamagedInteract(Entity<DHCarrierDamagedComponent> ent, ref InteractUsingEvent args)
    {
        if (args.Handled || !_tool.HasQuality(args.Used, WeldingQuality))
            return;

        args.Handled = true;
        _tool.UseTool(args.Used, args.User, ent, ent.Comp.RepairTime, new[] { WeldingQuality },
            new DHCarrierRepairDoAfterEvent(), ent.Comp.RepairFuel);
    }

    private void OnRepaired(Entity<DHCarrierDamagedComponent> ent, ref DHCarrierRepairDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled)
            return;

        args.Handled = true;
        if (!ent.Comp.WasDisabled)
            _power.SetPowerDisabled(ent, false);

        var hull = Exists(ent.Comp.Grid) ? _decks.HullOf(ent.Comp.Grid) : (EntityUid?) null;
        RemCompDeferred<DHCarrierDamagedComponent>(ent);
        _popup.PopupEntity(Loc.GetString("dh-carrier-machine-repaired"), ent, args.User);

        if (hull != null)
            RefreshLights(hull.Value, ent.Owner);
    }

    private void OnBreachInteract(Entity<DHCarrierBreachComponent> ent, ref InteractUsingEvent args)
    {
        if (args.Handled || !_tool.HasQuality(args.Used, WeldingQuality))
            return;

        args.Handled = true;
        if (SteelInHands(args.User) == null)
        {
            _popup.PopupEntity(Loc.GetString("dh-carrier-breach-need-steel"), ent, args.User);
            return;
        }

        _tool.UseTool(args.Used, args.User, ent, ent.Comp.WeldTime, new[] { WeldingQuality },
            new DHCarrierBreachWeldDoAfterEvent(), ent.Comp.WeldFuel);
    }

    private void OnBreachWelded(Entity<DHCarrierBreachComponent> ent, ref DHCarrierBreachWeldDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled)
            return;

        args.Handled = true;
        if (SteelInHands(args.User) is not { } steel || !_stack.TryUse(new Entity<StackComponent?>(steel.Owner, steel.Comp), 1))
        {
            _popup.PopupEntity(Loc.GetString("dh-carrier-breach-need-steel"), ent, args.User);
            return;
        }

        _popup.PopupEntity(Loc.GetString("dh-carrier-breach-sealed"), ent, args.User);
        var hull = Exists(ent.Comp.Grid) ? _decks.HullOf(ent.Comp.Grid) : (EntityUid?) null;
        QueueDel(ent);
        if (hull != null)
            RefreshLights(hull.Value, ent.Owner);
    }

    private Entity<StackComponent>? SteelInHands(EntityUid user)
    {
        foreach (var held in _hands.EnumerateHeld(user))
        {
            if (TryComp<StackComponent>(held, out var stack) && stack.StackTypeId == SteelStack && stack.Count > 0)
                return (held, stack);
        }

        return null;
    }

    #endregion

    #region Последствия

    /// <summary>
    /// Энергетика: пока там выбито оборудование или течёт реактор, по всему кораблю гаснет свет (аварийные лампы со
    /// своими батареями горят). <paramref name="repaired"/> — то, что уже починено, но ещё не убрано.
    /// </summary>
    private void RefreshLights(EntityUid hull, EntityUid? repaired = null)
    {
        var dark = EngineeringDamaged(hull, repaired);
        if (dark == _darkened.ContainsKey(hull))
            return;

        if (dark)
        {
            var list = new List<EntityUid>();
            var query = EntityQueryEnumerator<PoweredLightComponent, ApcPowerReceiverComponent, TransformComponent>();
            while (query.MoveNext(out var uid, out _, out var receiver, out var xform))
            {
                if (receiver.PowerDisabled || !_decks.OnCarrier(xform.GridUid, hull))
                    continue;

                _power.SetPowerDisabled(uid, true, receiver);
                list.Add(uid);
            }

            _darkened[hull] = list;
            _assault.AnnounceToFaction(DHAssaultFaction.Empire, Loc.GetString("dh-carrier-damage-sender"),
                Loc.GetString("dh-carrier-damage-blackout"));
            return;
        }

        if (_darkened.Remove(hull, out var lights))
        {
            foreach (var uid in lights)
            {
                if (!TerminatingOrDeleted(uid))
                    _power.SetPowerDisabled(uid, false);
            }

            _assault.AnnounceToFaction(DHAssaultFaction.Empire, Loc.GetString("dh-carrier-damage-sender"),
                Loc.GetString("dh-carrier-damage-power-restored"));
        }
    }

    private bool EngineeringDamaged(EntityUid hull, EntityUid? except)
    {
        var damaged = EntityQueryEnumerator<DHCarrierDamagedComponent>();
        while (damaged.MoveNext(out var uid, out var comp))
        {
            if (uid != except && !TerminatingOrDeleted(uid) && Exists(comp.Grid) && _decks.HullOf(comp.Grid) == hull &&
                KindOf(comp.Grid, comp.Compartment) == DHCarrierCompartmentKind.Engineering)
            {
                return true;
            }
        }

        var leaks = EntityQueryEnumerator<DHCarrierBreachComponent>();
        while (leaks.MoveNext(out var uid, out var comp))
        {
            if (uid != except && !TerminatingOrDeleted(uid) && Exists(comp.Grid) && _decks.HullOf(comp.Grid) == hull &&
                KindOf(comp.Grid, comp.Compartment) == DHCarrierCompartmentKind.Engineering)
            {
                return true;
            }
        }

        return false;
    }

    #endregion

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var now = _timing.CurTime;
        UpdateShakes(now);
        UpdateFalling(now);

        for (var i = _secondary.Count - 1; i >= 0; i--)
        {
            if (now < _secondary[i].At)
                continue;

            var point = _secondary[i].Point;
            _secondary.RemoveAt(i);
            _explosion.QueueExplosion(point, "Default", 45f, 3f, 9f, null, canCreateVacuum: false);
        }

        if (now < _nextUpdate)
            return;

        _nextUpdate = now + Interval;
        var minutes = (float) Interval.TotalMinutes;
        var drain = new Dictionary<EntityUid, float>();

        // Выбитые машины искрят и тянут прочность.
        var damaged = EntityQueryEnumerator<DHCarrierDamagedComponent, TransformComponent>();
        while (damaged.MoveNext(out var uid, out var comp, out var xform))
        {
            if (!Exists(comp.Grid))
                continue;

            var hull = _decks.HullOf(comp.Grid);
            drain[hull] = drain.GetValueOrDefault(hull) + DamagedDrainPerMinute * minutes;
            if (now >= comp.NextSpark)
            {
                comp.NextSpark = now + TimeSpan.FromSeconds(_random.NextFloat(3f, 8f));
                Spawn(SparksProto, xform.Coordinates);
            }
        }

        // Утечки реактора.
        var leaks = EntityQueryEnumerator<DHCarrierBreachComponent>();
        while (leaks.MoveNext(out var uid, out var leak))
        {
            if (!Exists(leak.Grid))
                continue;

            var hull = _decks.HullOf(leak.Grid);
            drain[hull] = drain.GetValueOrDefault(hull) + LeakDrainPerMinute * minutes;
            if (leak.VentFraction > 0f && _atmos.GetTileMixture(uid, excite: true) is { } air)
                air.Multiply(1f - leak.VentFraction);
        }

        // Пожары на кораблях с отсеками.
        var fires = EntityQueryEnumerator<DHTileFireComponent, TransformComponent>();
        while (fires.MoveNext(out _, out _, out var xform))
        {
            if (xform.GridUid is { } grid && HasComp<DHCarrierCompartmentsComponent>(grid))
            {
                var hull = _decks.HullOf(grid);
                drain[hull] = drain.GetValueOrDefault(hull) + FireDrainPerMinute * minutes;
            }
        }

        foreach (var (hull, amount) in drain)
        {
            _assault.DamageCarrier(hull, amount, announce: false);
        }

        UpdateConsoles();
    }

    #region Схема повреждений

    private void OnConsoleOpened(Entity<DHCarrierDamageConsoleComponent> ent, ref BoundUIOpenedEvent args)
    {
        UpdateConsole(ent);
    }

    private void UpdateConsoles()
    {
        var query = EntityQueryEnumerator<DHCarrierDamageConsoleComponent>();
        while (query.MoveNext(out var uid, out var console))
        {
            UpdateConsole((uid, console));
        }
    }

    private void UpdateConsole(Entity<DHCarrierDamageConsoleComponent> ent)
    {
        if (!_ui.IsUiOpen(ent.Owner, DHCarrierDamageUiKey.Key) || Transform(ent).GridUid is not { } consoleGrid)
            return;

        // Схема — по всем уровням авианосца.
        var rows = new List<DHCarrierCompartmentRow>();
        foreach (var grid in _decks.Group(consoleGrid))
        {
            if (Layout(grid) is not { } layout)
                continue;

            var damaged = new Dictionary<string, int>();
            var damagedQuery = EntityQueryEnumerator<DHCarrierDamagedComponent>();
            while (damagedQuery.MoveNext(out _, out var comp))
            {
                if (comp.Grid == grid)
                    damaged[comp.Compartment] = damaged.GetValueOrDefault(comp.Compartment) + 1;
            }

            var leaks = new Dictionary<string, int>();
            var leakQuery = EntityQueryEnumerator<DHCarrierBreachComponent>();
            while (leakQuery.MoveNext(out _, out var leak))
            {
                if (leak.Grid == grid)
                    leaks[leak.Compartment] = leaks.GetValueOrDefault(leak.Compartment) + 1;
            }

            var fires = new Dictionary<string, int>();
            var fireQuery = EntityQueryEnumerator<DHTileFireComponent, TransformComponent>();
            while (fireQuery.MoveNext(out _, out _, out var xform))
            {
                if (xform.GridUid == grid && CompartmentAt(layout, xform.LocalPosition) is { } compartment)
                    fires[compartment.Id] = fires.GetValueOrDefault(compartment.Id) + 1;
            }

            foreach (var compartment in layout.Compartments)
            {
                rows.Add(new DHCarrierCompartmentRow(compartment.Name, compartment.Kind,
                    damaged.GetValueOrDefault(compartment.Id), fires.GetValueOrDefault(compartment.Id),
                    leaks.GetValueOrDefault(compartment.Id)));
            }
        }

        if (rows.Count == 0)
            return;

        var hull = 0f;
        var maxHull = 100f;
        if (TryComp<DHAssaultCarrierComponent>(_decks.HullOf(consoleGrid), out var carrier))
        {
            hull = carrier.Hull;
            maxHull = carrier.MaxHull;
        }

        _ui.SetUiState(ent.Owner, DHCarrierDamageUiKey.Key, new DHCarrierDamageState(hull, maxHull, rows));
    }

    #endregion
}
