#!/usr/bin/env python3
"""Generate ONK-026 Delarey's surface, upper floor and roofs.

Run from the repository root: python Tools/_DarkestHour/distress/delarey_build.py
"""
import os
import sys
import math
import re
from collections import Counter
from collections import deque

sys.path.insert(0, os.path.join(os.path.dirname(__file__), '..', 'planet_map'))
import terminus_build as tb
import terminus3_build as tb3

tb.X0, tb.X1, tb.Y0, tb.Y1 = -128, 127, -128, 127

DESTINATION = os.path.join(tb.ROOT, 'Resources', 'Maps', '_DarkestHour', 'Distress', 'delarey.yml')
MAP_COMPONENTS = [
    '    - type: DHDistressColony',
    '      system: DHSystemDistressDelarey',
    '      body: Delarey',
    '      systemName: dh-distress-system-delarey',
    '      expeditionBriefing: dh-distress-briefing-delarey-ek',
    '      survivorBriefing: dh-distress-briefing-delarey-survivor',
]
PAD_POSITIONS = [(-104, 0), (0, -104)]
SURVIVOR_POSITIONS = [(-87, 88), (-63, -73), (44, -37)]
CORE_POSITION = (77, 80)

# Each building has a continuous stairwell at the same XY coordinates on all three levels.
BUILDINGS = (
    (-108, 27, -75, 58, 'FloorWood', (-79, 54)),
    (-108, 68, -75, 103, 'FloorWood', (-79, 99)),
    (-65, 27, -25, 55, 'FloorSteel', (-29, 51)),
    (-65, 68, -25, 103, 'FloorSteel', (-29, 99)),
    (-108, -105, -25, -28, 'FloorWhite', (-28, -31)),
    (25, -105, 61, -65, 'FloorSteelDirty', (58, -68)),
    (70, -105, 104, -65, 'FloorSteelDirty', (101, -68)),
    (25, -55, 61, -27, 'FloorSteel', (58, -30)),
    (70, -55, 104, -27, 'FloorTechMaint2', (101, -30)),
    (52, 59, 102, 102, 'FloorSteelDirty', (99, 99)),
    (23, 71, 44, 102, 'FloorSteel', (41, 99)),
    (23, 29, 44, 61, 'FloorTechMaint2', (41, 58)),
)

# Furnishings adapted from the main grids of Box, Packed and Sushi. Bounds are inclusive tile coordinates.
INTERIORS = (
    ('ward', (29, -31, 33, -28), (-104, -98), (-107, -104, -84, -86),
     {'BedsheetMedical', 'LockerMedicineFilled', 'MedicalBed', 'Table', 'TableGlass'}),
    ('operating room', (18, -37, 22, -33), (-36, -82), (-54, -84, -26, -59),
     {'ClothingBackpackDuffelSurgeryFilled', 'CrateMedicalSurgery', 'CrateSurgery',
      'LockerMedicineFilled', 'OperatingTable', 'SinkWide', 'SmartFridge', 'TableGlass'}),
    ('laboratory', (18, -22, 20, -17), (73, -44), (71, -54, 103, -28),
     {'ChemDispenser', 'ChemMaster', 'KitchenReagentGrinder', 'MachineCentrifuge',
      'Sink', 'TableGlass'}),
    ('cargo break room', (69, -31, 73, -28), (26, 32), (24, 30, 43, 60),
     {'Chair', 'RandomDrinkGlass', 'RandomFoodSingle', 'Table'}),
    ('upper dormitory', (14, 12, 16, 16), (-104, 32), (-107, 28, -76, 57),
     {'Bed', 'BedsheetSpawner', 'CurtainsWhiteOpen'}),
    ('upper office', (54, 36, 55, 38), (28, 78), (24, 72, 43, 101),
     {'ChairOfficeDark', 'TableWood', 'BoxFolderYellow', 'BoxFolderRed', 'PaperBin5'}),
    ('upper ward', (91, 96, 91, 98), (-101, -99), (-107, -104, -26, -29),
     {'MedicalBed', 'MedkitBruteFilled', 'MedkitFilled', 'Table'}),
)
INTERIOR_SOURCES = {
    'upper dormitory': ('packed.yml', '2', 1),
    'upper office': ('packed.yml', '2', 1),
    'upper ward': ('sushi.yml', '2', 1),
}
INTERIOR_REQUIRED = {
    'ward': {'MedicalBed': 2, 'BedsheetMedical': 2, 'LockerMedicineFilled': 1},
    'operating room': {'OperatingTable': 2, 'TableGlass': 4, 'SinkWide': 1},
    'laboratory': {'ChemDispenser': 1, 'ChemMaster': 1, 'TableGlass': 2},
    'cargo break room': {'Chair': 8, 'Table': 7},
    'upper dormitory': {'Bed': 9, 'BedsheetSpawner': 9, 'CurtainsWhiteOpen': 9},
    'upper office': {'ChairOfficeDark': 2, 'TableWood': 2},
    'upper ward': {'MedicalBed': 2, 'Table': 1, 'MedkitFilled': 1},
}
INTERIOR_ITEMS = {'BedsheetMedical', 'ClothingBackpackDuffelSurgeryFilled',
                  'KitchenReagentGrinder', 'MachineCentrifuge', 'RandomDrinkGlass', 'RandomFoodSingle',
                  'BedsheetSpawner', 'CurtainsWhiteOpen', 'BoxFolderYellow', 'BoxFolderRed', 'PaperBin5',
                  'MedkitBruteFilled', 'MedkitFilled'}
