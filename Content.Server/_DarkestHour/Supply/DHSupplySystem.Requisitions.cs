using System.Linq;
using System.Text;
using Content.Shared._DarkestHour.City;
using Content.Shared._DarkestHour.Squads;
using Content.Shared._DarkestHour.Supply;
using Content.Shared.Access.Systems;
using Content.Shared.Interaction;
using Content.Shared.Labels.EntitySystems;
using Content.Shared.Paper;
using Content.Shared.Storage.Components;
using Content.Shared.Storage.EntitySystems;
using Robust.Shared.Audio;
using Robust.Shared.Prototypes;

namespace Content.Server._DarkestHour.Supply;

/// <summary>
/// Карго по бланкам (решение автора 2026-12-04, по образцу RuCM/RMC-14): терминал заявок печатает бланк, офицер с
/// доступом вкладывает его в компьютер склада. Готовые ящики берутся со склада стороны, предметы поштучно стоят очки
/// командования и раскладываются по ящикам упаковки по весу. Ящики поднимает грузовой лифт с надписью заявки.
/// </summary>
public sealed partial class DHSupplySystem
{
    [Dependency] private AccessReaderSystem _accessReader = default!;
    [Dependency] private PaperSystem _paper = default!;
    [Dependency] private LabelSystem _label = default!;
    [Dependency] private SharedEntityStorageSystem _entityStorage = default!;
    [Dependency] private MetaDataSystem _metaData = default!;

    private static readonly SoundSpecifier PrintSound = new SoundPathSpecifier("/Audio/Machines/printer.ogg");
    private static readonly SoundSpecifier ApproveSound = new SoundPathSpecifier("/Audio/Machines/high_tech_confirm.ogg");
    private static readonly SoundSpecifier DenySound = new SoundPathSpecifier("/Audio/Machines/custom_deny.ogg");
    private const string DeniedStampName = "stamp-component-stamped-name-denied";

    /// <summary>Сквозная нумерация бланков по каталогам.</summary>
    private readonly Dictionary<string, int> _formNumbers = new();

    private void InitializeRequisitions()
    {
        SubscribeLocalEvent<DHRequisitionTerminalComponent, BoundUIOpenedEvent>(OnTerminalOpened);
        SubscribeLocalEvent<DHRequisitionTerminalComponent, DHRequisitionPrintMessage>(OnPrint);
        SubscribeLocalEvent<DHSupplyConsoleComponent, InteractUsingEvent>(OnFormInserted);
    }

    /// <summary>Есть ли у человека доступ к заказу и одобрению на этом компьютере склада.</summary>
    private bool CanApprove(Entity<DHSupplyConsoleComponent> console, EntityUid user)
    {
        if (console.Comp.ApproveAccess.Count == 0)
            return true;

        var tags = _accessReader.FindAccessTags(user);
        return console.Comp.ApproveAccess.Any(tags.Contains);
    }

    #region Терминал заявок

    private void OnTerminalOpened(Entity<DHRequisitionTerminalComponent> ent, ref BoundUIOpenedEvent args)
    {
        UpdateTerminal(ent, args.Actor);
    }

    private void UpdateTerminal(Entity<DHRequisitionTerminalComponent> ent, EntityUid? actor = null)
    {
        if (!_proto.TryIndex(ent.Comp.Catalog, out var catalog))
            return;

        var state = new DHRequisitionTerminalState
        {
            Points = _points.Points(catalog.Faction),
            CrateCapacity = catalog.CrateCapacity,
            Requester = actor is { } user ? RequesterName(user) : string.Empty,
        };

        var stock = Stock(catalog);
        foreach (var entry in catalog.Entries)
        {
            state.Rows.Add(new DHRequisitionRow
            {
                Id = entry.Id,
                Proto = entry.Proto,
                Category = entry.Category,
                Stock = stock.GetValueOrDefault(entry.Id),
                MaxPerOrder = Math.Max(1, stock.GetValueOrDefault(entry.Id)),
                LockedBy = LockedBy(catalog, entry.Id),
            });
        }

        foreach (var item in catalog.Items)
        {
            state.Rows.Add(new DHRequisitionRow
            {
                Id = item.Id,
                Proto = item.Proto,
                Category = item.Category,
                Item = true,
                Cost = item.Cost,
                Weight = item.Weight,
                MaxPerOrder = item.MaxPerOrder,
                LockedBy = LockedBy(catalog, item.Id),
            });
        }

        _ui.SetUiState(ent.Owner, DHRequisitionUiKey.Key, state);
    }

