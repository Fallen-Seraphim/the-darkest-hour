using Content.Shared.Chat;
using Robust.Shared.Timing;
using Robust.Shared.Utility;

namespace Content.Client.UserInterface.Systems.Chat.Widgets;

public partial class ChatBox
{
    private const int ResultLimit = 100;
    private float _searchDelay;

    private void InitHistorySearch()
    {
        FindButton.OnToggled += args => SetHistorySearch(args.Pressed);
        CloseSearch.OnPressed += _ => CloseHistorySearch();
        Query.OnTextChanged += _ => _searchDelay = 0.16f;
        Query.OnTextEntered += _ => RefreshSearch();
    }

    internal void SetHistorySearch(bool open)
    {
        if (!open)
        {
            CloseHistorySearch();
            return;
        }
        FindButton.Pressed = true;
        SearchRow.Visible = true;
        Query.GrabKeyboardFocus();
        RefreshSearch();
    }

    private void CloseHistorySearch()
    {
        if (!SearchRow.Visible && !Results.Visible)
            return;
        SearchRow.Visible = Results.Visible = false;
        FindButton.Pressed = false;
        Contents.Visible = true;
        Results.Clear();
        Query.Clear();
        _searchDelay = 0;
    }

    private void QueueSearch()
    {
        if (SearchRow.Visible && _searchDelay <= 0)
            _searchDelay = 0.2f;
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);
        if (_searchDelay > 0 && (_searchDelay -= args.DeltaSeconds) <= 0)
            RefreshSearch();
    }

    // Render a separate view. Never replay notifications or mutate message read flags.
    internal void RefreshSearch()
    {
        _searchDelay = 0;
        var query = Query.Text.Trim();
        Results.Clear();
        Results.Visible = SearchRow.Visible && query.Length != 0;
        Contents.Visible = !Results.Visible;
        Matches.Text = string.Empty;
        if (!Results.Visible)
            return;

        var found = new List<ChatMessage>();
        for (var i = _controller.History.Count - 1; i >= 0; i--)
        {
            var msg = _controller.History[i].Msg;
            if (msg.HideChat || !ChatInput.FilterButton.Popup.IsActive(msg.Channel) ||
                !msg.Message.Contains(query, StringComparison.OrdinalIgnoreCase))
                continue;
            found.Add(msg);
            if (found.Count == ResultLimit)
                break;
        }

        Matches.Text = found.Count == ResultLimit
            ? Loc.GetString("dh-chat-recent")
            : Loc.GetString("dh-chat-results", ("count", found.Count));
        for (var i = found.Count - 1; i >= 0; i--)
        {
            var msg = found[i];
            var formatted = new FormattedMessage(3);
            formatted.PushColor(msg.MessageColorOverride ?? msg.Channel.TextColor());
            formatted.AddMarkupOrThrow(msg.WrappedMessage);
            formatted.Pop();
            Results.AddMessage(formatted, tagsAllowed: null);
        }
    }
}
