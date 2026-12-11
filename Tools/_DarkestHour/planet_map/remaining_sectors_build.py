#!/usr/bin/env python3
"""
DarkestHour: remaining Siege planet sectors (playable stubs / solid generators).

Sectors: CoastDam, OilRig (ЗП-2), Forest, FieldVillage, DesertRls, FoothillsPko, Mountains (ЗП-1).
Patterns mirror MilitaryBase / Spaceport (terminus_build / terminus3 write helpers).

Run from repo root:
  python3 Tools/_DarkestHour/planet_map/remaining_sectors_build.py
  python3 Tools/_DarkestHour/planet_map/remaining_sectors_build.py --only Mountains
  python3 Tools/_DarkestHour/planet_map/remaining_sectors_build.py --preview /tmp/sectors
"""
from __future__ import annotations

import argparse
import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import terminus_build as tb  # noqa: E402
import terminus3_build as t3  # noqa: E402
import sector_common as sc  # noqa: E402

OUT = sc.SECTORS_OUT
SIZE = 256  # chunk-aligned 256×256 (ops-zone rebuild)
CONCRETE = sc.CONCRETE
ASPHALT = sc.ASPHALT

# Road/tunnel policy (user lock): nearly roadless.
# Allowed links ONLY: MB↔Spaceport, MB↔DesertRls, MB↔FoothillsPko.
# OilRig: NO road/tunnel (shuttle LZ only). Coast/Village/Forest/Mountains: no edge tunnels.
GRAPH = {
    'CoastDam': [],
    'OilRig': [],
    'Forest': [],
    'FieldVillage': [],
    # Desert NE cell — west mouth toward MilitaryBase (NE approach into base network)
    'DesertRls': [('W', 'MilitaryBase', 48)],
    # Foothills — south mouth to MilitaryBase only (almost no roads)
    'FoothillsPko': [('S', 'MilitaryBase', 8)],
    'Mountains': [],
}

EXTRA_KNOWN = {
    'DHSectorTunnelStub', 'DHSectorTunnelConnector',
    'DHWarpPointCoastDam', 'DHWarpPointOilRig', 'DHWarpPointForest',
    'DHWarpPointFieldVillage', 'DHWarpPointDesertRls', 'DHWarpPointFoothillsPko',
    'DHWarpPointMountains',
    'DHSectorCoastDam', 'DHSectorOilRig', 'DHSectorForest', 'DHSectorFieldVillage',
    'DHSectorDesertRls', 'DHSectorFoothillsPko', 'DHSectorMountains',
    'DHControlPointForest', 'DHControlPointMountains', 'DHControlPointOilRig',
    # RuCM / RMC14 props (ported into abandoned / industrial sectors)
    'RMCPropPowerTransformer', 'RMCPropFireHydrantRed', 'RMCPropFireHydrantGrey',
    'RMCPropTurbine', 'RMCPropVehicleCargoCrane', 'RMCPropDropshipdamage',
    'RMCFiltrationMachineSoloTankWaste', 'RMCFiltrationMachineSoloTankEmpty',
    'RMCFiltrationMachineBroken', 'RMCFiltrationMachineABroken', 'RMCFiltrationMachineBBroken',
    'RMCFiltrationSedimentationTankBroken', 'RMCFiltrationDistributionDamaged',
    'RMCBarrelYellow', 'RMCBarrelFire', 'RMCBarrelBlack', 'RMCBarrelRed', 'RMCBarrelBrown',
    'RMCBarrelPileYard', 'RMCContainerBlueLeft', 'RMCContainerBlueMiddle', 'RMCContainerRedLeft',
}


