using Content.Server._DarkestHour.Assault;
using Content.Server.GameTicking;
using Content.Shared._DarkestHour.Assault;
using Content.Shared.GameTicking;
using Content.Shared.GameTicking.Components;
using Robust.Shared.Audio;

namespace Content.Server._DarkestHour.Announcements;

/// <summary>
/// Roundstart / conflict-choice wake announcements from faction AIs
/// (Empire Black Queen, Republic S.A.L.I.Z.A.I.N., ONC M.A.R.S.).
/// Pattern mirrors CM ARES online: faction-only radio + AI sting, in-universe text only.
/// Fires once per participating faction when the first fighter of that side spawns.
/// </summary>
public sealed class DHFactionWakeAnnounceSystem : EntitySystem
{
    [Dependency] private readonly DHAssaultRuleSystem _assault = default!;
    [Dependency] private readonly DHWaldenConflictSystem _walden = default!;
    [Dependency] private readonly ServerGameTicker _ticker = default!;

    private static readonly SoundSpecifier BlackQueenSound =
        new SoundPathSpecifier("/Audio/_DarkestHour/Announcements/AI/black_queen_online.ogg");

    private static readonly SoundSpecifier SalizainSound =
        new SoundPathSpecifier("/Audio/_DarkestHour/Announcements/AI/salizain_online.ogg");

    private static readonly SoundSpecifier MarsSound =
        new SoundPathSpecifier("/Audio/_DarkestHour/Announcements/AI/mars_online.ogg");

    public override void Initialize()
    {
        base.Initialize();
        // After Assault marks the fighter / Players dict so AnnounceToFaction can reach them.
        SubscribeLocalEvent<PlayerSpawnCompleteEvent>(OnPlayerSpawned, after: new[] { typeof(DHAssaultRuleSystem) });
    }

    private void OnPlayerSpawned(PlayerSpawnCompleteEvent ev)
    {
        if (!TryComp<DHAssaultFighterComponent>(ev.Mob, out var fighter))
            return;

        var query = EntityQueryEnumerator<DHAssaultRuleComponent, DHWaldenConflictRuleComponent, GameRuleComponent>();
        while (query.MoveNext(out var rule, out _, out var waldenComp, out var gameRule))
        {
            if (!_ticker.IsGameRuleActive((rule, gameRule)))
                continue;

            if (!_walden.TryGetSelected(rule, out var conflict, waldenComp))
                continue;

            var faction = fighter.Faction;
            if (faction != conflict.Attacker && faction != conflict.Defender)
                continue;

            if (!waldenComp.WakeAnnounced.Add(faction))
                continue;

            if (!TryGetWakeLocale(faction, conflict.ID, out var senderKey, out var textKey))
                continue;

            var sender = Loc.GetString(senderKey);
            var text = Loc.GetString(textKey);
            _assault.AnnounceToFaction(faction, sender, text, SoundOf(faction), onScreen: true);
        }
    }

    private static bool TryGetWakeLocale(DHAssaultFaction faction, string conflictId,
        out string senderKey, out string textKey)
    {
        senderKey = SenderKey(faction);
        textKey = conflictId switch
        {
            "DHWaldenVAL18" => faction switch
            {
                DHAssaultFaction.Empire => "dh-wake-empire-val18",
                DHAssaultFaction.Expedition => "dh-wake-onc-val18",
                _ => string.Empty,
            },
            "DHWaldenVAL7" => faction switch
            {
                DHAssaultFaction.Empire => "dh-wake-empire-val7",
                DHAssaultFaction.Republic => "dh-wake-republic-val7",
                _ => string.Empty,
            },
            "DHWaldenVAL24" => faction switch
            {
                DHAssaultFaction.Expedition => "dh-wake-onc-val24",
                DHAssaultFaction.Republic => "dh-wake-republic-val24",
                _ => string.Empty,
            },
            _ => string.Empty,
        };

        return textKey.Length > 0;
    }

    private static string SenderKey(DHAssaultFaction faction)
    {
        return faction switch
        {
            DHAssaultFaction.Republic => "dh-wake-sender-salizain",
            DHAssaultFaction.Expedition => "dh-wake-sender-mars",
            _ => "dh-wake-sender-black-queen",
        };
    }

    private static SoundSpecifier SoundOf(DHAssaultFaction faction)
    {
        return faction switch
        {
            DHAssaultFaction.Republic => SalizainSound,
            DHAssaultFaction.Expedition => MarsSound,
            _ => BlackQueenSound,
        };
    }
}
