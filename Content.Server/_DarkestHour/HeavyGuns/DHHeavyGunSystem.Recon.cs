using Content.Shared._DarkestHour.Assault;
using Content.Shared._DarkestHour.Recon;
using Content.Shared._DarkestHour.Vehicles;

namespace Content.Server._DarkestHour.HeavyGuns;

/// <summary>
/// Сторона целей скана. Сам скан — пост РЭР (DHScanSystem, переработка 2026-12-03); глобальный орбитальный скан убран.
/// </summary>
public sealed partial class DHHeavyGunSystem
{
    /// <summary>
    /// Миномёт — стороны того, кто его развернул (на поверхности станция у всех одна — база Республики, по ней
    /// сторону не понять).
    /// </summary>
    private void SetScanFactionFromUser(EntityUid target, EntityUid user)
    {
        if (TryComp<DHScanTargetComponent>(target, out var comp) && FactionOf(user) is { } faction)
            comp.Faction = faction;
    }

    /// <summary>Чей объект для скана.</summary>
    public DHAssaultFaction? ScanFactionOf(EntityUid uid, DHScanTargetComponent target)
    {
        if (target.Faction is { } faction)
            return faction;

        if (TryComp<DHVehicleComponent>(uid, out var vehicle))
            return vehicle.Faction;

        return FactionOf(uid);
    }
}
