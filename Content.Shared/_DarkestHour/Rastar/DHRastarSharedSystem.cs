using Content.Shared.Item;
using Content.Shared.Doors;
using Content.Shared.Movement.Systems;
using Content.Shared.Popups;
using Content.Shared.Weapons.Ranged.Components;
using Content.Shared.Weapons.Ranged.Events;

namespace Content.Shared._DarkestHour.Rastar;

/// <summary>Поражённые и Переработанные не пользуются оружием людей и быстрее на ногу.</summary>
public sealed partial class DHRastarSharedSystem : EntitySystem
{
    [Dependency] private SharedPopupSystem _popup = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<DHRastarStrickenComponent, ShotAttemptedEvent>(OnShotAttempted);
        SubscribeLocalEvent<DHRastarStrickenComponent, PickupAttemptEvent>(OnPickupAttempt);
        SubscribeLocalEvent<DHRastarStrickenComponent, RefreshMovementSpeedModifiersEvent>(OnRefreshSpeed);
        SubscribeLocalEvent<DHRastarDoorComponent, BeforeDoorOpenedEvent>(OnDoorOpen);
    }

    private void OnDoorOpen(Entity<DHRastarDoorComponent> ent, ref BeforeDoorOpenedEvent args)
    {
        if (args.User == null || !HasComp<DHRastarStrickenComponent>(args.User))
            args.Cancel();
    }

    private void OnShotAttempted(Entity<DHRastarStrickenComponent> ent, ref ShotAttemptedEvent args)
    {
        // Своё оружие (плевок Распылителя) — можно, чужое в руках — нет.
        if (args.Used.Owner != ent.Owner)
            args.Cancel();
    }

    private void OnPickupAttempt(Entity<DHRastarStrickenComponent> ent, ref PickupAttemptEvent args)
    {
        if (!HasComp<GunComponent>(args.Item))
            return;

        args.Cancel();
        if (args.ShowPopup)
            _popup.PopupClient(Loc.GetString("dh-rastar-no-guns"), ent, ent);
    }

    private void OnRefreshSpeed(Entity<DHRastarStrickenComponent> ent, ref RefreshMovementSpeedModifiersEvent args)
    {
        // Переработанным скорость задаёт сам облик; ускоряются только проросшие люди.
        if (!HasComp<DHRastarHumanComponent>(ent))
            return;

        args.ModifySpeed(1.15f, 1.15f);
    }
}

/// <summary>Поражённый из человека (а не Переработанный облик).</summary>
[RegisterComponent, Robust.Shared.GameStates.NetworkedComponent]
public sealed partial class DHRastarHumanComponent : Component;