class BaseSector(sc.SectorMap):
    folder: str = ''
    surface_name: str = 'surface.yml'
    levels_meta: dict = {}  # z -> (filename, title)
    fill_tile = tb.SAND
    ambient = '#D8B059FF'

    def out_dir(self):
        return os.path.join(OUT, self.folder)

    def markers_common(self, warp_proto, sector_marker, cx=0, cy=0):
        self.ent(sector_marker, cx, cy, free=True)
        self.ent(warp_proto, cx, cy + 6, free=True)

    def scrub_desert(self, n=420):
        flora = [p for p in ('RMCGrassDesert', 'RMCCacti1', 'RMCCactus', 'RMCTreeJoshua',
                             'RMCBoulderLarge', 'FloraRockSolid1') if p in self.known]
        for _ in range(n):
            x = self.rng.randint(tb.X0 + 4, tb.X1 - 4)
            y = self.rng.randint(tb.Y0 + 4, tb.Y1 - 4)
            if (x, y) in self.res or (x, y) in self.occ or (x, y) in self.water:
                continue
            if flora and self.rng.random() < 0.45:
                self.ent(self.rng.choice(flora), x, y)
            else:
                self.decal(self.rng.choice(['Rock01', 'Rock02', 'Rock04', 'DirtMedium']), x, y)

    def scrub_forest(self, n=980):
        trees = [p for p in ('FloraTreeConifer', 'FloraTree', 'FloraTreeStumpConifer',
                             'RMCBoulderLarge') if p in self.known]
        for _ in range(n):
            x = self.rng.randint(tb.X0 + 3, tb.X1 - 3)
            y = self.rng.randint(tb.Y0 + 3, tb.Y1 - 3)
            if (x, y) in self.res or (x, y) in self.occ:
                continue
            if trees and self.rng.random() < 0.7:
                self.ent(self.rng.choice(trees), x, y)
            elif self.rng.random() < 0.4:
                self.decal('DirtLight', x, y)

    def house_roofs(self, houses, z1=1, z2=None):
        """Walkable roof decks above village/outpost buildings (roofs always present)."""
        for hx0, hy0, hx1, hy1 in houses:
            self.lv_rect(z1, hx0, hy0, hx1, hy1, 'FloorWood')
            for x in range(hx0, hx1 + 1):
                for y in (hy0, hy1):
                    self.lv_ent(z1, 'Railing', x, y)
            for y in range(hy0 + 1, hy1):
                for x in (hx0, hx1):
                    self.lv_ent(z1, 'Railing', x, y)
            # surface ladder up to roof
            lx, ly = (hx0 + hx1) // 2, hy0 + 1
            self.ladder(lx, ly, 0, z1)
        if z2 is None:
            return
        # One taller structure gets a second roof deck
        hx0, hy0, hx1, hy1 = houses[0]
        self.lv_rect(z2, hx0 + 1, hy0 + 1, hx1 - 1, hy1 - 1, 'FloorWood')
        for x in range(hx0 + 1, hx1):
            for y in (hy0 + 1, hy1 - 1):
                self.lv_ent(z2, 'Railing', x, y)
        self.ladder((hx0 + hx1) // 2, hy0 + 2, z1, z2)


# --------------------------------------------------------------------------- CoastDam
class CoastDam(BaseSector):
    sector_id = 'CoastDam'
    folder = 'CoastDam'
    surface_name = 'coast_dam.yml'
    seed = 202612201

    def ground(self):
        # MUST read clearly: deep → wide мелководье → кромка → land (also south bay).
        # Bands are deliberately wide so overview / in-game shore is obvious.
        shore = -14

        def classify(x, y):
            # wavy shoreline
            edge = shore + int(4 * math.sin(y * 0.07) + 3 * tb.noise(x, y, 9, 2))
            dist = x - edge
            if dist < -36:
                return 'deep'
            if dist < -2:
                return 'shallow'  # ~34-tile мелководье shelf
            if dist < 8:
                return 'kromka'  # dry sand/pebble bank edge
            n = tb.noise(x, y, 16, 9)
            if n > 0.7:
                return 'FloorDirt'
            if n < 0.2:
                return tb.DIRT
            return tb.GRASS if dist > 16 else 'FloorDirt'

        for x in range(tb.X0 + 1, tb.X1):
            for y in range(tb.Y0 + 1, tb.Y1):
                # south bay: deep west → shallow shelf → sand кромка → land east
                if y < -48 and x < 20:
                    if x < -20:
                        self.water[(x, y)] = True
                        self.tiles[(x, y)] = tb.DIRT
                    elif x < 2:
                        self.water[(x, y)] = False
                        self.tiles[(x, y)] = 'FloorAsteroidSand' if (x + y) % 2 else 'FloorDirt'
                    elif x < 10:
                        self.tiles[(x, y)] = 'FloorAsteroidSand'
                        if self.rng.random() < 0.3:
                            self.decal(self.rng.choice(['Rock01', 'DirtMedium']), x, y)
                    else:
                        self.tiles[(x, y)] = tb.GRASS if tb.noise(x, y, 11, 3) > 0.4 else 'FloorDirt'
                    continue
                kind = classify(x, y)
                if kind == 'deep':
                    self.water[(x, y)] = True
                    self.tiles[(x, y)] = tb.DIRT
                elif kind == 'shallow':
                    self.water[(x, y)] = False  # мелководье
                    self.tiles[(x, y)] = 'FloorAsteroidSand' if (x + y) % 2 else 'FloorDirt'
                elif kind == 'kromka':
                    self.tiles[(x, y)] = 'FloorAsteroidSand'
                    if self.rng.random() < 0.45:
                        self.decal(self.rng.choice(['DirtLight', 'DirtMedium', 'Rock01', 'Rock02']), x, y)
                else:
                    self.tiles[(x, y)] = kind
        # Extra кромка props / pebbles along the bank (visible edge belt)
        for y in range(tb.Y0 + 2, tb.Y1 - 2):
            edge = shore + int(4 * math.sin(y * 0.07))
            for dx in range(0, 9):
                x = edge + dx
                if (x, y) in self.water or (x, y) not in self.tiles:
                    continue
                if self.tiles.get((x, y)) in ('FloorAsteroidSand', 'FloorDirt', tb.DIRT):
                    if self.rng.random() < 0.5:
                        self.decal(self.rng.choice(['Rock01', 'Rock02', 'DirtMedium', 'DirtLight']), x, y)
        for y in range(tb.Y0, tb.Y1 + 1):
            self.temperate_edge[y] = shore + 10

    def dam(self):
        x0, y0, x1, y1 = -36, -6, 24, 8
        self.dry(x0, y0, x1, y1)
        self.rect(x0, y0, x1, y1, CONCRETE)
        self.rect(x0, y0 + 5, x1, y1, ASPHALT)
        for x in range(x0, x1 + 1):
            self.ent('Railing', x, y1, tb.R180)
            if x % 11 not in (4, 5, 6):
                self.ent('Railing', x, y0)
            if x % 4 < 2:
                self.decal('WarnLineGreyscaleN', x, y0 + 6, '#C8C8C8A0')
        for x in range(x0 + 6, x1 - 4, 10):
            self.ent('RMCPropTurbine', x, y0 + 2, foot=[(x, y0 + 1), (x, y0 + 2), (x, y0 + 3)])
        bx = x0 + 2
        self.building(bx, y0 + 1, bx + 8, y0 + 5, 'WallReinforced', 'FloorSteel',
                      doors=[(bx + 4, y0 + 5, 'AirlockEngineeringGlass')],
                      windows=[(bx + 2, y0 + 1), (bx + 6, y0 + 1)], window='ReinforcedWindow')
        self.grid('ComputerPowerMonitoring', bx + 2, y0 + 4)
        self.ent('ChairOfficeDark', bx + 2, y0 + 3)
        self.ent('DHControlPointDam', (x0 + x1) // 2, y0 + 3)
        self.reserve(x0 - 2, y0 - 2, x1 + 2, y1 + 2)

    def coast_outpost(self):
        self.building(-8, 16, 10, 28, 'WallSolid', 'FloorSteel',
                      doors=[(1, 16, 'AirlockGlass')],
                      windows=[(-4, 28), (0, 28), (4, 28)])
        self.ent('DHSpawnPointRepublicInfantry', -4, 20, free=True)
        self.ent('DHSpawnPointRepublicInfantry', 0, 20, free=True)
        self.lz(18, 18, 'LZ Coast Dam', clear=8)

    def build(self):
        self.ground()
        # No edge tunnels / highways — dam crest is the only hard surface.
        self.dam()
        self.coast_outpost()
        self.markers_common('DHWarpPointCoastDam', 'DHSectorCoastDam', 0, 12)
        self.scrub_forest(n=320)
        self.place_water()
        self.edge()


# --------------------------------------------------------------------------- OilRig
class OilRig(BaseSector):
    sector_id = 'OilRig'
    folder = 'OilRig'
    surface_name = 'oil_rig.yml'
    # 4 Z: −1 under-platform plant, 0 deck, +1 bridge, +2 helideck
    levels_meta = {
        -1: ('oil_rig_m1.yml', 'Oil Rig −1'),
        1: ('oil_rig_p1.yml', 'Oil Rig +1'),
        2: ('oil_rig_p2.yml', 'Oil Rig +2'),
    }
    seed = 202612202
    ambient = '#C8A060FF'

    def ground(self):
        # Proper water → мелководье → sand кромка → platform/land (NOT a deep-water cliff).
        # Radial bands from platform core (-22, -12); NE islet is dry hinterland.
        for x in range(tb.X0 + 1, tb.X1):
            for y in range(tb.Y0 + 1, tb.Y1):
                # dry NE hinterland with shoreline кромка toward water
                if x > 16 and y > 14:
                    n = tb.noise(x, y, 14, 21)
                    # soft shore belt where hinterland meets water shelf
                    if x < 28 or y < 26:
                        self.tiles[(x, y)] = 'FloorAsteroidSand'
                        if self.rng.random() < 0.35:
                            self.decal(self.rng.choice(['Rock01', 'Rock02', 'DirtMedium']), x, y)
                    else:
                        self.tiles[(x, y)] = 'FloorDesert' if n > 0.55 else tb.SAND
                    continue
                dx, dy = x + 22, y + 12
                r2 = dx * dx + dy * dy
                if r2 < 420:
                    # under / inside platform footprint — dry (steel laid later)
                    self.tiles[(x, y)] = tb.SAND
                elif r2 < 620:
                    # dry sand кромка immediately around platform legs (shore/platform transition)
                    self.tiles[(x, y)] = 'FloorAsteroidSand'
                    if self.rng.random() < 0.4:
                        self.decal(self.rng.choice(['Rock01', 'DirtLight', 'DirtMedium']), x, y)
                elif r2 < 1200:
                    # wide мелководье ring around platform
                    self.water[(x, y)] = False
                    self.tiles[(x, y)] = tb.SAND if (x + y) % 2 else 'FloorAsteroidSand'
                elif r2 < 2000 or (x > 4 and y > -4):
                    # broader shallow shelf toward NE shore / tanker approaches
                    self.water[(x, y)] = False
                    self.tiles[(x, y)] = 'FloorAsteroidSand'
                    if self.rng.random() < 0.12:
                        self.decal('DirtLight', x, y)
                else:
                    self.water[(x, y)] = True  # deep open water
                    self.tiles[(x, y)] = tb.SAND
        # Extra pebble belt where shallow meets NE dry land
        for x in range(8, 36):
            for y in range(4, 28):
                if (x, y) in self.water:
                    continue
                if self.tiles.get((x, y)) in (tb.SAND, 'FloorAsteroidSand', 'FloorDesert'):
                    if self.rng.random() < 0.25:
                        self.tiles[(x, y)] = 'FloorAsteroidSand'
                        self.decal(self.rng.choice(['Rock01', 'DirtMedium', 'Rock02']), x, y)

    def platform_and_tanker(self):
        # NEW composition: dual platforms SW of center — shuttle LZ only, NO roads/tunnels.
        px0, py0, px1, py1 = -40, -28, -4, 4
        self.dry(px0 - 2, py0 - 2, px1 + 2, py1 + 2)
        self.rect(px0, py0, px1, py1, 'FloorSteel')
        for x in range(px0, px1 + 1):
            for y in (py0, py1):
                self.ent('WallReinforced', x, y, free=True)
        for y in range(py0 + 1, py1):
            for x in (px0, px1):
                self.ent('WallReinforced', x, y, free=True)
        for x in range(px0 + 4, px1 - 4, 5):
            self.ent('RMCFiltrationMachineSoloTankWaste', x, py0 + 4)
            self.decal('RMCDecalOilBase', x, py0 + 3, '#FFFFFFC0')
        self.scatter(['RMCBarrelRed', 'RMCBarrelYellow', 'RMCBarrelBlack', 'RMCBarrelBrown'],
                     px0 + 2, py0 + 6, px1 - 2, py1 - 2, 18)
        self.building(px0 + 2, py1 - 8, px0 + 14, py1 - 2, 'WallReinforced', 'FloorDark',
                      doors=[(px0 + 8, py1 - 8, 'AirlockGlass')],
                      windows=[(px0 + 4, py1 - 2), (px0 + 10, py1 - 2)])
        self.grid('ComputerPowerMonitoring', px0 + 4, py1 - 3)
        self.ent('DHControlPointTerminal', (px0 + px1) // 2, py0 - 3, free=True)
        # ЗП-2 shuttle pad on platform (ONLY access — no road/tunnel)
        self.lz((px0 + px1) // 2, (py0 + py1) // 2, 'ЗП-2 Oil Rig (shuttle only)', clear=7)
        # Tanker pontoon south of platform (new placement)
        tx0, ty0, tx1, ty1 = -36, -52, 0, -32
        self.dry(tx0 - 1, ty0 - 1, tx1 + 1, ty1 + 1)
        for x in range(tx0, tx1 + 1):
            for y in range(ty0, ty1 + 1):
                self.tile(x, y, 'FloorSteel')
                if x in (tx0, tx1) or y in (ty0, ty1):
                    self.ent('WallReinforced', x, y, free=True)
        cy = (ty0 + ty1) // 2
        for x in range(tx0 + 4, tx1 - 4, 5):
            self.ent('RMCFiltrationMachineSoloTankEmpty', x, cy + 2)
            self.ent('RMCFiltrationMachineSoloTankEmpty', x, cy - 2)
        # bridge +1 on tanker
        sx = tx0 + 2
        self.building(sx, ty0 + 2, sx + 10, ty1 - 2, 'WallReinforced', 'FloorDark',
                      doors=[(sx + 10, cy, 'AirlockGlass')],
                      windows=[(sx + 3, ty1 - 2), (sx + 7, ty1 - 2)])
        self.ladder(sx + 3, cy, 0, 1)
        self.lv_building(1, sx, ty0 + 2, sx + 10, ty1 - 2, 'WallReinforced', 'FloorDark',
                         windows=[(sx + 3, ty1 - 2), (sx + 7, ty1 - 2)])
        for i, proto in enumerate(('ComputerRadar', 'ComputerBroken', 'ComputerRadar')):
            self.lv_ent(1, proto, sx + 2 + i * 2, ty1 - 3)
        # −1 under-platform plant
        self.ladder(px0 + 8, py0 + 6, -1, 0)
        self.lv_building(-1, px0 + 2, py0 + 2, px1 - 2, py1 - 2, 'WallReinforced', 'Plating',
                         lights='Poweredlight')
        for x in range(px0 + 6, px1 - 4, 5):
            self.lv_ent(-1, 'RMCFiltrationMachineSoloTankWaste', x, py0 + 6)
            self.lv_ent(-1, 'RMCBarrelBlack', x, py1 - 4)
        self.lv_ent(-1, 'ComputerBroken', px0 + 8, py1 - 5)
        self.lv_ent(-1, 'RMCFiltrationMachineBroken', px0 + 14, py0 + 8)
        # +2 helideck
        hx0, hy0 = px0 + 8, py0 + 4
        hx1, hy1 = px1 - 6, py1 - 4
        lx, ly = (hx0 + hx1) // 2, hy0 + 2
        self.lv_rect(1, lx - 1, ly - 1, lx + 1, ly + 1, 'FloorSteel')
        self.ladder(lx, ly, 0, 2)
        self.lv_rect(2, hx0, hy0, hx1, hy1, 'FloorSteelMono')
        for x in range(hx0, hx1 + 1):
            for y in (hy0, hy1):
                self.lv_ent(2, 'Railing', x, y)
        for y in range(hy0 + 1, hy1):
            for x in (hx0, hx1):
                self.lv_ent(2, 'Railing', x, y)
        crane = 'RMCPropVehicleCargoCrane'
        self.lv_ent(2, crane if crane in self.known else 'MachineFrame',
                    (hx0 + hx1) // 2, (hy0 + hy1) // 2)
        # Isolated NE islet with barracks (footbridge only — not a road network)
        self.dry(24, 28, 48, 48)
        self.rect(26, 30, 46, 46, CONCRETE)
        for x in range(px1, 26):
            self.dry(x, 0, x, 2)
            self.tile(x, 0, 'FloorWood')
            self.tile(x, 1, 'FloorWood')
        self.building(30, 34, 42, 44, 'WallSolid', 'FloorSteel',
                      doors=[(36, 34, 'AirlockCargoGlass')])
        self.ent('DHSpawnPointRepublicInfantry', 34, 38, free=True)
        self.ent('DHSpawnPointRepublicInfantry', 38, 38, free=True)

    def build(self):
        self.ground()
        # NO roads, NO tunnels — shuttle LZ only.
        self.platform_and_tanker()
        self.markers_common('DHWarpPointOilRig', 'DHSectorOilRig', -20, -10)
        self.scrub_desert(n=60)
        self.place_water()
        self.edge()


# --------------------------------------------------------------------------- Forest
class Forest(BaseSector):
    sector_id = 'Forest'
    folder = 'Forest'
    surface_name = 'forest.yml'
    # Surface = 1 Z; abandoned mine = 2 levels down (−1 / −2).
    levels_meta = {
        -1: ('forest_m1.yml', 'Forest Mine −1'),
        -2: ('forest_m2.yml', 'Forest Mine −2'),
    }
    seed = 202612203
    fill_tile = tb.GRASS
    ambient = '#A8C070FF'

    def ground(self):
        for y in range(tb.Y0, tb.Y1 + 1):
            self.temperate_edge[y] = tb.X1
        for x in range(tb.X0 + 1, tb.X1):
            for y in range(tb.Y0 + 1, tb.Y1):
                n = tb.noise(x, y, 14, 33)
                if n > 0.75:
                    self.tiles[(x, y)] = tb.DIRT
                elif n < 0.15:
                    self.tiles[(x, y)] = 'FloorDirt'
                else:
                    self.tiles[(x, y)] = tb.GRASS

    def outpost(self):
        # Heavily abandoned ranger post — RuCM industrial wreckage, no asphalt roads.
        self.building(-14, -10, 10, 12, 'WallSolid', 'FloorWood',
                      doors=[(-2, -10, 'AirlockGlass'), (2, -10, 'AirlockGlass')],
                      windows=[(-8, 12), (-2, 12), (4, 12)], roof=True)
        for x in range(-10, 8, 3):
            self.ent('Chair', x, 6)
        self.ent('DHControlPointForest', -2, -14, free=True)
        self.ent('DHFlagRepublicPlanted', -1, -14, free=True)
        self.lz(20, -20, 'LZ Forest Clearing', clear=8)
        self.ent('DHSpawnPointRepublicInfantry', -8, 0, free=True)
        self.ent('DHSpawnPointRepublicInfantry', -4, 0, free=True)
        self.ent('DHSpawnPointRepublicInfantry', 0, 0, free=True)
        # Abandoned logging yard — RuCM barrels / filtration wreckage / transformer
        self.rect(16, 8, 40, 28, tb.DIRT)
        self.scatter(['RMCBarrelBlack', 'RMCBarrelYellow', 'RMCBarrelBrown', 'CrateGenericSteel',
                      'Girder', 'RMCBarrelFire'], 18, 10, 38, 26, 28)
        for proto, dx, dy in (
            ('ComputerBroken', 20, 12), ('RMCPropPowerTransformer', 28, 14),
            ('RMCFiltrationMachineBroken', 24, 20), ('RMCFiltrationMachineABroken', 32, 18),
            ('RMCFiltrationSedimentationTankBroken', 36, 22), ('RMCBarrelPileYard', 22, 24),
            ('RMCContainerBlueLeft', 18, 16), ('RMCContainerRedLeft', 34, 12),
            ('FloraTreeStumpConifer', 38, 10), ('RMCPropDropshipdamage', 30, 8),
        ):
            self.ent(proto, dx, dy, free=True)
        # Second abandoned cabin NW + ruined pump shed
        self.building(-48, 20, -34, 32, 'WallSolid', 'FloorWood',
                      doors=[(-41, 20, 'AirlockGlass')],
                      windows=[(-46, 32), (-38, 32)], roof=False)
        self.scatter(['RMCBarrelBlack', 'Girder', 'CrateGenericSteel', 'RMCBarrelFire'],
                     -46, 22, -36, 30, 12)
        self.ent('ComputerBroken', -44, 28, free=True)
        self.ent('RMCFiltrationDistributionDamaged', -40, 26, free=True)
        self.building(-56, -28, -42, -16, 'WallSolid', 'Plating',
                      doors=[(-49, -28, 'AirlockGlass')], roof=False)
        self.scatter(['RMCBarrelBlack', 'RMCBarrelYellow', 'Girder'], -54, -26, -44, -18, 10)
        self.ent('RMCFiltrationMachineBBroken', -50, -22, free=True)

    def abandoned_mine(self):
        # Surface headframe / shaft collar SE of outpost — MORE abandoned clutter.
        mx, my = 40, 36
        self.rect(mx - 8, my - 8, mx + 10, my + 8, tb.DIRT)
        self.building(mx - 4, my - 4, mx + 4, my + 4, 'WallSolid', 'Plating',
                      doors=[(mx, my - 4, 'AirlockGlass')], roof=True)
        self.ent('SignDanger', mx + 3, my - 5, free=True)
        self.scatter(['RMCBarrelBlack', 'RMCBarrelYellow', 'Girder', 'CrateGenericSteel',
                      'RMCBarrelFire'], mx - 7, my - 7, mx + 9, my + 7, 14)
        for proto, dx, dy in (('RMCPropPowerTransformer', 8, -2), ('ComputerBroken', -3, 3),
                              ('RMCFiltrationMachineSoloTankWaste', 6, 4)):
            self.ent(proto, mx + dx, my + dy, free=True)
        # Collapsed spur shed
        self.building(mx + 12, my - 2, mx + 22, my + 8, 'WallSolid', 'Plating',
                      doors=[(mx + 12, my + 3, 'AirlockGlass')], roof=False)
        self.scatter(['Girder', 'RMCBarrelBlack', 'CrateGenericSteel'], mx + 13, my - 1, mx + 21, my + 7, 8)
        self.ladder(mx, my, -2, 0)
        # −1 gallery — longer abandoned workings
        self.lv_building(-1, mx - 18, my - 10, mx + 18, my + 12, 'WallRock', 'FloorAsteroidSand',
                         doors=[(mx, my - 10, 'AirlockGlass')], lights='AlwaysPoweredWallLight')
        for i, proto in enumerate(('RMCBarrelBlack', 'CrateGenericSteel', 'Girder',
                                   'RMCBarrelBlack', 'CrateGenericSteel', 'Girder',
                                   'RMCBarrelFire', 'CrateGenericSteel', 'RMCBarrelYellow',
                                   'Girder', 'RMCBarrelBlack', 'CrateGenericSteel')):
            self.lv_ent(-1, proto, mx - 14 + (i % 5) * 5, my - 4 + (i // 5) * 5)
        for x in range(mx - 14, mx + 14, 3):
            self.lv_ent(-1, 'Rack', x, my + 10)
        self.lv_ent(-1, 'ComputerBroken', mx - 8, my + 4)
        self.lv_ent(-1, 'RMCPropPowerTransformer', mx + 10, my - 2)
        # Side drift west
        self.lv_building(-1, mx - 36, my - 4, mx - 20, my + 8, 'WallRock', 'FloorAsteroidSand',
                         doors=[(mx - 20, my + 2, 'AirlockGlass')], lights='AlwaysPoweredWallLight')
        self.scatter(['RMCBarrelBlack', 'Girder', 'CrateGenericSteel'], mx - 34, my - 2, mx - 22, my + 6, 8)
        # −2 deeper chamber (ore cache / collapsed spur)
        self.lv_building(-2, mx - 12, my - 8, mx + 12, my + 10, 'WallRockSand', 'FloorAsteroidSand',
                         doors=[(mx, my - 8, 'AirlockGlass')], lights='AlwaysPoweredWallLight')
        self.lv_ent(-2, 'ComputerBroken', mx - 4, my + 4)
        for proto, dx, dy in (('Girder', -6, 0), ('Girder', 6, 2), ('RMCBarrelFire', 2, -2),
                              ('CrateGenericSteel', -2, 4), ('RMCBoulderLarge', 4, 0),
                              ('RMCBarrelBlack', -8, 2), ('Girder', 8, -4), ('RMCBarrelYellow', 0, 6)):
            self.lv_ent(-2, proto, mx + dx, my + dy)
        # Second deep pocket
        self.lv_building(-2, mx + 14, my - 4, mx + 28, my + 8, 'WallRockSand', 'FloorAsteroidSand',
                         doors=[(mx + 14, my + 2, 'AirlockGlass')], lights='AlwaysPoweredWallLight')
        self.scatter(['Girder', 'RMCBarrelBlack', 'CrateGenericSteel'], mx + 16, my - 2, mx + 26, my + 6, 8)

    def build(self):
        self.ground()
        # NO roads, NO tunnels — footpads at outpost / mine only.
        self.rect(-14, -12, 10, -10, tb.DIRT)
        self.rect(36, 32, 44, 34, tb.DIRT)
        self.outpost()
        self.abandoned_mine()
        self.markers_common('DHWarpPointForest', 'DHSectorForest')
        self.scrub_forest(n=1200)
        self.edge()


# --------------------------------------------------------------------------- FieldVillage
class FieldVillage(BaseSector):
    sector_id = 'FieldVillage'
    folder = 'FieldVillage'
    surface_name = 'field_village.yml'
    # 3 Z: surface + house roofs +1, taller roof +2 (roofs always present)
    levels_meta = {
        1: ('field_village_p1.yml', 'Field Village +1'),
        2: ('field_village_p2.yml', 'Field Village +2'),
    }
    seed = 202612204
    fill_tile = tb.GRASS
    ambient = '#B8C878FF'

    def ground(self):
        for y in range(tb.Y0, tb.Y1 + 1):
            self.temperate_edge[y] = tb.X1
        for x in range(tb.X0 + 1, tb.X1):
            for y in range(tb.Y0 + 1, tb.Y1):
                n = tb.noise(x, y, 20, 44)
                if abs(x) < 56 and y < 18:
                    self.tiles[(x, y)] = 'FloorDirt' if n > 0.55 else tb.DIRT  # fields
                else:
                    self.tiles[(x, y)] = tb.GRASS if n < 0.7 else tb.DIRT

    def village(self):
        # NEW scatter layout — country dirt tracks only; roofs on ALL houses.
        houses = [(-48, 16, -34, 28), (-20, 22, -6, 34), (8, 10, 22, 22), (36, 18, 50, 30),
                  (-40, -24, -26, -12), (-8, -30, 6, -16), (20, -22, 34, -10),
                  (44, -8, 56, 4), (-56, -6, -44, 6)]
        # Local dirt tracks between clusters (not edge-to-edge highways)
        self.rect(-42, 18, 40, 20, tb.DIRT)
        self.rect(-10, -28, -6, 24, tb.DIRT)
        self.rect(18, -18, 48, -16, tb.DIRT)
        for hx0, hy0, hx1, hy1 in houses:
            self.building(hx0, hy0, hx1, hy1, 'WallSolid', 'FloorWood',
                          doors=[((hx0 + hx1) // 2, hy0, 'AirlockGlass')],
                          windows=[(hx0 + 2, hy1), (hx1 - 2, hy1)], roof=True)
            bed = 'RMCBedBunk' if 'RMCBedBunk' in self.known else 'Bed'
            self.ent(bed, hx0 + 2, hy0 + 2)
            if self.rng.random() < 0.5:
                self.ent('RMCPropFireHydrantRed', hx1 + 1, hy0 + 2, free=True)
        self.house_roofs(houses, z1=1, z2=2)
        self.ent('DHControlPointVillage', -12, 26, free=True)
        self.ent('DHSpawnPointRepublicInfantry', -44, 20, free=True)
        self.ent('DHSpawnPointRepublicInfantry', 14, 14, free=True)
        self.lz(-30, 40, 'LZ Village Field', clear=8)

    def crash(self):
        # Simplified crash scar (no shuttle YAML dependency) — burnt furrow + debris.
        cx, cy = 28, -28
        for x in range(cx - 10, cx + 22):
            for y in range(cy - 3, cy + 4):
                self.tile(x, y, 'FloorPlanetDirt')
                self.res.add((x, y))
                if self.rng.random() < 0.35:
                    self.decal('burnt' + str(self.rng.randint(1, 4)), x, y, '#FFFFFFC0')
        for proto, dx, dy in (('ComputerBroken', 0, 0), ('Girder', 3, 1), ('Girder', 6, -1),
                              ('RMCBarrelFire', -2, 2), ('CrateGenericSteel', 8, 0),
                              ('CrateFoodMRE', 10, 1)):
            self.ent(proto, cx + dx, cy + dy, free=True)
        self.building(cx - 4, cy + 6, cx + 6, cy + 14, 'WallSolid', 'Plating',
                      doors=[(cx, cy + 6, 'AirlockGlass')], roof=False)
        for x in range(cx - 3, cx + 5):
            for y in range(cy + 7, cy + 13):
                if self.rng.random() < 0.2:
                    self.tile(x, y, 'Lattice')

    def build(self):
        self.ground()
        # Dirt tracks only inside village — no edge tunnels / highways.
        self.village()
        self.crash()
        self.markers_common('DHWarpPointFieldVillage', 'DHSectorFieldVillage', -12, 28)
        self.scrub_forest(n=360)
        self.edge()


# --------------------------------------------------------------------------- DesertRls
class DesertRls(BaseSector):
    sector_id = 'DesertRls'
    folder = 'DesertRls'
    surface_name = 'desert_rls.yml'
    levels_meta = {1: ('desert_rls_p1.yml', 'Desert RLS +1')}
    seed = 202612205

    def ground(self):
        for x in range(tb.X0 + 1, tb.X1):
            for y in range(tb.Y0 + 1, tb.Y1):
                n = tb.noise(x, y, 18, 55)
                if n > 0.72:
                    self.tiles[(x, y)] = 'FloorDesert'
                elif n < 0.18:
                    self.tiles[(x, y)] = 'FloorLowDesert'
                else:
                    self.tiles[(x, y)] = tb.SAND
                if n > 0.88 and x > 40:
                    self.ent(tb.ROCK, x, y)

    def rls_site(self):
        x0, y0, x1, y1 = -18, -12, 22, 16
        self.fence_rect(x0 - 2, y0 - 2, x1 + 2, y1 + 2,
                        gates=[(0, y0 - 2), (1, y0 - 2)])
        self.rect(x0, y0, x1, y1, CONCRETE)
        self.building(x0 + 2, y0 + 2, x0 + 18, y1 - 2, 'WallReinforced', 'FloorDark',
                      doors=[(x0 + 10, y0 + 2, 'DHAirlockRepublicGlassLocked')],
                      windows=[(x0 + 6, y1 - 2), (x0 + 14, y1 - 2)], window='ReinforcedWindow')
        for i, p in enumerate(('ComputerRadar', 'ComputerRadar', 'ComputerAlert', 'ComputerBroken')):
            self.grid(p, x0 + 4 + i * 3, y1 - 4)
            self.ent('ChairOfficeDark', x0 + 4 + i * 3, y1 - 5)
        self.ent('DHControlPointRadar', x0 + 4, y0 + 4)
        self.ent('DHCommsRelayRepublic', x1 - 6, y0 + 4, free=True)
        # mast pre-deploy pad (Republic RLS already has a live mast; pad for spare / empire capture)
        self.rect(x1 - 4, y1 - 8, x1 + 2, y1 - 2, 'FloorSteelMono')
        self.ent('DHLightPostGrid', x1 - 1, y1 - 5, name='comms_mast_predeploy:DesertRls', free=True)
        self.ladder(x0 + 4, y0 + 8, 0, 1)
        self.lv_building(1, x0 + 4, y0 + 4, x0 + 16, y1 - 4, 'WallReinforced', 'FloorDark',
                         windows=[(x0 + 8, y1 - 4), (x0 + 12, y1 - 4)])
        self.lv_ent(1, 'ComputerRadar', x0 + 8, y1 - 6)
        self.lz(-30, -30, 'LZ Desert Approach', clear=8)
        self.ent('DHSpawnPointRepublicInfantry', x0 + 6, y0 + 6, free=True)
        self.ent('DHSpawnPointRepublicInfantry', x0 + 10, y0 + 6, free=True)

    def build(self):
        self.ground()
        # Almost no roads — short pad to W tunnel (MilitaryBase) only.
        self.rect(-40, 44, -18, 52, CONCRETE)
        self.rls_site()
        self.tunnels(GRAPH['DesertRls'], approach_len=8)
        self.markers_common('DHWarpPointDesertRls', 'DHSectorDesertRls', 0, 0)
        self.scrub_desert()
        self.edge()


# --------------------------------------------------------------------------- FoothillsPko
class FoothillsPko(BaseSector):
    sector_id = 'FoothillsPko'
    folder = 'FoothillsPko'
    surface_name = 'foothills_pko.yml'
    # 3 Z: ammo bunker −1, battery 0, observation / AA deck +1
    levels_meta = {
        -1: ('foothills_pko_m1.yml', 'Foothills PKO −1'),
        1: ('foothills_pko_p1.yml', 'Foothills PKO +1'),
    }
    seed = 202612206
    ambient = '#C0A878FF'

    def ground(self):
        for x in range(tb.X0 + 1, tb.X1):
            for y in range(tb.Y0 + 1, tb.Y1):
                n = tb.fbm(x, y, 61)
                if n > 0.6:
                    self.tiles[(x, y)] = 'FloorDesert'
                elif n > 0.4:
                    self.tiles[(x, y)] = tb.DIRT
                else:
                    self.tiles[(x, y)] = tb.SAND
                if n > 0.78 and y > 20:
                    self.ent(tb.ROCK, x, y)

    def pko_battery(self):
        x0, y0, x1, y1 = -10, 8, 28, 36
        self.rect(x0 - 2, y0 - 6, x1 + 2, y0 - 1, CONCRETE)
        self.building(x0, y0, x1, y1, 'WallPlastitanium', 'FloorSteel',
                      doors=[(x0 + 8, y0, 'DHAirlockRepublicGlassLocked'),
                             (x0 + 9, y0, 'DHAirlockRepublicGlassLocked')],
                      windows=[], lights='AlwaysPoweredWallLight')
        # simplified galleries
        self.ent('DHHeavyGunBreech400', x0 + 20, y0 + 12, tb.R90)
        self.ent('DHHeavyGunBarrel400', x0 + 19, y0 + 12, tb.R90)
        self.ent('DHComputerAntiOrbital', x0 + 24, y0 + 12, tb.R180,
                 comps=['    - type: ApcPowerReceiver', '      powerLoad: 50',
                        '    - type: DHControlPointPowered', '      point: pko'])
        self.ent('Chair', x0 + 24, y0 + 13)
        for i, s in enumerate(['HighExplosive', 'ArmorPiercing', 'Incendiary']):
            self.ent('DHHeavyShell400' + s, x0 + 22 + i, y0 + 8)
        self.ent('DHControlPointAntiOrbital', x0 + 3, y0 + 20)
        self.ent('DHCommsRelayRepublic', x0 + 3, y0 + 4, free=True)
        # mast pre-deploy
        self.rect(x1 + 4, y0, x1 + 12, y0 + 8, 'FloorSteelMono')
        self.ent('DHLightPostGrid', x1 + 8, y0 + 4, name='comms_mast_predeploy:FoothillsPko', free=True)
        # bunker −1 ammo
        self.ladder(x0 + 4, y0 + 6, -1, 0)
        self.lv_building(-1, x0 + 2, y0 + 2, x0 + 16, y0 + 14, 'WallReinforced', 'FloorDark',
                         lights='Poweredlight')
        for x in range(x0 + 4, x0 + 14, 3):
            self.lv_ent(-1, 'Rack', x, y0 + 12)
        # +1 observation / AA gallery over battery roof
        self.ladder(x0 + 12, y0 + 6, 0, 1)
        self.lv_building(1, x0 + 2, y0 + 2, x1 - 2, y1 - 2, 'WallReinforced', 'FloorDark',
                         windows=[(x0 + 8, y1 - 2), (x0 + 16, y1 - 2), (x0 + 24, y1 - 2)])
        self.lv_ent(1, 'ComputerRadar', x0 + 10, y1 - 4)
        self.lv_ent(1, 'ChairOfficeDark', x0 + 10, y1 - 5)
        self.lv_ent(1, 'DHHeavyGunBreech400', x0 + 20, y0 + 10, tb.R90)
        self.lz(-28, -20, 'LZ Foothills', clear=8)
        self.ent('DHSpawnPointRepublicAntiAir', x0 + 6, y0 + 4, free=True)
        self.ent('DHSpawnPointRepublicInfantry', x0 + 10, y0 + 4, free=True)

    def build(self):
        self.ground()
        # Especially almost no roads — tiny spur to S tunnel (MilitaryBase) only.
        self.rect(4, -40, 12, 6, CONCRETE)
        self.pko_battery()
        self.tunnels(GRAPH['FoothillsPko'], approach_len=6)
        self.markers_common('DHWarpPointFoothillsPko', 'DHSectorFoothillsPko', 0, 0)
        self.scrub_desert(n=320)
        self.edge()


# --------------------------------------------------------------------------- Mountains
class Mountains(BaseSector):
    sector_id = 'Mountains'
    folder = 'Mountains'
    surface_name = 'mountains.yml'
    # 5 Z: cave −2/−1, surface 0, observation +1/+2
    levels_meta = {
        -2: ('mountains_m2.yml', 'Mountains −2'),
        -1: ('mountains_m1.yml', 'Mountains −1'),
        1: ('mountains_p1.yml', 'Mountains +1'),
        2: ('mountains_p2.yml', 'Mountains +2'),
    }
    seed = 202612207
    ambient = '#A89888FF'
    fill_tile = tb.DIRT

    def ground(self):
        for x in range(tb.X0 + 1, tb.X1):
            for y in range(tb.Y0 + 1, tb.Y1):
                n = tb.fbm(x, y, 77)
                if n > 0.55:
                    self.tiles[(x, y)] = 'FloorAsteroidSandRed'
                elif n > 0.35:
                    self.tiles[(x, y)] = tb.DIRT
                else:
                    self.tiles[(x, y)] = tb.SAND
                # dense rock ridges — leave path corridors clear later
                if n > 0.62 and abs(x) > 6 and abs(y) > 6:
                    if self.rng.random() < 0.55:
                        self.ent(tb.ROCK, x, y)

    def paths_and_zp1(self):
        # Mountain trails only (dirt) — no asphalt highways.
        self.mountain_trails(width=3)
        # Clear rocks on trail cells.
        kept = []
        for e in self.ents:
            ex, ey = math.floor(e[1]), math.floor(e[2])
            if e[0] == tb.ROCK and self.tiles.get((ex, ey)) == tb.DIRT:
                self.occ.discard((ex, ey))
                continue
            kept.append(e)
        self.ents = kept

        # Compact ЗП-1 pad (not a highway hub) — trails lead here.
        self.rect(-6, -4, 14, 12, CONCRETE)
        self.rect(-2, 0, 10, 8, 'FloorDark')
        self.lz(4, 4, 'ЗП-1 Горный перевал', clear=7)
        self.ent('DHControlPointMountains', 4, 14, free=True)
        # observation bunker +1/+2 (compact)
        self.building(-2, 18, 10, 28, 'WallReinforced', 'FloorSteel',
                      doors=[(4, 18, 'AirlockGlass')],
                      windows=[(0, 28), (4, 28), (8, 28)])
        self.ladder(0, 22, 0, 2)
        for z in (1, 2):
            self.lv_building(z, -2, 18, 10, 28, 'WallReinforced', 'FloorDark',
                             windows=[(0, 28), (4, 28), (8, 28)])
        self.lv_ent(2, 'ComputerRadar', 6, 26)
        self.lv_ent(2, 'ChairOfficeDark', 6, 25)
        # caves −1/−2 with RuCM debris ( visibly abandoned workings )
        self.ladder(8, 0, -2, 0)
        self.lv_building(-1, -10, -10, 16, 10, 'WallRockSand', 'FloorAsteroidSand',
                         doors=[(4, -10, 'AirlockGlass')], lights='AlwaysPoweredWallLight')
        self.scatter(['RMCBarrelBlack', 'RMCBarrelYellow', 'CrateGenericSteel', 'Girder'],
                     -8, -8, 14, 8, 14)
        self.lv_ent(-1, 'RMCFiltrationMachineBroken', 0, 4)
        # second cave mouth NE of plateau
        self.lv_building(-1, 22, 8, 42, 26, 'WallRock', 'FloorAsteroidSand',
                         doors=[(22, 16, 'AirlockGlass')], lights='AlwaysPoweredWallLight')
        self.ladder(26, 16, -1, 0)
        self.lv_building(-2, -6, -6, 12, 6, 'WallRockSand', 'FloorAsteroidSand',
                         doors=[(4, -6, 'AirlockGlass')], lights='AlwaysPoweredWallLight')
        for proto, dx, dy in (('Girder', -4, 0), ('Girder', 4, 2), ('RMCBarrelFire', 0, 2),
                              ('RMCBoulderLarge', 6, -2), ('CrateGenericSteel', -6, 2),
                              ('RMCBarrelBlack', 2, -2), ('RMCFiltrationMachineABroken', -2, 2)):
            self.lv_ent(-2, proto, 4 + dx, dy)
        self.ent('DHSpawnPointRepublicInfantry', 0, 22, free=True)
        self.ent('DHSpawnPointRepublicInfantry', 6, 22, free=True)

    def build(self):
        self.ground()
        # Trails only — no edge tunnels (useless stubs dropped).
        self.paths_and_zp1()
        self.markers_common('DHWarpPointMountains', 'DHSectorMountains', 4, 20)
        self.edge()


BUILDERS = {
    'CoastDam': CoastDam,
    'OilRig': OilRig,
    'Forest': Forest,
    'FieldVillage': FieldVillage,
    'DesertRls': DesertRls,
    'FoothillsPko': FoothillsPko,
    'Mountains': Mountains,
}


def preview(m, path, scale=2):
    try:
        from PIL import Image
    except ImportError:
        print('preview skipped: Pillow not installed')
        return
    x0, y0, x1, y1 = tb.X0, tb.Y0, tb.X1, tb.Y1
    img = Image.new('RGB', ((x1 - x0 + 1) * scale, (y1 - y0 + 1) * scale), (16, 14, 12))
    px = img.load()
    colors = {
        tb.SAND: (194, 168, 120), 'FloorDesert': (210, 176, 110), 'FloorLowDesert': (180, 150, 90),
        tb.DIRT: (120, 90, 60), tb.GRASS: (80, 120, 55), 'FloorDirt': (110, 85, 55),
        sc.ASPHALT: (48, 48, 52), sc.CONCRETE: (120, 120, 128), 'FloorSteel': (100, 110, 120),
        'FloorDark': (40, 42, 48), 'FloorWood': (140, 100, 60), 'FloorConcreteMono': (110, 110, 118),
        'FloorSteelMono': (140, 145, 155), 'FloorPlanetDirt': (100, 75, 50),
        'FloorAsteroidSandRed': (160, 110, 80), 'Plating': (70, 70, 78),
    }

    def put(x, y, col):
        if not (x0 <= x <= x1 and y0 <= y <= y1):
            return
        bx, by = (x - x0) * scale, (y1 - y) * scale
        for i in range(scale):
            for j in range(scale):
                px[bx + i, by + j] = col

    deep, shallow = (28, 55, 105), (95, 165, 185)
    for (x, y), t in m.tiles.items():
        put(x, y, colors.get(t, (90, 90, 90)))
    for (x, y) in m.water:
        put(x, y, deep if m.water[x, y] else shallow)
    for e in m.ents:
        proto, x, y = e[0], math.floor(e[1]), math.floor(e[2])
        if 'Wall' in proto or proto.startswith('DHWorldEdge') or proto == tb.ROCK:
            put(x, y, (35, 35, 40))
        elif 'Tunnel' in proto or 'Sector' in proto:
            put(x, y, (40, 200, 255))
        elif 'LandingZone' in proto or 'ControlPoint' in proto:
            put(x, y, (255, 50, 50))
        elif 'Water' in proto:
            if 'Deep' in proto:
                put(x, y, deep)
            else:
                put(x, y, shallow if m.water.get((x, y)) is False or 'Shallow' in proto or 'Shore' in proto else deep)
    img.save(path)
    print('preview:', path, img.size)


def build_one(name, known, tiles, preview_dir=None):
    cls = BUILDERS[name]
    sc.setup_bounds(SIZE, SIZE)
    m = cls(known)
    m.build()
    if m.missing - EXTRA_KNOWN:
        print(f'{name}: missing protos skipped:', sorted(m.missing - EXTRA_KNOWN))
    if preview_dir:
        os.makedirs(preview_dir, exist_ok=True)
        preview(m, os.path.join(preview_dir, f'{name}.png'))
    out = m.out_dir()
    os.makedirs(out, exist_ok=True)
    surface = os.path.join(out, m.surface_name)
    protos, used = tb.write_surface(m, surface, station_id=name, fill=m.fill_tile,
                                    ambient_light=m.ambient)
    for z, (fname, title) in m.levels_meta.items():
        if z not in m.levels or not m.levels[z].tiles:
            # ensure empty level still has a tile so grid is valid
            m.lv_rect(z, -1, -1, 1, 1, 'FloorSteel' if z > 0 else 'FloorDark')
        pz, tz = sc.write_level(m.levels[z], os.path.join(out, fname), title, z < 0)
        protos |= pz
        used |= tz
    bad = sorted(p for p in protos if p not in known and p not in EXTRA_KNOWN)
    badt = sorted(t for t in used if t not in tiles and t != 'Space')
    if bad or badt:
        print(f'{name} ERRORS: protos {bad}, tiles {badt}')
        return False
    print(f'{name} OK → {os.path.relpath(out, sc.ROOT)}')
    return True


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument('--only', nargs='+', choices=sorted(BUILDERS), help='Build subset of sectors')
    ap.add_argument('--preview', help='Directory for PNG previews')
    args = ap.parse_args()

    known, tiles = tb.known_protos()
    known |= EXTRA_KNOWN
    tb.KNOWN_TILES.update(tiles)

    names = args.only or list(BUILDERS)
    ok = True
    for name in names:
        if not build_one(name, known, tiles, args.preview):
            ok = False
    if not ok:
        sys.exit(1)
    print('Remaining Siege sectors written.')


if __name__ == '__main__':
    main()
