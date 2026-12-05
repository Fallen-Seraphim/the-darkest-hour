using Robust.Shared.GameStates;

namespace Content.Shared._DarkestHour.Distress;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class DHExpeditionPointsComponent : Component
{
    [DataField, AutoNetworkedField]
    public int Points = 8000;
}

[RegisterComponent, NetworkedComponent]
public sealed partial class DHExpeditionSupplyConsoleComponent : Component;
