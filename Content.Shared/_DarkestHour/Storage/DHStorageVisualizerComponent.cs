namespace Content.Shared._DarkestHour.Storage;

/// <summary>
/// Sets visibility on open/closed/(optional empty) sprite layers for wearable storage.
/// Port of RMC14/CMU <c>CMStorageVisualizerComponent</c>.
/// </summary>
[RegisterComponent]
public sealed partial class DHStorageVisualizerComponent : Component
{
    /// <summary>Sprite layer map key for the closed flap/lid.</summary>
    [DataField]
    public string? StorageClosed;

    /// <summary>Sprite layer map key for the open flap/lid.</summary>
    [DataField]
    public string? StorageOpen;

    /// <summary>Optional empty-only layer (hidden when the bag has contents).</summary>
    [DataField]
    public string? StorageEmpty;

    /// <summary>
    /// If true, keep using open/closed layers while empty instead of an empty-only presentation.
    /// </summary>
    [DataField]
    public bool ShowOpenClosedWhenEmpty;
}
