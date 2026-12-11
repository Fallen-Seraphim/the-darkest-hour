"""Республиканский эсминец-стенд для корабль-корабль (Siege): два уровня + турели RAO-400/700.

Корпус (уровень 0) + палуба (уровень 1, ``*_deck.yml``). Верхний грид цепляется через
``DHCarrierDecksSystem.LoadDecks`` (тот же суффикс ``_deck``, что у авианосца).

Запуск из корня репозитория::

    python3 Tools/_DarkestHour/destroyer/build_destroyer.py
"""
from __future__ import annotations

import base64
import os
import struct
from collections import defaultdict

OUT = "Resources/Maps/_DarkestHour/Shuttles/republic_destroyer.yml"
OUT_DECK = "Resources/Maps/_DarkestHour/Shuttles/republic_destroyer_deck.yml"

# Корпус: узкий прямоугольник нос вверх (Y+).
X0, X1 = -7, 7
Y0, Y1 = -18, 18

FLOOR = "CMFloorSteel"
BRIDGE_FLOOR = "CMFloorOffice"
ENG_FLOOR = "CMFloorPlate"
WALL = "WallShuttle"
WINDOW = "Window"

N4 = ((0, 1), (0, -1), (1, 0), (-1, 0))


def rect(x0, y0, x1, y1):
    for x in range(x0, x1 + 1):
        for y in range(y0, y1 + 1):
            yield x, y