    private string? LockedBy(DHSupplyCatalogPrototype catalog, string id)
    {
        if (catalog.Bank != DHBankOrg.None || !_points.EntryLocked(catalog.Faction, id))
            return null;

        return _points.EntryNode(catalog.Faction, id)?.Name.Id;
    }

    /// <summary>«Ряд. Иванов (2-е отделение)» — имя и отряд того, кто печатает бланк.</summary>
    private string RequesterName(EntityUid user)
    {
        var name = Name(user);
        if (TryComp<DHSquadMemberComponent>(user, out var member) && _proto.TryIndex(member.Squad, out var squad))
            return Loc.GetString("dh-requisition-requester-squad", ("name", name), ("squad", Loc.GetString(squad.Name)));

        return name;
    }

    private void OnPrint(Entity<DHRequisitionTerminalComponent> ent, ref DHRequisitionPrintMessage args)
    {
        if (!_proto.TryIndex(ent.Comp.Catalog, out var catalog))
            return;

        var now = _timing.CurTime;
        if (now < ent.Comp.NextPrint)
            return;

        var lines = Normalize(catalog, args.Lines);
        if (lines.Count == 0)
        {
            _popup.PopupEntity(Loc.GetString("dh-requisition-empty"), ent, args.Actor);
            return;
        }

        ent.Comp.NextPrint = now + ent.Comp.PrintCooldown;

        var number = _formNumbers.GetValueOrDefault(catalog.ID) + 1;
        _formNumbers[catalog.ID] = number;

        var paper = Spawn(ent.Comp.Form, Transform(ent).Coordinates);
        var form = EnsureComp<DHRequisitionFormComponent>(paper);
        form.Catalog = catalog.ID;
        form.Number = number;
        form.Lines = lines;
        form.Requester = RequesterName(args.Actor);
        form.Reason = Trim(args.Reason, 120);
        form.DeliverTo = Trim(args.DeliverTo, 60);

        _metaData.SetEntityName(paper, Loc.GetString("dh-requisition-form-name", ("number", number)));
        if (TryComp<PaperComponent>(paper, out var paperComp))
            _paper.SetContent((paper, paperComp), FormText(catalog, form));

        _audio.PlayPvs(PrintSound, ent);
        _popup.PopupEntity(Loc.GetString("dh-requisition-printed", ("number", number)), ent, args.Actor);
    }

    private static string Trim(string text, int max)
    {
        text = text.Trim();
        return text.Length > max ? text[..max] : text;
    }

    /// <summary>Строки бланка: только существующие позиции, количество в пределах, без повторов.</summary>
    private List<DHRequisitionLine> Normalize(DHSupplyCatalogPrototype catalog, List<DHRequisitionLine> lines)
    {
        var result = new Dictionary<string, int>();
        foreach (var line in lines)
        {
            if (line.Count <= 0)
                continue;

            var max = catalog.Items.Find(i => i.Id == line.Id)?.MaxPerOrder ??
                      (catalog.Entries.Exists(e => e.Id == line.Id) ? 10 : 0);
            if (max == 0)
                continue;

            result[line.Id] = Math.Min(max, result.GetValueOrDefault(line.Id) + line.Count);
        }

        return result.Select(p => new DHRequisitionLine(p.Key, p.Value)).ToList();
    }

