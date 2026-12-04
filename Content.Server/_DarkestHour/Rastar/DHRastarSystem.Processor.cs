using System.Linq;
using Content.Shared._DarkestHour.Rastar;
using Content.Shared.Humanoid;
using Content.Shared.Mobs.Components;
using Content.Shared.Popups;

namespace Content.Server._DarkestHour.Rastar;

public sealed partial class DHRastarSystem
{
    /// <summary>На каком расстоянии от переработчика возможна эволюция.</summary>
    private const float EvolveRange = 2f;

    private readonly HashSet<Entity<HumanoidProfileComponent>> _corpses = new();
    private readonly HashSet<Entity<DHRastarProcessorComponent>> _processors = new();

    private void InitializeProcessor()
    {
        SubscribeLocalEvent<DHRastarComponent, DHRastarEvolveActionEvent>(OnEvolve);
    }

    private void UpdateProcessors(TimeSpan now)
    {
        var query = EntityQueryEnumerator<DHRastarProcessorComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var processor, out var xform))
        {
            if (processor.Target is { } target)
            {
                // Тело унесли, оно ожило или исчезло — переработка сорвана.
                if (TerminatingOrDeleted(target) || !_mobState.IsDead(target) || HasComp<DHRastarComponent>(target) ||
                    !_transform.InRange(Transform(target).Coordinates, xform.Coordinates, processor.Range + 0.5f))
                {
                    SetProcessing((uid, processor), null);
                    continue;
                }

                if (now < processor.End)
                    continue;

                SetProcessing((uid, processor), null);
                AddPoints(processor.Points);
                Broadcast(Loc.GetString("dh-rastar-processed", ("points", processor.Points)));
                MakeStricken(target);
                continue;
            }

            _corpses.Clear();
            _lookup.GetEntitiesInRange(xform.Coordinates, processor.Range, _corpses);
            foreach (var corpse in _corpses)
            {
                if (!_mobState.IsDead(corpse) || HasComp<DHRastarComponent>(corpse) || Processing(corpse))
                    continue;

                processor.End = now + TimeSpan.FromSeconds(processor.Duration);
                SetProcessing((uid, processor), corpse);
                _popup.PopupEntity(Loc.GetString("dh-rastar-processing", ("target", corpse.Owner)), uid,
                    PopupType.MediumCaution);
                break;
            }
        }
    }

    private bool Processing(EntityUid corpse)
    {
        var query = EntityQueryEnumerator<DHRastarProcessorComponent>();
        while (query.MoveNext(out var processor))
        {
            if (processor.Target == corpse)
                return true;
        }

        return false;
    }

    private void SetProcessing(Entity<DHRastarProcessorComponent> processor, EntityUid? target)
    {
        processor.Comp.Target = target;
        _appearance.SetData(processor, DHRastarProcessorVisuals.Active, target != null);
    }

    private void OnEvolve(Entity<DHRastarComponent> ent, ref DHRastarEvolveActionEvent args)
    {
        if (args.Handled || _mobState.IsDead(ent))
            return;

        _processors.Clear();
        _lookup.GetEntitiesInRange(Transform(ent).Coordinates, EvolveRange, _processors);
        if (_processors.Count == 0)
        {
            _popup.PopupEntity(Loc.GetString("dh-rastar-evolve-no-processor"), ent, ent);
            return;
        }

        if (!TrySpend(args.Cost, ent))
            return;

        args.Handled = true;
        var coords = Transform(ent).Coordinates;
        var body = Spawn(args.Into, coords);

        if (_mind.TryGetMind(ent, out var mindId, out _))
            _mind.TransferTo(mindId, body, ghostCheckOverride: true);

        // Человеческое тело распадается: снаряжение падает на пол.
        if (HasComp<DHRastarHumanComponent>(ent))
        {
            _hands.DropAll(ent.Owner, checkActionBlocker: false);
            var slots = new List<string>();
            var enumerator = _inventory.GetSlotEnumerator(ent.Owner);
            while (enumerator.NextItem(out _, out var slot))
            {
                slots.Add(slot.Name);
            }

            foreach (var slot in slots)
            {
                _inventory.TryUnequip(ent, slot, true, true);
            }
        }

        _popup.PopupEntity(Loc.GetString("dh-rastar-evolved", ("target", body)), body, PopupType.LargeCaution);
        QueueDel(ent);
        Broadcast(Loc.GetString("dh-rastar-evolved-broadcast", ("target", body)));
    }
}
