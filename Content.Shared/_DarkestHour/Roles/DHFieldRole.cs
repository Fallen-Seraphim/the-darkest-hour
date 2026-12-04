using Content.Shared.Actions;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._DarkestHour.Roles;

/// <summary>
/// Способности боевой роли (решение автора 2026-12-04): у каждой роли — активные действия и пассивный бонус.
/// Пулемётчикам, снайперу, огнемётчику и зенитчику выдаётся должностью, специалисту по вооружению Империи —
/// выбранным комплектом (<c>DHKitAutoEquip.setComponents</c>).
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class DHFieldRoleComponent : Component
{
    /// <summary>Действия, которые получает боец.</summary>
    [DataField]
    public List<EntProtoId> Actions = new();

    [ViewVariables]
    public List<EntityUid?> ActionEntities = new();

    /// <summary>Пассивно: разброс оружия в руках (1 — без изменений).</summary>
    [DataField, AutoNetworkedField]
    public float SpreadMultiplier = 1f;

    /// <summary>Пассивно: урон его пуль по дверям и шлюзам.</summary>
    [DataField, AutoNetworkedField]
    public float DoorDamageMultiplier = 1f;

    /// <summary>Пассивно: получаемый урон от огня (Heat).</summary>
    [DataField, AutoNetworkedField]
    public float HeatDamageMultiplier = 1f;

    /// <summary>Пассивно: время установки станка и гнезда пулемёта.</summary>
    [DataField, AutoNetworkedField]
    public float MountDelayMultiplier = 1f;

    /// <summary>Пассивно: время захвата цели ПЗРК.</summary>
    [DataField, AutoNetworkedField]
    public float ManpadsLockMultiplier = 1f;

    /// <summary>Пассивно: столько секунд неподвижности — и боец скрыт, как под маскировкой (0 — нет).</summary>
    [DataField, AutoNetworkedField]
    public float StillConcealDelay;
}

/// <summary>Временная боевая стойка от активной способности: рывок, прицельный огонь, задержка дыхания, подавление.</summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState, AutoGenerateComponentPause]
public sealed partial class DHCombatStanceComponent : Component
{
    [DataField, AutoNetworkedField]
    public float SpeedMultiplier = 1f;

    [DataField, AutoNetworkedField]
    public float SpreadMultiplier = 1f;

    [DataField, AutoNetworkedField]
    public float DamageMultiplier = 1f;

    [DataField, AutoNetworkedField]
    public bool KnockdownImmune;

    /// <summary>Попадания и пули рядом с точкой прицеливания подавляют противника.</summary>
    [DataField, AutoNetworkedField]
    public bool Suppressive;

    [DataField, AutoPausedField]
    public TimeSpan End;
}

/// <summary>Боец под подавляющим огнём: медленнее и стреляет хуже.</summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState, AutoGenerateComponentPause]
public sealed partial class DHSuppressedComponent : Component
{
    [DataField, AutoNetworkedField]
    public float SpeedMultiplier = 0.75f;

    [DataField, AutoNetworkedField]
    public float SpreadMultiplier = 1.6f;

    [DataField, AutoPausedField]
    public TimeSpan End;
}

/// <summary>Оружие в руках бойца с модификаторами роли/стойки: разброс и урон считаются от держащего.</summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class DHHolderModifiedGunComponent : Component;

/// <summary>Активная способность — боевая стойка на время.</summary>
public sealed partial class DHCombatStanceActionEvent : InstantActionEvent
{
    [DataField]
    public float Duration = 5f;

    [DataField]
    public float SpeedMultiplier = 1f;

    [DataField]
    public float SpreadMultiplier = 1f;

    [DataField]
    public float DamageMultiplier = 1f;

    [DataField]
    public bool KnockdownImmune;

    [DataField]
    public bool Suppressive;

    [DataField]
    public LocId? Popup;
}

/// <summary>«Огненная стена»: полоса огня поперёк взгляда в паре клеток впереди.</summary>
public sealed partial class DHFireWallActionEvent : InstantActionEvent
{
    [DataField]
    public int Length = 5;

    [DataField]
    public int Distance = 2;

    [DataField]
    public float Duration = 12f;
}

/// <summary>«Метка цели»: противник подсвечен на тактической карте своей стороны.</summary>
public sealed partial class DHMarkTargetActionEvent : EntityTargetActionEvent
{
    [DataField]
    public float Duration = 20f;
}

/// <summary>«Воздушная тревога»: воздушные цели противника на тактической карте и предупреждение своим рядом.</summary>
public sealed partial class DHAirAlertActionEvent : InstantActionEvent
{
    [DataField]
    public float Duration = 30f;

    [DataField]
    public float WarnRange = 30f;
}
