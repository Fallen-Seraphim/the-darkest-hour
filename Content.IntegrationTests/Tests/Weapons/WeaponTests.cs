using Content.IntegrationTests.Tests.Interaction;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Systems;
using Content.Shared.FixedPoint;
using Content.Shared.Weapons.Ranged.Components;
using Content.Shared.Weapons.Ranged.Systems;
using Content.Shared.Wieldable.Components;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests.Weapons;

public sealed class WeaponTests : InteractionTest
{
    protected override string PlayerPrototype => "MobHuman"; // The default test mob only has one hand
    private static readonly EntProtoId MobHuman = "MobHuman";
    private static readonly EntProtoId Rmar = "DHWeaponSniperRMARASM1518";

    [Test]
    public async Task GunRequiresWieldTest()
    {
        var gunSystem = SEntMan.System<SharedGunSystem>();
        var damageSystem = SEntMan.System<DamageableSystem>();

        await AddAtmosphere(); // prevent the Urist from suffocating

        var urist = await SpawnTarget(MobHuman);

        var rifle = await PlaceInHands(Rmar);
        var rifleEntity = ToServer(rifle);

        Assert.That(HasComp<GunRequiresWieldComponent>(rifle),
            "Looks like you've removed the 'GunRequiresWield' component from the RMAR." +
            "If this was intentional, please update WeaponTests.cs to reflect this change!");

        // Hand selection starts one fire interval. Test the grip only once that lockout expires.
        var gun = Comp<GunComponent>(rifle);
        var timing = Server.ResolveDependency<Robust.Shared.Timing.IGameTiming>();
        var remaining = gun.NextFire - timing.CurTime;
        if (remaining > System.TimeSpan.Zero)
            await RunTicks((int) System.Math.Ceiling(remaining.TotalSeconds * timing.TickRate) + 1);

        Assert.That(gunSystem.CanShoot(gun), Is.True, "RMAR still on cooldown after selection");
        var startAmmo = gunSystem.GetAmmoCount(rifleEntity);
        var wieldComp = Comp<WieldableComponent>(rifle);

        Assert.That(startAmmo, Is.GreaterThan(0), "RMAR was spawned with no ammo!");
        Assert.That(wieldComp.Wielded, Is.False, "RMAR was spawned wielded!");

        await AttemptShoot(urist, false); // should fail due to not being wielded
        var updatedAmmo = gunSystem.GetAmmoCount(rifleEntity);

        Assert.That(updatedAmmo,
            Is.EqualTo(startAmmo),
            "RMAR discharged ammo when the weapon should not have fired!");
        Assert.That(damageSystem.GetTotalDamage(ToServer(urist)),
            Is.EqualTo(FixedPoint2.Zero),
            "Urist took damage when the weapon should not have fired!");

        await UseInHand();

        Assert.That(wieldComp.Wielded, Is.True, "RMAR failed to wield when interacted with!");

        await AttemptShoot(urist);
        updatedAmmo = gunSystem.GetAmmoCount(rifleEntity);

        Assert.That(updatedAmmo, Is.EqualTo(startAmmo - 1), "RMAR failed to discharge appropriate amount of ammo!");
        Assert.That(damageSystem.GetTotalDamage(ToServer(urist)),
            Is.GreaterThan(FixedPoint2.Zero),
            "RMAR was fired but urist sustained no damage!");
    }
}
