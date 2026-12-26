using System.Linq;
using Content.Server._DarkestHour.Announcements;
using System.Numerics;
using Content.Server._DarkestHour.Supply;
using Content.Server._DarkestHour.ThirdParty;
using Content.Server.Ghost.Roles.Components;
using Content.Server.Humanoid.Systems;
using Content.Server.Mind;
using Content.Shared._DarkestHour.Assault;
using Content.Shared._DarkestHour.Supply;
using Content.Shared.Buckle.Components;
using Robust.Shared.Map;
using Robust.Shared.Player;
using Robust.Shared.Utility;

namespace Content.Server._DarkestHour.Assault;

public sealed partial class DHAssaultRuleSystem
{
    private void ReserveAnnouncement(DHAssaultFaction side, string message) =>
        EntityManager.System<DHFactionWakeAnnounceSystem>().AnnounceReserve(side, message);

    public int ReserveCount(DHAssaultFaction side)
    {
        foreach (var rule in ActiveRules())
            return rule.Comp.Tickets.GetValueOrDefault(side);
        return 0;
    }

    public bool TryOrderReserve(DHSupplyNodePrototype node)
    {
        var side = node.Faction;
        foreach (var rule in ActiveRules())
        {
            if (rule.Comp.Outcome != DHAssaultOutcome.None ||
                !EntityManager.System<DHWaldenConflictSystem>().TryGetSelected(rule.Owner, out var conflict) ||
                side != conflict.Attacker && side != conflict.Defender)
                continue;

            if (!node.SpecialDeployment)
            {
                rule.Comp.Tickets[side] = rule.Comp.Tickets.GetValueOrDefault(side) + node.ReserveTickets;
                PushGhostStatuses(rule.Comp);
                ReserveAnnouncement(side, Loc.GetString("dh-reserve-added", ("count", node.ReserveTickets)));
                return true;
            }

            var queue = EntityManager.System<DHThirdPartySystem>();
            var id = "reserve-" + side;
            if (queue.IsOpen(id))
                return false;
            var unit = side switch
            {
                DHAssaultFaction.Empire => "Guard",
                DHAssaultFaction.Republic => "Lav",
                _ => "Raid",
            };
            var key = "dh-reserve-" + side.ToString().ToLowerInvariant();
            var enemy = side == conflict.Attacker ? conflict.Defender : conflict.Attacker;
            var slots = new Dictionary<string, int> { ["Commander"] = 1, ["Medic"] = 1 };
            if (side != DHAssaultFaction.Empire)
                slots.Add("Technician", 1);
            slots.Add("Specialist", 1);
            if (side != DHAssaultFaction.Republic)
                slots.Add("Gunner", side == DHAssaultFaction.Empire ? 1 : 2);
            slots.Add("Rifleman", side == DHAssaultFaction.Empire ? 1 : 4);

            var name = Loc.GetString(key);
            var team = slots.SelectMany(kv => Enumerable.Repeat(kv.Key, kv.Value)).ToArray();
            queue.Open(new DHThirdPartySystem.Recruitment
            {
                Id = id,
                Name = key,
                Description = key + "-desc",
                Roles = slots.Keys.Select(r => (r, (LocId) ReserveRole(unit, r), (LocId) (ReserveRole(unit, r) + "-desc"))).ToList(),
                Slots = slots,
                Deadline = _serverTicker.RoundDuration() + TimeSpan.FromMinutes(3),
                Gather = TimeSpan.FromSeconds(60),
                MinTotal = 1,
                OnExpired = Cancel,
                OnReadySquad = volunteers =>
                {
                    if (!Exists(rule.Owner) || rule.Comp.Outcome != DHAssaultOutcome.None)
                        return;
                    if (_landing.GetSurface(rule.Comp.TargetSystem, rule.Comp.TargetBody) is not { } surface ||
                        _landing.EnsureAtmosphere(rule.Comp.TargetSystem, rule.Comp.TargetBody) is not { } sky ||
                        !_dropships.TryDeployReserve(surface, sky, side, name, team.Length, out var seats))
                    {
                        Cancel();
                        return;
                    }

                    for (var i = 0; i < team.Length; i++)
                        SpawnReservist(side, unit, team[i], seats[i], i < volunteers.Count ? volunteers[i].Session : null);
                    ReserveAnnouncement(side, Loc.GetString("dh-reserve-arrived", ("unit", name)));
                    ReserveAnnouncement(enemy, Loc.GetString(key + "-enemy"));
                },
            });
            ReserveAnnouncement(side, Loc.GetString("dh-reserve-ordered", ("unit", name)));
            return true;

            void Cancel()
            {
                if (!Exists(rule.Owner) || rule.Comp.Outcome != DHAssaultOutcome.None)
                    return;
                EntityManager.System<DHCommandPointsSystem>().CancelDeployment(node);
                ReserveAnnouncement(side, Loc.GetString("dh-reserve-cancelled", ("unit", name)));
            }
        }
        return false;
    }

