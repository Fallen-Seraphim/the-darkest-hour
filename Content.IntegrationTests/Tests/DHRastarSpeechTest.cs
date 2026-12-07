using System.Linq;
using System.Numerics;
using System.Reflection;
using System.Globalization;
using Content.Client.UserInterface.Systems.Chat;
using Content.IntegrationTests.Fixtures;
using Content.Server._DarkestHour.Distress;
using Content.Server.Chat.Systems;
using Content.Server.Mind;
using Content.Server.Radio.EntitySystems;
using Content.Shared.Chat;
using Content.Shared.Radio;
using Content.Shared.Radio.Components;
using Robust.Client.UserInterface;
using Robust.Shared.GameObjects;
using Robust.Shared.Localization;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.IntegrationTests.Tests;

public sealed class DHRastarSpeechTest : GameTest
{
    public override PoolSettings PoolSettings => new() { Connected = true, DummyTicker = false, Dirty = true };

    [Test]
    public async Task SpeechAndRadioRespectRecipients()
    {
        await Pair.CreateTestMap();
        var coords = Pair.TestMap!.GridCoords;
        var minds = Server.System<MindSystem>();
        var chat = Server.System<ChatSystem>();
        var radio = Server.System<RadioSystem>();
        var devices = Server.System<RadioDeviceSystem>();
        EntityUid human = default;
        EntityUid ally = default;
        EntityUid ghost = default;
        EntityUid source = default;
        EntityUid ordinarySpeaker = default;
        EntityUid playerMind = default;

        await Server.WaitAssertion(() =>
        {
            human = SSpawnAtPosition("MobHuman", coords);
            minds.MakeSentient(human);
            playerMind = minds.CreateMind(ServerSession!.UserId, "Speech test");
            minds.TransferTo(playerMind, human);
            ally = SSpawnAtPosition("DHRastarHunter", coords);
            ghost = SSpawnAtPosition("MobObserver", coords);
            source = SSpawnAtPosition("DHRastarMindPlayer", coords);
            ordinarySpeaker = SSpawnAtPosition("MobHuman", coords);
            SEntMan.EnsureComponent<IntrinsicRadioReceiverComponent>(human);
            SEntMan.EnsureComponent<ActiveRadioComponent>(human).Channels.Add("DHRastarMind");
        });
        await Pair.RunTicksSync(15);

        await Speak(source, "hiddenlocal", InGameICChatType.Speak);
        await AssertReceived("hiddenlocal", false);
        await Speak(source, "hiddenwhisper", InGameICChatType.Whisper);
        await AssertReceived("hiddenwhisper", false);
        await Speak(source, "visibleemote", InGameICChatType.Emote);
        await AssertReceived("visibleemote", true);
        await Speak(ordinarySpeaker, "ordinaryspeech", InGameICChatType.Speak);
        await AssertReceived("ordinaryspeech", true);

        ProtoId<RadioChannelPrototype> channelId = "DHRastarMind";
        var channel = Server.ResolveDependency<IPrototypeManager>().Index(channelId);
        await Server.WaitPost(() => radio.SendRadioMessage(source, "hiddenradio", channel, source));
        await Pair.RunTicksSync(10);
        await AssertReceived("hiddenradio", false);

        await Server.WaitPost(() => minds.TransferTo(playerMind, ally));
        await Pair.RunTicksSync(10);
        await Speak(source, "allylocal", InGameICChatType.Speak);
        await AssertReceived("allylocal", true);
        await Speak(source, "allywhisper", InGameICChatType.Whisper);
        await AssertReceived("allywhisper", true);
        await Server.WaitPost(() => radio.SendRadioMessage(source, "allyradio", channel, source));
        await Pair.RunTicksSync(10);
        await AssertReceived("allyradio", true);

        await Server.WaitPost(() => minds.TransferTo(playerMind, ghost));
        await Pair.RunTicksSync(10);
        await Speak(source, "ghostlocal", InGameICChatType.Speak);
        await AssertReceived("ghostlocal", true);
        await Speak(source, "ghostwhisper", InGameICChatType.Whisper);
        await AssertReceived("ghostwhisper", true);
        await Server.WaitPost(() => radio.SendRadioMessage(source, "ghostradiomessage", channel, source));
        await Pair.RunTicksSync(10);
        await AssertReceived("ghostradiomessage", true);

        await Server.WaitPost(() =>
        {
            minds.TransferTo(playerMind, human);
            var xform = Server.System<SharedTransformSystem>();
            xform.SetCoordinates(human, coords.Offset(new Vector2(20, 0)));
            var microphone = SSpawnAtPosition("RadioHandheld", coords);
            var speaker = SSpawnAtPosition("RadioHandheld", coords.Offset(new Vector2(20, 0)));
            devices.SetMicrophoneEnabled(microphone, null, true, true);
            devices.SetSpeakerEnabled(speaker, null, true, true);
        });
        await Pair.RunTicksSync(10);
        await Speak(ordinarySpeaker, "relayedhuman", InGameICChatType.Speak);
        await AssertReceived("relayedhuman", true);
        await Speak(source, "notrelayedrastar", InGameICChatType.Speak);
        await AssertReceived("notrelayedrastar", false);

        async Task Speak(EntityUid speaker, string message, InGameICChatType type)
        {
            await Server.WaitPost(() => chat.TrySendInGameICMessage(speaker, message, type, false, ignoreActionBlocker: true));
            await Pair.RunTicksSync(10);
        }
    }

