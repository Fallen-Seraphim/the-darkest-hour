using System.Linq;
using System.Numerics;
using Content.Client._DarkestHour.Lobby;
using Content.Client._DarkestHour.Walden;
using Content.IntegrationTests.Fixtures;
using Robust.Shared.Maths;

namespace Content.IntegrationTests.Tests._DarkestHour;

[TestFixture, NonParallelizable]
public sealed class DHStarChartTest : GameTest
{
    public override PoolSettings PoolSettings => new() { InLobby = true };

    [Test]
    public async Task ChartOpensCatalogueAndWalden()
    {
        await Pair.Client.WaitAssertion(() =>
        {
            using var atlas = new DHWaldenAtlas();
            var map = atlas.Children.OfType<DHUniverseMap>().Single();
            var sector = atlas.Children.OfType<DHWaldenSectorMapControl>().Single();
            var size = new Vector2(1024, 720);
            atlas.Measure(size);
            atlas.Arrange(new UIBox2(default, size));
            Assert.That(map.Visible, Is.True);
            Assert.That(map.Width, Is.GreaterThan(500));
            Assert.That(DHUniverseMap.Systems.Select(w => w.Position), Is.Unique);

            foreach (var code in new[] { "ARG-001", "ARG-054" })
            {
                var argon = DHUniverseMap.Systems.Single(w => w.Code == code);
                Assert.That(argon.X, Is.GreaterThan(DHUniverseMap.Walden.X));
                Assert.That(argon.Y, Is.LessThan(DHUniverseMap.Walden.Y));
                map.ZoomAt(map.Pixel(argon.Position), 8);
                Assert.That(map.Visible, Is.True, code);
                map.ResetView();
            }

            var open = map.Open;
            foreach (var system in DHUniverseMap.Systems)
            {
                var picked = -1;
                map.Open = w => picked = w.Index;
                map.SelectAt(map.Pixel(system.Position));
                Assert.That(picked, Is.EqualTo(system.Index), system.Code);
            }
            map.Open = open;

            foreach (var w in DHUniverseMap.Worlds)
            {
                Assert.That(w.Name, Does.Not.StartWith("dh-chart-"));
                Assert.That(w.Note, Does.Not.StartWith("dh-chart-"));
                map.Open!.Invoke(w);
                Assert.That(map.Visible, Is.False, w.Code);
                var entries = DHAtlasSurvey.Build(w);
                Assert.That(entries.Count(e => e.World == w), Is.EqualTo(1));
                Assert.That(entries.Select(e => e.Body.Id), Is.Unique);
                for (var i = 1; i < entries.Length; i++)
                {
                    var item = entries[i];
                    var profile = item.Survey;
                    var parent = entries.Single(e => e.Body.Id == item.Body.OrbitParent);
                    Assert.That(profile.PeriodDays(parent.Survey.Mass, item.Body.Kind ==
                        Content.Shared._DarkestHour.Shuttles.Rift.DHCelestialKind.Moon), Is.Positive);
                    Assert.That(profile.Density, Is.InRange(500, 8000));
                    Assert.That(profile.Pressure > 0, Is.EqualTo(profile.Mix.Length > 0));
                    if (item.Surface == "earth")
                    {
                        Assert.That(profile.Gravity, Is.InRange(9.78, 9.84));
                        Assert.That(profile.Mass, Is.InRange(5.96e24, 5.99e24));
                    }
                    atlas.SelectBody(i);
                }
                atlas.ShowUniverse();
            }

            map.ZoomAt(map.Pixel(DHUniverseMap.Walden), 8);
            Assert.That(sector.Visible, Is.True);
            Assert.That(map.Visible, Is.False);
            foreach (var id in new[] { "VAL-1", "VAL-7", "VAL-18", "VAL-24" })
            {
                atlas.OpenSystem(id);
                Assert.That(sector.Visible, Is.False, id);
                var system = Robust.Shared.IoC.IoCManager.Resolve<Robust.Shared.Prototypes.IPrototypeManager>()
                    .Index<Content.Shared._DarkestHour.Shuttles.Rift.DHStarSystemPrototype>("DHSystem" + id.Replace("-", ""));
                for (var i = 0; i < system.Bodies.Count; i++)
                {
                    var body = system.Bodies[i];
                    var survey = DHAtlasSurvey.Walden(body).Survey;
                    if (body.Landable)
                    {
                        var pressure = body.SurfaceGases.Values.Sum() * 8.314462618 * body.SurfaceTemperature / 2500;
                        Assert.That(pressure, Is.EqualTo(survey.Pressure).Within(0.01));
                        Assert.That(body.SurfaceTemperature, Is.EqualTo(survey.Temperature));
                    }
                    atlas.SelectBody(i);
                }
                atlas.ShowSector();
            }

            atlas.ShowUniverse();
            map.ResetView();
            map.ZoomAt(map.Pixel(DHUniverseMap.Worlds[0].Position), 8);
            Assert.That(map.Visible, Is.True);
            map.ResetView();
            map.SelectAt(map.Pixel(DHUniverseMap.Walden));
            Assert.That(sector.Visible, Is.True);
        });
    }
}
