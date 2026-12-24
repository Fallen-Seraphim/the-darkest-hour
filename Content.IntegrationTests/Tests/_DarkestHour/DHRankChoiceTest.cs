#nullable enable
using System.Collections.Generic;
using Robust.Shared.Prototypes;
using Content.IntegrationTests.Fixtures;
using Content.Server._DarkestHour.Characters;
using Content.Shared.Preferences;
using Content.Shared.Roles;

namespace Content.IntegrationTests.Tests._DarkestHour;

[TestFixture]
public sealed class DHRankChoiceTest : GameTest
{
    public override PoolSettings PoolSettings => new() { InLobby = true };

    [Test]
    public async Task SelectionSurvivesSavingButCannotBypassTime()
    {
        await Pair.Server.WaitAssertion(() =>
        {
            ProtoId<JobPrototype> jobId = "DHGarrisonInfantryOfficer";
            var job = SProtoMan.Index(jobId);
            const string junior = "DHRankRepublicSecondLieutenant";
            const string senior = "DHRankRepublicFirstLieutenant";
            var times = new Dictionary<string, TimeSpan>();
            var profile = new HumanoidCharacterProfile();
            string? Rank() => job.ResolveRank(SEntMan, SProtoMan, profile, times)?.Id;

            profile.DHDetails.PreferredRanks[job.ID] = senior;
            times[job.PlayTimeTracker.Id] = TimeSpan.FromHours(25) - TimeSpan.FromSeconds(1);
            Assert.That(Rank(), Is.EqualTo(junior));
            times[job.PlayTimeTracker.Id] = TimeSpan.FromHours(25);
            Assert.That(Rank(), Is.EqualTo(senior));
            var copy = profile.DHDetails.Clone();
            copy.PreferredRanks[job.ID] = junior;
            Assert.That(Rank(), Is.EqualTo(senior));
            profile.DHDetails = DHCharacterDetailsDb.Deserialize(DHCharacterDetailsDb.Serialize(copy));
            Assert.That(Rank(), Is.EqualTo(junior));
            profile.DHDetails.PreferredRanks[job.ID] = "DHRankRepublicPrivate";
            Assert.That(Rank(), Is.EqualTo(senior));
            profile.DHDetails.PreferredRanks.Clear();
            Assert.That(Rank(), Is.EqualTo(senior));
        });
    }
}
