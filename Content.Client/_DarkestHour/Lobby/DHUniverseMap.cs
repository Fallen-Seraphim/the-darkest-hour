using System.Linq;
using System.Numerics;
using Content.Client._DarkestHour.UI;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Shared.Input;

namespace Content.Client._DarkestHour.Lobby;

// Schematic chart positions from the author's sketch. These are never navigation coordinates.
internal sealed record DHChartWorld(int Index, string Code, int X, int Y, int Wave, string Tint, string Terrain, string Surface)
{
    public Vector2 Position => new(X, Y);
    public string SystemName => Loc.GetString($"dh-chart-s{Index}");
    public string Name => Loc.GetString($"dh-chart-p{Index}");
    public string Note => Loc.GetString($"dh-chart-note{Index}");
}

internal sealed class DHUniverseMap : Control
{
    internal static readonly DHChartWorld[] Worlds =
    [
        new(0, "SOL", 458, 652, 0, "#a68864", "dry", "earth"), // Земля
        new(1, "SOL", 458, 652, 0, "#aab3bc", "rock", "luna"), // Луна
        new(2, "SOL", 458, 652, 0, "#ca6c48", "dry", "mars"), // Марс
        new(3, "SOL", 458, 652, 0, "#edbc79", "dry", "titan"), // Титан
        new(4, "SOL", 458, 652, 0, "#e1c47b", "dry", "venus"), // Венера
        new(5, "SOL", 458, 652, 0, "#a89d92", "rock", "mercury"), // Меркурий
        new(6, "KL-100", 444, 681, 1, "#689c74", "sea", "gagarin"), // Гагарин
        new(7, "KL-105", 444, 681, 2, "#86aa84", "sea", "secundus"), // Секундус
        new(8, "KL-104", 483, 678, 1, "#698b80", "sea", "atlantis"), // Новая Атлантика
        new(9, "KL-102", 488, 647, 1, "#a4af62", "sea", "sunnyflair"), // Саннифлаэр
        new(10, "KL-108", 455, 631, 1, "#609c94", "ocean", "sirius"), // Сириус-Примус
        new(11, "KL-112", 436, 658, 1, "#a4b8c5", "ice", "procyon"), // Процион
        new(12, "KL-110", 440, 635, 1, "#639569", "sea", "vega"), // Вега-Примарис
        new(13, "KL-106", 480, 631, 1, "#c69b6b", "dry", "altair"), // Альтаир-Прайм
        new(14, "REP-16", 400, 604, 2, "#9daeba", "ice", "forten"), // Фортен
        new(15, "REP-14", 406, 659, 2, "#939dac", "ice", "nikolaevsk"), // Николаевск
        new(16, "REP-12", 413, 699, 2, "#b9b76e", "sea", "aurelia"), // Аурелия
        new(17, "REP-11", 419, 626, 2, "#6da09c", "ocean", "ariana"), // Ариана
        new(18, "REP-10", 463, 718, 2, "#719b71", "sea", "angels"), // Энджелс-Просперети
        new(19, "KL-171", 518, 672, 2, "#928272", "rock", "paria"), // Пария
        new(20, "REP-18", 466, 584, 2, "#b1a59b", "dry", "vyshina"), // Вышина
        new(21, "REP-15", 503, 597, 2, "#b89e55", "sea", "sigitaria"), // Сигитария
        new(22, "REP-17", 523, 630, 2, "#92a879", "sea", "passion"), // Пассион-Прайм
        new(23, "KL-213", 345, 719, 3, "#709eac", "rock", "kane"), // Кейн-Прайм
        new(24, "IMP-002", 440, 532, 3, "#bbd4e4", "ice", "alpha"), // Альфа-B
        new(25, "IMP-001", 476, 526, 3, "#92a77a", "sea", "balion"), // Балион
        new(26, "FED-001", 406, 766, 3, "#ac9861", "sea", "solaris"), // Солярис
        new(27, "FED-001", 406, 766, 3, "#9854cc", "rock", "ezro"), // Эзро
        new(28, "FED-002", 520, 783, 3, "#bf895c", "rock", "shine"), // Шайн
        new(29, "FED-005", 568, 815, 3, "#a8b8c7", "ice", "dornan"), // Дорнан
        new(30, "KL-611", 615, 544, 3, "#67a591", "sea", "zoiland"), // Цойланд
        new(31, "ONK-001", 206, 741, 4, "#8dabc0", "sea", "elijah"), // Элайджа-Капитал
        new(32, "ONK-047", 302, 911, 4, "#b19776", "dry", "miola"), // Миола
        new(33, "ONK-016", 240, 635, 4, "#7990af", "sea", "roneiro"), // Ронейро
        new(34, "FED-032", 325, 842, 4, "#837263", "rock", "elei"), // Элей
        new(35, "FED-033", 336, 870, 4, "#907c76", "dry", "fuks"), // Фукс
        new(36, "SW-632", 372, 934, 4, "#97559d", "giant", "sw632"), // SW-632
        new(37, "EMA-100", 337, 382, 4, "#aeaa6b", "sea", "tarrau"), // Таррау
        new(38, "EMA-105", 316, 362, 4, "#82b399", "sea", "utopia"), // Утопия
        new(39, "EMP-056", 342, 429, 4, "#ab955f", "dry", "ozur"), // Озур
        new(40, "EMP-055", 361, 396, 4, "#7cabbd", "ocean", "sky"), // Скай
        new(41, "EMP-057", 395, 381, 4, "#969da8", "rock", "memoria"), // Мемория
        new(42, "ARG-001", 210, 424, -1, "#FFAE82", "sea", "argonian"), // Аргониан
        new(43, "ARG-054", 245, 465, -1, "#E68460", "rock", "argeitar"), // Аргейтар
        new(44, "REP-13", 413, 699, 2, "#c2a896", "rock", "reylan"), // Рейлан
    ];

