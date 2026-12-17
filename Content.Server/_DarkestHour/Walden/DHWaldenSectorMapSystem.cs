using System.Linq;
using Content.Server.Popups;
using Content.Shared._DarkestHour.Assault;
using Content.Shared._DarkestHour.Walden;
using Content.Shared.Popups;
using Content.Shared.UserInterface;
using Robust.Server.GameObjects;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server._DarkestHour.Walden;

/// <summary>
/// Настольная карта сектора Вальден: публикация линий/подписей на консоли одной стороны.
/// Намеренно без Overwatch — только секторный холст и межсистемные связи.
/// </summary>
public sealed class DHWaldenSectorMapSystem : EntitySystem
{
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly IPrototypeManager _prototypes = default!;
    [Dependency] private readonly PopupSystem _popup = default!;
    [Dependency] private readonly UserInterfaceSystem _ui = default!;

    private readonly Dictionary<DHAssaultFaction, List<DHWaldenMapLine>> _lines = new();
    private readonly Dictionary<DHAssaultFaction, Dictionary<Vector2i, string>> _labels = new();

    /// <summary>Активный конфликт раунда (stub; голосование — отдельно).</summary>
    public string? ActiveConflictId { get; set; } = "VAL-7";

    public override void Initialize()
    {
        base.Initialize();

        Subs.BuiEvents<DHWaldenSectorMapComponent>(DHWaldenSectorMapUiKey.Key, subs =>
        {
            subs.Event<BoundUIOpenedEvent>(OnOpened);
            subs.Event<DHWaldenSectorMapPublishMessage>(OnPublish);
            subs.Event<DHWaldenSectorMapClearMessage>(OnClear);
        });
    }

    private void OnOpened(Entity<DHWaldenSectorMapComponent> ent, ref BoundUIOpenedEvent args)
    {
        UpdateUi(ent);
    }

    private void OnPublish(Entity<DHWaldenSectorMapComponent> ent, ref DHWaldenSectorMapPublishMessage args)
    {
        if (!ent.Comp.CanDraw)
            return;

        var time = _timing.CurTime;
        if (time < ent.Comp.NextPublish)
        {
            var wait = (int) Math.Ceiling((ent.Comp.NextPublish - time).TotalSeconds);
            _popup.PopupEntity(Loc.GetString("dh-walden-map-publish-cooldown", ("seconds", wait)), args.Actor, args.Actor, PopupType.SmallCaution);
            return;
        }

        var lines = args.Lines;
        if (lines.Count > ent.Comp.MaxLines)
            lines = lines.Take(ent.Comp.MaxLines).ToList();

        var labels = new Dictionary<Vector2i, string>();
        foreach (var (pos, text) in args.Labels)
        {
            if (labels.Count >= ent.Comp.MaxLabels)
                break;

            var cleaned = text.Trim();
            if (cleaned.Length == 0)
                continue;

            if (cleaned.Length > ent.Comp.MaxLabelLength)
                cleaned = cleaned[..ent.Comp.MaxLabelLength];

            labels[ClampCanvas(pos)] = cleaned;
        }

        var faction = ent.Comp.Faction;
        _lines[faction] = new List<DHWaldenMapLine>(lines);
        _labels[faction] = labels;

        var next = time + ent.Comp.PublishCooldown;
        var query = EntityQueryEnumerator<DHWaldenSectorMapComponent>();
        while (query.MoveNext(out var uid, out var console))
        {
            if (console.Faction != faction)
                continue;

            console.NextPublish = next;
            UpdateUi((uid, console));
        }

        _popup.PopupEntity(Loc.GetString("dh-walden-map-published"), args.Actor, args.Actor, PopupType.Medium);
    }

    private void OnClear(Entity<DHWaldenSectorMapComponent> ent, ref DHWaldenSectorMapClearMessage args)
    {
        if (!ent.Comp.CanDraw)
            return;

        var faction = ent.Comp.Faction;
        _lines[faction] = new List<DHWaldenMapLine>();
        _labels[faction] = new Dictionary<Vector2i, string>();

        var query = EntityQueryEnumerator<DHWaldenSectorMapComponent>();
        while (query.MoveNext(out var uid, out var console))
        {
            if (console.Faction != faction)
                continue;

            UpdateUi((uid, console));
        }
    }

    private void UpdateUi(Entity<DHWaldenSectorMapComponent> ent)
    {
        if (!_prototypes.TryIndex(ent.Comp.Sector, out DHWaldenSectorPrototype? sector))
            return;

        var faction = ent.Comp.Faction;
        if (!_lines.TryGetValue(faction, out var lines))
            lines = new List<DHWaldenMapLine>();
        if (!_labels.TryGetValue(faction, out var labels))
            labels = new Dictionary<Vector2i, string>();

        string? conflictLabel = null;
        if (ActiveConflictId is { } active)
        {
            var system = sector.Systems.FirstOrDefault(s => s.Id == active);
            if (system != null)
            {
                conflictLabel = Loc.GetString("dh-walden-map-conflict-active",
                    ("system", Loc.GetString(system.Name)),
                    ("attacker", system.Attacker is { } atk ? Loc.GetString(atk) : "?"),
                    ("defender", system.Defender is { } def ? Loc.GetString(def) : "?"));
            }
        }

        var state = new DHWaldenSectorMapState(
            sector.ID,
            Loc.GetString(sector.Name),
            sector.Systems.ToList(),
            sector.Links.ToList(),
            new List<DHWaldenMapLine>(lines),
            new Dictionary<Vector2i, string>(labels),
            ActiveConflictId,
            conflictLabel,
            ent.Comp.CanDraw,
            ent.Comp.NextPublish,
            faction);

        _ui.SetUiState(ent.Owner, DHWaldenSectorMapUiKey.Key, state);
    }

    private static Vector2i ClampCanvas(Vector2i pos)
    {
        return new Vector2i(
            Math.Clamp(pos.X, 0, 1000),
            Math.Clamp(pos.Y, 0, 1000));
    }
}
