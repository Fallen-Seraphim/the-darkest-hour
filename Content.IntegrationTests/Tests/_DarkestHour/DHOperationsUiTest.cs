using System.Collections.Generic;
using System.Linq;
using Content.Client._DarkestHour.Squads;
using Content.Shared._DarkestHour.Squads;
using Robust.Shared.Maths;
using Content.Client._DarkestHour.Vendors;
using Content.Client.Radio.Ui;
using Content.Client.UserInterface.Controls;
using Content.Client.UserInterface.Systems.Inventory.Windows;
using Content.Shared._DarkestHour.Vendors;
using Content.Shared.Radio.Components;
using Content.Client._DarkestHour.Overwatch;
using Content.Client._DarkestHour.TacticalMap;
using Robust.Shared.GameObjects;
using Content.Client._DarkestHour.Supply;
using Content.Client._DarkestHour.UI;
using Content.Client.HealthAnalyzer.UI;
using Content.Client.RoundEnd;
using Content.IntegrationTests.Fixtures;
using Content.Shared._DarkestHour.Assault;
using Content.Shared._DarkestHour.Overwatch;
using Content.Shared._DarkestHour.Supply;
using Content.Shared.MedicalScanner;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;

namespace Content.IntegrationTests.Tests._DarkestHour;

[TestFixture, NonParallelizable]
public sealed class DHOperationsUiTest : GameTest
{
    public override PoolSettings PoolSettings => new() { InLobby = true };

    [Test]
    public async Task TacticalMarksFollowFloorAndKeepLocalDraft()
    {
        await Pair.Client.WaitAssertion(() =>
        {
            var window = new DHTacticalMapWindow();
            var control = Descendants(window).OfType<DHTacticalMapControl>().Single();
            var ground = new NetEntity(101);
            var roof = new NetEntity(102);
            var state = new DHOverwatchState(DHAssaultFaction.Expedition, new(), new(), ground, 1, new())
            {
                Levels = [new() { Map = ground, Level = 0 }, new() { Map = roof, Level = 1 }],
            };
            var requests = new List<DHTacticalInkRequest>();
            window.OnInk += requests.Add;
            window.UpdateState(state);
            Assert.That(requests.Single().Map, Is.EqualTo(ground));
            var mark = new DHTacticalMark(default, default, 0, "A");
            control.Draft.Add(mark);
            window.ApplyInk(new(ground, 1, [mark], true, false));
            Assert.That(control.Draft, Has.Count.EqualTo(1));
            Assert.That(control.Published, Has.Count.EqualTo(1));
            control.SelectedLevel = 1;
            window.UpdateState(state);
            Assert.That(requests.Last().Map, Is.EqualTo(roof));
            window.ApplyInk(new(ground, 2, [mark], true, false));
            Assert.That(control.Published, Is.Empty);
            Assert.That(control.Draft, Is.Empty);
            control.SelectedLevel = 0;
            window.UpdateState(state);
            Assert.That(control.Draft.Single(), Is.EqualTo(mark));
            window.Dispose();
        });
    }

    [Test]
    public async Task WatchFiltersDoNotChangeOrderRecipients()
    {
        await Pair.Client.WaitAssertion(() =>
        {
            var window = new DHOverwatchWindow();
            var state = new DHOverwatchState(DHAssaultFaction.Expedition,
                [new() { Name = "Alex", Job = "Pilot", Health = 75 },
                 new() { Name = "Max", Job = "Medic", Status = DHOverwatchStatus.Critical }],
                new(), null, 0, new()) { FactionOrders = true, MaxOrderLength = 8 };
            window.UpdateState(state, null, null);
            var inputs = Descendants(window).OfType<LineEdit>().ToList();
            var search = inputs.First();
            var order = inputs.Last();
            Assert.That(order.Parent.Visible, Is.False);
            state.CanOrder = true;
            window.UpdateState(state, null, null);
            Assert.That(order.Parent.Visible, Is.True);
            var recipient = order.Parent.GetChild(0) as Label;
            var address = recipient.Text;
            var send = order.Parent.GetChild(3) as Button;
            Assert.That(send.Disabled, Is.True);
            order.SetText("Hold", true);
            Assert.That(send.Disabled, Is.False);
            search.SetText("pilot", true);
            Assert.That(Descendants(window).OfType<DHReadoutBar>().Count(), Is.EqualTo(1));
            Assert.That(recipient.Text, Is.EqualTo(address));
            Assert.That(order.Text, Is.EqualTo("Hold"));
            order.SetText("123456789", true);
            Assert.That(send.Disabled, Is.True);
        });
    }

