using Content.Server._DarkestHour.Hearing;
using Content.Server._DarkestHour.Medical.Trauma;
using Content.Server.Chat.Systems;
using Content.Shared._DarkestHour.Medical.Stims;
using Content.Shared.Damage;
using Content.Shared.Damage.Systems;
using Content.Shared.EntityEffects;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Jittering;
using Content.Shared.Mobs.Systems;
using Content.Shared.Movement.Systems;
using Content.Shared.Popups;
using Content.Shared.StatusEffectNew;
using Content.Shared.Stunnable;
using Content.Shared.Weapons.Ranged.Components;
using Content.Shared.Weapons.Ranged.Systems;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Server._DarkestHour.Medical.Stims;

/// <summary>
/// Боевые стимуляторы (решения автора 2026-12-04). Пока реагент в крови — бонусы; кончился — откат, тяжесть которого
/// равна суммарной дозе захода в обычных дозах (15 ед.). Повторная доза во время отката продлевает действие, но
/// незавершённый откат переходит в долг и сделает следующий тяжелее. Двойная доза и больше уже во время действия
/// калечит; два разных стимулятора сразу бьют по сердцу. Тяжёлый откат убивает.
/// <list type="bullet">
/// <item>O⁴ — бег ×1,2, снимает удушье. Откат: одышка и удушье, бег до ×0,4. Передоз — ожог лёгких (пневмоторакс).</item>
/// <item>«Ярость» — боль притуплена (реагент), ближний бой ×1,3, бег ×1,05. Откат: обморок, боль, аритмия
/// (урон сердцу), слабость. Передоз — урон сердцу сразу.</item>
/// <item>«Фокус» — разброс ×0,65, звон и муть от разрывов вдвое слабее. Откат: тремор (разброс до ×2,5),
/// смазанная речь, мигрень, муть в глазах; с полуторной дозы — судороги с повреждением мозга.</item>
/// </list>
/// </summary>
public sealed partial class DHCombatStimSystem : EntitySystem
{
    [Dependency] private ChatSystem _chat = default!;
    [Dependency] private DHConcussionSystem _concussion = default!;
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private SharedGunSystem _gun = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedJitteringSystem _jitter = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private MovementSpeedModifierSystem _movement = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private StatusEffectsSystem _status = default!;
    [Dependency] private SharedStunSystem _stun = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private DHTraumaSystem _trauma = default!;

    /// <summary>Обычная доза (автоинъектор), единиц: тяжесть отката 1.</summary>
    public const float StandardDose = 15f;

    /// <summary>Сколько держится «действует» после последнего срабатывания метаболизма.</summary>
    private static readonly TimeSpan Grace = TimeSpan.FromSeconds(3);

    private static readonly TimeSpan TickInterval = TimeSpan.FromSeconds(1);

    private static readonly EntProtoId ForcedSleep = "StatusEffectForcedSleeping";
    private static readonly EntProtoId Slurred = "StatusEffectSlurred";

