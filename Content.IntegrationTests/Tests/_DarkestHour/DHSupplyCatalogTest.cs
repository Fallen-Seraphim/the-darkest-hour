using System.Collections.Generic;
using System.Linq;
using Content.Client._DarkestHour.Supply;
using Content.IntegrationTests.Fixtures;
using Content.Shared._DarkestHour.Supply;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;

namespace Content.IntegrationTests.Tests._DarkestHour;

[TestFixture, NonParallelizable]
public sealed class DHSupplyCatalogTest : GameTest
{
    public override PoolSettings PoolSettings => new() { InLobby = true };

    [Test]
    public async Task CatalogFiltersSurviveStockUpdates()
    {
        await Pair.Client.WaitAssertion(() =>
        {
            var window = new DHSupplyWindow();
            var row = new DHSupplyStockRow("test", "ClothingBackpack", "dh-supply-category-ammo", 2) { Max = 4 };
            var state = new DHSupplyBuiState([row], true, DHSupplyElevatorMode.Lowered, 0, 0);
            window.UpdateState(state);
            var search = Descendants(window).OfType<LineEdit>().Single();
            var available = Descendants(window).OfType<Button>().Single(button => button.ToggleMode);
            int Icons() => Descendants(window).OfType<TextureRect>().Count(icon => icon.MinHeight == 32 && icon.Texture != null);

            Assert.That(Icons(), Is.EqualTo(1));
            search.SetText("NoMatchingCargoItem", true);
            Assert.That(Icons(), Is.Zero);
            search.SetText("", true);
            Assert.That(Icons(), Is.EqualTo(1));
            available.Pressed = true;
            row.Count = 0;
            window.UpdateState(state);
            Assert.That(Icons(), Is.Zero);
            state.Paid = true;
            state.Balance = 3;
            row.Price = 3;
            window.UpdateState(state);
            Assert.That(Icons(), Is.EqualTo(1));
            row.Price = 4;
            window.UpdateState(state);
            Assert.That(Icons(), Is.Zero);
        });
    }

    private static IEnumerable<Control> Descendants(Control root)
    {
        foreach (var child in root.Children)
        {
            yield return child;
            foreach (var nested in Descendants(child))
                yield return nested;
        }
    }
}
