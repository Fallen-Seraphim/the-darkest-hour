using Content.Server._DarkestHour.Rastar;
using Content.Server.Chat.Managers;
using Content.Server.Chat.Systems;
using Content.Server.GameTicking;
using Content.Server.RoundEnd;
using Content.Server.Shuttles.Systems;
using Content.Server.Station.Systems;
using Content.Shared._DarkestHour.Rastar;
using Content.Shared.Access.Systems;
using Content.Shared.Damage;
using Content.Shared.Damage.Systems;
using Content.Shared.GameTicking;
using Content.Shared.GameTicking.Components;
using Content.Shared.GameTicking.Events;
using Content.Shared.GameTicking.Rules;
using Content.Shared.Interaction;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.Popups;
using Content.Shared.Station;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.EntitySerialization.Systems;
using Robust.Shared.Map;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Utility;

namespace Content.Server._DarkestHour.Distress;

public enum DHDistressOutcome : byte
{
    None,
    /// <summary>Ядро и узлы уничтожены, Растара не осталось.</summary>
    OnkMajor,
    /// <summary>Кобальтовая торпеда, экспедиция успела уйти.</summary>
    OnkMinor,
    /// <summary>Кобальт выжег всё — и экспедицию тоже.</summary>
    Scorched,
    /// <summary>Экспедиция ушла или вышло время, ядро живо.</summary>
    RastarMinor,
    /// <summary>Экспедиция погибла или зараза попала на корабль.</summary>
    RastarMajor,
}

/// <summary>
/// «Сигнал бедствия» (решения автора 2026-12-04, claude/distress-signal.md): Экспедиционный Корпус ОНК на корвете
/// отвечает на сигнал бедствия с колонии, захваченной Растаром.
/// </summary>
[RegisterComponent, Access(typeof(DHDistressRuleSystem)), AutoGenerateComponentPause]
public sealed partial class DHDistressRuleComponent : Component
{
    [DataField]
    public ResPath CorvettePath = new("/Maps/_DarkestHour/Distress/ek_corvette.yml");

    [DataField]
    public EntProtoId CorvetteStation = "DHStationEKCorvette";

    [DataField]
    public LocId CorvetteName = "dh-distress-corvette-name";

    [DataField]
    public EntProtoId MindProto = "DHRastarMind";

    /// <summary>Шанс, что выживший уже заражён (сам не знает).</summary>
    [DataField]
    public float SurvivorInfectedChance = 0.3f;

    /// <summary>Торпеду можно вызвать не раньше этого с начала раунда — или когда пала половина экспедиции.</summary>
    [DataField]
    public TimeSpan TorpedoAfter = TimeSpan.FromMinutes(25);

    [DataField]
    public TimeSpan TorpedoCountdown = TimeSpan.FromMinutes(5);

    [DataField]
    public TimeSpan TimeLimit = TimeSpan.FromMinutes(75);

    [ViewVariables]
    public EntityUid? Corvette;

    [ViewVariables]
    public MapId CorvetteMap = MapId.Nullspace;

    [ViewVariables]
    public MapId ColonyMap = MapId.Nullspace;

    [ViewVariables]
    public EntityUid? CorvetteStationUid;

    /// <summary>Корвет побывал у колонии (дальше — проверка заразы на борту по возвращении).</summary>
    [ViewVariables]
    public bool VisitedColony;

    [DataField, AutoPausedField]
    public TimeSpan RoundStart;

    [DataField, AutoPausedField]
    public TimeSpan? TorpedoAt;

    [ViewVariables]
    public bool TorpedoAnnouncedMinute;

    [DataField, AutoPausedField]
    public TimeSpan NextCheck;

    [ViewVariables]
    public int ExpeditionSpawned;

    [ViewVariables]
    public DHDistressOutcome Outcome;
}

/// <summary>Боец Экспедиционного Корпуса в этом раунде.</summary>
[RegisterComponent]
public sealed partial class DHExpeditionMemberComponent : Component;

/// <summary>Пульт кобальтовой торпеды на корвете: два нажатия подряд у командования ЭК.</summary>
[RegisterComponent]
public sealed partial class DHCobaltTorpedoConsoleComponent : Component
{
    [ViewVariables]
    public TimeSpan ConfirmUntil;
}