    internal static readonly DHChartWorld[] Systems = Worlds.DistinctBy(w => w.Position).ToArray();
    internal static readonly Vector2 Walden = new(178, 503);
    private static readonly Vector2[] Fronts = [new(277,407), new(378,290), new(681,306), new(471,1001), new(713,986)];
    private static readonly Color Amber = Color.FromHex("#FFCB73");
    private static readonly Color Cyan = Color.FromHex("#86E2EC");
    private static readonly Color[] WaveColors = [Amber, Color.White, Cyan, Color.FromHex("#C3B9FF"), Color.FromHex("#FFAC87")];
    private readonly Font _main = DHFonts.Terminal(IoCManager.Resolve<IResourceCache>(), 12, true);
    private readonly Font _small = DHFonts.Terminal(IoCManager.Resolve<IResourceCache>(), 10);
    private readonly List<UIBox2> _occupied = new();
    private readonly Vector2[] _fillBuffer = new Vector2[Regions.Max(r => r.Fill.Length)];
    private static readonly Vector2 Origin = new(443, 586);
    private Vector2 _center = Origin;
    private Vector2? _down;
    private Vector2 _cursor = new(-100,-100);
    private bool _dragged;
    private float _zoom = 1;
    public Action<DHChartWorld>? Open;
    public Action? EnterSector;
    public bool Waves;
    private float Scale => Math.Max(0.01f, Math.Min(PixelWidth / 726f, PixelHeight / 914f) * _zoom);
    internal Vector2 Pixel(Vector2 pt) => PixelSize / 2f + (pt - _center) * Scale;

    public DHUniverseMap()
    {
        MouseFilter = MouseFilterMode.Stop;
        RectClipContent = HorizontalExpand = VerticalExpand = true;
    }

    public void ResetView()
    {
        _zoom = 1;
        _center = Origin;
        _down = null;
        _cursor = new(-100,-100);
    }

    private DHChartWorld? Hit(Vector2 p)
    {
        var nearest = Systems.MinBy(w => Vector2.DistanceSquared(Pixel(w.Position),p));
        return nearest != null && Vector2.Distance(Pixel(nearest.Position),p) < 13 * UIScale ? nearest : null;
    }

    private void Label(DrawingHandleScreen h, Vector2 p, string text, Color color, bool major = false, bool force = false)
    {
        var font = major ? _main : _small;
        var size = h.GetDimensions(font,text,UIScale);
        var pos = p - size / 2;
        var bounds = new UIBox2(pos - new Vector2(3,1),pos+size+new Vector2(3,1));
        if (!force && _occupied.Any(b => b.Intersects(bounds)))
            return;
        _occupied.Add(bounds);
        h.DrawRect(bounds,Color.FromHex("#06111B").WithAlpha(force ? 0.96f : 0.70f));
        h.DrawString(font,pos,text,UIScale,color);
    }