    [Test]
    public async Task CommandTreeRetainsGraphDuringSearch()
    {
        await Pair.Client.WaitAssertion(() =>
        {
            var window = new DHCommandTreeWindow();
            var node = new DHCommandTreeNodeRow("a", "dh-supply-category-ammo", "dh-supply-ui-title",
                null, 1, 150, DHCommandTreeNodeState.Available, new(), new());
            window.UpdateState(new DHCommandTreeState(100, 10, [node]));
            var search = Descendants(window).OfType<LineEdit>().Single();
            search.SetText("not-a-match", true);
            var canvas = Descendants(window).OfType<DHCommandTreeCanvas>().Single();
            Assert.That(canvas.TryGetCard("a", out _), Is.True);
            search.SetText("", true);
            Assert.That(Descendants(window).OfType<Label>().Any(l => l.Text == "1 / 1"), Is.True);
        });
    }

    [Test]
    public async Task EmptyScannerAndReport()
    {
        await Pair.Client.WaitAssertion(() =>
        {
            var scanner = new HealthAnalyzerControl();
            var temperature = scanner.FindControl<Label>("TemperatureLabel");
            var initial = temperature.Text;
            scanner.Populate(new HealthAnalyzerUiState { Temperature = 310f });
            Assert.That(temperature.Text, Is.EqualTo(initial));
            Assert.That(scanner.FindControl<DHReadoutBar>("BloodMeter").Visible, Is.False);
            var report = new RoundEndSummaryWindow("Walden", "[bold]VAL-18-E[/bold]", TimeSpan.FromMinutes(15), 1, []);
            try
            {
                Assert.That(report.IsOpen, Is.True);
            }
            finally
            {
                report.Close();
            }
        });
    }

    [Test]
    public async Task ReattachEquipmentAndRefreshRadio()
    {
        await Pair.Client.WaitAssertion(() =>
        {
            var slots = new StrippingWindow().InventoryButtons;
            slots.AddButton(new SlotButton { SlotName = "belt" }, default);
            slots.ClearButtons();
            Assert.That(slots.GetButton("belt"), Is.Null);
            var belt = new SlotButton { SlotName = "belt" };
            slots.AddButton(belt, default);
            Assert.That(slots.GetButton("belt"), Is.SameAs(belt));

            var menu = new IntercomMenu();
            var radio = new IntercomComponent { SupportedChannels = ["Common", "CentCom"], CurrentChannel = "CentCom" };
            menu.Update((default, radio));
            menu.Update((default, radio));
            var channels = menu.FindControl<OptionButton>("ChannelOptions");
            Assert.That(channels.ItemCount, Is.EqualTo(2));
            Assert.That(channels.SelectedId, Is.EqualTo(1));
            radio.SupportedChannels.Clear();
            menu.Update((default, radio));
            Assert.That(channels.Disabled, Is.True);
            Assert.That(menu.FindControl<Button>("MicButton").Disabled, Is.True);
        });
    }

