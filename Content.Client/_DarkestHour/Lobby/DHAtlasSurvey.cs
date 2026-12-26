using System.Linq;
using System.Numerics;
using Content.Shared._DarkestHour.Shuttles.Rift;

namespace Content.Client._DarkestHour.Lobby;

// The survey is deliberately independent of navigation radii, gas moles per tile and combat maps.
// Units: mean diameter in km, bulk density in kg/m³, mean temperature in K, pressure in kPa.
// Orbits are in AU for planets and km for moons. Gas fractions are by volume.
internal sealed record DHSurvey(int Diameter, int Density, int Temperature, double Pressure = 0,
    string Mix = "", double Orbit = 0, string Material = "stone")
{
    public double Mass => Math.PI / 6 * Math.Pow(Diameter * 1000d, 3) * Density;
    public double Gravity => 6.67430e-11 * Mass / Math.Pow(Diameter * 500d, 2);
    public double PeriodDays(double primaryMass, bool moon)
    {
        var metres = Orbit * (moon ? 1000 : 149597870700d);
        return Math.Tau * Math.Sqrt(Math.Pow(metres, 3) / (6.67430e-11 * (primaryMass + Mass))) / 86400;
    }
}

internal sealed record DHAtlasEntry(DHCelestialBody Body, DHSurvey Survey, string? Surface = null,
    DHChartWorld? World = null, string? Terrain = null);

internal static class DHAtlasSurvey
{
    private const string Air = "N₂ 78.08 · O₂ 20.95 · Ar 0.93 · CO₂ 0.04";
    private const string Dry = "N₂ 77.5 · O₂ 21.6 · Ar 0.84 · CO₂ 0.06";
    private const string Dense = "N₂ 84 · O₂ 15 · Ar 0.95 · CO₂ 0.05";
    private const string Thin = "CO₂ 95.3 · N₂ 2.7 · Ar 1.6 · O₂ 0.13 · CO 0.27";
    private const string Gas = "H₂ 89.8 · He 10 · CH₄ 0.2";
    private const string Ice = "H₂ 81 · He 16.5 · CH₄ 2.5";
    private const string Solar = "H 92 · He 7.9 · Z 0.1";

