using Content.IntegrationTests.Fixtures;
using Content.Server._DarkestHour.Rastar;
using Content.Server.Mind;
using Content.Shared._DarkestHour.Rastar;
using Robust.Shared;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests;

public sealed class DHRastarVisibilityTest : GameTest
{
    public override PoolSettings PoolSettings => new() { Connected = true, DummyTicker = false, Dirty = true };

    [Test]
    public async Task MindIsVisibleOnlyToRastarAndGhostViewers()
    {
        await Server.WaitPost(() => Server.CfgMan.SetCVar(CVars.NetPVS, true));
        await Pair.CreateTestMap();
        var coords = Pair.TestMap!.GridCoords;
        var minds = Server.System<MindSystem>();
        var rastar = Server.System<DHRastarSystem>();
        EntityUid human = default;
        EntityUid observer = default;
        EntityUid mindBody = default;
        EntityUid revenant = default;
        var processed = new EntityUid[4];
        EntityUid playerMind = default;
        NetEntity rastarMind = default;
        NetEntity ghost = default;
        NetEntity mark = default;

        await Server.WaitAssertion(() =>
        {
            human = SSpawnAtPosition("MobHuman", coords);
            minds.MakeSentient(human);
            playerMind = minds.CreateMind(ServerSession!.UserId, "Visibility test");
            minds.TransferTo(playerMind, human);
            mindBody = SSpawnAtPosition("DHRastarMindPlayer", coords);
            rastarMind = SEntMan.GetNetEntity(mindBody);
            mark = SEntMan.GetNetEntity(SSpawnAtPosition("DHRastarHuntMark", coords));
            ghost = SEntMan.GetNetEntity(SSpawnAtPosition("MobObserver", coords));
            observer = SSpawnAtPosition("MobObserver", coords);
            revenant = SSpawnAtPosition("MobRevenant", coords);
            processed[0] = SSpawnAtPosition("DHRastarHunter", coords);
            processed[1] = SSpawnAtPosition("DHRastarRam", coords);
            processed[2] = SSpawnAtPosition("DHRastarSprayer", coords);
            processed[3] = SSpawnAtPosition("DHRastarSporebearer", coords);
        });

        await Pair.RunTicksSync(30);
        await AssertVisible(rastarMind, false);
        await AssertVisible(mark, false);
        await AssertVisible(ghost, false);

        await Server.WaitPost(() => rastar.MakeStricken(human));
        await Pair.RunTicksSync(30);
        await AssertVisible(rastarMind, true);
        await AssertVisible(mark, true);
        await AssertVisible(ghost, false);

        await Server.WaitPost(() => SEntMan.RemoveComponent<DHRastarStrickenComponent>(human));
        await Pair.RunTicksSync(30);
        await AssertVisible(rastarMind, false);
        await AssertVisible(mark, false);
        await AssertVisible(ghost, false);

        await Server.WaitPost(() => minds.TransferTo(playerMind, observer));
        await Pair.RunTicksSync(30);
        await AssertVisible(rastarMind, true);
        await AssertVisible(ghost, true);

        await Server.WaitPost(() => minds.TransferTo(playerMind, revenant));
        await Pair.RunTicksSync(30);
        await AssertVisible(rastarMind, true);
        await AssertVisible(ghost, true);

        foreach (var body in processed)
        {
            await Server.WaitPost(() => minds.TransferTo(playerMind, body));
            await Pair.RunTicksSync(30);
            await AssertVisible(rastarMind, true);
            await AssertVisible(ghost, false);
        }

        await Server.WaitPost(() => minds.TransferTo(playerMind, mindBody));
        await Pair.RunTicksSync(30);
        await AssertVisible(rastarMind, true);
        await AssertVisible(ghost, false);
    }

    private async Task AssertVisible(NetEntity netEntity, bool expected)
    {
        await Client.WaitAssertion(() =>
        {
            var visible = CEntMan.TryGetEntity(netEntity, out var entity) &&
                          CEntMan.EntityExists(entity.Value) &&
                          (CEntMan.GetComponent<MetaDataComponent>(entity.Value).Flags & MetaDataFlags.Detached) == 0;
            Assert.That(visible, Is.EqualTo(expected));
        });
    }
}
