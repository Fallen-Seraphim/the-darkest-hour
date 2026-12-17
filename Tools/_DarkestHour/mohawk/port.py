#!/usr/bin/env python3
"""
Port CMU Mohawk-class «Omaha» hull into DH as «Mohawk» (sibling of already-ported Midway).

Source: flex5hybrid/RussianCM Content.CMU/.../Dropships/Mohawk/omaha*.yml
  (same Mohawk class folder Midway came from; product name «Mohawk» vs «Midway»).

Usage (from repo root):
  python3 Tools/_DarkestHour/mohawk/port.py /path/to/RussianCM
"""
from __future__ import annotations

import base64
import json
import math
import os
import re
import shutil
import struct
import sys
from collections import Counter

import yaml
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
RUCM = sys.argv[1] if len(sys.argv) > 1 else "/tmp/RussianCM"
SRC_MAPS = os.path.join(RUCM, "Content.CMU/Resources/Maps/CMU14/Dropships/Mohawk")
SRC_PROTOS = os.path.join(RUCM, "Content.CMU/Resources/Prototypes/CMU14/Vehicles/Dropships/Mohawk")
SRC_TEX = os.path.join(RUCM, "Content.CMU/Resources/Textures/CMU14/Dropships/Mohawk")
OUT_TEX = os.path.join(ROOT, "Resources/Textures/_CMU14/Dropships/Mohawk")
OUT_PROTOS = os.path.join(ROOT, "Resources/Prototypes/_DarkestHour/Shuttles/Mohawk")
OUT_MAPS = os.path.join(ROOT, "Resources/Maps/_DarkestHour/Shuttles")


class Loader(yaml.SafeLoader):
    pass


Loader.add_multi_constructor("!", lambda loader, suffix, node: None)


def load_yaml(path):
    return yaml.load(open(path, encoding="utf-8"), Loader=Loader)


def newid(n: str) -> str:
    return n.replace("CMUMohawkOmaha", "DHMohawk").replace("CMUMohawk", "DHMohawk")


def fixpath(p: str) -> str:
    if p.startswith("CMU14/"):
        return "_" + p
    if p.startswith("/Textures/CMU14/"):
        return "/Textures/_CMU14/" + p[len("/Textures/CMU14/") :]
    if p.startswith("Textures/CMU14/"):
        return "Textures/_CMU14/" + p[len("Textures/CMU14/") :]
    return p


def parents_of(x):
    p = x.get("parent")
    if p is None:
        return []
    return p if isinstance(p, list) else [p]


def chain(defs, i):
    out = [i]
    x = defs.get(i)
    if not x:
        return out
    for p in parents_of(x):
        out += chain(defs, p)
    return out


def merge_map(a, b):
    r = dict(a)
    for k, v in b.items():
        if isinstance(v, dict) and isinstance(r.get(k), dict):
            r[k] = merge_map(r[k], v)
        else:
            r[k] = v
    return r


def resolve(defs, i):
    x = defs.get(i, {})
    comps = {}
    for p in parents_of(x):
        for t, c in resolve(defs, p).items():
            comps[t] = merge_map(comps[t], c) if t in comps else dict(c)
    for c in x.get("components", []) or []:
        t = c["type"]
        c2 = {k: v for k, v in c.items() if k != "type"}
        comps[t] = merge_map(comps[t], c2) if t in comps else c2
    return comps


def own(defs, n, t):
    for c in defs.get(n, {}).get("components", []) or []:
        if c["type"] == t:
            return c
    return None


def load_defs():
    defs = {}
    for fn in os.listdir(SRC_PROTOS):
        if not fn.endswith(".yml"):
            continue
        data = load_yaml(os.path.join(SRC_PROTOS, fn))
        items = data if isinstance(data, list) else [data]
        for d in items:
            if isinstance(d, dict) and d.get("type") == "entity" and "id" in d:
                defs[d["id"]] = d
    return defs


