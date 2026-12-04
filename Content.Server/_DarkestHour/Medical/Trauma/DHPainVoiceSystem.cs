using System.Linq;
using Content.Server.Chat.Systems;
using Content.Shared._DarkestHour.Medical.Trauma;
using Content.Shared.Damage;
using Content.Shared.Damage.Systems;
using Content.Shared.Mobs.Systems;
using Content.Shared.Chat.Prototypes;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Server._DarkestHour.Medical.Trauma;

/// <summary>
/// Вскрики при попадании (решение автора 2026-12-04, референс — runechat боли RuCM): получил заметный урон телом —
/// с шансом вскрикивает («АЙ!!», «Я РАНЕН!!»), от тяжёлого попадания — кричит («АРГХ!!!», «МЕДИК!!!»). Только живые
/// и в сознании, не чаще раза в несколько секунд; обезболенный вскрикивает реже. Считается только урон, который
/// бьёт сразу (удары, пули, осколки, ожоги, током), а не кровопотеря, удушье и яды.
/// </summary>
public sealed partial class DHPainVoiceSystem : EntitySystem
{
    [Dependency] private ChatSystem _chat = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private Content.Server._DarkestHour.Medical.Stims.DHCombatStimSystem _stims = default!;
    [Dependency] private IGameTiming _timing = default!;

    private const string ScreamEmote = "DHPainScream";
    private const string CryEmote = "DHPainCry";

    /// <summary>Типы урона, от которых вскрикивают.</summary>
    private static readonly string[] HurtTypes = ["Blunt", "Slash", "Piercing", "Heat", "Cold", "Shock", "Caustic"];

    /// <summary>Меньше этого урона за раз — не вскрикивает; от этого — кричит.</summary>
    private const float CryThreshold = 6f;
    private const float ScreamThreshold = 25f;

    private const float CryChance = 0.4f;
    private const float ScreamChance = 0.7f;

    /// <summary>Обезболенный (омниреазин, «Тишина» и т. п.) вскрикивает реже.</summary>
    private const float SuppressedFactor = 0.4f;

    /// <summary>Под стимулятором клич звучит почти на каждое заметное попадание.</summary>
    private const float StimmedChance = 0.8f;

    /// <summary>Кличи по порядку: свой стороны (белый список эмоции), иначе общий клич стимулятора.</summary>
    private static readonly string[] Warcries = ["DHImperialWarcry", "DHWarcry", "DHOnkWarcry", "DHStimWarcry"];

    private static readonly TimeSpan Cooldown = TimeSpan.FromSeconds(3.5);

    private readonly Dictionary<EntityUid, TimeSpan> _next = new();

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<Content.Shared.GameTicking.RoundRestartCleanupEvent>(_ => _next.Clear());
    }

    /// <summary>
    /// Вызывается из <see cref="DHTraumaSystem"/> на каждое изменение урона: DamageChangedEvent направленное,
    /// широковещательная подписка его не получает, а вторая подписка на DHTraumaComponent запрещена.
    /// </summary>
    public void OnDamaged(Entity<DHTraumaComponent> ent, DamageChangedEvent args)
    {
        if (!args.DamageIncreased || args.DamageDelta is not { } delta)
            return;

        var trauma = ent.Comp;

        var hurt = 0f;
        foreach (var type in HurtTypes)
        {
            if (delta.DamageDict.TryGetValue(type, out var amount) && amount > 0)
                hurt += amount.Float();
        }

        if (hurt < CryThreshold || _mobState.IsIncapacitated(ent))
            return;

        var now = _timing.CurTime;
        if (_next.TryGetValue(ent, out var next) && now < next)
            return;

        // Чистим устаревшие записи, чтобы словарь не рос за раунд (отдельная подписка на снятие компонента
        // для DHTraumaComponent невозможна — он уже занят DHTraumaSystem).
        if (_next.Count > 256)
        {
            foreach (var key in _next.Where(p => p.Value < now).Select(p => p.Key).ToList())
                _next.Remove(key);
        }

        var scream = hurt >= ScreamThreshold;
        var chance = scream ? ScreamChance : CryChance;
        if (_stims.IsStimmed(ent))
            chance = StimmedChance;
        else if (now < trauma.PainSuppressionUntil && trauma.PainSuppression > 0f)
            chance *= SuppressedFactor;

        if (!_random.Prob(chance))
            return;

        _next[ent] = now + Cooldown;

        // Под боевым стимулятором — боевой клич своей стороны вместо крика боли (решение автора 2026-12-04).
        if (_stims.IsStimmed(ent))
        {
            foreach (var warcry in Warcries)
            {
                if (_proto.HasIndex<EmotePrototype>(warcry) && _chat.TryEmoteWithChat(ent, warcry))
                    return;
            }
        }

        _chat.TryEmoteWithChat(ent, scream ? ScreamEmote : CryEmote);
    }
}
