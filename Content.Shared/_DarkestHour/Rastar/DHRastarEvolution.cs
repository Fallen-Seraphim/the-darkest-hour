using Content.Shared.Actions;
using Content.Shared.DoAfter;
using Robust.Shared.Map;
using Robust.Shared.Serialization;

namespace Content.Shared._DarkestHour.Rastar;

[RegisterComponent]
public sealed partial class DHRastarEvolutionComponent : Component
{
    [DataField]
    public DHRastarEvolutionStage Stage;

    [DataField]
    public DHRastarForm Form;

    [DataField]
    public DHRastarUpgrade Upgrade;
}

[Serializable, NetSerializable]
public enum DHRastarEvolutionStage : byte
{
    Stricken,
    Mature,
    Specialized,
    Upgraded,
}

[Serializable, NetSerializable]
public enum DHRastarForm : byte
{
    None,
    Ram,
    Hunter,
    Sprayer,
    Sporebearer,
}

[Serializable, NetSerializable]
public enum DHRastarUpgrade : byte
{
    None,
    Resilience,
    Power,
}

[Serializable, NetSerializable]
public enum DHRastarEvolutionChoice : byte
{
    Mature,
    Ram,
    Hunter,
    Sprayer,
    Sporebearer,
    Resilience,
    Power,
}

public static class DHRastarEvolution
{
    public static readonly Color MatureSkin = Color.FromHex("#425c32");

    public static bool TryGetCost(DHRastarEvolutionStage stage, DHRastarEvolutionChoice choice, out int cost)
    {
        cost = (stage, choice) switch
        {
            (DHRastarEvolutionStage.Stricken, DHRastarEvolutionChoice.Mature) => 60,
            (DHRastarEvolutionStage.Mature, DHRastarEvolutionChoice.Ram) => 150,
            (DHRastarEvolutionStage.Mature, DHRastarEvolutionChoice.Hunter) => 100,
            (DHRastarEvolutionStage.Mature, DHRastarEvolutionChoice.Sprayer) => 120,
            (DHRastarEvolutionStage.Mature, DHRastarEvolutionChoice.Sporebearer) => 120,
            (DHRastarEvolutionStage.Specialized, DHRastarEvolutionChoice.Resilience) => 100,
            (DHRastarEvolutionStage.Specialized, DHRastarEvolutionChoice.Power) => 100,
            _ => 0,
        };
        return cost > 0;
    }
}

[Serializable, NetSerializable]
public enum DHRastarEvolutionUiKey : byte
{
    Key,
}

[Serializable, NetSerializable]
public sealed class DHRastarEvolutionState(
    DHRastarEvolutionStage stage,
    DHRastarForm form,
    DHRastarUpgrade upgrade,
    int biomass,
    bool hasMind,
    bool nearProcessor) : BoundUserInterfaceState
{
    public readonly DHRastarEvolutionStage Stage = stage;
    public readonly DHRastarForm Form = form;
    public readonly DHRastarUpgrade Upgrade = upgrade;
    public readonly int Biomass = biomass;
    public readonly bool HasMind = hasMind;
    public readonly bool NearProcessor = nearProcessor;
}

[Serializable, NetSerializable]
public sealed class DHRastarEvolutionSelectMessage(DHRastarEvolutionChoice choice) : BoundUserInterfaceMessage
{
    public readonly DHRastarEvolutionChoice Choice = choice;
}

public sealed partial class DHRastarEvolutionMenuActionEvent : InstantActionEvent;

public sealed partial class DHRastarRushActionEvent : InstantActionEvent;

public sealed partial class DHRastarSlamActionEvent : EntityTargetActionEvent;

public sealed partial class DHRastarSporeShotActionEvent : WorldTargetActionEvent;

public sealed partial class DHRastarSubclassActionEvent : InstantActionEvent;

public sealed partial class DHRastarSubclassShotActionEvent : WorldTargetActionEvent;

[Serializable, NetSerializable]
public sealed partial class DHRastarRushDoAfterEvent : SimpleDoAfterEvent;

[Serializable, NetSerializable]
public sealed partial class DHRastarSlamDoAfterEvent : SimpleDoAfterEvent;

[Serializable, NetSerializable]
public sealed partial class DHRastarSporeShotDoAfterEvent : DoAfterEvent
{
    [DataField]
    public NetCoordinates Coordinates;

    private DHRastarSporeShotDoAfterEvent() { }

    public DHRastarSporeShotDoAfterEvent(NetCoordinates coordinates)
    {
        Coordinates = coordinates;
    }

    public override DoAfterEvent Clone() => new DHRastarSporeShotDoAfterEvent(Coordinates);
}

[Serializable, NetSerializable]
public sealed partial class DHRastarSupportDoAfterEvent : DoAfterEvent
{
    [DataField]
    public bool Mend;

    [DataField]
    public float Radius;

    [DataField]
    public float Heal;

    private DHRastarSupportDoAfterEvent() { }

    public DHRastarSupportDoAfterEvent(bool mend, float radius, float heal = 0f)
    {
        Mend = mend;
        Radius = radius;
        Heal = heal;
    }

    public override DoAfterEvent Clone() => new DHRastarSupportDoAfterEvent(Mend, Radius, Heal);
}