    private string EntryName(DHSupplyCatalogPrototype catalog, string id)
    {
        EntProtoId? proto = catalog.Entries.Find(e => e.Id == id)?.Proto ?? catalog.Items.Find(i => i.Id == id)?.Proto;
        return proto is { } p && _proto.TryIndex<EntityPrototype>(p, out var entity) ? entity.Name : id;
    }

    private int LineCost(DHSupplyCatalogPrototype catalog, DHRequisitionLine line)
    {
        return (catalog.Items.Find(i => i.Id == line.Id)?.Cost ?? 0) * line.Count;
    }

    private string FormText(DHSupplyCatalogPrototype catalog, DHRequisitionFormComponent form)
    {
        var text = new StringBuilder();
        text.AppendLine(Loc.GetString("dh-requisition-form-header", ("number", form.Number)));
        text.AppendLine(Loc.GetString("dh-requisition-form-requester", ("name", form.Requester)));
        if (form.DeliverTo.Length > 0)
            text.AppendLine(Loc.GetString("dh-requisition-form-deliver", ("to", form.DeliverTo)));
        if (form.Reason.Length > 0)
            text.AppendLine(Loc.GetString("dh-requisition-form-reason", ("reason", form.Reason)));
        text.AppendLine();
        var total = 0;
        foreach (var line in form.Lines)
        {
            var cost = LineCost(catalog, line);
            total += cost;
            text.AppendLine(cost > 0
                ? Loc.GetString("dh-requisition-form-line-cost", ("name", EntryName(catalog, line.Id)), ("count", line.Count), ("cost", cost))
                : Loc.GetString("dh-requisition-form-line", ("name", EntryName(catalog, line.Id)), ("count", line.Count)));
        }

        text.AppendLine();
        text.AppendLine(Loc.GetString("dh-requisition-form-total", ("cost", total)));
        text.Append(Loc.GetString("dh-requisition-form-footer"));
        return text.ToString();
    }

    #endregion

    #region Компьютер склада

    private void OnFormInserted(Entity<DHSupplyConsoleComponent> ent, ref InteractUsingEvent args)
    {
        if (args.Handled || !TryComp<DHRequisitionFormComponent>(args.Used, out var form))
            return;

        args.Handled = true;
        var user = args.User;

        if (!_proto.TryIndex(ent.Comp.Catalog, out var catalog) || form.Catalog != catalog.ID)
        {
            Deny(ent, user, Loc.GetString("dh-requisition-wrong-side"));
            return;
        }

        if (form.Processed)
        {
            Deny(ent, user, Loc.GetString("dh-requisition-already"));
            return;
        }

        if (!CanApprove(ent, user))
        {
            Deny(ent, user, Loc.GetString("dh-requisition-no-access"));
            return;
        }

        // Бланк с печатью «Отказано» склад не принимает — его просто забирают.
        if (TryComp<PaperComponent>(args.Used, out var paper) && paper.StampedBy.Any(s => s.StampedName == DeniedStampName))
        {
            form.Processed = true;
            QueueDel(args.Used);
            Deny(ent, user, Loc.GetString("dh-requisition-denied", ("number", form.Number)));
            return;
        }

        if (FindElevator(ent) is not { } elevator)
        {
            Deny(ent, user, Loc.GetString("dh-supply-no-elevator"));
            return;
        }

        // Проверка всего бланка до списания: закрытое древом, запас ящиков, очки за поштучное.
        var stock = Stock(catalog);
        var cost = 0;
        foreach (var line in form.Lines)
        {
            if (_points.EntryLocked(catalog.Faction, line.Id))
            {
                Deny(ent, user, Loc.GetString("dh-requisition-locked", ("item", EntryName(catalog, line.Id))));
                return;
            }

            if (catalog.Entries.Exists(e => e.Id == line.Id) && stock.GetValueOrDefault(line.Id) < line.Count)
            {
                Deny(ent, user, Loc.GetString("dh-requisition-no-stock", ("item", EntryName(catalog, line.Id)),
                    ("have", stock.GetValueOrDefault(line.Id))));
                return;
            }

            cost += LineCost(catalog, line);
        }

        if (cost > 0 && !_points.TrySpend(catalog.Faction, cost))
        {
            Deny(ent, user, Loc.GetString("dh-command-points-not-enough", ("cost", cost)));
            return;
        }

        var label = Loc.GetString("dh-requisition-crate-label", ("number", form.Number),
            ("to", form.DeliverTo.Length > 0 ? form.DeliverTo : form.Requester));

        // Готовые ящики — со склада стороны; поштучное — по ящикам упаковки.
        var packed = new List<(EntProtoId Proto, int Weight)>();
        foreach (var line in form.Lines)
        {
            if (catalog.Entries.Find(e => e.Id == line.Id) is { } entry)
            {
                stock[entry.Id] -= line.Count;
                for (var i = 0; i < line.Count; i++)
                {
                    elevator.Comp.Shipments.Add(new DHRequisitionShipment { Crate = entry.Proto, Label = label });
                }
            }
            else if (catalog.Items.Find(i => i.Id == line.Id) is { } item)
            {
                for (var i = 0; i < line.Count; i++)
                {
                    packed.Add((item.Proto, Math.Max(1, item.Weight)));
                }
            }
        }

        elevator.Comp.Shipments.AddRange(Pack(catalog, packed, label));

        form.Processed = true;
        QueueDel(args.Used);
        _audio.PlayPvs(ApproveSound, ent);
        _popup.PopupEntity(Loc.GetString("dh-requisition-approved", ("number", form.Number), ("cost", cost)), ent, user);
        UpdateConsoles(catalog.ID);
    }

