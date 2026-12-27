using System.Numerics;
using Content.Server._DarkestHour.Assault;
using Content.Shared._DarkestHour.Assault;
using Content.Shared._DarkestHour.Aviation;
using Content.Shared._DarkestHour.HeavyGuns;
using Content.Shared._DarkestHour.Shuttles.Rift;
using Content.Shared.Verbs;

namespace Content.Server._DarkestHour.HeavyGuns;

public sealed partial class DHHeavyGunSystem
{
    public DHAssaultFaction AirSide => _assault.ActiveSiegeSides()?.Attacker ?? DHAssaultFaction.Empire;
    public DHAssaultFaction GroundSide => _assault.ActiveSiegeSides()?.Defender ?? DHAssaultFaction.Republic;
    public DHAssaultFaction RadarSide(DHRadarComponent radar) => radar.Faction switch
    {
        DHAssaultFaction.Empire => AirSide,
        DHAssaultFaction.Republic => GroundSide,
        _ => radar.Faction
    };

    public DHAssaultFaction FlightSide(EntityUid uid)
    {
        if (TryComp<DHAircraftComponent>(uid, out var aircraft) && _aircraft.Pilot(aircraft) is { } pilot &&
            FactionOf(pilot) is { } pilotSide)
            return pilotSide;
        if (TryComp<DHDropshipComponent>(uid, out var ship) && ship.Pilot is { } driver &&
            FactionOf(driver) is { } shuttleSide)
            return shuttleSide;
        return FactionOf(uid) ?? AirSide;
    }

    private DHAssaultFaction BatterySide(EntityUid uid, DHInterceptorComponent gun) =>
        FactionOf(uid) ?? (gun.AirRange > 0 ? GroundSide : AirSide);

    public bool CanIntercept(EntityUid uid, DHInterceptorComponent gun, TimeSpan now) =>
        !Unpowered(uid) && !_ewRadar.Jammed(uid, BatterySide(uid, gun)) &&
        (gun.Automatic ? RadarCovers(uid) : gun.InterceptUntil > now);

    private bool Operable(EntityUid user, Entity<DHInterceptorComponent> gun) =>
        !Deleted(gun.Owner) && Transform(gun).Anchored && !Unpowered(gun) &&
        FactionOf(user) == BatterySide(gun, gun.Comp);

    private void OnBatteryVerbs(Entity<DHInterceptorComponent> ent, ref GetVerbsEvent<Verb> args)
    {
        if (!args.CanAccess || !args.CanInteract || args.Hands == null || !Operable(args.User, ent))
            return;

        var user = args.User;
        var gun = ent.Comp;
        var verbs = args.Verbs;
        void Add(string label, Action action, string? tooltip = null) => verbs.Add(new Verb
        {
            Text = label,
            Message = tooltip,
            Act = () =>
            {
                if (Operable(user, ent))
                    action();
            },
        });

        var auto = gun.Automatic;
        Add(auto ? "ПВО • Ручное управление" : "ПВО • Автомат по РЛС", () =>
        {
            gun.Automatic = !auto;
            if (auto) gun.Designated = null;
            gun.FireUntil = gun.InterceptUntil = TimeSpan.Zero;
        });
        if (auto)
            return;

        Add("ПВО • Перехватить следующий боеприпас (10 с)", () =>
        {
            if (!gun.Automatic)
                gun.InterceptUntil = _timing.CurTime + TimeSpan.FromSeconds(10);
        });

        var now = _timing.CurTime;
        foreach (var track in Tracks(ent, gun))
        {
            var id = track.Id;
            var marked = gun.Designated == id && gun.MarkUntil > now;
            // Verb equality includes Text. Moving coordinates belong in the tooltip.
            var label = $"{Name(id)} • {GetNetEntity(id)}";
            Add(marked ? $"ПВО • Огонь по метке  {label}" : $"ПВО • Отметить  {label}", () =>
            {
                if (gun.Automatic || Deleted(id))
                    return;

                if (!marked)
                {
                    gun.Designated = id;
                    gun.MarkUntil = _timing.CurTime + TimeSpan.FromSeconds(20);
                    gun.FireUntil = TimeSpan.Zero;
                }
                else if (gun.Designated == id && gun.MarkUntil > _timing.CurTime &&
                         gun.Ammo > 0 && gun.NextReady <= _timing.CurTime)
                    gun.FireUntil = _timing.CurTime + TimeSpan.FromSeconds(2);
            }, $"{track.Distance:0} м  [{track.Position.X:0}, {track.Position.Y:0}]");
        }
    }

    private readonly record struct AirTrack(EntityUid Id, Vector2 Position, float Distance, float Factor);

    private List<AirTrack> Tracks(EntityUid uid, DHInterceptorComponent gun)
    {
        var result = new List<AirTrack>();
        var xf = Transform(uid);
        var origin = _transform.GetWorldPosition(xf);
        var ship = gun.AirRange <= 0;
        var ground = ship ? _carrierDecks.BaseMap(xf.MapUid) : DefenceGround(uid, xf);
        var sky = ship ? ground : TryComp<DHPlanetSurfaceMapComponent>(ground, out var surface)
            ? _landing.GetAtmosphere(surface.System, surface.Body) : null;
        if (sky == null || ground == null)
            return result;

        var side = BatterySide(uid, gun);
        void Track(EntityUid target, TransformComponent transform, float factor = 1)
        {
            if (FlightSide(target) == side || target == xf.GridUid)
                return;
            var pos = _transform.GetWorldPosition(transform);
            var distance = Vector2.Distance(origin, pos);
            if (distance <= (ship ? gun.Radius : gun.AirRange))
                result.Add(new(target, pos, distance, factor));
        }

        var planes = EntityQueryEnumerator<DHAircraftComponent, TransformComponent>();
        while (planes.MoveNext(out var plane, out var data, out var transform))
        {
            if (_timing.CurTime < data.FlaresUntil || (!ship && _aircraft.IsSpaceborne(data, transform.MapUid)))
                continue;
            if (transform.MapUid == sky && (data.State is DHAircraftState.Airborne or DHAircraftState.Returning || ship && data.State == DHAircraftState.Space))
                Track(plane, transform);
            else if (!ship && data.State == DHAircraftState.Pass && StackGround(data.PassSurface) == ground)
                Track(plane, transform, DHAircraftBallistics.AirDefenceFactor(data.Altitude));
        }

        var ships = EntityQueryEnumerator<DHDropshipComponent, TransformComponent>();
        while (ships.MoveNext(out var shuttle, out var data, out var transform))
        {
            if (data.State == DHDropshipState.InFlight && _timing.CurTime >= data.FlaresUntil &&
                InAirOver(transform.MapUid, ground.Value, sky.Value))
                Track(shuttle, transform);
        }

        if (!ship)
        {
            var carriers = EntityQueryEnumerator<DHAssaultCarrierComponent, TransformComponent>();
            while (carriers.MoveNext(out var carrier, out var data, out var transform))
                if (!data.Downed && transform.MapUid == sky)
                    Track(carrier, transform);
        }
        result.Sort((a, b) => a.Distance.CompareTo(b.Distance));
        return result;
    }
}