INTERIOR_POWERED = {'ChemDispenser', 'ChemMaster', 'KitchenReagentGrinder', 'MachineCentrifuge', 'SmartFridge'}


def load_interiors():
    interiors = {name: [] for name, *_ in INTERIORS}
    sources = {INTERIOR_SOURCES.get(name, ('box.yml', '8364', 0))[:2] for name, *_ in INTERIORS}
    for filename, grid in sorted(sources):
        path = os.path.join(tb.ROOT, 'Resources', 'Maps', filename)
        with open(path, encoding='utf-8') as file:
            text = file.read()
        for group in re.finditer(r'(?ms)^- proto: (.+?)\n  entities:\n(.*?)(?=^- proto: |^\.\.\.$)', text):
            proto, contents = group.groups()
            applicable = [entry for entry in INTERIORS if proto in entry[4] and
                          INTERIOR_SOURCES.get(entry[0], ('box.yml', '8364', 0))[:2] == (filename, grid)]
            if not applicable:
                continue
            for entity in re.split(r'(?m)^  - uid: \d+\n', contents)[1:]:
                transform = re.search(r'(?ms)^    - type: Transform\n(.*?)(?=^    - type: |\Z)', entity)
                if not transform:
                    continue
                data = transform.group(1)
                position = re.search(r'(?m)^      pos: ([-\d.]+),([-\d.]+)$', data)
                parent = re.search(r'(?m)^      parent: (\d+)$', data)
                if not position or not parent or parent.group(1) != grid:
                    continue
                x, y = map(float, position.groups())
                rotation = re.search(r'(?m)^      rot: ([-\d.eE]+) rad$', data)
                rot = float(rotation.group(1)) if rotation else 0.0
                for name, (x0, y0, x1, y1), _, _, _ in applicable:
                    if x0 <= math.floor(x) <= x1 and y0 <= math.floor(y) <= y1:
                        interiors[name].append((proto, x, y, rot))
    for name, entries in interiors.items():
        counts = Counter(entry[0] for entry in entries)
        for proto, expected in INTERIOR_REQUIRED[name].items():
            if counts[proto] != expected:
                raise ValueError(f'Incomplete source interior {name}: {proto} has {counts[proto]}, expected {expected}')
    return interiors