    private void Deny(EntityUid console, EntityUid user, string message)
    {
        _audio.PlayPvs(DenySound, console);
        _popup.PopupEntity(message, console, user);
    }

    /// <summary>Раскладка поштучного по ящикам: тяжёлое первым, каждый предмет — в первый ящик, где хватает места.</summary>
    private List<DHRequisitionShipment> Pack(DHSupplyCatalogPrototype catalog, List<(EntProtoId Proto, int Weight)> items,
        string label)
    {
        var crates = new List<(DHRequisitionShipment Shipment, int Free)>();
        foreach (var (proto, weight) in items.OrderByDescending(i => i.Weight))
        {
            var index = crates.FindIndex(c => c.Free >= weight);
            if (index < 0)
            {
                crates.Add((new DHRequisitionShipment { Crate = catalog.PackCrate, Label = label }, catalog.CrateCapacity));
                index = crates.Count - 1;
            }

            var crate = crates[index];
            crate.Shipment.Contents.Add(proto);
            crates[index] = (crate.Shipment, crate.Free - weight);
        }

        return crates.Select(c => c.Shipment).ToList();
    }

    /// <summary>Ящик по бланку на платформе: содержимое внутрь, надпись заявки на крышку.</summary>
    private void SpawnShipment(DHRequisitionShipment shipment, Robust.Shared.Map.EntityCoordinates coordinates)
    {
        var crate = Spawn(shipment.Crate, coordinates);
        if (TryComp<EntityStorageComponent>(crate, out var storage))
        {
            foreach (var proto in shipment.Contents)
            {
                var item = Spawn(proto, coordinates);
                if (!_entityStorage.Insert(item, crate, storage))
                    Log.Warning($"Заявка: {proto} не влез в {ToPrettyString(crate)}");
            }
        }

        if (shipment.Label.Length > 0)
            _label.Label(crate, shipment.Label);
    }

    private void UpdateTerminals(string catalogId)
    {
        var query = EntityQueryEnumerator<DHRequisitionTerminalComponent>();
        while (query.MoveNext(out var uid, out var terminal))
        {
            if (terminal.Catalog == catalogId && _ui.IsUiOpen(uid, DHRequisitionUiKey.Key))
                UpdateTerminal((uid, terminal));
        }
    }

    #endregion
}
