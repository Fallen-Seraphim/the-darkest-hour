using Content.Server.Atmos;
using Content.Server.Atmos.EntitySystems;
using Content.Shared.Atmos;
using Content.Shared.Atmos.Components;
using Content.Shared.Atmos.Piping.Unary.Components;
using Content.Shared.Atmos.Reactions;
using JetBrains.Annotations;

namespace Content.Server._DarkestHour.Atmos.Reactions;

/// <summary>
/// Тетракислород O⁴ (боевой стимулятор, решение автора 2026-12-04) устойчив только под давлением баллона или
/// канистры. Где угодно ещё — в комнате, трубах, контейнерах — сразу распадается на кислород: O⁴ → 2 O₂.
/// </summary>
[UsedImplicitly]
public sealed partial class DHTetraoxygenDecayReaction : IGasReactionEffect
{
    public ReactionResult React(GasMixture mixture, IGasMixtureHolder? holder, AtmosphereSystem atmosphereSystem,
        float heatScale)
    {
        if (holder is GasTankComponent or GasCanisterComponent)
            return ReactionResult.NoReaction;

        var moles = mixture.GetMoles(Gas.Tetraoxygen);
        if (moles <= 0f)
            return ReactionResult.NoReaction;

        mixture.AdjustMoles(Gas.Tetraoxygen, -moles);
        mixture.AdjustMoles(Gas.Oxygen, moles * 2f);
        return ReactionResult.Reacting;
    }
}