    // Split a concave outline at its vertex latitudes. Each band is a set of
    // disjoint trapezoids, so translucent fills never overlap themselves.
    private sealed class Territory
    {
        public readonly Color Tint;
        public readonly Vector2[] Outline;
        public readonly Vector2[] Fill;

        public Territory(string hex, params Vector2[] outline)
        {
            Tint = Color.FromHex(hex);
            Outline = outline;
            var fill = new List<Vector2>();
            var levels = outline.Select(p => p.Y).Distinct().Order().ToArray();
            for (var k = 1; k < levels.Length; k++)
            {
                var top = levels[k - 1];
                var bottom = levels[k];
                var edges = new List<(Vector2 A, Vector2 B)>();
                for (var i = 0; i < outline.Length; i++)
                {
                    var a = outline[i];
                    var b = outline[(i + 1) % outline.Length];
                    if (Math.Min(a.Y, b.Y) > top || Math.Max(a.Y, b.Y) < bottom)
                        continue;
                    Vector2 At(float y) => Vector2.Lerp(a, b, (y - a.Y) / (b.Y - a.Y));
                    edges.Add((At(top), At(bottom)));
                }
                edges.Sort((l, r) => (l.A.X + l.B.X).CompareTo(r.A.X + r.B.X));
                for (var j = 1; j < edges.Count; j += 2)
                {
                    var left = edges[j - 1];
                    var right = edges[j];
                    fill.AddRange([left.A, right.A, right.B, left.A, right.B, left.B]);
                }
            }
            Fill = fill.ToArray();
        }
    }