    [Test]
    public async Task VendorRespectsStockAndPermissionsDuringSearch()
    {
        await Pair.Client.WaitAssertion(() =>
        {
            var vendor = new DHGearVendorWindow();
            vendor.SetVendor(new DHGearVendorComponent
            {
                Sections = [new() { Name = "dh-kit-label", Entries = [
                    new() { Proto = "Crowbar" }, new() { Proto = "Crowbar" }, new() { Proto = "Crowbar" }] }],
            });
            var state = new DHGearVendorUserState([new() { Allowed = true, Choices = 1, Entries = [
                new() { Allowed = false, Stock = 1 }, new() { Allowed = true, Stock = 0 },
                new() { Allowed = true, Stock = -1 }] }]);
            vendor.UpdateState(state);
            int Rows() => Descendants(vendor).OfType<EntityPrototypeView>().Count();
            Assert.That(Rows(), Is.EqualTo(2));
            Descendants(vendor).OfType<Button>().Single(b => b.ToggleMode).Pressed = true;
            vendor.UpdateState(state);
            Assert.That(Rows(), Is.EqualTo(1));
            var search = Descendants(vendor).OfType<LineEdit>().Single();
            search.SetText("not-a-match", true);
            Assert.That(Rows(), Is.Zero);
            search.SetText("", true);
            state.Sections[0].Taken = 1;
            vendor.UpdateState(state);
            Assert.That(Rows(), Is.Zero);
        });
    }

    [Test]
    public async Task CombatReadoutsAndSquadSearch()
    {
        await Pair.Client.WaitAssertion(() =>
        {
            var gauge = new DHReadoutBar();
            gauge.SetReserve(59, 100, 60);
            Assert.That(gauge.Fill, Is.EqualTo(DHNavalPlot.Caution));
            Assert.That(gauge.Marker, Is.EqualTo(0.6f));
            gauge.SetReserve(60, 100, 60);
            Assert.That(gauge.Fill, Is.EqualTo(DHNavalPlot.Cyan));
            gauge.SetReserve(0, 0);
            Assert.That(gauge.Visible, Is.False);
            Assert.That(gauge.Marker, Is.Null);
            Assert.That(DHNavalPlot.ReserveColor(6, 30), Is.EqualTo(DHNavalPlot.Amber));
            Assert.That(DHNavalPlot.ReserveColor(0, 30), Is.EqualTo(DHNavalPlot.Caution));

            var console = new DHSquadConsoleWindow();
            var state = new DHSquadConsoleState([new("a", "Alpha", Color.White)],
                [new(default, "Alex", "Pilot", "a", true, true),
                 new(default, "Max", "Medic", "a", true, false),
                 new(default, "Sam", "Engineer", null, true, false)]);
            console.UpdateState(state);
            IEnumerable<string> Labels() => Descendants(console).OfType<Label>().Select(l => l.Text);
            var header = Labels().First(t => t != null && t.Contains("Alpha") && t.Contains("2"));
            var search = Descendants(console).OfType<LineEdit>().Single();
            search.SetText("medic", true);
            console.UpdateState(state);
            Assert.That(Labels(), Does.Contain(header));
            Assert.That(Labels(), Does.Contain("1 / 3"));
            search.SetText("alpha", true);
            Assert.That(Labels(), Does.Contain("2 / 3"));
        });
    }

    [Test]
    public async Task LobbyResizesWithoutCrowdingAtlas()
    {
        await Pair.Client.WaitAssertion(() =>
        {
            using var lobby = new Content.Client.Lobby.UI.LobbyGui();
            lobby.SetPanelWidth(650);
            var atlas = Descendants(lobby).OfType<Content.Client._DarkestHour.Lobby.DHWaldenAtlas>().Single();
            foreach (var width in new[] { 1280, 1920, 1024, 1280 })
            {
                var size = new System.Numerics.Vector2(width, width == 1920 ? 1080 : 720);
                lobby.Measure(size);
                lobby.Arrange(new UIBox2(default, size));
                lobby.Measure(size);
                lobby.Arrange(new UIBox2(default, size));
                Assert.That(lobby.RightSide.Width, Is.LessThanOrEqualTo(Math.Min(650, width * 0.36f) + 1));
                Assert.That(atlas.Width, Is.GreaterThan(width * 0.5f));
                Assert.That(atlas.Height, Is.GreaterThan(200));
            }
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
