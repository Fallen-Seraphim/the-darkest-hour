// Перенесено из RMC-14 (github.com/RMC-14/RMC-14, MIT): звания должности.
using Content.Shared._RMC14.Marines.Roles.Ranks;
using Robust.Shared.Prototypes;
using Content.Shared.Preferences;
using System.Linq;

namespace Content.Shared.Roles;

public sealed partial class JobPrototype
{
    /// <summary>
    ///     Ranks of the job, highest first: the first one whose requirements (usually playtime on the job) pass is given.
    /// </summary>
    [DataField]
    public Dictionary<ProtoId<RankPrototype>, HashSet<JobRequirement>?>? Ranks;

    // Role definitions list the highest rank first. A preference never grants access.
    public ProtoId<RankPrototype>? ResolveRank(IEntityManager entities, IPrototypeManager prototypes,
        HumanoidCharacterProfile? profile, IReadOnlyDictionary<string, TimeSpan> times)
    {
        if (Ranks == null)
            return null;

        var preferred = profile?.DHDetails.PreferredRanks.GetValueOrDefault(ID);
        ProtoId<RankPrototype>? highest = null;
        foreach (var (id, requirements) in Ranks)
        {
            if (!prototypes.HasIndex(id) || requirements != null &&
                requirements.Any(req => !req.Check(entities, prototypes, profile, times, out _)))
                continue;

            if (preferred == null || preferred == id.Id)
                return id;

            highest ??= id;
        }

        return highest;
    }
}