    // Vertex coordinates use the original 960 x 1280 sketch. Neighbours share edges.
    private static readonly Vector2[] Mandate =
    [
        new(286, 358), new(296, 351), new(304, 353), new(319, 348), new(334, 332), new(349, 319),
        new(359, 337), new(357, 373), new(344, 386), new(324, 410), new(308, 393)
    ];
    private static readonly Vector2[] ImperialWest =
    [
        new(324, 410), new(305, 438), new(286, 453), new(299, 460), new(300, 475), new(307, 480),
        new(306, 501), new(315, 516), new(318, 527), new(328, 529), new(335, 541), new(363, 559),
        new(392, 586)
    ];
    private static readonly Vector2[] ImperialSouth =
    [
        new(392, 586), new(400, 578), new(424, 573), new(430, 566), new(446, 565), new(454, 559),
        new(476, 562), new(493, 572), new(514, 575), new(520, 591), new(536, 604), new(542, 629)
    ];
    private static readonly Vector2[] ImperialEast =
    [
        new(542, 629), new(549, 624), new(556, 625), new(561, 616), new(568, 616), new(576, 599),
        new(567, 587), new(560, 585), new(558, 578), new(544, 573), new(546, 554), new(553, 549),
        new(562, 541), new(561, 529), new(572, 522), new(571, 506), new(585, 483), new(585, 469),
        new(596, 463), new(601, 454), new(620, 450), new(640, 434), new(651, 422), new(666, 415),
        new(671, 376)
    ];
    private static readonly Vector2[] North =
    [
        new(357, 373), new(367, 365), new(390, 364), new(403, 355), new(415, 356), new(429, 346),
        new(443, 344), new(451, 351), new(463, 345), new(484, 349), new(504, 345), new(521, 349),
        new(534, 354), new(524, 370), new(503, 385), new(472, 381), new(442, 391), new(471, 377),
        new(511, 371), new(523, 358), new(506, 344), new(515, 327), new(532, 325), new(552, 330),
        new(568, 326), new(583, 328), new(594, 317), new(598, 296), new(603, 296), new(598, 326),
        new(580, 339), new(563, 341), new(554, 368), new(566, 346), new(582, 344), new(601, 332),
        new(612, 298), new(606, 291), new(618, 286), new(631, 291), new(640, 304), new(654, 307),
        new(660, 315), new(659, 329), new(667, 343), new(667, 359), new(675, 370), new(671, 376)
    ];
    private static readonly Vector2[] OnkTop =
    [
        new(175, 386), new(198, 378), new(211, 390), new(219, 389), new(237, 408), new(251, 417),
        new(272, 432), new(286, 453)
    ];
    // The protectorate meets Mear in the north and Walden in the southwest.
    private static readonly Vector2[] ArgonWest =
    [
        new(175, 386), new(181, 410), new(178, 428), new(186, 461),
        new(198, 467), new(205, 482), new(215, 488), new(221, 504), new(221, 524)
    ];
    private static readonly Vector2[] WaldenSouth =
    [
        new(221, 524), new(216, 542), new(212, 567)
    ];
    private static readonly Vector2[] TerrianEdge =
    [
        new(318, 979), new(304, 958), new(297, 942), new(279, 935), new(270, 912),
        new(251, 897), new(247, 878), new(232, 867), new(218, 868), new(205, 847),
        new(190, 842), new(178, 833), new(189, 810), new(182, 800),
        new(199, 797), new(192, 775), new(177, 767), new(182, 741), new(198, 715),
        new(203, 691), new(198, 677), new(211, 662), new(208, 643), new(222, 626),
        new(216, 613), new(226, 590), new(212, 567)
    ];
    private static readonly Vector2[] OnkEast =
    [
        new(286, 453), new(272, 451), new(265, 468), new(279, 476), new(271, 496), new(247, 494),
        new(240, 503), new(229, 504), new(221, 524), new(236, 521), new(249, 526), new(261, 522),
        new(267, 539), new(276, 544), new(286, 558), new(281, 576), new(287, 584), new(273, 605),
        new(263, 617), new(255, 632), new(258, 649), new(252, 662), new(259, 669), new(250, 673),
        new(262, 694), new(258, 710), new(272, 750), new(270, 765), new(278, 777), new(276, 791),
        new(269, 795), new(278, 818), new(273, 828), new(288, 843), new(286, 854), new(302, 863),
        new(311, 885), new(328, 894), new(336, 917), new(334, 928), new(341, 937), new(326, 974),
        new(318, 979)
    ];
    private static readonly Vector2[] OnkWest =
    [
        new(318, 979), new(300, 974), new(284, 975), new(251, 933), new(229, 891), new(202, 881),
        new(159, 836), new(142, 765), new(170, 718), new(176, 695), new(177, 679), new(184, 660),
        new(181, 645), new(198, 618), new(193, 615), new(209, 595), new(212, 567), new(205, 550),
        new(190, 540), new(165, 531), new(157, 506), new(160, 491), new(151, 464), new(154, 443),
        new(144, 433), new(161, 409), new(175, 386)
    ];
    private static readonly Vector2[] RepublicWest =
    [
        new(392, 586), new(382, 598), new(379, 611), new(394, 633), new(387, 663), new(403, 674),
        new(390, 691), new(395, 705), new(434, 722), new(434, 740), new(452, 743), new(475, 739),
        new(491, 731), new(510, 712), new(534, 693)
    ];
    private static readonly Vector2[] RepublicEast =
    [
        new(534, 693), new(524, 684), new(502, 693), new(497, 669), new(518, 660), new(535, 651),
        new(542, 641), new(542, 629)
    ];
    private static readonly Vector2[] SolarEast =
    [
        new(534, 693), new(542, 707), new(539, 714), new(547, 724), new(548, 734), new(562, 745),
        new(574, 748), new(577, 758), new(560, 781), new(561, 790), new(552, 795), new(559, 806),
        new(582, 808), new(600, 824)
    ];
    private static readonly Vector2[] SolarSouth =
    [
        new(600, 824), new(585, 848), new(582, 859), new(597, 864), new(611, 873), new(622, 865),
        new(631, 876), new(642, 873), new(648, 882), new(664, 870), new(682, 867), new(692, 874),
        new(704, 886), new(697, 918), new(688, 925), new(689, 965), new(666, 974), new(649, 994),
        new(625, 999), new(598, 982), new(592, 989), new(558, 984), new(540, 959), new(511, 951),
        new(485, 951), new(452, 942), new(431, 938), new(407, 975), new(383, 979), new(382, 991),
        new(357, 999), new(331, 990), new(318, 979)
    ];
    private static readonly Vector2[] WesternNeutral =
    [
        new(365, 824), new(352, 834), new(344, 861), new(351, 883), new(346, 888), new(357, 894),
        new(350, 906), new(357, 920), new(355, 937), new(361, 949), new(373, 955), new(382, 979),
        new(407, 975), new(431, 938), new(421, 927), new(405, 923), new(401, 902), new(393, 891),
        new(392, 874), new(381, 869), new(384, 856), new(371, 849), new(373, 836)
    ];
    private static readonly Vector2[] Core =
    [
        new(435, 626), new(448, 620), new(456, 611), new(468, 617), new(487, 617), new(501, 628),
        new(504, 647), new(497, 669), new(502, 693), new(481, 699), new(466, 696), new(456, 703),
        new(431, 692), new(421, 669), new(431, 645)
    ];
    private static readonly Vector2[] Frontier =
    [
        new(178, 230), new(182, 218), new(210, 191), new(205, 165), new(222, 138), new(242, 121)
    ];
    private static readonly Vector2[] WestFront =
    [
        new(158, 256), new(143, 287), new(146, 316), new(161, 330), new(181, 324), new(203, 331)
    ];
    private static readonly Vector2[] EastFront =
    [
        new(401, 144), new(414, 179), new(397, 207), new(393, 245)
    ];

