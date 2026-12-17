using Content.Shared.Item;
using Robust.Shared.GameStates;

namespace Content.Shared._DarkestHour.Storage;

/// <summary>
/// CMU/RMC-style slot storage: every inserted item occupies a fixed cell size in this
/// container, instead of its tetris <see cref="ItemComponent"/> shape. Port of RMC14
/// FixedItemSizeStorage (see Content.Shared._RMC14.Item on RMC-14).
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
[Access(typeof(SharedItemSystem))]
public sealed partial class DHFixedItemSizeStorageComponent : Component
{
    /// <summary>
    /// Inclusive cell size used for every item in this storage (default 1×1 slot).
    /// </summary>
    [DataField, AutoNetworkedField]
    public Vector2i Size = new(1, 1);

    /// <summary>Cached Box2i for <see cref="Size"/>; rebuilt when null.</summary>
    public Box2i[]? CachedSize;
}