class Delarey(tb.World):
    def __init__(self, known):
        super().__init__(known)
        self.shelters = []

    def weather_free_areas(self):
        return self.shelters

    def house(self, x0, y0, x1, y1, floor, doors, windows=(), wall='WallSolid'):
        self.building(x0, y0, x1, y1, wall, floor, doors=doors, windows=windows,
                      lights='AlwaysPoweredWallLight', light_step=9)
        self.shelters.append((x0, y0, x1, y1))

    def furniture(self, prototype, positions):
        for x, y in positions:
            if not self.ent(prototype, x, y):
                raise ValueError(f'Cannot place {prototype} at {x},{y}')

    def roads(self):
        self.rect(-125, -8, 124, 8, 'RMCFloorAsphalt')
        self.rect(-8, -125, 8, 124, 'RMCFloorAsphalt')
        for x, y in PAD_POSITIONS:
            self.rect(x - 20, y - 20, x + 20, y + 20, 'FloorConcrete')
            self.lz(x, y, 'Delarey West' if x else 'Delarey South', clear=20)
        # Side streets reach the districts without crossing the landing pads.
        self.rect(-112, 16, -12, 21, 'FloorConcrete')
        self.rect(12, 16, 110, 21, 'FloorConcrete')
        self.rect(-112, -21, -12, -16, 'FloorConcrete')
        self.rect(12, -21, 110, -16, 'FloorConcrete')
        self.rect(-73, 22, -67, 105, 'FloorConcrete')
        self.rect(-110, 59, -23, 67, 'FloorConcrete')
        self.rect(-100, 22, -82, 26, 'FloorConcrete')
        self.rect(-54, 22, -36, 26, 'FloorConcrete')
        self.rect(-72, -27, -58, -22, 'FloorConcrete')
        self.rect(36, -26, 50, -22, 'FloorConcrete')
        self.rect(80, -26, 94, -22, 'FloorConcrete')

    def residential(self):
        self.house(-108, 27, -75, 58, 'FloorWood', [(-91, 27, 'AirlockGlass')],
                   [(-108, y) for y in range(34, 54, 4)])
        self.house(-108, 68, -75, 103, 'FloorWood', [(-91, 68, 'AirlockGlass')],
                   [(-108, y) for y in range(75, 99, 4)])
        self.house(-65, 27, -25, 55, 'FloorSteel', [(-45, 27, 'AirlockGlass'), (-25, 41, 'Airlock')],
                   [(x, 55) for x in range(-60, -29, 5)])
        self.house(-65, 68, -25, 103, 'FloorSteel', [(-45, 68, 'AirlockGlass'), (-25, 84, 'Airlock')],
                   [(x, 103) for x in range(-60, -29, 5)])
        for x0, y0, x1, y1 in [(-108, 27, -75, 58), (-108, 68, -75, 103),
                               (-65, 27, -25, 55), (-65, 68, -25, 103)]:
            mid = (x0 + x1) // 2
            self.wall_line(mid, y0 + 1, mid, y1 - 1, 'WallSolid',
                           gaps=[(mid, y0 + 1), (mid, y0 + 5), (mid, y1 - 5)])
            middle_y = (y0 + y1) // 2
            self.wall_line(x0 + 1, middle_y, x1 - 1, middle_y, 'WallSolid',
                           gaps=[(x0 + 7, middle_y), (x1 - 7, middle_y), (x1 - 1, middle_y)])
            self.furniture('Bed', [(x0 + 3, y1 - 3), (x1 - 3, y1 - 3)])
            self.furniture('Bed', [(x0 + 3, y0 + 8), (x1 - 3, y0 + 8)])
            self.furniture('TableWood', [(x0 + 4, y0 + 4), (x1 - 4, y0 + 4)])
            self.furniture('Chair', [(x0 + 4, y0 + 5), (x1 - 4, y0 + 5)])
        self.furniture('RMCBarrelFire', [(-70, 61), (-20, 64)])
        self.car(-18, 24, wreck=True)

    def medical(self):
        self.house(-108, -105, -25, -28, 'FloorWhite',
                   [(-65, -28, 'AirlockGlass'), (-25, -65, 'Airlock'),
                    (-108, -66, 'Airlock')],
                   [(x, -28) for x in range(-99, -70, 5)])
        self.wall_line(-83, -104, -83, -29, 'WallSolid',
                       gaps=[(-83, -90), (-83, -65), (-83, -41)])
        self.wall_line(-55, -104, -55, -29, 'WallSolid',
                       gaps=[(-55, -90), (-55, -65), (-55, -41)])
        for y in (-85, -58):
            self.wall_line(-107, y, -26, y, 'WallSolid',
                           gaps=[(-100, y), (-70, y), (-42, y)])
        for x in (-102, -94, -75, -67, -48, -39):
            for y in (-93, -75, -47):
                self.furniture('MedicalBed', [(x, y)])
        self.furniture('Table', [(-101, -35), (-73, -35), (-45, -35)])
        self.furniture('ChairOfficeDark', [(-101, -36), (-73, -36), (-45, -36)])

    def industry(self):
        self.house(25, -105, 61, -65, 'FloorSteelDirty',
                   [(43, -65, 'AirlockCargoGlass'), (61, -84, 'AirlockCargoGlass')],
                   wall='WallSolidRust')
        self.house(70, -105, 104, -65, 'FloorSteelDirty',
                   [(87, -65, 'AirlockCargoGlass'), (70, -84, 'AirlockCargoGlass')],
                   wall='WallSolidRust')
        self.house(25, -55, 61, -27, 'FloorSteel',
                   [(43, -27, 'AirlockGlass'), (61, -40, 'Airlock')])
        self.house(70, -55, 104, -27, 'FloorTechMaint2',
                   [(87, -27, 'AirlockGlass'), (70, -40, 'Airlock')])
        self.furniture('MachineFrame', [(x, -97) for x in (30, 38, 46, 54, 76, 84, 92, 100)])
        self.furniture('CrateGenericSteel', [(x, -72) for x in (31, 39, 47, 76, 84, 92)])
        self.furniture('Table', [(30, -32), (56, -32), (76, -32), (98, -32)])
        self.furniture('Chair', [(30, -33), (56, -33), (76, -33), (98, -33)])
        for proto, x in [('ResearchAndDevelopmentServer', 96), ('ComputerResearchAndDevelopment', 88)]:
            if not self.ent(proto, x, -50, comps=['    - type: ApcPowerReceiver', '      needsPower: False']):
                raise ValueError(f'Cannot place laboratory equipment {proto}')

    def cargo(self):
        self.rect(20, 24, 108, 106, 'FloorConcrete')
        self.house(52, 59, 102, 102, 'FloorSteelDirty',
                   [(52, 79, 'AirlockCargoGlass'), (77, 59, 'AirlockCargoGlass'),
                    (102, 79, 'AirlockCargoGlass')], wall='WallSolidRust')
        self.house(23, 71, 44, 102, 'FloorSteel',
                   [(33, 71, 'AirlockGlass'), (44, 86, 'Airlock')])
        self.house(23, 29, 44, 61, 'FloorTechMaint2',
                   [(33, 29, 'AirlockGlass'), (44, 44, 'Airlock')])
        self.furniture('Table', [(27, 96), (39, 96), (27, 55), (39, 55)])
        self.furniture('ChairOfficeDark', [(27, 95), (39, 95), (27, 54), (39, 54)])
        self.furniture('CrateGenericSteel', [(58, 65), (62, 65), (66, 65), (91, 65), (96, 65),
                                              (58, 95), (63, 95), (92, 95), (97, 95),
                                              (48, 34), (54, 34), (60, 34), (95, 35), (101, 35)])
        self.furniture('RMCBarrelBrown', [(57, 48), (59, 48), (96, 48), (98, 48)])
        self.furniture('RMCBarrelBlack', [(61, 48), (100, 48)])
        self.furniture('Rack', [(56, 88), (56, 90), (98, 88), (98, 90)])
        for x in (65, 74, 83):
            self.container(x, 32, 'WeYa')
        self.car(12, 27, wreck=True)
        self.furniture('DHRastarCore', [CORE_POSITION])
        self.furniture('DHRastarNode', [(70, 82), (80, 72)])
        self.furniture('DHRastarProcessor', [(84, 84)])
        self.furniture('DHRastarSporangium', [(71, 73)])
        for x in range(67, 87):
            for y in range(70, 90):
                if (x - CORE_POSITION[0]) ** 2 + (y - CORE_POSITION[1]) ** 2 <= 64:
                    self.ent('DHRastarCover', x, y, free=True)
        self.ent('SpawnPointDHDistressRastarMind', 78, 80, free=True)
        for x, y in [(73, 77), (74, 84), (80, 76), (82, 81)]:
            self.ent('SpawnPointDHDistressStricken', x, y, free=True)

    def paste_interiors(self, interiors, level=0):
        for name, (x0, y0, x1, y1), (tx, ty), (rx0, ry0, rx1, ry1), _ in INTERIORS:
            if INTERIOR_SOURCES.get(name, ('box.yml', '8364', 0))[2] != level:
                continue
            if not (rx0 <= tx <= tx + x1 - x0 <= rx1 and ry0 <= ty <= ty + y1 - y0 <= ry1):
                raise ValueError(f'Interior {name} does not fit its destination room')
            entries = sorted(interiors[name], key=lambda entry: entry[0] in INTERIOR_ITEMS)
            for source_proto, x, y, rot in entries:
                proto = source_proto
                ix, iy = math.floor(x), math.floor(y)
                comps = (['    - type: ApcPowerReceiver', '      needsPower: False']
                         if proto in INTERIOR_POWERED else None)
                if not self.ent(proto, tx + ix - x0, ty + iy - y0, rot,
                                comps=comps, free=source_proto in INTERIOR_ITEMS,
                                off=(x - ix, y - iy)):
                    raise ValueError(f'Cannot place {proto} in {name} at {tx + ix - x0},{ty + iy - y0}')

    def finish(self):
        for x, y in [(-116, 35), (-116, 55), (-116, 75), (-116, 95),
                     (-17, 34), (-17, 53), (-17, 77), (-17, 100),
                     (-116, -35), (-116, -55), (-116, -77), (-116, -98),
                     (17, -35), (17, -58), (17, -80), (17, -103),
                     (112, 30), (112, 50), (112, 70), (112, 90)]:
            self.ent('FloraTree', x, y)
        for x, y in [(-70, 32), (-70, 50), (-70, 76), (-70, 96),
                     (-28, 62), (-52, 62), (-89, 62),
                     (15, -29), (15, -57), (15, 23), (109, 23)]:
            self.ent('LightPostSmall', x, y)
        for x, y in SURVIVOR_POSITIONS:
            if not self.ent('SpawnPointDHDistressSurvivor', x, y, free=True):
                raise ValueError(f'Cannot place survivor spawn at {x},{y}')
        # Airlocks remain usable without requiring a colony-wide power simulation.
        for i, (proto, x, y, rot, name, comps) in enumerate(self.ents):
            if proto.startswith('Airlock'):
                self.ents[i] = (proto, x, y, rot, name,
                                ['    - type: ApcPowerReceiver', '      needsPower: False'])

    def validate_paths(self):
        # Doors can be opened; structural walls and large furniture cannot be walked through.
        blocked = {(math.floor(x), math.floor(y)) for proto, x, y, *_ in self.ents
                   if proto.startswith(('Wall', 'Window', 'Crate', 'Rack', 'MachineFrame', 'Bed',
                                        'MedicalBed', 'Table', 'RMCBarrel', 'RMCContainer',
                                        'OperatingTable', 'Sink', 'Locker', 'SmartFridge',
                                        'ChemDispenser', 'ChemMaster'))}
        start = PAD_POSITIONS[0]
        seen = {start}
        queue = deque([start])
        while queue:
            x, y = queue.popleft()
            for p in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                if self.inside(*p) and p not in blocked and p not in seen:
                    seen.add(p)
                    queue.append(p)
        for p in PAD_POSITIONS + SURVIVOR_POSITIONS + [(76, 80)] + [entry[5] for entry in BUILDINGS]:
            if p not in seen:
                raise ValueError(f'Unreachable critical position: {p}')
        for name, (x0, y0, x1, y1), (tx, ty), _, _ in INTERIORS:
            if INTERIOR_SOURCES.get(name, ('box.yml', '8364', 0))[2] != 0:
                continue
            for x in range(tx, tx + x1 - x0 + 1):
                for y in range(ty, ty + y1 - y0 + 1):
                    if (x, y) not in blocked and (x, y) not in seen:
                        raise ValueError(f'Inaccessible floor in {name}: {x},{y}')