    // Profiles are keyed by stable texture keys, not by political designations.
    private static readonly Dictionary<string, DHSurvey> Profiles = new()
    {
        ["earth"] = new(12742,5514,288,101.325,Air,1,"ocean"),
        ["luna"] = new(3475,3344,220,Orbit:384400),
        ["mars"] = new(6779,3934,210,.61,Thin,1.524),
        ["titan"] = new(5150,1880,94,147,"N₂ 94.9 · CH₄ 5 · H₂ 0.1",1221870,"ice"),
        ["venus"] = new(12104,5243,737,9200,"CO₂ 96.5 · N₂ 3.5",.723),
        ["mercury"] = new(4879,5429,440,Orbit:.387),
        ["jupiter"] = new(139820,1326,165,100,Gas,5.204,"gas"),
        ["saturn"] = new(116460,687,134,100,"H₂ 96.3 · He 3.25 · CH₄ 0.45",9.583,"gas"),
        ["uranus"] = new(50724,1270,76,100,"H₂ 82.5 · He 15.2 · CH₄ 2.3",19.19,"neptune"),
        ["neptune"] = new(49244,1638,72,100,"H₂ 80 · He 19 · CH₄ 1",30.07,"neptune"),
        ["ceres"] = new(940,2162,167,Orbit:2.77,Material:"ice"),
        ["io"] = new(3643,3528,110,Orbit:421700),
        ["europa"] = new(3122,3013,102,Orbit:671100,Material:"ice"),
        ["ganymede"] = new(5268,1936,110,Orbit:1070400,Material:"ice"),
        ["callisto"] = new(4821,1834,134,Orbit:1882700,Material:"ice"),
        ["gagarin"] = new(13240,5320,289,104,Air,1.19,"ocean"),
        ["secundus"] = new(11780,5090,276,96,Dry,1.54,"ocean"),
        ["atlantis"] = new(16400,4710,291,109,Air,.049,"ocean"),
        ["titov"] = new(4260,3670,266,16,"N₂ 90 · CO₂ 9 · Ar 1",48000),
        ["forest"] = new(5980,4380,285,83,"N₂ 75 · O₂ 24 · Ar 1",113000,"ocean"),
        ["sunnyflair"] = new(12060,5480,295,99,Air,112,"ocean"),
        ["sirius"] = new(13880,4720,299,112,Air,4.86,"ocean"),
        ["procyon"] = new(12620,5340,262,94,Dry,3.04,"ice"),
        ["vega"] = new(13940,5170,293,108,"N₂ 76 · O₂ 23 · Ar 0.94 · CO₂ 0.06",6.21,"ocean"),
        ["altair"] = new(14260,5530,304,142,Dense,3.11),
        ["forten"] = new(11870,5250,254,151,Dense,1.79,"ice"),
        ["nikolaevsk"] = new(10400,5210,260,89,Dry,1.26),
        ["aurelia"] = new(12920,5220,297,103,Air,1.09,"ocean"),
        ["reylan"] = new(3820,3270,259,Orbit:337000),
        ["ariana"] = new(15480,4970,294,110,Air,1.16,"ocean"),
        ["eiden"] = new(4620,3680,273,38,"N₂ 97 · CO₂ 2 · Ar 1",129000),
        ["zoller"] = new(5200,4110,280,64,"N₂ 77 · O₂ 22 · Ar 1",319000),
        ["ven"] = new(3810,3320,264,7,"N₂ 95 · CO₂ 5",719000,"ice"),
        ["angels"] = new(12790,5450,288,101,Air,.97,"ocean"),
        ["fogg"] = new(4970,3510,268,58,"N₂ 93 · CO₂ 5 · Ar 2",284000),
        ["paria"] = new(10920,5880,302,88,Dry,.82,"metal"),
        ["vyshina"] = new(8950,4650,274,53,"N₂ 70 · O₂ 29 · Ar 0.94 · CO₂ 0.06",1.17),
        ["sigitaria"] = new(12500,5150,290,98,Air,.86),
        ["passion"] = new(13110,4870,302,108,Air,1.21,"ocean"),
        ["kane"] = new(7830,4630,224,1.8,"CO₂ 81 · N₂ 17 · Ar 2",1.72,"metal"),
        ["alpha"] = new(10640,4560,218,49,"N₂ 90 · CO₂ 8 · Ar 2",1.62,"ice"),
        ["balion"] = new(13310,5370,287,103,Air,1.06,"ocean"),
        ["solaris"] = new(12670,5260,291,104,Air,1.14,"ocean"),
        ["ezro"] = new(3720,3620,254,Orbit:355000),
        ["shine"] = new(9720,5730,246,13,"CO₂ 71 · N₂ 27 · Ar 2",1.36,"metal"),
        ["dornan"] = new(8320,4190,228,7.3,"N₂ 76 · CO₂ 22 · Ar 2",1.31,"ice"),
        ["zoiland"] = new(14720,4610,281,132,Dense,2.38,"ocean"),
        ["elijah"] = new(12840,5460,286,102,Air,1.02,"ocean"),
        ["miola"] = new(11470,5020,308,87,Dry,.88),
        ["roneiro"] = new(13340,4970,279,113,Air,1.25,"ocean"),
        ["elei"] = new(7230,4230,233,2.7,Thin,1.55),
        ["fuks"] = new(8390,4980,212,.73,Thin,1.78,"metal"),
        ["sw632"] = new(128600,1120,136,100,Gas,6.18,"gas"),
        ["tarrau"] = new(12300,5220,291,100,Air,.95),
        ["utopia"] = new(13920,5480,295,109,Air,1.11,"ocean"),
        ["ozur"] = new(11420,5130,301,91,Dry,.94),
        ["sky"] = new(14260,4640,286,108,Air,1.27,"ocean"),
        ["memoria"] = new(7930,4130,237,8,Thin,1.46),
        ["argonian"] = new(11980,4980,297,117,"N₂ 82 · O₂ 16.9 · Ar 1 · CO₂ 0.1",1.07,"ocean"),
        ["argeitar"] = new(10610,5630,304,79,"N₂ 76 · O₂ 21 · Ar 2 · CO₂ 1",.93,"metal"),

        ["val18-a"] = new(5720,4780,610,Orbit:.21),
        ["val18-b"] = new(10940,5460,681,4300,"CO₂ 92 · N₂ 6 · SO₂ 2",.48),
        ["val18-d"] = new(14670,4230,304,137,Dense,.92,"ocean"),
        ["val18-e"] = new(12960,5410,295,102,Air,1.08,"ocean"),
        ["val18-e1"] = new(2930,3270,263,Orbit:216000),
        ["val18-e2"] = new(412,2370,255,Orbit:508000),
        ["val18-f"] = new(121400,1050,160,100,Gas,4.2,"gas"),
        ["val18-f1"] = new(5370,2570,132,34,"N₂ 98 · CH₄ 2",450000,"ice"),
        ["val18-f2"] = new(3140,2380,125,Orbit:821000,Material:"ice"),
        ["val18-f3"] = new(2510,1830,122,Orbit:1640000,Material:"ice"),
        ["val18-g"] = new(6720,2560,87,Orbit:9.6,Material:"ice"),
        ["val7-a"] = new(6100,4240,411,Orbit:.25),
        ["val7-b"] = new(11890,5110,245,80,Dry,.87,"ice"),
        ["val7-b1"] = new(2300,2870,220,Orbit:139000),
        ["val7-b2"] = new(1170,2120,219,Orbit:351000,Material:"ice"),
        ["val7-c"] = new(8530,3280,163,3.8,"N₂ 98 · Ar 2",1.58,"ice"),
        ["val7-d"] = new(52300,1470,90,100,Ice,6.1,"neptune"),
        ["val7-d1"] = new(1710,1600,79,Orbit:127000,Material:"ice"),
        ["val7-d2"] = new(2340,1860,78,Orbit:268000,Material:"ice"),
        ["val7-d3"] = new(1890,1730,76,Orbit:467000,Material:"ice"),
        ["val7-d4"] = new(1070,1410,76,Orbit:871000,Material:"ice"),
        ["val7-e"] = new(1460,1770,41,Orbit:23,Material:"ice"),
        ["val24-1"] = new(7180,4820,534,Orbit:.12),
        ["val24-2"] = new(128800,1570,140,100,"H₂ 86 · He 13.6 · CH₄ 0.4",2.63,"gas"),
        ["val24-2a"] = new(1620,3670,161,Orbit:231000),
        ["val24-2b"] = new(2290,3840,137,Orbit:412000),
        ["val24-2c"] = new(2980,2980,131,Orbit:709000),
        ["val24-2d"] = new(1820,2810,128,Orbit:1120000),
        ["val24-2e"] = new(3780,3420,128,Orbit:1710000),
        ["val24-2f"] = new(6420,4610,130,2.4,"N₂ 96 · CH₄ 3 · Ar 1",2650000,"metal"),
        ["val24-2g"] = new(1820,2010,124,Orbit:4380000,Material:"ice"),
        ["val24-3"] = new(46700,1610,82,100,Ice,7.88,"neptune"),
        ["val24-3a"] = new(1340,1760,68,Orbit:142000,Material:"ice"),
        ["val24-3b"] = new(2420,1890,69,Orbit:328000,Material:"ice"),
        ["val24-3c"] = new(1610,1410,67,Orbit:704000,Material:"ice"),
        ["val24-4"] = new(1920,1630,45,Orbit:18.3,Material:"ice"),
    };