    [TestCase("en-US")]
    [TestCase("ru-RU")]
    public async Task BriefingsPreserveMarkup(string culture)
    {
        await Pair.CreateTestMap();
        var system = Server.System<DHDistressRuleSystem>();
        var localization = Server.ResolveDependency<ILocalizationManager>();
        var previousCulture = localization.DefaultCulture;
        try
        {
            await Server.WaitPost(() => localization.SetCulture(CultureInfo.GetCultureInfo(culture)));
            var send = typeof(DHDistressRuleSystem).GetMethod("SendBriefing", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(send, Is.Not.Null);
            foreach (var key in new[] { "dh-distress-briefing-ek", "dh-distress-briefing-survivor", "dh-distress-briefing-delarey-ek", "dh-distress-briefing-delarey-survivor", "dh-distress-briefing-stricken", "dh-distress-briefing-rastar-mind" })
            {
                var expected = "";
                await Server.WaitPost(() =>
                {
                    expected = FormattedMessage.RemoveMarkupOrThrow(localization.GetString(key));
                    send!.Invoke(system, [ServerSession!, new LocId(key)]);
                });
                await Pair.RunTicksSync(10);
                await Client.WaitAssertion(() =>
                {
                    var history = Client.ResolveDependency<IUserInterfaceManager>().GetUIController<ChatUIController>().History;
                    var msg = history.Last().Msg;
                    Assert.That(msg.Channel, Is.EqualTo(ChatChannel.Server));
                    Assert.That(msg.WrappedMessage, Does.Contain("[color=").And.Contain("[bold]"));
                    Assert.That(msg.Message, Does.Not.Contain("[color=").And.Not.Contain("[bold]"));
                    Assert.That(FormattedMessage.TryFromMarkup(msg.WrappedMessage, out _), Is.True);
                    Assert.That(msg.Message, Is.EqualTo(expected));
                });
            }
        }
        finally
        {
            if (previousCulture != null)
                await Server.WaitPost(() => localization.SetCulture(previousCulture));
        }
    }

    private async Task AssertReceived(string marker, bool expected)
    {
        await Client.WaitAssertion(() =>
        {
            var history = Client.ResolveDependency<IUserInterfaceManager>().GetUIController<ChatUIController>().History;
            Assert.That(history.Any(item => item.Msg.Message.Contains(marker, StringComparison.OrdinalIgnoreCase)),
                Is.EqualTo(expected), marker);
        });
    }
}