def build_upper_levels(surface, known, interiors):
    upper = Delarey(known)
    roof = Delarey(known)
    for x0, y0, x1, y1, floor, ladder in BUILDINGS:
        upper.house(x0, y0, x1, y1, floor, [],
                    [(x, y1) for x in range(x0 + 5, x1 - 2, 6)])
        midx, midy = (x0 + x1) // 2, (y0 + y1) // 2
        upper.wall_line(midx, y0 + 1, midx, y1 - 1, 'WallSolid',
                        gaps=[(midx, y0 + 5), (midx, y1 - 5)])
        upper.wall_line(x0 + 1, midy, x1 - 1, midy, 'WallSolid',
                        gaps=[(x0 + 7, midy), (x1 - 7, midy)])
        for x, y in ((x1 - 6, y0 + 5), (x0 + 5, y1 - 6), (x1 - 6, y1 - 6)):
            upper.furniture('TableWood', [(x, y)])
            upper.furniture('Chair', [(x, y - 1)])
        if floor == 'FloorWood' or (x0, y0) in ((-65, 27), (-65, 68)):
            if (x0, y0) != (-108, 27):
                upper.furniture('Bed', [(x0 + 4, y0 + 8), (x0 + 7, y0 + 8)])
        elif floor == 'FloorWhite':
            upper.furniture('MedicalBed', [(x, y) for x in (-95, -91, -87, -60, -56, -52, -48)
                                            for y in (-90, -80)])
        else:
            upper.furniture('Rack', [(x0 + 4, y0 + 8), (x0 + 4, y0 + 10)])
            upper.furniture('CrateGenericSteel', [(x0 + 7, y0 + 8), (x0 + 8, y0 + 8)])
        roof.rect(x0, y0, x1, y1, 'FloorSteel')
        for world in (surface, upper, roof):
            world.furniture('DHZLadder', [ladder])

    upper.paste_interiors(interiors, level=1)
    for world in (upper, roof):
        if world.missing:
            raise ValueError(f'Missing upper-level prototypes: {sorted(world.missing)}')

    for x0, y0, x1, y1, _, start in BUILDINGS:
        blocked = {(math.floor(x), math.floor(y)) for proto, x, y, *_ in upper.ents
                   if proto.startswith(('Wall', 'Window', 'Bed', 'MedicalBed', 'Table', 'Locker', 'Rack', 'Crate'))}
        seen = {start}
        queue = deque([start])
        while queue:
            x, y = queue.popleft()
            for point in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                px, py = point
                if (x0 <= px <= x1 and y0 <= py <= y1 and point in upper.tiles and
                        point not in blocked and point not in seen):
                    seen.add(point)
                    queue.append(point)
        for x in range(x0, x1 + 1):
            for y in range(y0, y1 + 1):
                if (x, y) in upper.tiles and (x, y) not in blocked and (x, y) not in seen:
                    raise ValueError(f'Inaccessible upper floor at {x},{y}')
        if start not in roof.tiles or start in blocked:
            raise ValueError(f'Invalid stairwell at {start}')
    return upper, roof


