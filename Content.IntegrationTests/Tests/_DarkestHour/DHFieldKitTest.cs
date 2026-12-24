using Content.IntegrationTests.Fixtures;
using Content.Shared.Storage;
using Content.Shared.Storage.EntitySystems;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;

namespace Content.IntegrationTests.Tests._DarkestHour;

[TestFixture, NonParallelizable]
public sealed class DHFieldKitTest : GameTest
{
    public override PoolSettings PoolSettings => new() { InLobby = true };

    [Test]
    public async Task FactionStorageFilters()
    {
        await Pair.Server.WaitAssertion(() =>
        {
            var entities = Pair.Server.ResolveDependency<IEntityManager>();
            var storage = entities.System<SharedStorageSystem>();
            EntityUid Spawn(string id) => entities.SpawnEntity(id, MapCoordinates.Nullspace);

            void Check(string id, string allowed, string denied)
            {
                var container = Spawn(id);
                var good = Spawn(allowed);
                var bad = Spawn(denied);
                Assert.That(storage.CanInsert(container, good, out var reason), Is.True, $"{id} rejected {allowed} ({reason})");
                Assert.That(storage.CanInsert(container, bad, out _), Is.False, $"{id} accepted {denied}");
                entities.DeleteEntity(container);
                entities.DeleteEntity(good);
                entities.DeleteEntity(bad);
            }

            void CheckCapacity(string id, string magazine, int count)
            {
                var container = Spawn(id);
                for (var i = 0; i < count; i++)
                    Assert.That(storage.Insert(container, Spawn(magazine), out _, playSound: false), Is.True, $"{id} slot {i + 1}");

                var extra = Spawn(magazine);
                Assert.That(storage.CanInsert(container, extra, out _), Is.False, $"{id} exceeded {count} slots");
                entities.DeleteEntity(extra);
                entities.DeleteEntity(container);
            }

            Check("DHOncClothingBeltSwordBelt", "Cutlass", "Crowbar");
            Check("DHOncClothingOuterGreenMagazineVest", "DHMagazineIR17RR", "Cutlass");
            Check("DHOncClothingOuterCtToolVest", "Welder", "Cutlass");
            Check("DHOncClothingOuterMedicalVest", "DHSplint", "Crowbar");
            Check("DHOncClothingOuterGreenSidearmVest", "DHWeaponPistolIMP17", "Crowbar");

            foreach (var (faction, magazine, grenade) in new[]
            {
                ("Imperial", "DHMagazine145x114Std", "DHGrenadeImpFrag"),
                ("Republic", "DHMagazine556x45FMG", "DHGrenadeRepFrag"),
                ("Onc", "DHMagazineABZ9CLN", "ExGrenade"),
            })
            {
                var belt = $"DH{faction}ClothingBelt";
                var pouch = $"DH{faction}Pouch";
                foreach (var (kind, allowed, denied) in new[]
                {
                    ("Magazine", magazine, grenade),
                    ("Grenade", grenade, magazine),
                    ("Medical", "DHSplint", magazine),
                    ("Tool", "Crowbar", grenade),
                    ("General", magazine, pouch + "Tool"),
                })
                {
                    Check(belt + kind + "Belt", allowed, denied);
                    Check(pouch + kind, allowed, denied);
                }

                foreach (var suffix in new[] { "MedicFilled", "ToolFilled" })
                {
                    var filled = Spawn(belt + suffix);
                    var items = entities.GetComponent<StorageComponent>(filled).Container.ContainedEntities;
                    Assert.That(items, Has.Count.EqualTo(6), belt + suffix);
                    entities.DeleteEntity(filled);
                }

                CheckCapacity(pouch + "Magazine", magazine, 4);
                CheckCapacity(belt + "MagazineBelt", magazine, 8);
                CheckCapacity(belt + "Webbing", magazine, 8);
                CheckCapacity(belt + "WebbingAssault", magazine, 12);
                Check(belt + "HandgunBelt", "DHWeaponPistolIMP17", grenade);
                Check(belt + "Webbing", magazine, "FoodApple");
                Check(belt + "WebbingAssault", grenade, "FoodApple");
            }
        });
    }
}
