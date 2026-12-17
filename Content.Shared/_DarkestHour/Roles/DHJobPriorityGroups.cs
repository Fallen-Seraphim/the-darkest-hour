using Content.Shared.Roles;
using Robust.Shared.Prototypes;

namespace Content.Shared._DarkestHour.Roles;

/// <summary>
/// One High priority slot per live faction (Empire / Republic / ONC).
/// Other departments share a single global High slot.
/// </summary>
public static class DHJobPriorityGroups
{
    public const string Global = "global";

    /// <summary>High-priority group id for a job (faction mode, else side, else global).</summary>
    public static string GetGroup(ProtoId<JobPrototype> jobId, IPrototypeManager? proto)
    {
        if (proto == null)
            return Global;

        DepartmentPrototype? best = null;
        foreach (var department in proto.EnumeratePrototypes<DepartmentPrototype>())
        {
            if (department.EditorHidden)
                continue;

            if (!department.Roles.Contains(jobId))
                continue;

            if (best == null || department.Weight > best.Weight)
                best = department;
        }

        if (best == null)
            return Global;

        // Faction tabs are the High-slot boundary (no ИМП/КРА/ЭК subdivision).
        if (best.DHMode is { } mode && mode.Id.StartsWith("dh-jobs-faction-", StringComparison.Ordinal))
            return mode.Id;

        if (best.DHSide is { } side)
            return side.Id;

        if (best.DHMode is { } fallbackMode)
            return fallbackMode.Id;

        return Global;
    }

    public static bool SameGroup(ProtoId<JobPrototype> jobId, string group, IPrototypeManager? proto)
    {
        return GetGroup(jobId, proto) == group;
    }
}
