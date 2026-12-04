using Content.Shared.EntityEffects;
using Content.Shared.Movement.Systems;
using Content.Shared.Weapons.Melee;
using Content.Shared.Weapons.Melee.Events;
using Content.Shared.Weapons.Ranged.Components;
using Content.Shared.Weapons.Ranged.Events;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._DarkestHour.Medical.Stims;

// Боевые стимуляторы (решения автора 2026-12-04): O⁴, «Ярость», «Фокус». Дают бонусы, после конца действия — жёсткий
// откат, тем тяжелее, чем больше суммарная доза; при большой дозе откат убивает. Под стимулятором при попадании
// звучит боевой клич вместо крика боли. Код — DHCombatStimSystem (сервер).

[Serializable]
public enum DHStimKind : byte
{
    /// <summary>O⁴, тетракислород: бег, дыхание, выносливость. Откат — «кислородная яма».</summary>
    Oxygen4,

    /// <summary>«Ярость»: боль притуплена, ближний бой сильнее. Откат — сердце.</summary>
    Fury,

    /// <summary>«Фокус»: стрельба точнее, разрывы глушат слабее. Откат — тремор, мигрень, судороги.</summary>
    Focus,
}

/// <summary>Состояние одного стимулятора у бойца (только сервер).</summary>
public sealed class DHStimState
{
    /// <summary>Стимулятор в крови: продлевается каждым срабатыванием метаболизма.</summary>
    public TimeSpan ActiveUntil;

    /// <summary>Суммарная доза текущего захода, единиц (вместе с долгом незавершённого отката).</summary>
    public float Dose;

    public bool Active;

    /// <summary>Откат: тяжесть (1 — обычная доза) и конец.</summary>
    public float Severity;

    public TimeSpan CrashStart;
    public TimeSpan CrashEnd;

    public bool Crashing;

    /// <summary>Однократные события отката уже случились (обморок, судороги…).</summary>
    public bool CrashOnset;
}

/// <summary>
/// Боец под боевыми стимуляторами или в откате. Множители скорости, ближнего боя и разброса — сетевые (предсказание);
/// состояния стимуляторов — только на сервере.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState(true)]
public sealed partial class DHCombatStimComponent : Component
{
    [DataField, AutoNetworkedField]
    public float SpeedModifier = 1f;

    [DataField, AutoNetworkedField]
    public float MeleeModifier = 1f;

    [DataField, AutoNetworkedField]
    public float SpreadModifier = 1f;

    [ViewVariables]
    public Dictionary<DHStimKind, DHStimState> States = new();

    [ViewVariables]
    public TimeSpan NextTick;
}

/// <summary>Стимулятор действует: продлить действие и прибавить дозу (обычно — скорость метаболизма реагента).</summary>
public sealed partial class DHCombatStim : EntityEffectBase<DHCombatStim>
{
    [DataField(required: true)]
    public DHStimKind Kind;

    /// <summary>Единиц дозы за срабатывание при полном масштабе (= metabolismRate реагента).</summary>
    [DataField]
    public float Dose = 0.1f;

    public override string EntityEffectGuidebookText(IPrototypeManager prototype, IEntitySystemManager entSys) =>
        Loc.GetString("dh-entity-effect-guidebook-combat-stim", ("chance", Probability),
            ("kind", Loc.GetString($"dh-stim-kind-{Kind.ToString().ToLowerInvariant()}")));
}

/// <summary>Множители стимуляторов: скорость, ближний бой, разброс оружия в руках.</summary>
public sealed partial class DHCombatStimSharedSystem : EntitySystem
{
    [Dependency] private MovementSpeedModifierSystem _movement = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<DHCombatStimComponent, RefreshMovementSpeedModifiersEvent>(OnRefreshSpeed);
        SubscribeLocalEvent<DHCombatStimComponent, AfterAutoHandleStateEvent>(OnState);
        SubscribeLocalEvent<DHCombatStimComponent, ComponentRemove>(OnRemove);
        SubscribeLocalEvent<MeleeWeaponComponent, GetMeleeDamageEvent>(OnGetMeleeDamage);
        SubscribeLocalEvent<GunComponent, GunRefreshModifiersEvent>(OnGunRefresh);
    }

    private void OnRefreshSpeed(Entity<DHCombatStimComponent> ent, ref RefreshMovementSpeedModifiersEvent args)
    {
        if (MathF.Abs(ent.Comp.SpeedModifier - 1f) >= 0.001f)
            args.ModifySpeed(ent.Comp.SpeedModifier, ent.Comp.SpeedModifier);
    }

    private void OnState(Entity<DHCombatStimComponent> ent, ref AfterAutoHandleStateEvent args)
    {
        _movement.RefreshMovementSpeedModifiers(ent.Owner);
    }

    private void OnRemove(Entity<DHCombatStimComponent> ent, ref ComponentRemove args)
    {
        ent.Comp.SpeedModifier = 1f;
        if (!TerminatingOrDeleted(ent))
            _movement.RefreshMovementSpeedModifiers(ent.Owner);
    }

    private void OnGetMeleeDamage(Entity<MeleeWeaponComponent> ent, ref GetMeleeDamageEvent args)
    {
        if (TryComp<DHCombatStimComponent>(args.User, out var stim) && MathF.Abs(stim.MeleeModifier - 1f) >= 0.001f)
            args.Damage *= stim.MeleeModifier;
    }

    private void OnGunRefresh(Entity<GunComponent> ent, ref GunRefreshModifiersEvent args)
    {
        var holder = Transform(ent).ParentUid;
        if (!TryComp<DHCombatStimComponent>(holder, out var stim) || MathF.Abs(stim.SpreadModifier - 1f) < 0.001f)
            return;

        args.MinAngle *= stim.SpreadModifier;
        args.MaxAngle *= stim.SpreadModifier;
        args.AngleIncrease *= stim.SpreadModifier;
    }
}
