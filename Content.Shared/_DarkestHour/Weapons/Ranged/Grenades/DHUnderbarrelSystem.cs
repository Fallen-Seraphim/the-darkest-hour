using Content.Shared._ES.Weapons.Ranged.Attachments.Components;
using Content.Shared.Actions;
using Content.Shared.Hands.EntitySystems;
using Robust.Shared.Containers;

namespace Content.Shared._DarkestHour.Weapons.Ranged.Grenades;

/// <summary>
/// Подствольник (решение автора 2026-12-04): действие «Выстрел из подствольника» выдаётся тому, кто держит оружие с
/// подствольником в слоте обвеса. Действие живёт в самом подствольнике — событие выстрела приходит ему (сервер:
/// DHGrenadeShellSystem). Если подствольник ставят или снимают, когда оружие в руках, действие выдаётся и забирается
/// сразу.
/// </summary>
public sealed partial class DHUnderbarrelSystem : EntitySystem
{
    [Dependency] private SharedActionsSystem _actions = default!;
    [Dependency] private ActionContainerSystem _actionContainer = default!;
    [Dependency] private SharedHandsSystem _hands = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ESAttachableGunComponent, GetItemActionsEvent>(OnGetActions);
        SubscribeLocalEvent<DHUnderbarrelComponent, EntGotInsertedIntoContainerMessage>(OnAttached);
        SubscribeLocalEvent<DHUnderbarrelComponent, EntGotRemovedFromContainerMessage>(OnDetached);
    }

    /// <summary>Подствольник, стоящий на этом оружии, или null.</summary>
    public Entity<DHUnderbarrelComponent>? Underbarrel(EntityUid gun)
    {
        if (!TryComp<ContainerManagerComponent>(gun, out var containers))
            return null;

        foreach (var container in containers.Containers.Values)
        {
            foreach (var contained in container.ContainedEntities)
            {
                if (TryComp<DHUnderbarrelComponent>(contained, out var underbarrel))
                    return (contained, underbarrel);
            }
        }

        return null;
    }

    private void OnGetActions(Entity<ESAttachableGunComponent> ent, ref GetItemActionsEvent args)
    {
        if (!args.InHands || Underbarrel(ent) is not { } underbarrel)
            return;

        args.AddAction(ref underbarrel.Comp.ActionEntity, underbarrel.Comp.Action, underbarrel.Owner);
        Dirty(underbarrel);
    }

    /// <summary>Кто держит это оружие в руке (или null).</summary>
    private EntityUid? Holder(EntityUid gun)
    {
        var parent = Transform(gun).ParentUid;
        return parent.IsValid() && _hands.IsHolding(parent, gun) ? parent : null;
    }

    private void OnAttached(Entity<DHUnderbarrelComponent> ent, ref EntGotInsertedIntoContainerMessage args)
    {
        var gun = args.Container.Owner;
        if (!HasComp<ESAttachableGunComponent>(gun) || Holder(gun) is not { } holder)
            return;

        if (_actionContainer.EnsureAction(ent, ref ent.Comp.ActionEntity, ent.Comp.Action))
        {
            _actions.AddAction(holder, ent.Comp.ActionEntity.Value, ent.Owner);
            Dirty(ent);
        }
    }

    private void OnDetached(Entity<DHUnderbarrelComponent> ent, ref EntGotRemovedFromContainerMessage args)
    {
        var gun = args.Container.Owner;
        if (!HasComp<ESAttachableGunComponent>(gun) || Holder(gun) is not { } holder)
            return;

        _actions.RemoveProvidedActions(holder, ent);
    }
}
