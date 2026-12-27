using Content.IntegrationTests.Fixtures;
using Content.Shared._DarkestHour.Clothing.ModularArmor;
using Content.Shared.Containers.ItemSlots;
using Content.Shared.PowerCell.Components;
using Content.Shared.Weapons.Ranged.Components;
using Content.Shared.Whitelist;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._DarkestHour;

[TestFixture, NonParallelizable]
public sealed class DHRaidTest : GameTest
{
    [Test]
    public async Task RaidLoadouts()
    {
        var map = await Pair.CreateTestMap();
        await Pair.Server.WaitAssertion(() =>
        {
            var slots = Server.System<ItemSlotsSystem>();
            var lists = Server.System<EntityWhitelistSystem>();
            EntityUid SpawnHere(string id) => SSpawnAtPosition(id, map.GridCoords);
            int Armor(string id, string part) => SEntMan.GetComponent<DHPartArmorComponent>(SpawnHere(id)).ClassFor(part);
            Assert.That(Armor("DHRaidHelmetLight", "Head"), Is.EqualTo(1));
            Assert.That(Armor("DHRaidHelmetHeavy", "Head"), Is.EqualTo(2));
            Assert.That(Armor("DHRaidVestLight", "Torso"), Is.EqualTo(2));
            Assert.That(Armor("DHRaidVestHeavy", "Torso"), Is.EqualTo(3));
            var oldMag = SpawnHere("DHMagazineFS2CLN");
            var oldAmmo = SpawnHere("DHCartridge558x63CLN");
            foreach (var (model, caliber) in new[] { ("SR1", "558x45"), ("SR2", "558x30"),
                         ("SR3S", "762x54R"), ("SR4", "762x54R"), ("PistolRaid", "558x30") })
            {
                var gun = SpawnHere("DHWeapon" + model);
                Assert.That(SEntMan.HasComponent<PowerCellSlotComponent>(gun), Is.False, model);
                Assert.That(slots.TryGetSlot(gun, "gun_magazine", out var mag), Is.True);
                Assert.That(slots.TryGetSlot(gun, "gun_chamber", out var chamber), Is.True);
                Assert.That(slots.GetItemOrNull(gun, "gun_magazine"), Is.Not.Null);
                Assert.That(slots.GetItemOrNull(gun, "gun_chamber"), Is.Not.Null);
                Assert.That(lists.IsWhitelistPass(mag!.Whitelist, oldMag), Is.False);
                Assert.That(lists.IsWhitelistPass(chamber!.Whitelist, oldAmmo), Is.False);
                foreach (var load in new[] { "FMJ", "AP", "HP", "I" })
                {
                    var clip = SpawnHere("DHMagazine" + model + load);
                    var ammo = SpawnHere("DHCartridgeRaid" + caliber + load);
                    Assert.That(lists.IsWhitelistPass(mag.Whitelist, clip), Is.True, model);
                    Assert.That(lists.IsWhitelistPass(chamber.Whitelist, ammo), Is.True, model);
                    Assert.That(SEntMan.HasComponent<BallisticAmmoProviderComponent>(clip), Is.True);
                    Assert.That(SEntMan.HasComponent<CartridgeAmmoComponent>(ammo), Is.True);
                }
            }
        });
    }
}