def write_map(path: str, name: str, tiles: dict, walls: dict, ents: list, shuttle: bool):
    tile_ids = ["Space"] + sorted({t for t in tiles.values()})
    tid = {n: i for i, n in enumerate(tile_ids)}

    by = defaultdict(dict)
    for (x, y), tname in tiles.items():
        by[(x // 16, y // 16)][(x % 16, y % 16)] = tid[tname]

    chunk_list = []
    for (cx, cy), cells in sorted(by.items()):
        data = bytearray()
        for i in range(256):
            data += struct.pack("<iBBB", cells.get((i % 16, i // 16), 0), 0, 0, 0)
        chunk_list.append((cx, cy, base64.b64encode(bytes(data)).decode()))

    air = {}
    for (x, y) in tiles:
        air.setdefault((x // 4, y // 4), 0)
        air[(x // 4, y // 4)] |= 1 << ((x % 4) + (y % 4) * 4)

    all_ents = []
    for (x, y), proto in walls.items():
        all_ents.append((proto, x, y, None))
    all_ents += ents

    lines = []
    w = lines.append
    w("meta:")
    w("  format: 7")
    w("  category: Grid")
    w('  engineVersion: "289.0.0"')
    w('  forkId: ""')
    w('  forkVersion: ""')
    w("  time: 12/11/2026 08:00:00")
    w("  entityCount: ENTITY_COUNT")
    w("maps: []")
    w("grids:")
    w("- 1")
    w("orphans:")
    w("- 1")
    w("nullspace: []")
    w("tilemap:")
    for i, n in enumerate(tile_ids):
        w(f"  {i}: {n}")
    w("entities:")
    w('- proto: ""')
    w("  entities:")
    w("  - uid: 1")
    w("    components:")
    w("    - type: MetaData")
    w(f"      name: {name}")
    w("    - type: Transform")
    w("      parent: invalid")
    w("    - type: MapGrid")
    w("      chunks:")
    for cx, cy, data in chunk_list:
        w(f"        {cx},{cy}:")
        w(f"          ind: {cx},{cy}")
        w(f"          tiles: {data}")
        w("          version: 7")
    w("    - type: Broadphase")
    w("    - type: Physics")
    w("      fixedRotation: False")
    w("      bodyType: Dynamic")
    w("      bodyStatus: InAir")
    w("    - type: Fixtures")
    w("      fixtures: {}")
    w("    - type: OccluderTree")
    w("    - type: SpreaderGrid")
    if shuttle:
        w("    - type: Shuttle")
        w("      dampingModifier: 0.25")
    w("    - type: ImplicitRoof")
    w("    - type: GridPathfinding")
    w("    - type: Gravity")
    w("      enabled: True")
    w("      inherent: True")
    w("    - type: GridAtmosphere")
    w("      version: 2")
    w("      data:")
    w("        uniqueMixes:")
    w("        - temperature: 293.15")
    w("          volume: 2500")
    w("          moles:")
    w("            Oxygen: 21.824879")
    w("            Nitrogen: 82.10312")
    w("        tiles:")
    for (cx, cy), mask in sorted(air.items()):
        w(f"          {cx},{cy}:")
        w(f"            0: {mask}")
    w("        chunkSize: 4")
    w("    - type: GasTileOverlay")
    w("    - type: RadiationGridResistance")
    w("    - type: NavMap")
    w("    - type: ExplosionAirtightGrid")

    by_proto = defaultdict(list)
    for proto, x, y, rot in all_ents:
        by_proto[proto].append((x, y, rot))

    uid = 2
    for proto in sorted(by_proto):
        w(f"- proto: {proto}")
        w("  entities:")
        for x, y, rot in by_proto[proto]:
            w(f"  - uid: {uid}")
            w("    components:")
            w("    - type: Transform")
            if rot is not None:
                w(f"      rot: {rot!r} rad")
            w(f"      pos: {x + 0.5},{y + 0.5}")
            w("      parent: 1")
            uid += 1

    w("...")
    text = "\n".join(lines) + "\n"
    text = text.replace("ENTITY_COUNT", str(uid - 1))
    os.makedirs(os.path.dirname(path), exist_ok=True)
    open(path, "w", encoding="utf-8").write(text)
    print(path, "entities", uid - 1, "tiles", len(tiles))


def hull_shell(tiles, walls, floor):
    """Прямоугольный корпус: пол внутри, стены по периметру."""
    for x, y in rect(X0, Y0, X1, Y1):
        tiles[(x, y)] = floor
    for x in range(X0, X1 + 1):
        walls[(x, Y0)] = WALL
        walls[(x, Y1)] = WALL
    for y in range(Y0 + 1, Y1):
        walls[(X0, y)] = WALL
        walls[(X1, y)] = WALL
    # Смотровые окна на носу / бортах
    for x in (-2, -1, 0, 1, 2):
        walls[(x, Y1)] = WINDOW
    for y in (10, 0, -10):
        walls[(X0, y)] = WINDOW
        walls[(X1, y)] = WINDOW


def build_hull():
    tiles = {}
    walls = {}
    ents = []

    hull_shell(tiles, walls, FLOOR)

    # Инженерный пол кормы
    for x, y in rect(X0 + 1, Y0 + 1, X1 - 1, Y0 + 6):
        tiles[(x, y)] = ENG_FLOOR

    # Мостик-черновик на нижней палубе (операторская)
    for x, y in rect(X0 + 1, Y1 - 6, X1 - 1, Y1 - 1):
        tiles[(x, y)] = BRIDGE_FLOOR

    def put(proto, x, y, rot=None):
        ents.append((proto, x, y, rot))

    # Лестница на верхнюю палубу (центр)
    put("DHZLadder", 0, 0)

    # Консоль / кресло / свет
    put("ComputerShuttle", 0, Y1 - 3)
    put("ChairPilotSeat", 0, Y1 - 4)
    put("ComputerRadar", 2, Y1 - 3)
    put("DHComputerRiftNav", -2, Y1 - 3)
    put("Poweredlight", -4, 8)
    put("Poweredlight", 4, 8)
    put("Poweredlight", -4, -8)
    put("Poweredlight", 4, -8)
    put("Poweredlight", 0, Y1 - 2)
    put("Poweredlight", 0, Y0 + 2)

    # Двигатели / атмос-заглушки
    put("SMESBasic", -3, Y0 + 3)
    put("SMESBasic", 3, Y0 + 3)
    put("SubstationBasic", 0, Y0 + 3)
    put("APCBasic", 0, Y0 + 5)

    # БК на нижней палубе (для турелей верхней)
    for i, wh in enumerate(("HighExplosive", "ArmorPiercing", "Incendiary", "Cluster")):
        put(f"DHHeavyShell400{wh}", -4 + i, -2)
        put(f"DHHeavyShell400{wh}", -4 + i, -3)
        put(f"DHHeavyShell700{wh}", 1 + (i % 2), -2 - (i // 2))

    put("ClosetEmergencyFilledRandom", -5, 2)
    put("ClosetEmergencyFilledRandom", 5, 2)
    put("FireExtinguisher", -5, 3)
    put("FireExtinguisher", 5, 3)

    # Воздушный шлюз / выход (тестовый)
    walls[(0, Y0)] = "AirlockGlassShuttle"

    return tiles, walls, ents


def build_deck():
    """Верхняя палуба: мостик + две турели RAO (400 + 700). Чуть уже корпуса."""
    tiles = {}
    walls = {}
    ents = []

    dx0, dx1 = X0 + 1, X1 - 1
    dy0, dy1 = -8, 14

    for x, y in rect(dx0, dy0, dx1, dy1):
        tiles[(x, y)] = FLOOR
    for x in range(dx0, dx1 + 1):
        walls[(x, dy0)] = WALL
        walls[(x, dy1)] = WALL
    for y in range(dy0 + 1, dy1):
        walls[(dx0, y)] = WALL
        walls[(dx1, y)] = WALL
    for x in (-2, -1, 0, 1, 2):
        walls[(x, dy1)] = WINDOW

    # Мостик на носу палубы
    for x, y in rect(dx0 + 1, dy1 - 5, dx1 - 1, dy1 - 1):
        tiles[(x, y)] = BRIDGE_FLOOR

    def put(proto, x, y, rot=None):
        ents.append((proto, x, y, rot))

    put("DHZLadder", 0, 0)  # стык с нижней
    put("ComputerShuttle", 0, dy1 - 3)
    put("ChairPilotSeat", 0, dy1 - 4)
    put("DHComputerRiftNav", -2, dy1 - 3)
    put("ComputerRadar", 2, dy1 - 3)
    put("Poweredlight", -3, 6)
    put("Poweredlight", 3, 6)
    put("Poweredlight", 0, dy1 - 2)
    put("Poweredlight", 0, dy0 + 2)

    # Турели: тяжёлая 700 на носу палубы, лёгкая 400 на корме палубы
    put("DHSpaceTurretRepublicHeavy", -3, 8)
    put("DHSpaceTurretRepublicLight", 3, -4)
    # Запас снарядов у башен
    put("DHHeavyShell700HighExplosive", -3, 7)
    put("DHHeavyShell700HighExplosive", -4, 7)
    put("DHHeavyShell700ArmorPiercing", -2, 7)
    put("DHHeavyShell400HighExplosive", 3, -5)
    put("DHHeavyShell400HighExplosive", 4, -5)
    put("DHHeavyShell400ArmorPiercing", 2, -5)

    put("ClosetEmergencyFilledRandom", -4, 2)
    put("DHFlagRepublic", 4, dy1 - 2)

    return tiles, walls, ents


def main():
    tiles, walls, ents = build_hull()
    write_map(OUT, "RDS-1 Striker (test destroyer)", tiles, walls, ents, shuttle=True)

    tiles, walls, ents = build_deck()
    write_map(OUT_DECK, "RDS-1 Striker — upper deck", tiles, walls, ents, shuttle=False)


if __name__ == "__main__":
    main()
