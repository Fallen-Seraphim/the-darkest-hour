using Robust.Shared.Serialization;
using Robust.Shared.Utility;

namespace Content.Shared._DarkestHour.Assault;

/// <summary>
/// Консоль выбора корпуса челнока вторжения: Mohawk (CMU Omaha) или Midway.
/// Меняет карту на маркере ангара и перезагружает челнок, пока он стоит в ангаре.
/// </summary>
[RegisterComponent]
public sealed partial class DHDropshipPickConsoleComponent : Component;

[Serializable, NetSerializable]
public enum DHDropshipPickUiKey : byte
{
    Key,
}

[Serializable, NetSerializable]
public enum DHDropshipHull : byte
{
    Midway,
    Mohawk,
}

[Serializable, NetSerializable]
public sealed class DHDropshipPickState(
    DHDropshipHull selected,
    bool canSwap,
    string? status) : BoundUserInterfaceState
{
    public readonly DHDropshipHull Selected = selected;
    public readonly bool CanSwap = canSwap;
    public readonly string? Status = status;
}

[Serializable, NetSerializable]
public sealed class DHDropshipPickMessage(DHDropshipHull hull) : BoundUserInterfaceMessage
{
    public readonly DHDropshipHull Hull = hull;
}

/// <summary>Пути карт кабин для выбора корпуса.</summary>
public static class DHDropshipHullMaps
{
    public static readonly ResPath Midway = new("/Maps/_DarkestHour/Shuttles/midway.yml");
    public static readonly ResPath Mohawk = new("/Maps/_DarkestHour/Shuttles/mohawk.yml");

    public static ResPath Path(DHDropshipHull hull) => hull switch
    {
        DHDropshipHull.Mohawk => Mohawk,
        _ => Midway,
    };

    public static DHDropshipHull FromPath(ResPath path)
    {
        var s = path.ToString();
        if (s.Contains("mohawk", StringComparison.OrdinalIgnoreCase))
            return DHDropshipHull.Mohawk;
        return DHDropshipHull.Midway;
    }
}
