using Content.IntegrationTests.Fixtures;
using Content.Server._DarkestHour.Assault;
using Content.Shared._DarkestHour.Assault;
using Content.Shared.GameTicking.Components;
using Content.Shared.Radio.Components;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._DarkestHour;

[TestFixture, NonParallelizable]
public sealed class DHSiegeResultTest : GameTest
{
    public override PoolSettings PoolSettings => new() { InLobby = true, Dirty = true };

    [Test]
    public async Task MusicFollowsBothSidesOfEachConflict()
    {
        var map = await Pair.CreateTestMap();
        await Pair.Server.WaitAssertion(() =>
        {
            var system = Server.System<DHAssaultRuleSystem>();
            Assert.That(system.RoundTheme(), Is.Null);
            var rule = SSpawnAtPosition("DHAssaultRule", map.GridCoords);
            SEntMan.EnsureComponent<ActiveGameRuleComponent>(rule);
            var conflict = SEntMan.GetComponent<DHWaldenConflictRuleComponent>(rule);
            var assault = SEntMan.GetComponent<DHAssaultRuleComponent>(rule);
            foreach (var (id, attack, defend) in new[]
                     { ("DHWaldenVAL18", "03", "04"), ("DHWaldenVAL7", "03", "05"), ("DHWaldenVAL24", "04", "05") })
            {
                conflict.Conflict = id;
                Server.System<DHWaldenConflictSystem>().ApplyPendingOrDefault(rule);
                foreach (var (outcome, track) in new[]
                         {
                             (DHAssaultOutcome.None, "02"),
                             (DHAssaultOutcome.ImperialMajor, attack),
                             (DHAssaultOutcome.ImperialMinor, attack),
                             (DHAssaultOutcome.RepublicMajor, defend),
                             (DHAssaultOutcome.RepublicMinor, defend),
                         })
                {
#pragma warning disable RA0002 // Inject a completed result without ending the test server's round.
                    assault.Outcome = outcome;
#pragma warning restore RA0002
                    Assert.That(system.RoundTheme(), Is.EqualTo($"/Audio/_DarkestHour/Siege/{track}.ogg"));
                }
            }
        });
    }

    [Test]
    public async Task AirNetsReachBothCommandAndOperators()
    {
        var map = await Pair.CreateTestMap();
        await Pair.Server.WaitAssertion(() =>
        {
            foreach (var (command, headset, channel) in new[]
                     {
                         ("DHClothingHeadsetAltRepublicCommand", "DHRepublicAirHeadset", "DHRepublicAir"),
                         ("DHEKClothingHeadsetCommand", "DHEKAirHeadset", "DHExpeditionCorpsAir"),
                         ("DHClothingHeadsetAltImperialCommand", "DHClothingHeadsetAltImperialPilot", "DHImperialSkat"),
                     })
            {
                foreach (var id in new[] { command, headset })
                {
                    var radio = SSpawnAtPosition(id, map.GridCoords);
                    var channels = SEntMan.GetComponent<EncryptionKeyHolderComponent>(radio).Channels;
                    Assert.That(channels.Contains(channel), Is.True, id);
                    Assert.That(channels.Count, Is.GreaterThanOrEqualTo(id == command ? 6 : 4), id);
                }
            }
        });
    }
}
