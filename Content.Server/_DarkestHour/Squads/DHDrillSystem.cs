using Content.Server.Chat.Systems;
using Content.Server._DarkestHour.Assault;
using Content.Shared._DarkestHour.Assault;
using Content.Shared._DarkestHour.Squads;
using Content.Shared._RMC14.Marines.Roles.Ranks;
using Content.Shared.ActionBlocker;
using Content.Shared.Actions;
using Content.Shared.Chat;
using Content.Shared.Mobs.Systems;
using Content.Shared.Popups;
using Content.Shared.Speech;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server._DarkestHour.Squads;

public sealed class DHDrillRankChanged : EntityEventArgs;

[RegisterComponent]
public sealed partial class DHDrillOfficerComponent : Component
{
    public EntityUid? Action;
    public uint Token;
    public TimeSpan MenuUntil;
    public TimeSpan Ready;
}

[RegisterComponent]
public sealed partial class DHDrillQuietComponent : Component
{
    public TimeSpan Until;
}

public sealed partial class DHDrillSystem : EntitySystem
{
    [Dependency] private SharedRankSystem _ranks = default!;
    [Dependency] private SharedActionsSystem _actions = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private MobStateSystem _mobs = default!;
    [Dependency] private ActionBlockerSystem _blocker = default!;
    [Dependency] private ChatSystem _chat = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private IGameTiming _time = default!;
    private static readonly EntProtoId DrillAction = "DHActionDrill";
    private uint _nextToken;
    private static readonly TimeSpan Cooldown = TimeSpan.FromSeconds(45);

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<RankComponent, MapInitEvent>((uid, _, _) => Refresh(uid));
        SubscribeLocalEvent<RankComponent, DHDrillRankChanged>((uid, _, _) => Refresh(uid));
        SubscribeLocalEvent<RankComponent, ComponentShutdown>((uid, _, _) => Revoke(uid));
        SubscribeLocalEvent<DHDrillOfficerComponent, DHDrillActionEvent>(Open);
        SubscribeLocalEvent<DHDrillQuietComponent, SpeakAttemptEvent>(Quiet);
        SubscribeNetworkEvent<DHDrillChoiceEvent>(Select);
    }

    private readonly record struct Grade(DHAssaultFaction Side, int Level, bool Officer, string Corps = "");

    private Grade? Rank(EntityUid uid, bool checkFaction = true)
    {
        var rank = _ranks.GetRank(uid);
        if (rank?.Paygrade is not { Length: > 1 } code ||
            !(rank.ID.StartsWith("DHRank") || rank.ID.StartsWith("DHReserve")) ||
            code[^1] is < '1' or > '9')
            return null;

        var n = code[^1] - '0';
        var prefix = code[..^1];
        // Ship and marine commissioned grades of the same number are peers.
        Grade? grade = prefix switch
        {
            "E" => new(DHAssaultFaction.Republic, n, false),
            "W" => new(DHAssaultFaction.Republic, 6 + n, true),
            "O" => new(DHAssaultFaction.Republic, 10 + n, true),
            "IF" => new(DHAssaultFaction.Empire, n, false),
            "IM" => new(DHAssaultFaction.Empire, n >= 3 ? n + 1 : n, n >= 3),
            "IMO" or "IFO" => new(DHAssaultFaction.Empire, 10 + n, true),
            "EC" => new(DHAssaultFaction.Expedition, n, false),
            "ECO" => new(DHAssaultFaction.Expedition, 10 + n, true),
            "GUARD" => new(DHAssaultFaction.Empire, n, n == 3, prefix),
            "LAV" => new(DHAssaultFaction.Republic, n, n == 3, prefix),
            "RAID" => new(DHAssaultFaction.Expedition, n, n == 3, prefix),
            _ => null
        };
        if (checkFaction && grade is { } g && TryComp<DHAssaultFighterComponent>(uid, out var fighter) && fighter.Faction != g.Side)
            return null;
        return grade;
    }

    private void Refresh(EntityUid uid)
    {
        // PlayerSpawnComplete may still be assigning the station faction here.
        if (Rank(uid, false) is not { Officer: true })
        {
            Revoke(uid);
            return;
        }
        var comp = EnsureComp<DHDrillOfficerComponent>(uid);
        if (comp.Action == null)
            _actions.AddAction(uid, ref comp.Action, DrillAction);
    }

    private void Revoke(EntityUid uid)
    {
        if (TerminatingOrDeleted(uid) || !TryComp<DHDrillOfficerComponent>(uid, out var comp))
            return;
        _actions.RemoveAction(comp.Action);
        comp.Action = null;
        comp.Token = 0;
        RemCompDeferred<DHDrillOfficerComponent>(uid);
    }

    private void Quiet(Entity<DHDrillQuietComponent> ent, ref SpeakAttemptEvent args)
    {
        if (_time.CurTime < ent.Comp.Until)
            args.Cancel();
    }

    private void Open(Entity<DHDrillOfficerComponent> ent, ref DHDrillActionEvent ev)
    {
        if (ev.Handled || ev.Performer != ent.Owner || !TryComp<ActorComponent>(ent, out var actor) ||
            ent.Comp.Ready > _time.CurTime || !_mobs.IsAlive(ent) || Rank(ent) is not { Officer: true })
            return;
        ev.Handled = true;
        if (!_blocker.CanSpeak(ent))
        {
            _popup.PopupEntity(Loc.GetString("dh-drill-cannot-speak"), ent, ent);
            return;
        }
        ent.Comp.MenuUntil = _time.CurTime + TimeSpan.FromSeconds(15);
        ent.Comp.Token = ++_nextToken;
        RaiseNetworkEvent(new DHDrillMenuEvent(ent.Comp.Token), actor.PlayerSession);
    }

    private void Select(DHDrillChoiceEvent ev, EntitySessionEventArgs args)
    {
        if (args.SenderSession.AttachedEntity is not { } uid || !TryComp<DHDrillOfficerComponent>(uid, out var comp) ||
            ev.Token == 0 || ev.Token != comp.Token || comp.MenuUntil <= _time.CurTime)
            return;
        comp.Token = 0;
        Issue(uid, ev.Order);
    }

    public bool Issue(EntityUid uid, DHDrillOrder order)
    {
        if (!Enum.IsDefined(order) || !TryComp<DHDrillOfficerComponent>(uid, out var comp) ||
            comp.Action == null || comp.Ready > _time.CurTime || !_mobs.IsAlive(uid) || !_blocker.CanSpeak(uid) ||
            Rank(uid) is not { Officer: true } officer)
            return false;

        comp.Ready = _time.CurTime + Cooldown;
        _actions.SetCooldown(comp.Action, Cooldown);
        var phrase = order switch
        {
            DHDrillOrder.Silence => "dh-drill-say-quiet",
            DHDrillOrder.Salute => "dh-drill-say-salute",
            _ when officer.Side == DHAssaultFaction.Empire => "dh-drill-say-empire",
            _ when officer.Side == DHAssaultFaction.Expedition => "dh-drill-say-onk",
            _ => "dh-drill-say-republic"
        };
        _chat.TrySendInGameICMessage(uid, Loc.GetString(phrase), InGameICChatType.Speak, false);
        foreach (var target in _lookup.GetEntitiesInRange<RankComponent>(Transform(uid).Coordinates, 7f))
        {
            if (target.Owner == uid || !_mobs.IsAlive(target) || Rank(target) is not { } junior ||
                junior.Side != officer.Side || junior.Corps != officer.Corps || junior.Level >= officer.Level)
                continue;
            if (order == DHDrillOrder.Silence)
            {
                var quiet = EnsureComp<DHDrillQuietComponent>(target);
                if (quiet.Until > _time.CurTime)
                    continue;
                quiet.Until = _time.CurTime + TimeSpan.FromSeconds(10);
                _popup.PopupEntity(Loc.GetString("dh-drill-silenced"), target, target);
            }
            else if (order == DHDrillOrder.Salute)
                _chat.TryEmoteWithChat(target, "Salute", forceEmote: true);
            else if (_blocker.CanSpeak(target))
                _chat.TryEmoteWithChat(target, officer.Side switch
                {
                    DHAssaultFaction.Empire => "DHImperialWarcry",
                    DHAssaultFaction.Expedition => "DHOnkWarcry",
                    _ => "DHWarcry"
                }, forceEmote: true);
        }
        return true;
    }
}