    private static readonly Territory[] Regions =
    [
        new("#629BCD", [
            new(459, 274), new(486, 253), new(519, 248), new(515, 264), new(577, 250), new(619, 251),
            new(661, 238), new(681, 246), new(734, 223), new(781, 230), new(779, 271), new(720, 268),
            new(675, 288), new(618, 286), new(604, 294), new(594, 317), new(583, 328), new(568, 326),
            new(552, 330), new(532, 325), new(515, 327), new(503, 332), new(492, 316), new(471, 300)
        ]),
        new("#E7B465", [
            ..ImperialWest,
            ..ImperialSouth,
            ..ImperialEast,
            ..North.Reverse()
        ]),
        new("#FFC478", [
            ..Mandate
        ]),
        new("#E7B465", [
            new(349, 319), new(356, 298), new(369, 285), new(371, 266), new(382, 264), new(405, 270),
            new(429, 269), new(459, 274), new(471, 300), new(492, 316), new(503, 332), new(504, 345),
            new(484, 349), new(463, 345), new(451, 351), new(443, 344), new(429, 346), new(415, 356),
            new(403, 355), new(390, 364), new(367, 365), new(357, 373), new(359, 337)
        ]),
        new("#9993C8", [
            new(618, 286), new(647, 283), new(675, 288), new(720, 268), new(733, 272), new(756, 290),
            new(752, 322), new(735, 343), new(733, 352), new(712, 364), new(688, 372), new(671, 376),
            new(675, 370), new(667, 359), new(667, 343), new(659, 329), new(660, 315), new(654, 307),
            new(640, 304), new(631, 291)
        ]),
        new("#AEB3BB", [
            ..OnkEast.Skip(8),
            ..TerrianEdge,
            ..WaldenSouth.Reverse()
        ]),
        new("#F39976", [
            ..OnkTop,
            ..OnkEast.Take(9),
            ..ArgonWest.Reverse()
        ]),
        new("#FFCB73", [
            ..ArgonWest,
            ..WaldenSouth,
            ..OnkWest.Skip(17)
        ]),
        new("#998CD2", [
            ..TerrianEdge.Reverse(),
            ..OnkWest.Take(17)
        ]),
        new("#998CD2", [
            ..OnkTop,
            new(305, 438), new(324, 410), new(308, 393), new(286, 358), new(257, 354), new(227, 342), new(203, 331)
        ]),
        new("#478DF5", [
            ..ImperialWest.Skip(2),
            ..RepublicWest,
            ..SolarEast,
            ..SolarSouth,
            ..OnkEast.Reverse()
        ]),
        new("#69DDC2", [
            ..ImperialSouth,
            ..RepublicEast.Reverse(),
            ..RepublicWest.Reverse()
        ]),
        new("#8CC2F0", [
            ..Core
        ]),
        new("#8979AF", [
            ..WesternNeutral
        ]),
        new("#788399", [
            ..ImperialEast.Skip(12),
            new(689, 369), new(712, 364), new(733, 352), new(752, 322), new(766, 448), new(744, 469),
            new(734, 513), new(721, 526), new(713, 540), new(694, 515), new(685, 531), new(665, 534),
            new(644, 529), new(633, 534), new(606, 523), new(589, 548), new(585, 566), new(557, 560),
            new(570, 537)
        ]),
        new("#8CC2F0", [
            ..RepublicEast.Reverse(),
            ..SolarEast,
            new(612, 827), new(621, 834), new(647, 815), new(661, 782), new(654, 773), new(666, 749),
            new(666, 730), new(678, 710), new(672, 688), new(678, 676), new(665, 669), new(693, 636),
            new(707, 603), new(703, 573), new(713, 560), new(713, 540), new(694, 515), new(685, 531),
            new(665, 534), new(644, 529), new(633, 534), new(606, 523), new(589, 548), new(585, 566),
            new(557, 560), new(570, 537), new(562, 541), new(553, 549), new(546, 554), new(544, 573),
            new(558, 578), new(560, 585), new(567, 587), new(576, 599), new(568, 616), new(561, 616),
            new(556, 625), new(549, 624)
        ]),
        new("#A486C8", [
            new(693, 636), new(707, 603), new(703, 573), new(713, 560), new(713, 540), new(721, 526),
            new(734, 513), new(746, 549), new(738, 588), new(723, 620), new(707, 645)
        ]),
        new("#A486C8", [
            new(692, 874), new(706, 867), new(726, 885), new(736, 917), new(735, 952), new(724, 987),
            new(687, 1024), new(648, 1021), new(625, 999), new(649, 994), new(666, 974), new(689, 965),
            new(688, 925), new(697, 918), new(704, 886)
        ]),
        new("#A486C8", [
            new(318, 979), new(331, 990), new(357, 999), new(382, 991), new(383, 979), new(407, 975),
            new(431, 938), new(452, 942), new(485, 951), new(511, 951), new(540, 959), new(558, 984),
            new(592, 989), new(598, 982), new(625, 999), new(593, 1026), new(501, 1030), new(446, 1014),
            new(390, 1008), new(373, 1027), new(352, 1032), new(320, 1016)
        ]),
    ];

