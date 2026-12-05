using Content.Shared.Actions;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._DarkestHour.Rastar;

// Растар (решение автора 2026-12-04, claude/distress-signal.md): агрессивная биомасса с коллективным сознанием.
// Сознание строит, покров растёт от ядра и узлов, споры заражают, заражённый становится Поражённым, Поражённый —
// Переработанным.

/// <summary>Принадлежит Растару: тела, Сознание, структуры. Покров их лечит и не замедляет.</summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class DHRastarComponent : Component;

/// <summary>Клетка покрова биомассы.</summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class DHRastarCoverComponent : Component;

/// <summary>Ядро или узел: от них растёт покров.</summary>
[RegisterComponent, AutoGenerateComponentPause]
public sealed partial class DHRastarSourceComponent : Component
{
    /// <summary>Радиус покрова, клеток.</summary>
    [DataField]
    public int Radius = 5;

    /// <summary>Сколько новых клеток за такт роста.</summary>
    [DataField]
    public int GrowthPerTick = 3;

    /// <summary>Ядро: его гибель — поражение Растара, Сознание без него угасает.</summary>
    [DataField]
    public bool Core;

    [DataField, AutoPausedField]
    public TimeSpan BoostUntil;
}

/// <summary>Важная структура, повреждение которой ощущает коллектив.</summary>
[RegisterComponent]
public sealed partial class DHRastarAlertComponent : Component;

/// <summary>Биологическая дверь, открываемая только телами Растара.</summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class DHRastarDoorComponent : Component;

/// <summary>Спорангий: периодически выбрасывает облако спор.</summary>
[RegisterComponent, AutoGenerateComponentPause]
public sealed partial class DHRastarSporangiumComponent : Component
{
    [DataField]
    public float Interval = 20f;

    [DataField]
    public float Radius = 2.5f;

    [DataField]
    public EntProtoId Cloud = "DHRastarSporeCloud";

    [DataField, AutoPausedField]
    public TimeSpan NextBurst;
}

/// <summary>Переработчик: перерабатывает трупы рядом — очки Сознанию и подъём трупа Поражённым.</summary>
[RegisterComponent, AutoGenerateComponentPause]
public sealed partial class DHRastarProcessorComponent : Component
{
    [DataField]
    public float Range = 1.2f;

    [DataField]
    public float Duration = 15f;

    [DataField]
    public int Points = 40;

    [ViewVariables]
    public EntityUid? Target;

    [DataField, AutoPausedField]
    public TimeSpan End;
}

/// <summary>
/// Сознание Растара: бестелесный разум, строящий структуры за очки биомассы; без ядра угасает.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class DHRastarMindComponent : Component
{
    [DataField, AutoNetworkedField]
    public int Points = 100;

    [DataField, AutoNetworkedField]
    public int MaxPoints = 400;

    /// <summary>Очков в секунду, плюс по одному за каждый узел.</summary>
    [DataField]
    public float Regen = 1f;

    [ViewVariables]
    public float Accumulator;

    [DataField]
    public List<EntProtoId> Actions = new();

    [ViewVariables]
    public List<EntityUid?> ActionEntities = new();

    /// <summary>Сколько осталось жить без ядра.</summary>
    [ViewVariables]
    public TimeSpan? CorelessUntil;
}

/// <summary>Заражённый спорами: скрытая инкубация, затем — Поражённый. Необратимо.</summary>
[RegisterComponent, AutoGenerateComponentPause]
public sealed partial class DHRastarInfectedComponent : Component
{
    [DataField]
    public float Incubation = 300f;

    [DataField, AutoPausedField]
    public TimeSpan Start;

    [DataField, AutoPausedField]
    public TimeSpan NextSymptom;
}

/// <summary>Одежда, защищающая от спор: противогаз, ОЗК.</summary>
[RegisterComponent]
public sealed partial class DHRastarSporeProtectionComponent : Component;

/// <summary>Поражённый: человек, проросший биомассой. Оружием не пользуется.</summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class DHRastarStrickenComponent : Component;

/// <summary>Удары заражают с этим шансом.</summary>
[RegisterComponent]
public sealed partial class DHRastarInfectiveMeleeComponent : Component
{
    [DataField]
    public float Chance = 0.25f;
}

/// <summary>Сознание растит структуру в выбранной клетке покрова.</summary>
public sealed partial class DHRastarBuildActionEvent : WorldTargetActionEvent
{
    [DataField(required: true)]
    public EntProtoId Structure;

    [DataField]
    public int Cost = 50;

    /// <summary>Не ближе этого к другой такой же структуре.</summary>
    [DataField]
    public float Spacing;
}

public sealed partial class DHRastarMarkActionEvent : WorldTargetActionEvent;

public sealed partial class DHRastarBoostActionEvent : WorldTargetActionEvent
{
    [DataField]
    public int Cost = 40;
}

/// <summary>Спороносец: облако спор вокруг себя.</summary>
public sealed partial class DHRastarSporeBurstActionEvent : InstantActionEvent
{
    [DataField]
    public float Radius = 2.5f;
}

/// <summary>Спороносец: подлечить тела Растара вокруг.</summary>
public sealed partial class DHRastarMendActionEvent : InstantActionEvent
{
    [DataField]
    public float Radius = 3f;

    [DataField]
    public float Heal = 30f;
}

/// <summary>Сознание: вернуться к ядру.</summary>
public sealed partial class DHRastarToCoreActionEvent : InstantActionEvent;

/// <summary>Сознание: сколько биомассы, узлов и тел.</summary>
public sealed partial class DHRastarStatusActionEvent : InstantActionEvent;

[Serializable, NetSerializable]
public enum DHRastarProcessorVisuals : byte
{
    Active,
}