def sprite_yaml(sp, ind="    ", keepmap=False):
    out = []
    path = sp.get("sprite")
    if path:
        out.append(f"{ind}sprite: {fixpath(path)}")
    for k in ["drawdepth", "offset", "noRot", "snapCardinals", "overrideDir", "enableOverrideDir", "color"]:
        if k in sp:
            v = sp[k]
            if isinstance(v, bool):
                v = "true" if v else "false"
            elif k in ("offset", "color"):
                v = f'"{v}"'
            out.append(f"{ind}{k}: {v}")
    if "layers" in sp:
        out.append(f"{ind}layers:")
        for L in sp["layers"]:
            first = True
            L = {kk: vv for kk, vv in L.items() if keepmap or kk != "map"}
            for k, v in L.items():
                pre = f"{ind}- " if first else f"{ind}  "
                first = False
                if k == "sprite":
                    v = fixpath(v)
                if isinstance(v, bool):
                    v = "true" if v else "false"
                elif isinstance(v, list):
                    v = "[ " + ", ".join(f'"{x}"' for x in v) + " ]"
                elif k == "state":
                    v = f'"{v}"'
                out.append(f"{pre}{k}: {v}")
    elif "state" in sp:
        out.append(f'{ind}state: "{sp["state"]}"')
    return out


def name_of(defs, n):
    for c in chain(defs, n):
        x = defs.get(c, {})
        if "name" in x:
            return x["name"]
    return "dropship fitting"


def copy_tree(src, dst):
    if os.path.isdir(dst):
        shutil.rmtree(dst)
    shutil.copytree(src, dst)


def copy_rsi(src, dst, states):
    os.makedirs(dst, exist_ok=True)
    meta = json.load(open(src + "/meta.json"))
    meta["states"] = [s for s in meta["states"] if s["name"] in states]
    meta["copyright"] = meta.get("copyright", "") + " Via RussianCM (CMU-14)."
    json.dump(meta, open(dst + "/meta.json", "w"), indent=4, ensure_ascii=False)
    for s in states:
        shutil.copy(f"{src}/{s}.png", f"{dst}/{s}.png")