    private void Uncertain(DrawingHandleScreen h, Vector2[] path)
    {
        for (var i = 1; i < path.Length; i++)
        {
            var a = Pixel(path[i - 1]);
            var b = Pixel(path[i]);
            var count = Math.Max(1, (int)Math.Ceiling(Vector2.Distance(a, b) / (9 * UIScale)));
            for (var j = 0; j < count; j++)
                h.DrawLine(Vector2.Lerp(a, b, (float)j / count), Vector2.Lerp(a, b, (j + .55f) / count), Color.LightGray.WithAlpha(.55f));
        }
    }

    private void DrawRegion(DrawingHandleScreen h, Territory region)
    {
        Span<Vector2> fill = _fillBuffer.AsSpan(0, region.Fill.Length);
        for (var i = 0; i < fill.Length; i++)
            fill[i] = Pixel(region.Fill[i]);
        h.DrawPrimitives(DrawPrimitiveTopology.TriangleList, fill, region.Tint.WithAlpha(Waves ? .045f : .155f));
        var vertices = region.Outline;
        for (var i = 0; i < vertices.Length; i++)
            h.DrawLine(Pixel(vertices[i]), Pixel(vertices[(i + 1) % vertices.Length]), region.Tint.WithAlpha(Waves ? .24f : .6f));
    }

    private void Border(DrawingHandleScreen h, Vector2 a, Vector2 b, Color c)
    {
        var n = (int)(Vector2.Distance(a,b)/11);
        for (var j=0;j<n;j++)
        {
            var p=Vector2.Lerp(a,b,(float)j/n);
            h.DrawLine(Pixel(p-new Vector2(6,-11)),Pixel(p+new Vector2(6,-11)),c.WithAlpha(.72f));
        }
    }

