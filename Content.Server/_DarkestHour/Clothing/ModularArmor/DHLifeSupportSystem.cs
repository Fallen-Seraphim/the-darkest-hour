using Content.Server.Body.Components;
using Content.Server.Body.Systems;
using Content.Shared._DarkestHour.Clothing.ModularArmor;
using Content.Shared.Atmos;
using Content.Shared.Body.Components;
using Content.Shared.Popups;
using Content.Shared.Temperature;
using Robust.Shared.Timing;

namespace Content.Server._DarkestHour.Clothing.ModularArmor;

/// <summary>Носитель МБ-4КП с включённым жизнеобеспечением (выдаётся и снимается <see cref="DHLifeSupportSystem"/>).</summary>
[RegisterComponent]
public sealed partial class DHLifeSupportUserComponent : Component
{
    [ViewVariables]
    public EntityUid Module;
}

/// <summary>
/// Жизнеобеспечение МБ-4КП (решение автора 2026-12-03): пока система включена и в запасе что-то есть, носитель в
/// своём шлеме дышит воздухом из неё (если не подключён баллон) и почти не теряет тепло в холоде. Запас ~10 минут;
/// выключенная система медленно его восполняет. Кончился — система выключается, дальше нужен баллон.
/// </summary>
public sealed partial class DHLifeSupportSystem : EntitySystem
{
    [Dependency] private DHModularArmorSystem _armor = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private IGameTiming _timing = default!;

    /// <summary>Во сколько раз жизнеобеспечение снижает теплообмен с холодной средой.</summary>
    private const float HeatTransfer = 0.05f;

    private TimeSpan _nextDirty;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<DHLifeSupportUserComponent, InhaleLocationEvent>(OnInhale,
            after: new[] { typeof(InternalsSystem) });
        SubscribeLocalEvent<DHLifeSupportUserComponent, BeforeHeatExchangeEvent>(OnHeatExchange);
    }

    private void OnInhale(Entity<DHLifeSupportUserComponent> ent, ref InhaleLocationEvent args)
    {
        // Баллон (internals) — в приоритете; без шлема с противогазом дышать из системы нечем.
        if (args.Gas != null || !TryComp<InternalsComponent>(ent, out var internals) ||
            internals.BreathTools.Count == 0)
        {
            return;
        }

        var volume = args.Respirator.BreathVolume;
        var moles = Atmospherics.OneAtmosphere * volume / (Atmospherics.R * Atmospherics.T20C);
        var air = new GasMixture(volume) { Temperature = Atmospherics.T20C };
        air.AdjustMoles(Gas.Oxygen, moles * Atmospherics.OxygenStandard);
        air.AdjustMoles(Gas.Nitrogen, moles * Atmospherics.NitrogenStandard);
        args.Gas = air;
    }

    private void OnHeatExchange(Entity<DHLifeSupportUserComponent> ent, ref BeforeHeatExchangeEvent args)
    {
        args.HeatTransferModifier *= HeatTransfer;
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var now = _timing.CurTime;
        var dirty = now >= _nextDirty;
        if (dirty)
            _nextDirty = now + TimeSpan.FromSeconds(1);

        var query = EntityQueryEnumerator<DHArmorSpecialComponent>();
        while (query.MoveNext(out var module, out var special))
        {
            if (special.Kind != DHArmorSpecialKind.LifeSupport)
                continue;

            var wearer = WearerOf(module);
            if (special.Active && wearer is { } user)
            {
                special.Reserve = MathF.Max(0f, special.Reserve - frameTime);
                if (special.Reserve <= 0f)
                {
                    _armor.SetLifeSupport((module, special), false);
                    _popup.PopupEntity(Loc.GetString("dh-armor-lifesupport-depleted"), user, user,
                        PopupType.MediumCaution);
                }
            }
            else
            {
                if (special.Active)
                    _armor.SetLifeSupport((module, special), false);

                special.Reserve = MathF.Min(special.MaxReserve, special.Reserve + special.Recharge * frameTime);
            }

            if (dirty)
                Dirty(module, special);

            if (special.Active && wearer is { } active)
                EnsureComp<DHLifeSupportUserComponent>(active).Module = module;
        }

        // Метка «дышит из системы» — только на текущем носителе включённой системы.
        var marks = EntityQueryEnumerator<DHLifeSupportUserComponent>();
        while (marks.MoveNext(out var uid, out var mark))
        {
            if (!TryComp<DHArmorSpecialComponent>(mark.Module, out var special) || !special.Active ||
                WearerOf(mark.Module) != uid)
            {
                RemCompDeferred<DHLifeSupportUserComponent>(uid);
            }
        }
    }

    /// <summary>Носитель брони, в слоте спецсистемы которой стоит модуль.</summary>
    private EntityUid? WearerOf(EntityUid module)
    {
        var suit = Transform(module).ParentUid;
        if (!HasComp<DHModularArmorComponent>(suit) || _armor.GetModule(suit, DHArmorSlot.Special) != module)
            return null;

        return _armor.GetWearer(suit);
    }
}