    private const float MaxSeverity = 4f;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<DHCombatStimComponent, ComponentStartup>((uid, comp, _) => comp.NextTick = _timing.CurTime);
    }

    #region API

    /// <summary>Действует ли сейчас хоть один боевой стимулятор (клич вместо крика боли).</summary>
    public bool IsStimmed(EntityUid uid)
    {
        if (!TryComp<DHCombatStimComponent>(uid, out var comp))
            return false;

        foreach (var state in comp.States.Values)
        {
            if (state.Active)
                return true;
        }

        return false;
    }

    /// <summary>Множитель звона и мути от разрывов («Фокус» — вдвое слабее).</summary>
    public float ConcussionFactor(EntityUid uid)
    {
        return Active(uid, DHStimKind.Focus) ? 0.5f : 1f;
    }

    /// <summary>Строки анализатора: что действует и какой откат идёт.</summary>
    public void AddSummary(EntityUid uid, List<string> lines)
    {
        if (!TryComp<DHCombatStimComponent>(uid, out var comp))
            return;

        var now = _timing.CurTime;
        foreach (var (kind, state) in comp.States)
        {
            var name = Loc.GetString(KindName(kind));
            if (state.Active)
            {
                lines.Add(Loc.GetString("dh-stim-analyzer-active", ("stim", name),
                    ("severity", SeverityKey(state.Dose / StandardDose))));
            }
            else if (state.Crashing)
            {
                lines.Add(Loc.GetString("dh-stim-analyzer-crash", ("stim", name),
                    ("severity", SeverityKey(state.Severity)),
                    ("seconds", (int) Math.Max(0, (state.CrashEnd - now).TotalSeconds))));
            }
        }
    }

    private static string KindName(DHStimKind kind) => $"dh-stim-kind-{kind.ToString().ToLowerInvariant()}";

    private string SeverityKey(float severity) => Loc.GetString(severity switch
    {
        >= 2f => "dh-stim-severity-lethal",
        >= 1.4f => "dh-stim-severity-heavy",
        >= 0.6f => "dh-stim-severity-normal",
        _ => "dh-stim-severity-light",
    });

    private bool Active(EntityUid uid, DHStimKind kind) =>
        TryComp<DHCombatStimComponent>(uid, out var comp) && comp.States.TryGetValue(kind, out var s) && s.Active;

    #endregion

    #region Приём

    /// <summary>Срабатывание метаболизма реагента-стимулятора.</summary>
    public void Dose(EntityUid uid, DHStimKind kind, float amount)
    {
        var comp = EnsureComp<DHCombatStimComponent>(uid);
        if (!comp.States.TryGetValue(kind, out var state))
        {
            state = new DHStimState();
            comp.States[kind] = state;
        }

        var now = _timing.CurTime;
        state.ActiveUntil = now + Grace;
        state.Dose += amount;

        if (state.Active)
            return;

        state.Active = true;
        // Откат не кончился: остаток уходит в долг нового захода — следующий откат тяжелее.
        if (state.Crashing)
        {
            var left = (float) Math.Clamp((state.CrashEnd - now) / (state.CrashEnd - state.CrashStart), 0, 1);
            state.Dose += state.Severity * StandardDose * left;
            state.Crashing = false;
        }

        _popup.PopupEntity(Loc.GetString($"dh-stim-onset-{kind.ToString().ToLowerInvariant()}"), uid, uid,
            PopupType.Medium);
        Refresh((uid, comp));
    }

    #endregion

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var now = _timing.CurTime;
        var query = EntityQueryEnumerator<DHCombatStimComponent>();
        var finished = new List<EntityUid>();
        while (query.MoveNext(out var uid, out var comp))
        {
            if (now < comp.NextTick)
                continue;

            comp.NextTick = now + TickInterval;
            if (!Tick((uid, comp), now))
                finished.Add(uid);
        }

        foreach (var uid in finished)
        {
            RemComp<DHCombatStimComponent>(uid);
            RefreshGuns(uid);
        }
    }

    /// <summary>Секунда жизни под стимуляторами. false — всё кончилось, компонент можно снять.</summary>
    private bool Tick(Entity<DHCombatStimComponent> ent, TimeSpan now)
    {
        var dead = _mobState.IsDead(ent);
        var anything = false;
        var active = 0;

        foreach (var (kind, state) in ent.Comp.States)
        {
            if (state.Active && now > state.ActiveUntil)
                StartCrash(ent, kind, state, now);

            if (state.Crashing && now >= state.CrashEnd)
            {
                state.Crashing = false;
                state.Severity = 0f;
                if (!dead)
                    _popup.PopupEntity(Loc.GetString("dh-stim-crash-over"), ent, ent, PopupType.Medium);
            }

            if (state.Active)
                active++;

            anything |= state.Active || state.Crashing;
            if (dead)
                continue;

            if (state.Active)
                TickActive(ent, kind, state);
            else if (state.Crashing)
                TickCrash(ent, kind, state, now);
        }

        // Два разных стимулятора сразу — сердце не выдерживает.
        if (active >= 2 && !dead)
        {
            _trauma.InjureOrgan(ent, "Heart", 0.15f * (active - 1));
            if (_random.Prob(0.05f))
                _popup.PopupEntity(Loc.GetString("dh-stim-mixed"), ent, ent, PopupType.MediumCaution);
        }

        Refresh(ent);
        return anything;
    }

    private void StartCrash(Entity<DHCombatStimComponent> ent, DHStimKind kind, DHStimState state, TimeSpan now)
    {
        state.Active = false;
        state.Crashing = true;
        state.CrashOnset = false;
        state.Severity = Math.Clamp(state.Dose / StandardDose, 0.2f, MaxSeverity);
        state.Dose = 0f;
        state.CrashStart = now;
        state.CrashEnd = now + TimeSpan.FromSeconds(Math.Min(600f, 60f + 120f * state.Severity));
        if (!_mobState.IsDead(ent))
        {
            _popup.PopupEntity(Loc.GetString($"dh-stim-crash-{kind.ToString().ToLowerInvariant()}"), ent, ent,
                PopupType.LargeCaution);
        }
    }

    /// <summary>Во время действия: O⁴ снимает удушье; двойная доза и больше — передозировка.</summary>
    private void TickActive(EntityUid uid, DHStimKind kind, DHStimState state)
    {
        var overdose = state.Dose > StandardDose * 2f;
        switch (kind)
        {
            case DHStimKind.Oxygen4:
                Damage(uid, "Asphyxiation", -1.5f);
                if (overdose && _random.Prob(0.03f))
                {
                    _trauma.CausePneumothorax(uid);
                    _popup.PopupEntity(Loc.GetString("dh-stim-overdose-oxygen4"), uid, uid, PopupType.MediumCaution);
                }

                break;
            case DHStimKind.Fury:
                if (overdose)
                {
                    _trauma.InjureOrgan(uid, "Heart", 0.2f);
                    if (_random.Prob(0.05f))
                        _popup.PopupEntity(Loc.GetString("dh-stim-overdose-fury"), uid, uid, PopupType.MediumCaution);
                }

                break;
            case DHStimKind.Focus:
                if (overdose && _random.Prob(0.03f))
                    Seizure(uid, 3f);
                break;
        }
    }

    /// <summary>Откат: каждую секунду, сила — по тяжести.</summary>
    private void TickCrash(EntityUid uid, DHStimKind kind, DHStimState state, TimeSpan now)
    {
        var s = state.Severity;
        var onset = !state.CrashOnset;
        state.CrashOnset = true;

        switch (kind)
        {
            case DHStimKind.Oxygen4:
                // Кислородная яма: удушье и одышка.
                Damage(uid, "Asphyxiation", 0.35f * s);
                if (_random.Prob(0.12f))
                    _chat.TryEmoteWithChat(uid, "Cough");
                if (_random.Prob(0.06f))
                    _popup.PopupEntity(Loc.GetString("dh-stim-crash-tick-oxygen4"), uid, uid, PopupType.MediumCaution);
                break;

            case DHStimKind.Fury:
                // Сердце: сначала обморок и вся притуплённая боль разом, дальше аритмия.
                if (onset)
                {
                    _status.TryUpdateStatusEffectDuration(uid, ForcedSleep, TimeSpan.FromSeconds(10f + 10f * s));
                    _trauma.AddPain(uid, 30f * s);
                }

                _trauma.InjureOrgan(uid, "Heart", 0.12f * s);
                if (_random.Prob(0.06f))
                {
                    _jitter.DoJitter(uid, TimeSpan.FromSeconds(2), true);
                    _popup.PopupEntity(Loc.GetString("dh-stim-crash-tick-fury"), uid, uid, PopupType.MediumCaution);
                }

                break;

            case DHStimKind.Focus:
                // Мигрень и тремор; с полуторной дозы — судороги.
                _status.TryUpdateStatusEffectDuration(uid, Slurred, TimeSpan.FromSeconds(3));
                if (_random.Prob(0.15f))
                    _jitter.DoJitter(uid, TimeSpan.FromSeconds(3), true, 4f, 6f);
                if (_random.Prob(0.08f))
                {
                    _concussion.Blind(uid, Math.Min(1f, 0.3f * s));
                    _trauma.AddPain(uid, 15f * s);
                    _popup.PopupEntity(Loc.GetString("dh-stim-crash-tick-focus"), uid, uid, PopupType.MediumCaution);
                }

                if (s >= 1.5f && _random.Prob(0.04f))
                    Seizure(uid, 2f * s);
                break;
        }
    }

    private void Seizure(EntityUid uid, float brain)
    {
        _stun.TryKnockdown(uid, TimeSpan.FromSeconds(4), true);
        _jitter.DoJitter(uid, TimeSpan.FromSeconds(5), true, 20f, 12f);
        _trauma.InjureOrgan(uid, "Brain", brain);
        _popup.PopupEntity(Loc.GetString("dh-stim-seizure", ("target", uid)), uid, PopupType.MediumCaution);
    }

    private void Damage(EntityUid uid, string type, float amount)
    {
        var spec = new DamageSpecifier();
        spec.DamageDict[type] = Content.Shared.FixedPoint.FixedPoint2.New(amount);
        _damageable.TryChangeDamage(uid, spec, ignoreResistances: true, interruptsDoAfters: false);
    }

    /// <summary>Пересчитать множители: действие и откаты всех стимуляторов.</summary>
    private void Refresh(Entity<DHCombatStimComponent> ent)
    {
        var speed = 1f;
        var melee = 1f;
        var spread = 1f;
        foreach (var (kind, state) in ent.Comp.States)
        {
            var s = state.Severity;
            switch (kind)
            {
                case DHStimKind.Oxygen4 when state.Active:
                    speed *= 1.2f;
                    break;
                case DHStimKind.Oxygen4 when state.Crashing:
                    speed *= MathF.Max(0.4f, 1f - 0.3f * s);
                    break;
                case DHStimKind.Fury when state.Active:
                    melee *= 1.3f;
                    speed *= 1.05f;
                    break;
                case DHStimKind.Fury when state.Crashing:
                    speed *= MathF.Max(0.5f, 1f - 0.2f * s);
                    melee *= 0.8f;
                    break;
                case DHStimKind.Focus when state.Active:
                    spread *= 0.65f;
                    break;
                case DHStimKind.Focus when state.Crashing:
                    spread *= MathF.Min(2.5f, 1f + 0.5f * s);
                    break;
            }
        }

        var comp = ent.Comp;
        var speedChanged = MathF.Abs(comp.SpeedModifier - speed) >= 0.001f;
        var spreadChanged = MathF.Abs(comp.SpreadModifier - spread) >= 0.001f;
        if (!speedChanged && !spreadChanged && MathF.Abs(comp.MeleeModifier - melee) < 0.001f)
            return;

        comp.SpeedModifier = speed;
        comp.MeleeModifier = melee;
        comp.SpreadModifier = spread;
        Dirty(ent);

        if (speedChanged)
            _movement.RefreshMovementSpeedModifiers(ent.Owner);
        if (spreadChanged)
            RefreshGuns(ent);
    }

    private void RefreshGuns(EntityUid uid)
    {
        foreach (var held in _hands.EnumerateHeld(uid))
        {
            if (HasComp<GunComponent>(held))
                _gun.RefreshModifiers(held);
        }
    }
}

/// <summary>Срабатывание метаболизма стимулятора → <see cref="DHCombatStimSystem.Dose"/>.</summary>
public sealed partial class DHCombatStimEntityEffectSystem : EntityEffectSystem<MetaDataComponent, DHCombatStim>
{
    [Dependency] private DHCombatStimSystem _stims = default!;

    protected override void Effect(Entity<MetaDataComponent> entity, ref EntityEffectEvent<DHCombatStim> args)
    {
        _stims.Dose(entity, args.Effect.Kind, args.Effect.Dose * args.Scale);
    }
}
