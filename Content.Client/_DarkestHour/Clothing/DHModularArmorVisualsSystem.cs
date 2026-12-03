using Content.Client.Clothing;
using Content.Shared._DarkestHour.Clothing.ModularArmor;
using Content.Shared._DarkestHour.Squads;
using Content.Shared.Clothing;
using Content.Shared.Item;
using Robust.Shared.Containers;
using Robust.Shared.Prototypes;

namespace Content.Client._DarkestHour.Clothing;

/// <summary>
/// Модули брони рисуются отдельными слоями поверх корпуса на персонаже: видно, что надето. У МБ-4 — свои состояния
/// повреждённой и разбитой пластины, слой спецсистемы и правый наплечник цвета отряда; у остальных разбитый модуль
/// затемнён. Смену модулей (вставка/извлечение) отслеживает общая система брони — повторная
/// подписка на те же события здесь уронила бы клиент.
/// </summary>
public sealed partial class DHModularArmorVisualsSystem : EntitySystem
{
    [Dependency] private SharedContainerSystem _container = default!;
    [Dependency] private SharedItemSystem _item = default!;
    [Dependency] private IPrototypeManager _proto = default!;

    private static readonly Color BrokenTint = Color.FromHex("#7a6f66");

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<DHModularArmorComponent, GetEquipmentVisualsEvent>(OnGetVisuals,
            after: [typeof(ClientClothingSystem)]);
        SubscribeLocalEvent<DHArmorModuleComponent, AfterAutoHandleStateEvent>(OnModuleState);
    }

    private void OnModuleState(Entity<DHArmorModuleComponent> ent, ref AfterAutoHandleStateEvent args)
    {
        if (_container.TryGetContainingContainer((ent, null, null), out var container) &&
            HasComp<DHModularArmorComponent>(container.Owner))
        {
            _item.VisualsChanged(container.Owner);
        }
    }

    private void OnGetVisuals(Entity<DHModularArmorComponent> ent, ref GetEquipmentVisualsEvent args)
    {
        foreach (var slot in DHModularArmor.Slots)
        {
            if (!_container.TryGetContainer(ent, DHModularArmor.ContainerId(slot), out var container) ||
                container.ContainedEntities.Count == 0 ||
                !TryComp<DHArmorModuleComponent>(container.ContainedEntities[0], out var module))
            {
                continue;
            }

            var item = container.ContainedEntities[0];
            PrototypeLayerData? layer = null;
            if (module.EquippedRsi != null && module.EquippedState != null)
            {
                layer = new PrototypeLayerData { RsiPath = module.EquippedRsi, State = module.EquippedState };
                if (module.DamageStates)
                {
                    // МБ-4 (решение автора 2026-12-03): трещины и нагар ниже половины прочности, сколы — у разбитой.
                    if (module.Broken)
                        layer.State += "_broken";
                    else if (module.Integrity < module.MaxIntegrity * 0.5f)
                        layer.State += "_damaged";
                }
                else if (module.Broken)
                {
                    layer.Color = BrokenTint;
                }
            }
            // Спецсистема своим слоем — из RSI экзоскелета (цвет стороны).
            else if (DHModularArmor.IsSpecial(slot) && ent.Comp.SpecialRsi != null &&
                     TryComp<DHArmorSpecialComponent>(item, out var special) && special.Layer != null)
            {
                layer = new PrototypeLayerData { RsiPath = ent.Comp.SpecialRsi, State = special.Layer };
            }

            if (layer != null)
                args.Layers.Add(($"{args.Slot}-dh-armor-{slot}", layer));
        }

        // Правый наплечник цвета отряда (решение автора 2026-12-03): серый слой наплечника поверх пластины правой руки,
        // окрашенный в цвет отряда. Есть только вместе с пластиной; повреждения — как у неё.
        if (ent.Comp.PatchRsi != null &&
            TryComp<DHSquadMemberComponent>(args.Equipee, out var member) &&
            _proto.TryIndex(member.Squad, out var squad) &&
            _container.TryGetContainer(ent, DHModularArmor.ContainerId(DHArmorSlot.ArmRight), out var armSlot) &&
            armSlot.ContainedEntities.Count > 0 &&
            TryComp<DHArmorModuleComponent>(armSlot.ContainedEntities[0], out var arm))
        {
            var state = ent.Comp.PatchState;
            if (arm.DamageStates)
            {
                if (arm.Broken)
                    state += "_broken";
                else if (arm.Integrity < arm.MaxIntegrity * 0.5f)
                    state += "_damaged";
            }

            args.Layers.Add(($"{args.Slot}-dh-armor-patch", new PrototypeLayerData
            {
                RsiPath = ent.Comp.PatchRsi,
                State = state,
                Color = squad.Color,
            }));
        }
    }
}
