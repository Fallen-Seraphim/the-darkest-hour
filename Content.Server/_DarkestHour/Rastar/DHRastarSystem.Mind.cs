using Content.Shared._DarkestHour.Rastar;
using Content.Shared.Popups;
using Robust.Shared.Map;

namespace Content.Server._DarkestHour.Rastar;

public sealed partial class DHRastarSystem
{
    /// <summary>Сколько Сознание живёт без ядра.</summary>
    private static readonly TimeSpan CorelessTime = TimeSpan.FromMinutes(3);

    /// <summary>Последняя точка Сознания над покровом: за край его не пускает (решение автора 2026-12-04).</summary>
    private readonly Dictionary<EntityUid, EntityCoordinates> _lastOnCover = new();

    private void InitializeMind()
    {
        SubscribeLocalEvent<DHRastarMindComponent, ComponentStartup>(OnMindStartup);
        SubscribeLocalEvent<DHRastarMindComponent, DHRastarBuildActionEvent>(OnBuild);
        SubscribeLocalEvent<DHRastarMindComponent, DHRastarToCoreActionEvent>(OnToCore);
        SubscribeLocalEvent<DHRastarMindComponent, DHRastarStatusActionEvent>(OnStatus);
        SubscribeLocalEvent<DHRastarMindComponent, ComponentShutdown>((uid, _, _) => _lastOnCover.Remove(uid));
    }

    private void OnMindStartup(Entity<DHRastarMindComponent> ent, ref ComponentStartup args)
    {
        foreach (var proto in ent.Comp.Actions)
        {
            EntityUid? action = null;
            _actions.AddAction(ent, ref action, proto);
            ent.Comp.ActionEntities.Add(action);
        }
    }

    private void UpdateMind(float frameTime, TimeSpan now)
    {
        var core = FindCore();
        var nodes = 0;
        var sources = EntityQueryEnumerator<DHRastarSourceComponent>();
        while (sources.MoveNext(out var source))
        {
            if (!source.Core)
                nodes++;
        }

        var minds = EntityQueryEnumerator<DHRastarMindComponent, TransformComponent>();
        while (minds.MoveNext(out var uid, out var mind, out var xform))
        {
            // Биомасса копится сама, быстрее с каждым узлом.
            mind.Accumulator += frameTime * (mind.Regen + 0.5f * nodes);
            if (mind.Accumulator >= 1f)
            {
                var whole = (int) mind.Accumulator;
                mind.Accumulator -= whole;
                if (mind.Points < mind.MaxPoints)
                {
                    mind.Points = Math.Min(mind.MaxPoints, mind.Points + whole);
                    Dirty(uid, mind);
                }
            }

            // Без ядра Сознание угасает.
            if (core == null)
            {
                if (mind.CorelessUntil == null)
                {
                    mind.CorelessUntil = now + CorelessTime;
                    Broadcast(Loc.GetString("dh-rastar-core-lost", ("minutes", (int) CorelessTime.TotalMinutes)),
                        PopupType.LargeCaution);
                }
                else if (now >= mind.CorelessUntil)
                {
                    Broadcast(Loc.GetString("dh-rastar-mind-faded"), PopupType.LargeCaution);
                    QueueDel(uid);
                    continue;
                }
            }
            else
            {
                mind.CorelessUntil = null;
            }

            // Сознание ходит только над покровом: дальше края травы не уходит — остаётся на месте, к ядру не
            // откидывает (решение автора 2026-12-04). Если над покровом его ещё не было — один раз к ядру.
            if (NearCover(xform.Coordinates, mind.LeashRange))
            {
                _lastOnCover[uid] = xform.Coordinates;
            }
            else if (_lastOnCover.TryGetValue(uid, out var last) && Exists(last.EntityId))
            {
                _transform.SetCoordinates(uid, last);
            }
            else if (core is { } coreUid)
            {
                _transform.SetCoordinates(uid, Transform(coreUid).Coordinates);
            }
        }
    }

    private readonly HashSet<Entity<DHRastarCoverComponent>> _nearCover = new();

    private bool NearCover(EntityCoordinates coords, float range)
    {
        _nearCover.Clear();
        _lookup.GetEntitiesInRange(coords, range, _nearCover, LookupFlags.Static);
        return _nearCover.Count > 0;
    }