    // Ordered survey slots. @ is the documented world, + is Secundus.
    // Other orbits are reconstructions: basalt, volcanic, gas, ice giant, frozen rock.
    private sealed record Layout(double SolarMass, string Slots);
    private static readonly Dictionary<string, Layout> Layouts = new()
    {
        ["gagarin"] = new(1.08, "vbb@+i"),
        ["atlantis"] = new(.122, "vbb@f"),
        ["sunnyflair"] = new(11, "vb@gif"),
        ["sirius"] = new(2.06, "vvbbb@f"),
        ["procyon"] = new(1.48, "vbb@f"),
        ["vega"] = new(2.14, "vb@ggif"),
        ["altair"] = new(1.79, "vb@bif"),
        ["forten"] = new(1.12, "vvbbbbbb@gif"),
        ["nikolaevsk"] = new(.95, "vvbbbbb@if"),
        ["aurelia"] = new(1.06, "vvbb@gif"),
        ["ariana"] = new(1.08, "vb@bgi"),
        ["angels"] = new(.99, "vbb@bgif"),
        ["paria"] = new(.94, "@bggif"),
        ["vyshina"] = new(.99, "vbb@fig"),
        ["sigitaria"] = new(.93, "vb@ggf"),
        ["passion"] = new(1.12, "vbb@iif"),
        ["kane"] = new(1.01, "vbb@gg"),
        ["alpha"] = new(.92, "vbbbbb@fi"),
        ["balion"] = new(1.03, "vb@bgif"),
        ["solaris"] = new(1.08, "vbb@ggif"),
        ["shine"] = new(1.01, "vbbb@gi"),
        ["dornan"] = new(.93, "vb@fi"),
        ["zoiland"] = new(1.45, "vvbbbbbbbb@gf"),
        ["elijah"] = new(1.01, "vbb@bgif"),
        ["miola"] = new(.97, "vb@gi"),
        ["roneiro"] = new(1.08, "vbbb@igf"),
        ["elei"] = new(.99, "vbb@i"),
        ["fuks"] = new(.95, "vbbb@gif"),
        ["sw632"] = new(1.08, "vbbbg@if"),
        ["tarrau"] = new(.98, "vbb@gi"),
        ["utopia"] = new(1.06, "vb@bgif"),
        ["ozur"] = new(1, "vb@fi"),
        ["sky"] = new(1.1, "vbb@gi"),
        ["memoria"] = new(.97, "vbbb@ig"),
        ["argonian"] = new(1.04, "vbb@bgi"),
        ["argeitar"] = new(.98, "vb@bgf"),
    };