    protected override void Draw(DrawingHandleScreen h)
    {
        h.DrawRect(PixelSizeBox, Color.FromHex("#060D17"));
        _occupied.Clear();
        for (var i=0;i<850;i++)
        {
            var p=Pixel(new Vector2((i*811%1669)-330,(i*i*73+i*157)%1201-100));
            h.DrawRect(new UIBox2(p,p+new Vector2(i%13==0 ? 2 : 1)),Cyan.WithAlpha(i%5*.065f+.065f));
        }
        for (var i=-500;i<=1500;i+=100)
        {
            h.DrawLine(Pixel(new(i,-500)),Pixel(new(i,1500)),Cyan.WithAlpha(.05f));
            h.DrawLine(Pixel(new(-500,i)),Pixel(new(1500,i)),Cyan.WithAlpha(.05f));
        }
        foreach (var region in Regions)
            DrawRegion(h, region);
        var violet=Color.FromHex("#B7A1FF");
        Uncertain(h, Frontier);
        Uncertain(h, WestFront);
        Uncertain(h, EastFront);
        Border(h,new(363,843),new(371,917),violet);
        Border(h,new(371,917),new(401,954),violet);
        Border(h,new(603,851),new(709,851),violet);
        Border(h,new(653,808),new(696,642),violet);
        Border(h,new(90,421),new(125,397),Color.Orange);
        Border(h,new(106,463),new(106,516),Color.Orange);
        Border(h,new(134,766),new(125,903),Color.Orange);
        Border(h,new(125,903),new(232,917),Color.Orange);
        Border(h,new(232,917),new(283,986),Color.Orange);
        Border(h,new(239,992),new(356,1022),Color.Orange);
        Border(h,new(319,561),new(372,593),Cyan);
        Border(h,new(347,589),new(386,716),Cyan);
        Border(h,new(386,716),new(439,747),Cyan);
        Border(h,new(439,747),new(545,724),Cyan);
        if (Waves)
        {
            for (var j=1;j<=4;j++)
                h.DrawCircle(Pixel(Worlds[0].Position),new[]{0,63,111,205,340}[j]*Scale,WaveColors[j].WithAlpha(.5f),false);
        }
        foreach (var system in Systems)
        {
            var point = Pixel(system.Position);
            _occupied.Add(new UIBox2(point - new Vector2(4)*UIScale, point + new Vector2(4)*UIScale));
        }
        var gate=Pixel(Walden);
        var d=11*UIScale;
        h.DrawCircle(gate,d*1.6f,Amber.WithAlpha(.14f));
        for(var i=0;i<4;i++)
        {
            var angle=i*MathF.PI/2;
            h.DrawLine(gate+new Vector2(MathF.Cos(angle),MathF.Sin(angle))*d,
                gate+new Vector2(-MathF.Sin(angle),MathF.Cos(angle))*d,Amber);
        }
        Label(h,gate+new Vector2(0,22)*UIScale,Loc.GetString("dh-chart-sector"),Amber,true,true);
        void Title(int x,int y,string key,Color c) => Label(h,Pixel(new(x,y)),Loc.GetString("dh-chart-"+key),c,true);
        if (!Waves)
        {
            var compact = Scale < .55f * UIScale;
            Title(466, 452, compact ? "imp-short" : "empire", Amber);
            Title(269, 210, "eternal", Color.LightGray);
            Title(269, 210 + (int)(17 * UIScale / Scale), "estimated", Color.LightGray);
            Title(226, 688, "onk", Color.LightGray);
            void Callout(int x, int y, int side, string key, Color color, int dy = 0)
            {
                var anchor = Pixel(new(x, y));
                var text = Loc.GetString("dh-chart-" + key);
                var extent = h.GetDimensions(_main, text, UIScale);
                var end = anchor + new Vector2(side * 42, dy) * UIScale;
                var center = end + new Vector2(side * (extent.X / 2 + 6 * UIScale), 0);
                if (center.X < extent.X / 2 || center.X > PixelWidth - extent.X / 2)
                {
                    Label(h, anchor, text, color, true);
                    return;
                }
                var before = _occupied.Count;
                Label(h, center, text, color, true);
                if (_occupied.Count > before)
                    h.DrawLine(anchor, end, color.WithAlpha(.65f));
            }
            Callout(189, 441, -1, "argon", Color.FromHex("#FFAE82"));
            Callout(225, 370, -1, "mear", violet, -12);
            Callout(186, 698, -1, "terrian", violet);
            Callout(724, 581, 1, "psi", violet);
            Callout(700, 986, 1, "alter", violet);
            Title(481, 985, "tsuiren", violet);
            Title(470, 710, compact ? "rep-short" : "rep", Cyan);
            Title(452, 847, compact ? "fed-short" : "fed", Color.FromHex("#79B4FF"));
            Title(430, 310, "mandate", Amber);
            Title(632, 262, "dead", Color.LightBlue);
            if (!compact)
            {
                Title(703, 326, "teyr", Color.LightBlue);
                Title(650, 465, "xair", Color.LightGray);
                Title(131, 906, "west", Color.Orange);
                Title(128, 583, "rastar", Color.Orange);
                Title(608, 661, "core", Color.LightBlue);
                Title(349, 763, "rift", Color.LightGray);
                Title(536, 418, "pass", Color.LightGray);
                Title(465, 666, "core", Color.LightBlue);
                foreach (var front in Fronts)
                    Label(h, Pixel(front), "F", Amber, true);
            }
        }
        var hover = Hit(_cursor);
        foreach (var w in Systems)
        {
            var p=Pixel(w.Position);
            var col=Waves && w.Wave >= 0 ? WaveColors[w.Wave] : Color.FromHex(w.Tint);
            var big=w.Code is "ARG-001" or "ARG-054" or "SOL" or "IMP-001" or "REP-10" or "ONK-001" or "FED-001";
            var capital = w.Code == "IMP-001";
            if (capital)
                h.DrawCircle(p, 10 * UIScale, Amber, false);
            h.DrawCircle(p,(capital ? 14 : big ? 9 : 6)*UIScale,col.WithAlpha(.23f));
            h.DrawCircle(p,(capital ? 6 : big ? 4 : 2.6f)*UIScale,col);
            h.DrawCircle(p,1.3f*UIScale,Color.White);
            if (big || _zoom>1.45f || w.Index is 37 or 38 && Scale > .8f * UIScale)
                Label(h,p+new Vector2(0,capital ? -19 : 15)*UIScale,Waves ? w.Code : w.Name,Color.White);
        }
        if (hover!=null)
        {
            var p=Pixel(hover.Position);
            h.DrawCircle(p,10*UIScale,Cyan,false);
            Label(h,p-new Vector2(0,22)*UIScale,hover.Code+"  /  "+hover.Name,Cyan,true,true);
        }
        if (PixelWidth > 640*UIScale)
        {
            if (!Waves)
                Label(h,new Vector2(84,146)*UIScale, "F  " + Loc.GetString("dh-chart-front"),Amber);
            for(var i=1;i<=4;i++)
                Label(h,new Vector2(84,26+i*24)*UIScale,Waves ? $"{Loc.GetString("dh-chart-wave")}  {i}" :
                    Loc.GetString("dh-chart-"+new[]{"","dead","west","neutral","border"}[i]),
                    Waves ? WaveColors[i] : new[]{Amber,Color.LightBlue,Color.Orange,violet,Cyan}[i]);
        }
    }