    /// <summary>Ядро Растара, если стоит.</summary>
    public EntityUid? FindCore()
    {
        var sources = EntityQueryEnumerator<DHRastarSourceComponent>();
        while (sources.MoveNext(out var uid, out var source))
        {
            if (source.Core && !TerminatingOrDeleted(uid))
                return uid;
        }

        return null;
    }

    /// <summary>Потратить биомассу Сознания.</summary>
    public bool TrySpend(int cost, EntityUid? notify = null)
    {
        if (GetMind() is not { } mind)
        {
            if (notify is { } who)
                _popup.PopupEntity(Loc.GetString("dh-rastar-no-mind"), who, who);
            return false;
        }

        if (mind.Comp.Points < cost)
        {
            if (notify is { } who)
            {
                _popup.PopupEntity(Loc.GetString("dh-rastar-not-enough",
                    ("have", mind.Comp.Points), ("need", cost)), who, who);
            }

            return false;
        }

        mind.Comp.Points -= cost;
        Dirty(mind);
        return true;
    }

    public void AddPoints(int points)
    {
        if (GetMind() is not { } mind)
            return;

        mind.Comp.Points = Math.Min(mind.Comp.MaxPoints, mind.Comp.Points + points);
        Dirty(mind);
    }

    private void OnBuild(Entity<DHRastarMindComponent> ent, ref DHRastarBuildActionEvent args)
    {
        if (args.Handled)
            return;

        if (!TryTile(args.Target, out var grid, out var tile) || !HasCover(grid, tile))
        {
            _popup.PopupEntity(Loc.GetString("dh-rastar-build-no-cover"), ent, ent);
            return;
        }

        // В клетке уже есть структура Растара (кроме самого покрова).
        var anchored = _map.GetAnchoredEntitiesEnumerator(grid, grid, tile);
        while (anchored.MoveNext(out var other))
        {
            if (HasComp<DHRastarComponent>(other.Value) && !HasComp<DHRastarCoverComponent>(other.Value))
            {
                _popup.PopupEntity(Loc.GetString("dh-rastar-build-occupied"), ent, ent);
                return;
            }
        }

        var proto = _proto.Index(args.Structure);
        if (proto.TryGetComponent<DHRastarSourceComponent>(out var source, EntityManager.ComponentFactory) &&
            source.Core && FindCore() != null)
        {
            _popup.PopupEntity(Loc.GetString("dh-rastar-build-core-exists"), ent, ent);
            return;
        }

        var coords = _map.GridTileToLocal(grid, grid, tile);
        if (args.Spacing > 0f)
        {
            foreach (var near in _lookup.GetEntitiesInRange(coords, args.Spacing))
            {
                if (MetaData(near).EntityPrototype?.ID == args.Structure.Id)
                {
                    _popup.PopupEntity(Loc.GetString("dh-rastar-build-too-close"), ent, ent);
                    return;
                }
            }
        }

        if (!TrySpend(args.Cost, ent))
            return;

        args.Handled = true;
        Spawn(args.Structure, coords);
        _popup.PopupEntity(Loc.GetString("dh-rastar-build-done", ("points", ent.Comp.Points)), ent, ent);
    }

    private void OnToCore(Entity<DHRastarMindComponent> ent, ref DHRastarToCoreActionEvent args)
    {
        if (args.Handled || FindCore() is not { } core)
            return;

        args.Handled = true;
        _transform.SetCoordinates(ent, Transform(core).Coordinates);
    }

    private void OnStatus(Entity<DHRastarMindComponent> ent, ref DHRastarStatusActionEvent args)
    {
        if (args.Handled)
            return;

        args.Handled = true;
        var nodes = 0;
        var sources = EntityQueryEnumerator<DHRastarSourceComponent>();
        while (sources.MoveNext(out var source))
        {
            if (!source.Core)
                nodes++;
        }

        var bodies = 0;
        var query = EntityQueryEnumerator<DHRastarStrickenComponent>();
        while (query.MoveNext(out var uid, out _))
        {
            if (!_mobState.IsDead(uid))
                bodies++;
        }

        _popup.PopupEntity(Loc.GetString("dh-rastar-status", ("points", ent.Comp.Points),
            ("max", ent.Comp.MaxPoints), ("nodes", nodes), ("bodies", bodies),
            ("core", FindCore() != null ? 1 : 0)), ent, ent, PopupType.Medium);
    }
}
