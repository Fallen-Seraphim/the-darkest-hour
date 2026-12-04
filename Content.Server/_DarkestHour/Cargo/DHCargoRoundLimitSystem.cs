using Content.Shared.Cargo.Prototypes;
using Content.Shared.GameTicking;
using Content.Shared.Popups;

namespace Content.Server._DarkestHour.Cargo;

/// <summary>
/// Сколько раз за раунд станция может получить этот товар карго (компонент — на прототипе ящика товара).
/// Решение автора 2026-12-04: модульная броня ОНК в карго ЭК — две МБ-4, одна МБ-4Л, одна МБ-4Т.
/// </summary>
[RegisterComponent]
public sealed partial class DHCargoRoundLimitComponent : Component
{
    [DataField]
    public int Limit = 1;
}

public sealed partial class DHCargoRoundLimitSystem : EntitySystem
{
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private Robust.Shared.Prototypes.IPrototypeManager _proto = default!;

    private readonly Dictionary<(EntityUid Station, string Product), int> _ordered = new();

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<RoundRestartCleanupEvent>(_ => _ordered.Clear());
    }

    /// <summary>Учесть одобряемый заказ; false — лимит раунда исчерпан (игроку — всплывашка).</summary>
    public bool TryReserve(EntityUid station, CargoProductPrototype product, int quantity, EntityUid? actor)
    {
        if (!_proto.TryIndex(product.Product, out var proto) ||
            !proto.TryGetComponent<DHCargoRoundLimitComponent>(out var limit, EntityManager.ComponentFactory))
        {
            return true;
        }

        var key = (station, product.ID);
        _ordered.TryGetValue(key, out var already);
        if (already + quantity > limit.Limit)
        {
            if (actor is { } user)
            {
                _popup.PopupCursor(Loc.GetString("dh-cargo-round-limit", ("left", Math.Max(0, limit.Limit - already))),
                    user);
            }

            return false;
        }

        _ordered[key] = already + quantity;
        return true;
    }

    /// <summary>Вернуть резерв, если заказ всё же не выполнен.</summary>
    public void Release(EntityUid station, CargoProductPrototype product, int quantity)
    {
        var key = (station, product.ID);
        if (_ordered.TryGetValue(key, out var already))
            _ordered[key] = Math.Max(0, already - quantity);
    }
}