    protected override void KeyBindDown(GUIBoundKeyEventArgs args)
    {
        base.KeyBindDown(args);
        if (args.Function != EngineKeyFunctions.UIClick)
            return;
        _down=args.RelativePixelPosition;
        _dragged=false;
        args.Handle();
    }

    protected override void KeyBindUp(GUIBoundKeyEventArgs args)
    {
        base.KeyBindUp(args);
        if (args.Function != EngineKeyFunctions.UIClick || _down==null)
            return;
        _down=null;
        args.Handle();
        var p=(Vector2)args.RelativePixelPosition;
        if (_dragged)
            return;
        SelectAt(p);
    }

    internal void SelectAt(Vector2 p)
    {
        var gap=p-Pixel(Walden);
        if (Hit(p) is {} system && Vector2.Distance(Pixel(system.Position), p) < Math.Min(10 * UIScale, gap.Length()))
            Open?.Invoke(system);
        else if (gap.Length()<18*UIScale || Math.Abs(gap.X)<40*UIScale && Math.Abs(gap.Y-22*UIScale)<10*UIScale)
            EnterSector?.Invoke();
        else if (Hit(p) is {} w)
            Open?.Invoke(w);
    }

    protected override void MouseExited()
    {
        base.MouseExited();
        _cursor = new(-100, -100);
    }

    protected override void MouseMove(GUIMouseMoveEventArgs args)
    {
        base.MouseMove(args);
        _cursor=args.RelativePixelPosition;
        if (_down is not {} start)
            return;
        _dragged |= Vector2.Distance(start,_cursor)>4*UIScale;
        if (_dragged)
            _center=Vector2.Clamp(_center-args.Relative*UIScale/Scale,Vector2.Zero,new Vector2(1000, 1100));
    }

    protected override void MouseWheel(GUIMouseWheelEventArgs args)
    {
        base.MouseWheel(args);
        args.Handle();
        ZoomAt(args.RelativePixelPosition, args.Delta.Y);
    }

    internal void ZoomAt(Vector2 cursor, float delta)
    {
        var offset=cursor-PixelSize/2f;
        var at=_center+offset/Scale;
        _zoom=Math.Clamp(_zoom*MathF.Pow(1.2f,delta),1,8);
        _center=_zoom==1 ? Origin : Vector2.Clamp(at-offset/Scale,Vector2.Zero,new Vector2(1000, 1100));
        if (delta>0 && _zoom>=3.5f && Vector2.Distance(at,Walden)<42)
            EnterSector?.Invoke();
    }
}