    private static string ReserveRole(string unit, string role) =>
        $"dh-reserve-{unit.ToLowerInvariant()}-{role.ToLowerInvariant()}";

    private void SpawnReservist(DHAssaultFaction side, string unit, string role, EntityCoordinates position,
        ICommonSession? session)
    {
        var key = ReserveRole(unit, role);
        var title = Loc.GetString(key);
        var mob = EntityManager.System<RandomHumanoidSystem>()
            .SpawnRandomHumanoid($"DHReserve{unit}{role}", position, title);
        EnsureComp<DHAssaultFighterComponent>(mob).Faction = side;
        var color = Color.FromHex(unit switch { "Guard" => "#24242B", "Lav" => "#B58CFF", _ => "#FF504B" });
        _speechColor.SetColor(mob, color);
        var orders = Loc.GetString(key + "-desc");
        if (session != null && EntityManager.System<MindSystem>().TryGetMind(session, out var mind, out _))
        {
            EntityManager.System<MindSystem>().TransferTo(mind, mob, ghostCheckOverride: true);
            foreach (var active in ActiveRules())
            {
                active.Comp.Players[session.UserId] = side;
                active.Comp.ReadyForWave.Remove(session.UserId);
            }
            _antag.SendBriefing(session, orders, FactionColor(side), null);
            return;
        }

        var ghost = EnsureComp<GhostRoleComponent>(mob);
        ghost.RoleName = title;
        ghost.RoleDescription = orders;
        ghost.RoleRules = Loc.GetString("dh-reserve-rules");
        EnsureComp<GhostTakeoverAvailableComponent>(mob);
    }
}

public sealed partial class DHDropshipSystem
{
    // One independent Midway per purchased group. Never bind it to the opposing carrier.
    public bool TryDeployReserve(EntityUid surface, EntityUid sky, DHAssaultFaction faction, string name,
        int count, out List<EntityCoordinates> seats)
    {
        seats = new();
        var path = new ResPath("/Maps/_DarkestHour/Shuttles/midway.yml");
        var entry = EntryPoint(surface, Vector2.Zero) + new Vector2(70 * (int) faction, 0);
        if (!_loader.TryLoadGrid(Transform(sky).MapID, path, out var grid, offset: entry))
            return false;
        var ship = grid.Value.Owner;
        var chairs = EntityQueryEnumerator<StrapComponent, TransformComponent>();
        while (chairs.MoveNext(out _, out _, out var xform))
        {
            if (xform.GridUid == ship)
                seats.Add(xform.Coordinates);
        }
        if (seats.Count < count)
        {
            Log.Error($"Reserve Midway has {seats.Count} seats for {count} troops");
            QueueDel(ship);
            return false;
        }

        var comp = SetupDropship(grid.Value, null, null, "Midway · " + name);
        comp.Surface = surface;
        comp.Flight = DHDropshipFlight.Atmosphere;
        comp.State = DHDropshipState.InFlight;
        comp.Level = -1;
        LoadDecks((ship, comp), path);
        SyncDecks((ship, comp));
        return true;
    }
}
