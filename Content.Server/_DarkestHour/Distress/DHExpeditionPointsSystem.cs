using Content.Shared._DarkestHour.Distress;

namespace Content.Server._DarkestHour.Distress;

public sealed class DHExpeditionPointsSystem : EntitySystem
{
    public bool TrySpend(Entity<DHExpeditionPointsComponent> ent, int cost)
    {
        if (cost < 0 || ent.Comp.Points < cost)
            return false;

        ent.Comp.Points -= cost;
        Dirty(ent);
        return true;
    }

    public void Award(Entity<DHExpeditionPointsComponent> ent, int amount)
    {
        if (amount <= 0)
            throw new ArgumentOutOfRangeException(nameof(amount));

        ent.Comp.Points = checked(ent.Comp.Points + amount);
        Dirty(ent);
    }
}
