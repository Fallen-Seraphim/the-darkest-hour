using Content.Shared._DarkestHour.Shuttles.Rift;

namespace Content.IntegrationTests.Tests._DarkestHour;

[TestFixture]
public sealed class DHRiftExitTest
{
    [Test]
    public void ClearanceUsesSolidRadius()
    {
        var body = new DHCelestialBody { Radius = 5000, EnterableDepth = 1000 };
        Assert.That(DHCelestial.ExitWarning(body, 4299), Is.EqualTo("dh-rift-nav-exit-body"));
        Assert.That(DHCelestial.ExitWarning(body, 4300), Is.Null);
    }

    [Test]
    public void RadiationLimitIsInclusive()
    {
        var body = new DHCelestialBody { Radius = 5000, Radiation = 8, RadiationFalloff = 1000 };
        Assert.That(DHCelestial.ExitWarning(body, 5499), Is.EqualTo("dh-rift-nav-exit-radiation"));
        Assert.That(DHCelestial.ExitWarning(body, 5500), Is.Null);
    }
}