def grid_tiles(doc):
    tm = doc["tilemap"]
    grid = [e for p in doc["entities"] for e in p["entities"] if e["uid"] == 1][0]
    tiles = {}
    for c in grid["components"]:
        if c["type"] != "MapGrid":
            continue
        for ch in c["chunks"].values():
            cx, cy = map(int, ch["ind"].split(","))
            b = base64.b64decode(ch["tiles"])
            n = len(b) // 256
            for i in range(256):
                t = struct.unpack_from("<i", b, i * n)[0]
                if t:
                    tiles[(cx * 16 + i % 16, cy * 16 + i // 16)] = tm[t]
    return tiles


def placements(doc):
    out = []
    for p in doc["entities"]:
        for e in p["entities"]:
            for c in e["components"]:
                if c["type"] == "Transform" and c.get("parent") == 1 and "pos" in c:
                    x, y = map(float, c["pos"].split(","))
                    rot = float(str(c.get("rot", "0 rad")).split()[0])
                    out.append((p["proto"], x, y, rot))
    return out


def chunks(cells):
    by = {}
    for (x, y), t in cells.items():
        by.setdefault((x // 16, y // 16), {})[(x % 16, y % 16)] = t
    res = []
    for (cx, cy), c in sorted(by.items()):
        data = bytearray()
        for i in range(256):
            data += struct.pack("<iBBB", c.get((i % 16, i // 16), 0), 0, 0, 0)
        res.append((cx, cy, base64.b64encode(bytes(data)).decode()))
    return res


def write_grid(path, name, cells, ents):
    L = [
        "meta:",
        "  format: 7",
        "  category: Grid",
        "  engineVersion: 264.0.0",
        "  forkId: ''",
        "  forkVersion: ''",
        "  time: '2026-12-17T00:00:00'",
        "  entityCount: ENTITY_COUNT",
        "maps: []",
        "grids:",
        "- 1",
        "orphans:",
        "- 1",
        "nullspace: []",
        "tilemap:",
        "  0: Space",
        "  1: DHMohawkTileInvisible",
        "entities:",
        "- proto: ''",
        "  entities:",
        "  - uid: 1",
        "    components:",
        "    - type: MetaData",
        f"      name: {name}",
        "    - type: Transform",
        "      parent: invalid",
        "    - type: MapGrid",
        "      canSplit: false",
        "      chunks:",
    ]
    for cx, cy, data in chunks(cells):
        L += [f"        {cx},{cy}:", f"          ind: {cx},{cy}", f"          tiles: {data}", "          version: 7"]
    L += [
        "    - type: Broadphase",
        "    - type: Physics",
        "      bodyType: Dynamic",
        "      fixedRotation: false",
        "    - type: Fixtures",
        "      fixtures: {}",
    ]
    groups = {}
    for proto, x, y, rot in ents:
        groups.setdefault(proto, []).append((x, y, rot))
    uid = 2
    for proto in sorted(groups):
        L += [f"- proto: {proto}", "  entities:"]
        for x, y, rot in groups[proto]:
            L += [f"  - uid: {uid}", "    components:", "    - type: Transform"]
            if rot:
                L.append(f"      rot: {rot!r} rad")
            L += [f"      pos: {x},{y}", "      parent: 1"]
            uid += 1
    L.append("...")
    open(path, "w", encoding="utf-8", newline="\n").write("\n".join(L).replace("ENTITY_COUNT", str(uid - 1)) + "\n")
    print(os.path.relpath(path, ROOT), "tiles", len(cells), "ents", uid - 1)


def classify(defs, n):
    ch = chain(defs, n)
    joined = " ".join(ch)
    if n in ("CMULifeSupportVent", "CMUMohawkRampMarker") or "CMUMohawkInternalModule" in joined:
        return "drop"
    if n == "RMCTinyFan":
        return ("replace", "AtmosDeviceFanTiny")
    if n == "WarpPoint":
        return ("replace", "WarpPoint")
    if n in ("AU14DropshipRadioSet", "AU14VehicleRadioSet"):
        return ("replace", "DHFieldPhoneEmpireDropship")
    if "CMComputerDropshipNavigation" in joined:
        return "nav"
    if "CMBaseWallInvincible" in joined:
        return "wall"
    if "CMUMohawkControl" in joined or "CMUMohawkRampControl" in joined or "CMUMohawkHatch" in joined:
        return "control"
    if "CMUMohawkDecoration" in joined:
        return "deco"
    if "CMSeatPilot" in joined:
        return "pilot"
    if "CMSeatPassenger" in joined:
        return "seat"
    if "CMUMohawkLight" in joined or "CMUMohawkDoubleLight" in joined:
        return "light"
    if "CMUMohawkDoor" in joined:
        return "door"
    if "CMUMohawkRampRailing" in joined:
        return "railing"
    if any(x in joined for x in ("CMUMohawkCamera", "CMUMohawkIntercom", "CMUMohawkMedicalCabinet")):
        return "wallmount"
    if any(x in joined for x in ("CMComputerDropship", "RMCOverwatchConsole", "CMUMohawkMapTable", "CMUMohawkWeaponsRack")):
        return "machine"
    raise Exception(f"unclassified {n} chain={ch}")


BASE = {
    "wall": "DHMohawkBulkheadBase",
    "deco": "DHMohawkHullBase",
    "control": "DHMohawkControlBase",
    "seat": "DHMohawkSeatBase",
    "pilot": "DHMohawkSeatBase",
    "light": "DHMohawkLightBase",
    "door": "DHMohawkDoorBase",
    "railing": "DHMohawkRailingBase",
    "wallmount": "DHMohawkWallmountBase",
    "machine": "DHMohawkMachineBase",
    "nav": "DHMohawkFlightConsoleBase",
}


def write_base():
    os.makedirs(OUT_PROTOS, exist_ok=True)
    text = open(os.path.join(ROOT, "Resources/Prototypes/_DarkestHour/Shuttles/Midway/base.yml"), encoding="utf-8").read()
    text = text.replace("Мидуэй", "Мохок").replace("Midway", "Mohawk").replace("DHMidway", "DHMohawk")
    text = text.replace("turf/midway/", "turf/omaha/").replace("machinery/midway/", "machinery/omaha/")
    # Keep Midway door audio path (shared).
    text = text.replace(
        "# Челнок «Мохок»",
        "# Челнок «Мохок» (корпус CMU Omaha класса Mohawk; продукт — выбор Mohawk vs Midway)",
        1,
    )
    open(os.path.join(OUT_PROTOS, "base.yml"), "w", encoding="utf-8", newline="\n").write(text)
    print("base.yml")


def write_tiles(tile_ids):
    lines = [
        "# Плитка пола «Мохока» (CMU Omaha / CM-SS13, CC-BY-SA-3.0).",
        "",
        "- type: tile",
        "  abstract: true",
        "  parent: CMTileBaseUnpryable",
        "  id: DHMohawkTileBase",
        "  name: tiles-dh-mohawk-floor",
        "",
        "- type: tile",
        "  parent: DHMohawkTileBase",
        "  id: DHMohawkTileInvisible",
        "  name: tiles-dh-mohawk-hull",
        "  sprite: /Textures/_CMU14/Dropships/Mohawk/tiles/invisible.png",
        "",
    ]
    for tid in sorted(tile_ids):
        h = tid.replace("CMUMohawkTile", "")
        src = os.path.join(SRC_TEX, "tiles", f"{tid}.png")
        dst = os.path.join(OUT_TEX, "tiles", f"{tid}.png")
        if os.path.exists(src):
            shutil.copy(src, dst)
        name = "tiles-dh-mohawk-floor"
        if "ramp" in tid.lower():
            name = "tiles-dh-mohawk-ramp"
        lines += [
            "- type: tile",
            "  parent: DHMohawkTileBase",
            f"  id: DHMohawkTile{h}",
            f"  name: {name}",
            f"  sprite: /Textures/_CMU14/Dropships/Mohawk/tiles/{tid}.png",
            "",
        ]
    open(os.path.join(OUT_PROTOS, "tiles.yml"), "w", encoding="utf-8", newline="\n").write("\n".join(lines))
    print("tiles.yml", len(tile_ids))


def write_parts(defs, need, kinds):
    out = [
        "# Сгенерировано Tools/_DarkestHour/mohawk/port.py из CMU Omaha (класс Mohawk).",
        "# Корпус продукта называется Mohawk (выбор vs Midway).",
        "",
    ]
    for n in need:
        k = kinds[n]
        if not isinstance(k, str) or k == "drop":
            continue
        nid = newid(n)
        out.append("- type: entity")
        out.append(f"  parent: {BASE[k]}")
        out.append(f"  id: {nid}")
        nm = name_of(defs, n)
        if k in ("wall", "deco", "door", "control", "machine", "wallmount", "seat", "pilot"):
            out.append(f"  name: {nm}")
        out.append("  components:")
        sp = resolve(defs, n).get("Sprite") if k not in ("wall", "deco") else (own(defs, n, "Sprite") or resolve(defs, n).get("Sprite"))
        if not sp:
            sp = {"sprite": "CMU14/Dropships/Mohawk/obj/structures/machinery/omaha/misc.rsi", "state": "blank"}
        sp = dict(sp)
        if k in ("seat", "pilot"):
            # Keep command_chair if present.
            state = "passenger_chair"
            for layer in sp.get("layers") or []:
                if layer.get("state") == "command_chair":
                    state = "command_chair"
                    break
            sp["layers"] = [{"state": state, "map": ["seat"]}]
            sp.pop("state", None)
        if k == "light":
            sp["layers"] = [{"state": "bptube1", "map": ["enum.PoweredLightLayers.Base"]}]
            sp.pop("state", None)
        if k == "door":
            # Door visuals live on DHMohawkDoorBase; keep only if sprite differs.
            pass
        out.append("  - type: Sprite")
        out += sprite_yaml(sp, keepmap=k in ("light", "door", "seat", "pilot"))
        if k == "wall":
            ic = own(defs, n, "Icon")
            oc = own(defs, n, "Occluder")
            if ic:
                out.append("  - type: Icon")
                out.append(f"    sprite: {fixpath(ic['sprite'])}")
                out.append(f'    state: "{ic["state"]}"')
            if oc is not None and oc.get("enabled") is False:
                out.append("  - type: Occluder")
                out.append("    enabled: false")
        if k == "light":
            pl = resolve(defs, n).get("PointLight") or {"offset": "0,0"}
            out.append("  - type: PointLight")
            out.append(f'    offset: "{pl.get("offset", "0,0")}"')
        if k == "machine":
            if "map" in str(sp).lower() or "omaha_map" in str(sp):
                bounds = "-0.45,-0.45,0.45,1.45"
                fx = resolve(defs, n).get("Fixtures") or {}
                try:
                    shape = ((fx.get("fixtures") or {}).get("fix1") or {}).get("shape") or {}
                    if isinstance(shape, dict) and shape.get("bounds"):
                        bounds = shape["bounds"]
                except Exception:
                    pass
                out.append("  - type: Fixtures")
                out.append("    fixtures:")
                out.append("      fix1:")
                out.append("        shape:")
                out.append("          !type:PhysShapeAabb")
                out.append(f'          bounds: "{bounds}"')
                out.append("        density: 60")
                out.append("        mask: [ MachineMask ]")
                out.append("        layer: [ MidImpassable, LowImpassable ]")
        if k == "seat" and any(
            (layer.get("state") == "command_chair") for layer in (sp.get("layers") or [])
        ):
            # Omaha RSI has no command_chair_buckled — keep the same frame when buckled.
            out.append("  - type: GenericVisualizer")
            out.append("    visuals:")
            out.append("      enum.StrapVisuals.State:")
            out.append("        seat:")
            out.append("          True: { state: command_chair }")
            out.append("          False: { state: command_chair }")
        out.append("")
    open(os.path.join(OUT_PROTOS, "parts.yml"), "w", encoding="utf-8", newline="\n").write("\n".join(out))
    print("parts.yml entities", sum(1 for n in need if isinstance(kinds[n], str) and kinds[n] != "drop"))


def convert_cabin(defs, kinds):
    src = os.path.join(SRC_MAPS, "omaha.yml")
    txt = open(src, encoding="utf-8").read()
    head, body = txt.split("entities:\n", 1)
    head = re.sub(r"CMUMohawkTile([0-9a-f]+)", r"DHMohawkTile\1", head)
    head = head.replace("CMShuttleTileInvisible", "DHMohawkTileInvisible")
    head = head.replace("name: Omaha", "name: Mohawk").replace("name: omaha", "name: Mohawk")
    blocks = re.split(r"(?m)^(?=- proto: )", body)
    out = []
    count = 0
    maxuid = 0
    for b in blocks:
        if not b.strip():
            continue
        m = re.match(r"- proto: (.*)\n", b)
        proto = m.group(1).strip()
        if b.rstrip().endswith("..."):
            b = b.rstrip()[:-3].rstrip() + "\n"
        for u in re.findall(r"uid: (\d+)", b):
            maxuid = max(maxuid, int(u))
        if proto == "''":
            lines = b.split("\n")
            res = []
            skip = False
            for l in lines:
                mm = re.match(r"    - type: (\w+)", l)
                if mm:
                    skip = mm.group(1) in ("Dropship", "MultiDeckDropship", "ShipFaction", "MohawkMechanisms")
                if not skip:
                    res.append(l)
            out.append("\n".join(res))
            count += 1
            continue
        k = kinds[proto]
        if k == "drop":
            continue
        new = k[1] if isinstance(k, tuple) else newid(proto)
        b = b.replace(f"- proto: {proto}\n", f"- proto: {new}\n", 1)
        count += len(re.findall(r"(?m)^  - uid: ", b))
        out.append(b)
    # Empire field phone + ramp entries + roof ladder (same pattern as Midway).
    extras = [
        ("DHFieldPhoneEmpireDropship", "0.5,-3.5", None),
        ("DHCommsRelayPortableEmpireFolded", "0.5,-2.5", None),
    ]
    for x in (-0.5, 0.5, 1.5):
        extras.append(("DHMohawkRampEntryDown", f"{x},-4.5", None))
    extras.append(("DHMohawkRoofLadderBottom", "1.5,7.5", None))
    for p, pos, rot in extras:
        maxuid += 1
        count += 1
        block = f"- proto: {p}\n  entities:\n  - uid: {maxuid}\n    components:\n    - type: Transform\n"
        if rot:
            block += f"      rot: {rot}\n"
        block += f"      parent: 1\n      pos: {pos}\n"
        out.append(block)
    res = head + "entities:\n" + "".join(x if x.endswith("\n") else x + "\n" for x in out) + "...\n"
    res = re.sub(r"entityCount: \d+", f"entityCount: {count}", res)
    open(os.path.join(OUT_MAPS, "mohawk.yml"), "w", encoding="utf-8", newline="\n").write(res)
    print("mohawk.yml entities", count)


def write_decks_yml():
    text = open(os.path.join(ROOT, "Resources/Prototypes/_DarkestHour/Shuttles/Midway/decks.yml"), encoding="utf-8").read()
    # Drop shared DHLandingZoneField (already in Midway decks); keep ladders from that section.
    before, _, after = text.partition("\n# --- Посадка вне ЗП ---")
    ladders = ""
    if after:
        # Keep only the roof-ladder block from the Midway file.
        m = re.search(r"\n# --- Лестница на крышу[\s\S]*", after)
        if m:
            ladders = m.group(0)
    text = before + ladders
    text = text.replace("Мидуэй", "Мохок").replace("Midway", "Mohawk").replace("DHMidway", "DHMohawk")
    text = text.replace("turf/midway/", "turf/omaha/").replace("machinery/midway/", "machinery/omaha/")
    text = text.replace("midway_underside.yml", "mohawk_underside.yml").replace("midway_roof.yml", "mohawk_roof.yml")
    open(os.path.join(OUT_PROTOS, "decks.yml"), "w", encoding="utf-8", newline="\n").write(text)
    print("decks.yml")


def write_underside_and_roof():
    lower = load_yaml(os.path.join(SRC_MAPS, "omaha_lower.yml"))
    lower_map = {
        "CMUMohawkOmahaOmaha31238b6790": "DHMohawkLandingGearFront",
        "CMUMohawkOmahaOmaha90e6a6eecd": "DHMohawkLandingGearRear",
        "CMUMohawkOmahaOmahaf9cf16aed6": "DHMohawkGearHatchFront",
        "CMUMohawkOmahaOmaha4684f400da": "DHMohawkGearHatchRear",
        "CMUMohawkOmahaOmahaadc494a4b5": "DHMohawkBelly",
        "CMUMohawkOmahaRampBulkhead": "DHMohawkRampBulkhead",
        "CMUMohawkOmahaOmahaAft12a1798b10": "DHMohawkRampControlOutside",
    }
    for n in range(4, 13):
        lower_map[f"CMUMohawkOmahaLoweredRamp{n}"] = f"DHMohawkRampLowered{n}"

    under_ents, under_cells = [], {}
    for proto, x, y, rot in placements(lower):
        if proto not in lower_map:
            continue
        new = lower_map[proto]
        under_ents.append((new, x, y, rot))
        if new.startswith(("DHMohawkRamp", "DHMohawkLandingGear")):
            under_cells[(math.floor(x), math.floor(y))] = 1
    for x in (-0.5, 0.5, 1.5):
        under_ents.append(("DHMohawkRampEntryUp", x, -3.5, 0.0))
    write_grid(os.path.join(OUT_MAPS, "mohawk_underside.yml"), "Mohawk underside", under_cells, under_ents)

    copy_rsi(
        SRC_TEX + "/obj/structures/machinery/omaha/misc_96x96.rsi",
        OUT_TEX + "/obj/structures/machinery/omaha/misc_96x96.rsi",
        ["landing_gear", "gear_hatch"],
    )
    copy_rsi(SRC_TEX + "/turf/omaha/belly.rsi", OUT_TEX + "/turf/omaha/belly.rsi", ["belly"])

    upper = load_yaml(os.path.join(SRC_MAPS, "omaha_upper.yml"))
    roof = grid_tiles(upper)
    xs = [x for x, _ in roof]
    ys = [y for _, y in roof]
    x0, x1, y0, y1 = min(xs), max(xs), min(ys), max(ys)
    W, H = (x1 - x0 + 1) * 32, (y1 - y0 + 1) * 32
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    for (x, y), tile in roof.items():
        path = os.path.join(SRC_TEX, "tiles", f"{tile}.png")
        if not os.path.exists(path):
            # Some roof tiles may only exist under tiles/ without extension quirks.
            raise FileNotFoundError(path)
        im = Image.open(path).convert("RGBA").crop((0, 0, 32, 32))
        img.alpha_composite(im, ((x - x0) * 32, (y1 - y) * 32))
    rsi = OUT_TEX + "/turf/omaha/roof.rsi"
    os.makedirs(rsi, exist_ok=True)
    img.save(rsi + "/roof.png")
    json.dump(
        {
            "version": 1,
            "license": "CC-BY-SA-3.0",
            "copyright": "CM-SS13 contributors via CMU-14 / RussianCM. Assembled for The Darkest Hour Mohawk (Omaha hull).",
            "size": {"x": W, "y": H},
            "states": [{"name": "roof"}],
        },
        open(rsi + "/meta.json", "w"),
        indent=4,
    )
    # Patch decks roof sprite path (Midway copy used turf/omaha/roof.rsi already after replace).
    cx, cy = (x0 + x1 + 1) / 2, (y0 + y1 + 1) / 2
    roof_ents = [("DHMohawkRoofArt", cx, cy, 0.0), ("DHMohawkRoofLadderTop", 1.5, 7.5, 0.0)]
    write_grid(os.path.join(OUT_MAPS, "mohawk_roof.yml"), "Mohawk roof", {k: 1 for k in roof}, roof_ents)
    print("roof", W, "x", H, "center", cx, cy)


def preview(map_name, out_png):
    """Simple floor+sprite preview (tiles + wall/hull sprites)."""
    R = os.path.join(ROOT, "Resources/")
    d = load_yaml(os.path.join(OUT_MAPS, f"{map_name}.yml"))
    protos = {}
    for f in ("base.yml", "parts.yml", "decks.yml"):
        data = load_yaml(os.path.join(OUT_PROTOS, f))
        for e in data or []:
            if isinstance(e, dict) and "id" in e:
                protos[e["id"]] = e
    tilesyml = {t["id"]: t for t in load_yaml(os.path.join(OUT_PROTOS, "tiles.yml")) if "id" in t}
    tm = d["tilemap"]
    grid = [e for p in d["entities"] for e in p["entities"] if e["uid"] == 1][0]
    tiles = {}
    for c in grid["components"]:
        if c["type"] == "MapGrid":
            for ch in c["chunks"].values():
                cx, cy = map(int, ch["ind"].split(","))
                b = base64.b64decode(ch["tiles"])
                n = len(b) // 256
                for i in range(256):
                    t = struct.unpack_from("<i", b, i * n)[0]
                    if t:
                        tiles[(cx * 16 + i % 16, cy * 16 + i // 16)] = tm[t]
    x0 = min(k[0] for k in tiles) - 2
    x1 = max(k[0] for k in tiles) + 3
    y0 = min(k[1] for k in tiles) - 2
    y1 = max(k[1] for k in tiles) + 3
    W = (x1 - x0) * 32
    H = (y1 - y0) * 32
    img = Image.new("RGBA", (W, H), (18, 22, 28, 255))

    def px(x, y):
        return int((x - x0) * 32), int((y1 - y) * 32)

    for (x, y), t in tiles.items():
        if t not in tilesyml or "Invisible" in t:
            continue
        path = tilesyml[t]["sprite"]
        if path.startswith("/"):
            path = path[1:]
        im = Image.open(os.path.join(R, path)).convert("RGBA").crop((0, 0, 32, 32))
        X, Y = px(x, y + 1)
        img.alpha_composite(im, (X, Y))

    def comp(pid, typ):
        e = protos.get(pid)
        out = {}
        while e:
            for c in e.get("components", []) or []:
                if c["type"] == typ:
                    out.update({k: v for k, v in c.items() if k != "type"})
            e = protos.get(e.get("parent"))
        return out

    items = []
    for p in d["entities"]:
        sp = comp(p["proto"], "Sprite")
        if not sp:
            continue
        for e in p["entities"]:
            for c in e["components"]:
                if c["type"] == "Transform" and c.get("parent") == 1:
                    x, y = map(float, c["pos"].split(","))
                    rot = float(str(c.get("rot", "0 rad")).split()[0])
                    items.append((x, y, rot, sp))
    for x, y, rot, sp in items:
        base = sp.get("sprite")
        ox, oy = map(float, str(sp.get("offset", "0,0")).split(","))
        for l in sp.get("layers") or [{"state": sp.get("state")}]:
            if l.get("visible") is False:
                continue
            s = l.get("sprite", base)
            st = l.get("state")
            if not s or not st:
                continue
            meta_path = os.path.join(R, "Textures", s, "meta.json")
            if not os.path.exists(meta_path):
                continue
            meta = json.load(open(meta_path))
            sw, sh = meta["size"]["x"], meta["size"]["y"]
            # Skip huge belly/roof art in cabin preview.
            if sw > 128 or sh > 128:
                continue
            png = os.path.join(R, "Textures", s, f"{st}.png")
            if not os.path.exists(png):
                continue
            im = Image.open(png).convert("RGBA")
            dirs = next((q.get("directions", 1) for q in meta["states"] if q["name"] == st), 1)
            di = 0
            if dirs >= 4:
                a = round(rot / (math.pi / 2)) % 4
                di = {0: 0, 1: 2, 2: 1, 3: 3}[a]
            cols = max(1, im.width // sw)
            fx = (di % cols) * sw
            fy = (di // cols) * sh
            fr = im.crop((fx, fy, fx + sw, fy + sh))
            X = int((x + ox - x0) * 32 - sw / 2)
            Y = int((y1 - (y + oy)) * 32 - sh / 2)
            if X >= -sw and Y >= -sh and X < W and Y < H:
                img.alpha_composite(fr, (max(0, X), max(0, Y)))
    img.save(out_png)
    print("preview", out_png, W, H)
    return (x1 - x0 - 5 + 1, y1 - y0 - 5 + 1)  # rough; real bbox computed elsewhere


def footprint(map_path):
    d = load_yaml(map_path)
    tiles = grid_tiles(d)
    xs = [x for x, _ in tiles]
    ys = [y for _, y in tiles]
    return {
        "filled": len(tiles),
        "min": (min(xs), min(ys)),
        "max": (max(xs), max(ys)),
        "size": (max(xs) - min(xs) + 1, max(ys) - min(ys) + 1),
    }


def main():
    assert os.path.isdir(SRC_MAPS), SRC_MAPS
    assert os.path.isdir(SRC_PROTOS), SRC_PROTOS

    print("copy omaha textures…")
    copy_tree(os.path.join(SRC_TEX, "turf/omaha"), os.path.join(OUT_TEX, "turf/omaha"))
    copy_tree(
        os.path.join(SRC_TEX, "obj/structures/machinery/omaha"),
        os.path.join(OUT_TEX, "obj/structures/machinery/omaha"),
    )
    # Ensure invisible tile exists.
    inv = os.path.join(OUT_TEX, "tiles/invisible.png")
    if not os.path.exists(inv):
        shutil.copy(os.path.join(SRC_TEX, "tiles/invisible.png"), inv)

    defs = load_defs()
    print("defs", len(defs))
    cabin = load_yaml(os.path.join(SRC_MAPS, "omaha.yml"))
    need = sorted({p["proto"] for p in cabin["entities"] if p.get("proto") and p["proto"] not in ("''", "")})
    kinds = {n: classify(defs, n) for n in need}
    print("kinds", Counter(k if isinstance(k, str) else "replace" for k in kinds.values()))

    tile_ids = sorted({v for v in cabin["tilemap"].values() if v.startswith("CMUMohawkTile")})
    write_base()
    write_tiles(tile_ids)
    write_parts(defs, need, kinds)
    convert_cabin(defs, kinds)
    write_decks_yml()
    write_underside_and_roof()

    fp = {
        "mohawk_cabin": footprint(os.path.join(OUT_MAPS, "mohawk.yml")),
        "midway_cabin": footprint(os.path.join(OUT_MAPS, "midway.yml")),
    }
    json.dump(fp, open(os.path.join(os.path.dirname(__file__), "footprint.json"), "w"), indent=2)
    print("footprint", fp)

    prev = os.path.join(os.path.dirname(__file__), "preview_mohawk.png")
    try:
        preview("mohawk", prev)
    except Exception as e:
        print("preview failed:", e)


if __name__ == "__main__":
    main()
