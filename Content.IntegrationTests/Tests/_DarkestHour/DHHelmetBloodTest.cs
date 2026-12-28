using Content.IntegrationTests.Fixtures;
using Content.Shared._DarkestHour.Stains;
using Content.Shared.Inventory;
using Robust.Shared.GameObjects;
using Robust.Shared.Maths;

namespace Content.IntegrationTests.Tests._DarkestHour;

[TestFixture]
public sealed class DHHelmetBloodTest : GameTest
{
    [Test]
    public async Task OnlyWornBloodyHelmetTriggersOverlay()
    {
        var map = await Pair.CreateTestMap();
        var entities = Pair.Server.ResolveDependency<IEntityManager>();
        await Pair.Server.WaitAssertion(() =>
        {
            var stains = entities.System<DHItemStainSystem>();
            var inventory = entities.System<InventorySystem>();
            var wearer = entities.SpawnEntity("MobHuman", map.GridCoords);
            var helmet = entities.SpawnEntity("DHClothingHeadHelmetMB4Imp", map.GridCoords);
            var beret = entities.SpawnEntity("ClothingHeadHatBeretEngineering", map.GridCoords);
            Assert.That(inventory.TryEquip(wearer, helmet, "head"));
            Assert.That(stains.HasBloodyHelmet(wearer), Is.False);
            Assert.That(stains.TryStain(helmet, DHItemStainKind.Oil, Color.Black));
            Assert.That(stains.HasBloodyHelmet(wearer), Is.False);
            Assert.That(stains.TryClean(helmet));
            Assert.That(stains.TryStain(helmet, DHItemStainKind.Blood, Color.Red));
            Assert.That(stains.HasBloodyHelmet(wearer));
            Assert.That(stains.TryClean(helmet));
            Assert.That(stains.HasBloodyHelmet(wearer), Is.False);
            Assert.That(stains.TryStain(helmet, DHItemStainKind.Blood, Color.Red));
            Assert.That(inventory.TryUnequip(wearer, "head"));
            Assert.That(stains.HasBloodyHelmet(wearer), Is.False);
            Assert.That(inventory.TryEquip(wearer, beret, "head"));
            Assert.That(stains.TryStain(beret, DHItemStainKind.Blood, Color.Red));
            Assert.That(stains.HasBloodyHelmet(wearer), Is.False);
        });
    }
}
