using Content.Client.Lobby;
using Content.Client.UserInterface.Systems.Chat;
using Content.IntegrationTests.Fixtures;
using Content.Shared.Chat;
using Robust.Client.State;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;

namespace Content.IntegrationTests.Tests._DarkestHour;

[TestFixture, NonParallelizable] // Takes keyboard focus in the live lobby.
public sealed class DHChatSearchTest : GameTest
{
    public override PoolSettings PoolSettings => new() { InLobby = true };

    [Test]
    public async Task SearchRespectsFiltersAndDraft()
    {
        var client = Pair.Client;
        await client.WaitAssertion(() =>
        {
            var lobby = (LobbyState) client.Resolve<IStateManager>().CurrentState;
            var chat = lobby.Lobby.Chat;
            var history = client.Resolve<IUserInterfaceManager>().GetUIController<ChatUIController>().History;
            var filter = chat.ChatInput.FilterButton.Popup;
            var start = history.Count;
            var draft = chat.ChatInput.Input.Text;
            var query = chat.FindControl<LineEdit>("Query");
            var results = chat.FindControl<OutputPanel>("Results");
            var matches = chat.FindControl<Label>("Matches");
            var message = new ChatMessage(ChatChannel.OOC, "Вальден-23", "Вальден-23", default, null);
            try
            {
                Assert.That(filter.IsActive(ChatChannel.OOC), Is.True);
                history.Add((default, message));
                history.Add((default, new ChatMessage(ChatChannel.None, message.Message, "filtered", default, null)));
                history.Add((default, new ChatMessage(ChatChannel.OOC, message.Message, "hidden", default, null, true)));
                chat.ChatInput.Input.Text = "draft";
                chat.SetHistorySearch(true);
                query.Text = "вальден-23";
                chat.RefreshSearch();
                Assert.That(results.Visible, Is.True);
                Assert.That(matches.Text, Does.EndWith("1"));
                Assert.That(message.Read, Is.False);
                chat.SetHistorySearch(false);
                Assert.That(results.Visible, Is.False);
                Assert.That(chat.ChatInput.Input.Text, Is.EqualTo("draft"));
            }
            finally
            {
                history.RemoveRange(start, history.Count - start);
                chat.SetHistorySearch(false);
                chat.ChatInput.Input.Text = draft;
            }
        });
    }
}
