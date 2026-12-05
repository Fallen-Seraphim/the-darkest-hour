using Content.Shared._DarkestHour.Rastar;
using Content.Shared.Popups;

namespace Content.Server._DarkestHour.Rastar;

public sealed partial class DHRastarSystem
{
    private void UpdatePersonalBiomass()
    {
        var query = EntityQueryEnumerator<DHRastarPersonalBiomassComponent>();
        while (query.MoveNext(out var uid, out var biomass))
        {
            if (!_mobState.IsAlive(uid) || biomass.Amount >= biomass.Maximum)
                continue;

            biomass.Amount = Math.Min(biomass.Maximum, biomass.Amount + (OnCover(uid) ? biomass.CoverRegen : biomass.Regen));
            Dirty(uid, biomass);
        }
    }

    private bool HasPersonalBiomass(EntityUid uid, float cost)
    {
        if (TryComp<DHRastarPersonalBiomassComponent>(uid, out var biomass) && biomass.Amount >= cost)
            return true;

        _popup.PopupEntity(Loc.GetString("dh-rastar-personal-biomass-insufficient"), uid, uid, PopupType.SmallCaution);
        return false;
    }

    private bool SpendPersonalBiomass(EntityUid uid, float cost)
    {
        if (!HasPersonalBiomass(uid, cost))
            return false;

        var biomass = Comp<DHRastarPersonalBiomassComponent>(uid);
        biomass.Amount -= cost;
        Dirty(uid, biomass);
        return true;
    }
}