    private static DHSurvey Star(double solarMass)
    {
        var diameter = (int)Math.Round(1391400 * Math.Pow(solarMass, solarMass > 1.5 ? .68 : .8));
        var density = (int)Math.Round(1.98847e30 * solarMass / (Math.PI / 6 * Math.Pow(diameter * 1000d, 3)));
        var temperature = (int)Math.Round(5772 * Math.Pow(solarMass, .55));
        return new(diameter, density, temperature, Mix: Solar, Material: "star");
    }

    public static DHAtlasEntry Walden(DHCelestialBody body)
    {
        var key = body.Name.ToString()["dh-celestial-".Length..];
        if (body.Kind == DHCelestialKind.Star)
            return new(body, Star(key switch { "val1" => .57, "val18" => 1.03, "val7" => .82, _ => .78 }));
        if (body.Kind == DHCelestialKind.Asteroid)
        {
            // Small fragments use their own measured metre-scale radius.
            var diameter = Math.Max(1, (int)Math.Round(body.Radius / 500));
            return new(body, new(diameter, key.StartsWith("val7") ? 1630 : 2680,
                key.StartsWith("val7") ? 190 : 310, Material: "debris"));
        }
        return new(body, Profiles[key], key);
    }

    // Only the diagram uses compressed radial spacing. The dossier uses Keplerian distances.
    public static DHAtlasEntry[] Build(DHChartWorld selected)
    {
        var primary = DHUniverseMap.Systems.First(w => w.Position == selected.Position);
        var solar = primary.Code == "SOL";
        var layout = solar ? new Layout(1, "") : Layouts[primary.Surface];
        var star = Star(layout.SolarMass);
        var entries = new List<DHAtlasEntry>();
        var sun = new DHCelestialBody
        {
            Id = "Star", Name = solar ? "dh-survey-sun" : "dh-survey-star",
            Kind = DHCelestialKind.Star, Radius = 43, Color = Color.FromHex(
                star.Temperature > 7100 ? "#BDDCFF" : star.Temperature < 4800 ? "#FF985D" : "#FFDE88"),
        };
        entries.Add(new(sun, star));

        var slot = 0;
        var parent = sun;
        var satellite = 0;
        void Add(string key, string? satelliteOf = null, DHSurvey? extra = null, string? type = null)
        {
            var profile = extra ?? Profiles[key];
            var moon = satelliteOf != null;
            if (moon && entries.Last(e => e.Body == parent).Surface != satelliteOf)
                throw new InvalidOperationException($"Unexpected host for {key}, expected {satelliteOf}");
            var world = DHUniverseMap.Worlds.FirstOrDefault(w => w.Surface == key);
            var giant = profile.Material is "gas" or "neptune";
            if (!moon)
            {
                slot++;
                satellite = 0;
            }
            else
                satellite++;
            var label = moon ? $"{parent.Id}{(char)('a' + satellite - 1)}" : slot.ToString("D2");
            var angle = moon ? slot + satellite * 2.4f : slot * 2.4f + primary.Index * .57f;
            var distance = moon ? 41 + satellite * 14 : 86 + slot * 91;
            var origin = moon ? parent : sun;
            var body = new DHCelestialBody
            {
                Id = label,
                Name = world != null ? $"dh-chart-p{world.Index}" :
                    extra == null ? $"dh-survey-{key}" : $"dh-survey-orbit-{slot}",
                Description = world != null ? $"dh-chart-note{world.Index}" : $"dh-survey-desc-{type ?? key}",
                Kind = moon ? DHCelestialKind.Moon : giant ? DHCelestialKind.GasGiant : DHCelestialKind.Planet,
                Radius = moon ? 8 : giant ? 27 : 15,
                Position = origin.Position + distance * new Vector2(MathF.Cos(angle), MathF.Sin(angle)),
                OrbitParent = origin.Id,
                Color = Color.FromHex(world?.Tint ?? (giant ? "#EDB771" : moon ? "#B7C7DA" : "#82BDCD")),
            };
            var terrain = type == "v" || key == "io" ? "lava" :
                giant ? "giant" : profile.Pressure == 0 ? "rock" : "sea";
            entries.Add(new(body, profile, key, world, terrain));
            if (!moon)
                parent = body;
        }

        if (solar)
        {
            Add("mercury");
            Add("venus");
            Add("earth");
            Add("luna", "earth");
            Add("mars");
            Add("ceres");
            Add("jupiter");
            foreach (var moon in new[] { "io", "europa", "ganymede", "callisto" })
                Add(moon, "jupiter");
            Add("saturn");
            Add("titan", "saturn");
            Add("uranus");
            Add("neptune");
            return entries.ToArray();
        }

        var focus = layout.Slots.IndexOf('@');
        var anchor = Profiles[primary.Surface].Orbit;
        for (var i = 0; i < layout.Slots.Length; i++)
        {
            var kind = layout.Slots[i];
            if (kind == '@')
            {
                Add(primary.Surface);
                switch (primary.Surface)
                {
                    case "atlantis":
                        Add("titov", "atlantis");
                        Add("forest", "atlantis");
                        break;
                    case "ariana":
                        Add("eiden", "ariana");
                        Add("zoller", "ariana");
                        Add("ven", "ariana");
                        break;
                    case "angels": Add("fogg", "angels"); break;
                    case "aurelia": Add("reylan", "aurelia"); break;
                    case "solaris": Add("ezro", "solaris"); break;
                }
                continue;
            }

            if (kind == '+')
            {
                Add("secundus");
                continue;
            }

            var orbit = anchor * Math.Pow(i < focus ? (focus > 5 ? 1.34 : 1.56) : 1.91, i - focus);
            var temperature = Math.Max(25, (int)Math.Round(255 * Math.Pow(layout.SolarMass, .9) / Math.Sqrt(orbit)));
            var variation = (primary.Index * 337 + i * 1291) % 3100;
            DHSurvey data = kind switch
            {
                'g' => new(98000 + 12 * variation, 860 + variation / 5, temperature + 22, 100, Gas, orbit, "gas"),
                'i' => new(36600 + 6 * variation, 1290 + variation / 7, temperature + 8, 100, Ice, orbit, "neptune"),
                'f' => new(2380 + variation, 1830 + variation / 4, temperature, Orbit: orbit, Material: "ice"),
                'v' => new(6790 + variation, 4890 + variation / 3, temperature + 240, 2600 + variation,
                    "CO₂ 94 · N₂ 5 · SO₂ 1", orbit),
                _ => new(3410 + variation, 3650 + variation / 2, temperature, Orbit: orbit),
            };
            Add($"orbit-{primary.Surface}-{i + 1}", extra: data, type: kind.ToString());
        }
        return entries.ToArray();
    }
}