public sealed partial class DHDistressRuleSystem : GameRuleSystem<DHDistressRuleComponent>
{
    [Dependency] private AccessReaderSystem _access = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private ChatSystem _chat = default!;
    [Dependency] private IChatManager _chatManager = default!;
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private MapLoaderSystem _loader = default!;
    [Dependency] private SharedMapSystem _map = default!;
    [Dependency] private MetaDataSystem _meta = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private DHRastarSystem _rastar = default!;
    [Dependency] private RoundEndSystem _roundEnd = default!;
    [Dependency] private ServerGameTicker _serverTicker = default!;
    [Dependency] private ShuttleSystem _shuttle = default!;
    [Dependency] private ServerStationSystem _station = default!;

    private static readonly SoundSpecifier AlarmSound = new SoundPathSpecifier("/Audio/Announcements/war.ogg");
    private static readonly TimeSpan CheckInterval = TimeSpan.FromSeconds(2);
    private static readonly HashSet<string> ExpeditionJobs =
    [
        "DHEKPlatoonCommander", "DHEKSergeant", "DHEKRifleman", "DHEKMachinegunner", "DHEKMedic", "DHEKFlamer",
        "DHEKEngineer", "DHEKQuartermaster", "DHEKPilot",
    ];

    private const string SurvivorJob = "DHDistressSurvivor";

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<RoundStartingEvent>(OnRoundStarting);
        SubscribeLocalEvent<PlayerSpawnCompleteEvent>(OnPlayerSpawned);
        SubscribeLocalEvent<DHCobaltTorpedoConsoleComponent, ActivateInWorldEvent>(OnTorpedoActivate);
    }

    // ---------------------------------------------------------------- старт

    protected override void Started(Entity<DHDistressRuleComponent, GameRuleComponent> rule,
        ref GameRuleStartedEvent args)
    {
        base.Started(rule, ref args);
        rule.Comp1.RoundStart = Timing.CurTime;
        if (GameTicker.RunLevel == GameRunLevel.InRound)
            Setup((rule.Owner, rule.Comp1));
    }

    private void OnRoundStarting(RoundStartingEvent ev)
    {
        var query = EntityQueryEnumerator<DHDistressRuleComponent, GameRuleComponent>();
        while (query.MoveNext(out var uid, out var comp, out var gameRule))
        {
            if (GameTicker.IsGameRuleActive((uid, gameRule)))
                Setup((uid, comp));
        }
    }

    /// <summary>Корвет ЭК — своя карта и вторая станция раунда; Сознание Растара — у ядра на колонии.</summary>
    private void Setup(Entity<DHDistressRuleComponent> rule)
    {
        if (rule.Comp.Corvette != null)
            return;

        rule.Comp.ColonyMap = _serverTicker.DefaultMap;
        _map.CreateMap(out var mapId);
        rule.Comp.CorvetteMap = mapId;
        if (!_loader.TryLoadGrid(mapId, rule.Comp.CorvettePath, out var grid))
        {
            Log.Error($"Distress: failed to load the corvette {rule.Comp.CorvettePath}");
            return;
        }

        var name = Loc.GetString(rule.Comp.CorvetteName);
        _meta.SetEntityName(grid.Value, name);
        rule.Comp.Corvette = grid.Value;
        var config = new StationConfig
        {
            StationPrototype = rule.Comp.CorvetteStation,
            StationComponentOverrides = new ComponentRegistry(),
        };
        rule.Comp.CorvetteStationUid = _station.InitializeNewStation(config, new[] { grid.Value.Owner }, name);

        // Корвет летит к колонии сам, без координатного диска, и может вернуться.
        _shuttle.TryAddFTLDestination(rule.Comp.ColonyMap, true, false, false, out _);
        _shuttle.TryAddFTLDestination(mapId, true, false, false, out _);

        if (_rastar.FindCore() is { } core && _rastar.GetMind() == null)
            Spawn(rule.Comp.MindProto, Transform(core).Coordinates);
    }

    private void OnPlayerSpawned(PlayerSpawnCompleteEvent ev)
    {
        var rules = QueryActiveRules();
        while (rules.MoveNext(out _, out var comp, out _, out _))
        {
            if (ev.JobId != null && ExpeditionJobs.Contains(ev.JobId))
            {
                EnsureComp<DHExpeditionMemberComponent>(ev.Mob);
                comp.ExpeditionSpawned++;
                _chatManager.DispatchServerMessage(ev.Player, Loc.GetString("dh-distress-briefing-ek"));
            }
            else if (ev.JobId == SurvivorJob)
            {
                _chatManager.DispatchServerMessage(ev.Player, Loc.GetString("dh-distress-briefing-survivor"));
                // Часть выживших уже несёт споры — и не знает об этом.
                if (_random.Prob(comp.SurvivorInfectedChance))
                {
                    _rastar.Infect(ev.Mob);
                    if (TryComp<DHRastarInfectedComponent>(ev.Mob, out var infected))
                        infected.Incubation = _random.NextFloat(360f, 720f);
                }
            }
        }
    }

    // ---------------------------------------------------------------- ход раунда

    protected override void ActiveTick(EntityUid uid, DHDistressRuleComponent component, GameRuleComponent gameRule,
        float frameTime)
    {
        base.ActiveTick(uid, component, gameRule, frameTime);

        var now = Timing.CurTime;
        if (component.Outcome != DHDistressOutcome.None || now < component.NextCheck)
            return;

        component.NextCheck = now + CheckInterval;
        var rule = (uid, component);

        if (component.TorpedoAt is { } at)
        {
            if (now >= at)
            {
                Detonate(rule);
                return;
            }

            if (!component.TorpedoAnnouncedMinute && at - now <= TimeSpan.FromMinutes(1))
            {
                component.TorpedoAnnouncedMinute = true;
                Announce(Loc.GetString("dh-distress-torpedo-minute"));
            }
        }

        var corvetteMap = component.Corvette is { } ship && !TerminatingOrDeleted(ship)
            ? Transform(ship).MapID
            : MapId.Nullspace;
        if (corvetteMap == component.ColonyMap)
            component.VisitedColony = true;

        var (ekAlive, _) = Expedition(null);
        var rastarAlive = 0;
        var bodies = EntityQueryEnumerator<DHRastarComponent, MobStateComponent>();
        while (bodies.MoveNext(out var body, out _, out _))
        {
            if (!_mobState.IsDead(body))
                rastarAlive++;
        }

        // Очаг уничтожен: ни ядра, ни Сознания, ни живых тел.
        if (_rastar.FindCore() == null && _rastar.GetMind() == null && rastarAlive == 0)
        {
            End(rule, DHDistressOutcome.OnkMajor);
            return;
        }

        // Экспедиция погибла целиком.
        if (component.ExpeditionSpawned > 0 && ekAlive == 0)
        {
            End(rule, DHDistressOutcome.RastarMajor);
            return;
        }

        // Корвет вернулся с колонии, а на борту — Растар или заражённый.
        if (component.VisitedColony && component.Corvette is { } corvette && corvetteMap == component.CorvetteMap &&
            Contaminated(corvette))
        {
            End(rule, DHDistressOutcome.RastarMajor);
            return;
        }

        if (now - component.RoundStart >= component.TimeLimit)
            End(rule, DHDistressOutcome.RastarMinor);
    }

    /// <summary>Живые бойцы ЭК (не Растар) — всего и вне колонии.</summary>
    private (int Alive, int Outside) Expedition(DHDistressRuleComponent? rule)
    {
        var alive = 0;
        var outside = 0;
        var query = EntityQueryEnumerator<DHExpeditionMemberComponent, MobStateComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out _, out _, out var xform))
        {
            if (_mobState.IsDead(uid) || HasComp<DHRastarComponent>(uid))
                continue;

            alive++;
            if (rule != null && xform.MapID != rule.ColonyMap)
                outside++;
        }

        return (alive, outside);
    }

    private bool Contaminated(EntityUid corvette)
    {
        var rastar = EntityQueryEnumerator<DHRastarComponent, MobStateComponent, TransformComponent>();
        while (rastar.MoveNext(out var uid, out _, out _, out var xform))
        {
            if (xform.GridUid == corvette && !_mobState.IsDead(uid))
                return true;
        }

        var infected = EntityQueryEnumerator<DHRastarInfectedComponent, TransformComponent>();
        while (infected.MoveNext(out _, out _, out var xform))
        {
            if (xform.GridUid == corvette)
                return true;
        }

        return false;
    }

    // ---------------------------------------------------------------- кобальтовая торпеда

    private void OnTorpedoActivate(Entity<DHCobaltTorpedoConsoleComponent> ent, ref ActivateInWorldEvent args)
    {
        if (args.Handled || !args.Complex)
            return;

        args.Handled = true;
        var user = args.User;
        if (!_access.IsAllowed(user, ent))
        {
            _popup.PopupEntity(Loc.GetString("dh-distress-torpedo-denied"), ent, user);
            return;
        }

        var rules = QueryActiveRules();
        while (rules.MoveNext(out _, out var comp, out _, out _))
        {
            if (comp.TorpedoAt != null)
            {
                _popup.PopupEntity(Loc.GetString("dh-distress-torpedo-already",
                    ("seconds", (int) (comp.TorpedoAt.Value - Timing.CurTime).TotalSeconds)), ent, user);
                return;
            }

            var now = Timing.CurTime;
            var (alive, _) = Expedition(null);
            var halfLost = comp.ExpeditionSpawned > 0 && alive * 2 <= comp.ExpeditionSpawned;
            if (now - comp.RoundStart < comp.TorpedoAfter && !halfLost)
            {
                _popup.PopupEntity(Loc.GetString("dh-distress-torpedo-not-yet",
                    ("minutes", (int) Math.Ceiling((comp.TorpedoAfter - (now - comp.RoundStart)).TotalMinutes))),
                    ent, user);
                return;
            }

            if (now > ent.Comp.ConfirmUntil)
            {
                ent.Comp.ConfirmUntil = now + TimeSpan.FromSeconds(5);
                _popup.PopupEntity(Loc.GetString("dh-distress-torpedo-confirm"), ent, user, PopupType.LargeCaution);
                return;
            }

            comp.TorpedoAt = now + comp.TorpedoCountdown;
            Announce(Loc.GetString("dh-distress-torpedo-launched",
                ("minutes", (int) comp.TorpedoCountdown.TotalMinutes)));
            return;
        }
    }

    /// <summary>Кобальт-60 над колонией: всё живое на её карте гибнет, биомасса выгорает.</summary>
    private void Detonate(Entity<DHDistressRuleComponent> rule)
    {
        var colony = rule.Comp.ColonyMap;
        var lethal = new DamageSpecifier { DamageDict = { ["Radiation"] = 400, ["Heat"] = 200 } };

        var mobs = EntityQueryEnumerator<MobStateComponent, TransformComponent>();
        var victims = new List<EntityUid>();
        while (mobs.MoveNext(out var uid, out _, out var xform))
        {
            if (xform.MapID == colony)
                victims.Add(uid);
        }

        foreach (var uid in victims)
        {
            _damageable.TryChangeDamage(uid, lethal, ignoreResistances: true);
            if (!_mobState.IsDead(uid))
                _mobState.ChangeMobState(uid, MobState.Dead);
        }

        var biomass = EntityQueryEnumerator<DHRastarComponent, TransformComponent>();
        var burn = new List<EntityUid>();
        while (biomass.MoveNext(out var uid, out _, out var xform))
        {
            if (xform.MapID == colony && !HasComp<MobStateComponent>(uid))
                burn.Add(uid);
        }

        foreach (var uid in burn)
        {
            QueueDel(uid);
        }

        var (_, outside) = Expedition(rule.Comp);
        End(rule, outside > 0 ? DHDistressOutcome.OnkMinor : DHDistressOutcome.Scorched);
    }

    // ---------------------------------------------------------------- конец

    private void Announce(string message)
    {
        _chat.DispatchGlobalAnnouncement(message, Loc.GetString("dh-distress-sender"), playSound: true,
            announcementSound: AlarmSound, colorOverride: Color.FromHex("#8fb35a"));
    }

    private void End(Entity<DHDistressRuleComponent> rule, DHDistressOutcome outcome)
    {
        if (rule.Comp.Outcome != DHDistressOutcome.None)
            return;

        rule.Comp.Outcome = outcome;
        Announce(Loc.GetString(OutcomeText(outcome)));
        _roundEnd.EndRound(TimeSpan.FromMinutes(1));
    }

    private static string OutcomeText(DHDistressOutcome outcome)
    {
        return outcome switch
        {
            DHDistressOutcome.OnkMajor => "dh-distress-outcome-onk-major",
            DHDistressOutcome.OnkMinor => "dh-distress-outcome-onk-minor",
            DHDistressOutcome.Scorched => "dh-distress-outcome-scorched",
            DHDistressOutcome.RastarMinor => "dh-distress-outcome-rastar-minor",
            DHDistressOutcome.RastarMajor => "dh-distress-outcome-rastar-major",
            _ => "dh-distress-outcome-none",
        };
    }

    protected override void AppendRoundEndText(Entity<DHDistressRuleComponent> rule, ref RoundEndTextAppendEvent args)
    {
        base.AppendRoundEndText(rule, ref args);
        args.AddLine(Loc.GetString(OutcomeText(rule.Comp.Outcome)));
        args.AddLine(Loc.GetString("dh-distress-end-spores"));
    }
}
