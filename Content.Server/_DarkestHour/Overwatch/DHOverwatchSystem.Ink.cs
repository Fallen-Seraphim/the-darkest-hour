using System.Linq;
using Content.Server._DarkestHour.Assault;
using Content.Shared._DarkestHour.Assault;
using Content.Shared._DarkestHour.Overwatch;

namespace Content.Server._DarkestHour.Overwatch;

public sealed partial class DHOverwatchSystem
{
    private sealed class Board
    {
        public readonly List<DHTacticalMark> Marks = new();
        public int Revision;
    }

    private readonly Dictionary<(DHAssaultFaction, EntityUid), Board> _boards = new();
    private readonly Dictionary<(EntityUid Console, EntityUid Actor), (EntityUid Map, Board Board, int Revision)> _inkReaders = new();
    private readonly Dictionary<EntityUid, TimeSpan> _nextInk = new();

    private bool Friendly(Entity<DHOverwatchConsoleComponent> ent, EntityUid actor) =>
        TryComp<DHAssaultFighterComponent>(actor, out var fighter) && fighter.Faction == ent.Comp.Faction;

    private void OnInk(Entity<DHOverwatchConsoleComponent> ent, ref DHTacticalInkRequest args)
    {
        if (!Friendly(ent, args.Actor) || !_ui.IsUiOpen(ent.Owner, DHOverwatchUiKey.Key, args.Actor) ||
            !TryGetEntity(args.Map, out var requested) || requested is not { } map || Surface(ent) is not { } surface ||
            map != surface && !_tacmap.Levels(surface).Any(l => l.Map == map))
            return;

        var key = (ent.Comp.Faction, map);
        if (!_boards.TryGetValue(key, out var board))
            _boards[key] = board = new Board();

        var accepted = false;
        if (args.Action != DHTacticalInkAction.Read && ent.Comp.CanOrder &&
            _timing.CurTime >= _nextInk.GetValueOrDefault(args.Actor))
        {
            _nextInk[args.Actor] = _timing.CurTime + TimeSpan.FromMilliseconds(400);
            if (args.Action == DHTacticalInkAction.Clear && args.Revision == board.Revision)
            {
                board.Marks.Clear();
                accepted = true;
            }
            else if (args.Action == DHTacticalInkAction.Append && args.Marks is { Count: > 0 and <= 256 } marks &&
                     board.Marks.Count + marks.Count <= 512 &&
                     marks.All(m => m.Color < 6 && m.Label is { Length: <= 32 } && !m.Label.Any(char.IsControl) &&
                         _tacmap.ContainsPoint(map, m.Start) && _tacmap.ContainsPoint(map, m.End)))
            {
                board.Marks.AddRange(marks);
                accepted = true;
            }
            if (accepted)
                board.Revision++;
        }
        SendInk(ent, args.Actor, map, board, accepted);
    }

    // Never put drawings in shared BUI state. Even a captured terminal must not reveal them.
    private void SendInk(Entity<DHOverwatchConsoleComponent> ent, EntityUid actor, EntityUid map, Board board, bool accepted)
    {
        _inkReaders[(ent.Owner, actor)] = (map, board, board.Revision);
        _ui.ServerSendUiMessage(ent.Owner, DHOverwatchUiKey.Key,
            new DHTacticalInkReply(GetNetEntity(map), board.Revision, new(board.Marks), ent.Comp.CanOrder, accepted), actor);
    }

    private void RefreshInk(Entity<DHOverwatchConsoleComponent> ent, EntityUid actor)
    {
        if (!_inkReaders.TryGetValue((ent.Owner, actor), out var reader))
            return;
        if (!Friendly(ent, actor) || !_boards.TryGetValue((ent.Comp.Faction, reader.Map), out var board) || board != reader.Board)
        {
            _inkReaders.Remove((ent.Owner, actor));
            _ui.ServerSendUiMessage(ent.Owner, DHOverwatchUiKey.Key,
                new DHTacticalInkReply(GetNetEntity(reader.Map), 0, new(), false, false), actor);
            return;
        }
        if (reader.Revision != board.Revision)
            SendInk(ent, actor, reader.Map, board, false);
    }
}
