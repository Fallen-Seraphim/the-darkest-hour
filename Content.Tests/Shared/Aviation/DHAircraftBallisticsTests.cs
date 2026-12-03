using Content.Shared._DarkestHour.Aviation;
using NUnit.Framework;

namespace Content.Tests.Shared.Aviation;

[TestFixture, TestOf(typeof(DHAircraftBallistics))]
[Parallelizable(ParallelScope.All)]
public sealed class DHAircraftBallisticsTests
{
    [TestCase(DHAircraftMunition.MissileAT, true, true)]
    [TestCase(DHAircraftMunition.MissileHE, true, true)]
    [TestCase(DHAircraftMunition.AntiRadiation, true, false)]
    [TestCase(DHAircraftMunition.Thermobaric, true, false)]
    [TestCase(DHAircraftMunition.BombHE, false, false)]
    public void MissileClassificationMatchesTargeting(DHAircraftMunition munition, bool expectedMissile, bool expectedLock)
    {
        Assert.That(DHAircraftBallistics.IsMissile(munition), Is.EqualTo(expectedMissile));
        Assert.That(DHAircraftBallistics.RequiresMissileLock(munition), Is.EqualTo(expectedLock));
    }
}
