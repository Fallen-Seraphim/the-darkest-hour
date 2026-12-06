using Robust.Shared.GameStates;

namespace Content.Shared._DarkestHour.Rastar;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class DHRastarPersonalBiomassComponent : Component
{
    [DataField, AutoNetworkedField]
    public float Amount = 100f;

    [DataField, AutoNetworkedField]
    public float Maximum = 100f;

    [DataField]
    public float Regen = 2f;

    [DataField]
    public float CoverRegen = 4f;
}