def main():
    known, tiles = tb.known_protos()
    world = Delarey(known)
    world.roads()
    world.residential()
    world.medical()
    world.industry()
    world.cargo()
    interiors = load_interiors()
    world.paste_interiors(interiors)
    world.finish()
    upper, roof = build_upper_levels(world, known, interiors)
    world.validate_paths()
    if world.missing:
        raise ValueError(f'Missing entity prototypes: {sorted(world.missing)}')
    protos, used_tiles = tb.write_surface(world, DESTINATION, station_id='Delarey',
                                           fill='FloorPlanetGrass', map_components=MAP_COMPONENTS,
                                           ambient_light='#D0E0CAFF')
    missing_protos = protos - known
    missing_tiles = used_tiles - tiles - {'Space'}
    if missing_protos or missing_tiles:
        raise ValueError(f'Missing prototypes: {sorted(missing_protos)}; tiles: {sorted(missing_tiles)}')
    for level, title, filename in ((upper, 'Delarey +1', 'delarey_p1.yml'),
                                   (roof, 'Delarey +2', 'delarey_p2.yml')):
        protos, used_tiles = tb3.write_level(level, os.path.join(os.path.dirname(DESTINATION), filename), title, False)
        missing_protos = protos - known
        missing_tiles = used_tiles - tiles - {'Space'}
        if missing_protos or missing_tiles:
            raise ValueError(f'Missing prototypes: {sorted(missing_protos)}; tiles: {sorted(missing_tiles)}')


if __name__ == '__main__':
    main()
