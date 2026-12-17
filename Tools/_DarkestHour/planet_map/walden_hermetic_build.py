#!/usr/bin/env python3
"""Empty hermetic ~71×71 (~5041 tile) Walden planet stubs for siege overhaul mapping.

Run from repo root:
  python3 Tools/_DarkestHour/planet_map/walden_hermetic_build.py

Writes Resources/Maps/_DarkestHour/Walden/val{18e,7b,242f}_hermetic.yml
and expects gameMap protos in Resources/Prototypes/_DarkestHour/Walden/hermetic_stubs.yml.
"""
from __future__ import annotations

import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import terminus_build as tb  # noqa: E402

OUT_DIR = os.path.join(tb.ROOT, "Resources/Maps/_DarkestHour/Walden")
SIZE = 71
HALF = SIZE // 2
FLOOR = "FloorSteel"
WALL = "RMCWallHybrisaHull"

MAPS = (
    ("val18e_hermetic", "VAL-18-E Hermetic Stub"),
    ("val7b_hermetic", "VAL-7-B Hermetic Stub"),
    ("val242f_hermetic", "VAL-24-2f Hermetic Stub"),
)


def build_tiles():
    tiles = {}
    for x in range(tb.X0, tb.X1 + 1):
        for y in range(tb.Y0, tb.Y1 + 1):
            tiles[(x, y)] = FLOOR
    return tiles


def build_ents():
    ents = []
    for x in range(tb.X0, tb.X1 + 1):
        for y in range(tb.Y0, tb.Y1 + 1):
            edge = x in (tb.X0, tb.X1) or y in (tb.Y0, tb.Y1)
            south_gap = y == tb.Y0 and abs(x) <= 1
            if edge and not south_gap:
                ents.append((WALL, x, y, 0))
    ents.append(("DHAirlockRMCColony", 0, tb.Y0, 0))
    ents.append(("SpawnPointLatejoin", 0, 0, 0))
    ents.append(("SpawnPointObserver", 2, 0, 0))
    return ents


def write_map(filename: str, display_name: str) -> None:
    tb.TILE_IDS.clear()
    tb.tile_id("Space")
    tiles = build_tiles()
    ents = build_ents()
    ch = tb.encode_chunks(tiles)
    lines = [
        "meta:",
        "  format: 7",
        "  category: Map",
        "  engineVersion: 293.0.1",
        "  forkId: darkest-hour",
        '  forkVersion: ""',
        "  time: 12/17/2026 12:00:00",
        "  entityCount: ENTITY_COUNT",
        "maps:",
        "- 1",
        "grids:",
        "- 2",
        "orphans: []",
        "nullspace: []",
        "tilemap:",
    ]
    for tname, idx in sorted(tb.TILE_IDS.items(), key=lambda kv: kv[1]):
        lines.append(f"  {idx}: {tname}")
    lines += [
        "entities:",
        '- proto: ""',
        "  entities:",
        "  - uid: 1",
        "    components:",
        "    - type: MetaData",
        f'      name: "{display_name}"',
        "    - type: Transform",
        "    - type: Map",
        "      mapPaused: True",
        "    - type: GridTree",
        "    - type: Broadphase",
        "    - type: OccluderTree",
        "  - uid: 2",
        "    components:",
        "    - type: MetaData",
        f"      name: {display_name} Grid",
        "    - type: Transform",
        "      parent: 1",
        "    - type: MapGrid",
        "      canSplit: False",
        "      chunks:",
    ]
    for cx, cy, data in ch:
        lines += [
            f"        {cx},{cy}:",
            f"          ind: {cx},{cy}",
            f"          tiles: {data}",
            "          version: 7",
        ]
    lines += [
        "    - type: Broadphase",
        "    - type: Physics",
        "      bodyStatus: InAir",
        "      angularDamping: 0.05",
        "      linearDamping: 0.05",
        "      fixedRotation: False",
        "      bodyType: Dynamic",
        "    - type: Fixtures",
        "      fixtures: {}",
        "    - type: BecomesStation",
        "      id: WaldenHermetic",
        "    - type: OccluderTree",
        "    - type: GridPathfinding",
        "    - type: Gravity",
        "      gravityShakeSound: !type:SoundPathSpecifier",
        "        path: /Audio/Effects/alert.ogg",
        "    - type: DecalGrid",
        "      chunkCollection:",
        "        version: 2",
        "        nodes: []",
        "    - type: SpreaderGrid",
        "    - type: ImplicitRoof",
        "    - type: Roof",
        "      data: {}",
    ]
    groups: dict[str, list] = {}
    for proto, x, y, rot in ents:
        groups.setdefault(proto, []).append((x + 0.5, y + 0.5, rot))
    uid = 3
    for proto in sorted(groups):
        lines += [f"- proto: {proto}", "  entities:"]
        for x, y, rot in groups[proto]:
            lines += [
                f"  - uid: {uid}",
                "    components:",
                "    - type: Transform",
                "      parent: 2",
                f"      pos: {tb.fmt(x)},{tb.fmt(y)}",
            ]
            if rot:
                lines.append(f"      rot: {rot!r} rad")
            uid += 1
    lines.append("...")
    os.makedirs(OUT_DIR, exist_ok=True)
    path = os.path.join(OUT_DIR, filename + ".yml")
    open(path, "w", encoding="utf-8", newline="\n").write(
        "\n".join(lines).replace("ENTITY_COUNT", str(uid - 1)) + "\n"
    )
    print(f"{os.path.relpath(path, tb.ROOT)}: tiles={len(tiles)} ents={uid - 1}")


def main() -> None:
    tb.X0 = tb.Y0 = -HALF
    tb.X1 = tb.Y1 = HALF
    for filename, display_name in MAPS:
        write_map(filename, display_name)


if __name__ == "__main__":
    main()
