using Content.Shared.Damage;
using Robust.Shared.GameStates;

namespace Content.Shared._DarkestHour.Weapons.Hitscan;

/// <summary>
/// Hitscan rail slug damage (Shenhen/Monolith-style beam). Pair with
/// <see cref="Content.Shared._DarkestHour.Weapons.Ballistics.DHBallisticsComponent"/>
/// so modular armour classes still apply.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class DHHitscanRailDamageComponent : Component
{
    [DataField(required: true)]
    public DamageSpecifier Damage = new();
}
