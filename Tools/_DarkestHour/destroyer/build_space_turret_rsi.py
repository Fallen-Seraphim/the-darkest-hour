"""Kitbash Imperial + Republic space turret RSI (wytank/spptank hull + railgun barrels).

South is authored carefully; N/E/W are NEAREST rotations of South (no per-dir drift).
Run from repo root::

    python3 Tools/_DarkestHour/destroyer/build_space_turret_rsi.py
"""
from __future__ import annotations

import json
import os

import numpy as np
from PIL import Image

ROOT = "Resources/Textures/_DarkestHour/Structures/HeavyGuns"
WY = "Resources/Textures/_RMC14/Structures/Vehicles/wytank.rsi"
SPP = "Resources/Textures/_RMC14/Structures/Vehicles/spptank.rsi"
MEDIA = "/cursor/stores/bc-3d9201c7-a773-4196-8995-8cea85d383d9/media/siege-turrets"


def split_2x2(path: str, cell: int = 128) -> list[Image.Image]:
    img = Image.open(path).convert("RGBA")
    assert img.size == (cell * 2, cell * 2), (path, img.size)
    return [
        img.crop((0, 0, cell, cell)),
        img.crop((cell, 0, cell * 2, cell)),
        img.crop((0, cell, cell, cell * 2)),
        img.crop((cell, cell, cell * 2, cell * 2)),
    ]


def compose_2x2(dirs: list[Image.Image], size: int) -> Image.Image:
    sheet = Image.new("RGBA", (size * 2, size * 2), (0, 0, 0, 0))
    for d, (x, y) in zip(dirs, [(0, 0), (size, 0), (0, size), (size, size)]):
        sheet.paste(d, (x, y))
    return sheet


def strip_stub_south(hull: Image.Image, from_y: int = 80) -> Image.Image:
    """Erase the single stub barrel protruding south (down) from the cupola."""
    a = np.array(hull)
    h, w = a.shape[:2]
    cx = w // 2
    for y in range(from_y, h):
        # widen slightly with depth so the whole stub disappears
        half = 10 + (y - from_y) // 4
        a[y, max(0, cx - half) : min(w, cx + half + 1), 3] = 0
    return Image.fromarray(a)


def rail_barrel_south(rail_south: Image.Image) -> Image.Image:
    """Crop railgun content and orient muzzle toward south (down)."""
    a = np.array(rail_south)
    ys, xs = np.where(a[:, :, 3] > 10)
    crop = rail_south.crop((int(xs.min()), int(ys.min()), int(xs.max()) + 1, int(ys.max()) + 1))
    # Source south frame draws muzzle toward -Y (up); flip so muzzle faces south.
    return crop.transpose(Image.FLIP_TOP_BOTTOM)


def paste(canvas: Image.Image, sprite: Image.Image, cx: int, cy: int) -> None:
    x = int(cx - sprite.size[0] / 2)
    y = int(cy - sprite.size[1] / 2)
    canvas.alpha_composite(sprite, (x, y))


def mount_plate(width: int, height: int) -> Image.Image:
    """Small dark seat under the barrels so they read as fixed to the hull."""
    img = Image.new("RGBA", (width, height), (0, 0, 0, 0))
    a = np.array(img)
    for y in range(height):
        for x in range(width):
            edge = x == 0 or y == 0 or x == width - 1 or y == height - 1
            a[y, x] = (28, 30, 34, 255) if edge else (42, 46, 52, 255)
    return Image.fromarray(a)


def build_south(
    size: int,
    hull_south: Image.Image,
    rail_south: Image.Image,
    barrels: int,
    hull_scale: float,
    barrel_scale: float,
    spacing: int,
    stub_y: int = 80,
) -> Image.Image:
    hull = strip_stub_south(hull_south, from_y=stub_y)
    hs = max(8, int(round(128 * hull_scale)))
    hull_s = hull.resize((hs, hs), Image.NEAREST)

    barrel = rail_barrel_south(rail_south)
    bw = max(4, int(round(barrel.size[0] * barrel_scale)))
    bh = max(8, int(round(barrel.size[1] * barrel_scale)))
    barrel_s = barrel.resize((bw, bh), Image.NEAREST)

    canvas = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    # Hull slightly above center so barrels have room to the south.
    hull_cx = size / 2
    hull_cy = size / 2 - size * 0.08
    paste(canvas, hull_s, hull_cx, hull_cy)

    # Front of stripped cupola (stub cut line), in canvas space.
    front_y = hull_cy - hs / 2 + stub_y * (hs / 128.0)
    plate_w = spacing * (barrels - 1) + bw + 10
    plate_h = max(7, bh // 9)
    plate = mount_plate(plate_w, plate_h)
    # Seat the plate *into* the hull front so barrels read as growing out of the cupola.
    plate_cy = front_y - plate_h * 0.55
    paste(canvas, plate, hull_cx, plate_cy)

    # Barrel roots buried in the plate/hull; muzzles extend south.
    barrel_cy = plate_cy + bh * 0.28
    if barrels == 2:
        xs = [hull_cx - spacing / 2, hull_cx + spacing / 2]
    elif barrels == 3:
        xs = [hull_cx - spacing, hull_cx, hull_cx + spacing]
    else:
        xs = [hull_cx]

    for x in xs:
        paste(canvas, barrel_s, x, barrel_cy)

    # Re-paste the rear/sides of the hull over the barrel roots so the cupola
    # visually owns the mount (barrels emerge from under the front lip).
    hull_mask = np.array(hull_s)
    # Keep only the upper ~stub_y portion (cupola body, not the cleared stub zone).
    keep_h = int(stub_y * (hs / 128.0)) - 2
    if keep_h > 0:
        top = Image.fromarray(hull_mask)
        # Clear everything south of keep_h so only the cupola body re-covers roots.
        a = np.array(top)
        a[keep_h:, :, 3] = 0
        top = Image.fromarray(a)
        paste(canvas, top, hull_cx, hull_cy)

    return canvas


def dirs_from_south(south: Image.Image) -> list[Image.Image]:
    # SS14 2×2: S, N, E, W — rotate NEAREST from south.
    return [
        south,
        south.rotate(180, resample=Image.NEAREST),
        south.rotate(-90, resample=Image.NEAREST),  # CW → East
        south.rotate(90, resample=Image.NEAREST),  # CCW → West
    ]


def save_rsi(path: str, size: int, sheet: Image.Image, copyright: str) -> None:
    os.makedirs(path, exist_ok=True)
    sheet.save(f"{path}/turret.png")
    meta = {
        "version": 1,
        "license": "CC-BY-SA-3.0",
        "copyright": copyright,
        "size": {"x": size, "y": size},
        "states": [{"name": "turret", "directions": 4}],
    }
    with open(f"{path}/meta.json", "w", encoding="utf-8") as f:
        json.dump(meta, f, indent=4)
        f.write("\n")
    print("wrote", path, sheet.size)


def preview(name: str, south: Image.Image, sheet: Image.Image) -> None:
    os.makedirs(MEDIA, exist_ok=True)
    south.save(f"{MEDIA}/{name}-south.png")
    sheet.save(f"{MEDIA}/{name}-sheet.png")
    print("preview", name)


def main() -> None:
    wy = split_2x2(f"{WY}/tank_turret_0.png")
    spp = split_2x2(f"{SPP}/tank_turret_0.png")
    rail = split_2x2(f"{SPP}/railgun_0.png")

    # Imperial IG-570 twin (medium) — larger
    med_s = build_south(208, wy[0], rail[0], barrels=2, hull_scale=1.48, barrel_scale=2.35, spacing=34, stub_y=80)
    med_sheet = compose_2x2(dirs_from_south(med_s), 208)
    save_rsi(
        f"{ROOT}/space_turret_medium.rsi",
        208,
        med_sheet,
        "IG-570 twin (208px): Imperial wytank turret hull + Republic spptank railgun barrels, kitbashed for The Darkest Hour (Siege S3)",
    )
    preview("space_turret_medium", med_s, med_sheet)

    # Imperial IG-300 triple (light)
    light_s = build_south(160, wy[0], rail[0], barrels=3, hull_scale=1.12, barrel_scale=1.75, spacing=20, stub_y=80)
    light_sheet = compose_2x2(dirs_from_south(light_s), 160)
    save_rsi(
        f"{ROOT}/space_turret_light.rsi",
        160,
        light_sheet,
        "IG-300 triple (160px): Imperial wytank turret hull + Republic spptank railgun barrels, kitbashed for The Darkest Hour (Siege S3)",
    )
    preview("space_turret_light", light_s, light_sheet)

    # Republic RAO-700 twin (heavy)
    rh_s = build_south(208, spp[0], rail[0], barrels=2, hull_scale=1.48, barrel_scale=2.35, spacing=34, stub_y=78)
    rh_sheet = compose_2x2(dirs_from_south(rh_s), 208)
    save_rsi(
        f"{ROOT}/space_turret_republic_heavy.rsi",
        208,
        rh_sheet,
        "RAO-700 twin: Republic spptank turret + railgun barrels kitbash for The Darkest Hour (Siege)",
    )
    preview("space_turret_republic_heavy", rh_s, rh_sheet)

    # Republic RAO-400 twin (light)
    rl_s = build_south(168, spp[0], rail[0], barrels=2, hull_scale=1.18, barrel_scale=1.9, spacing=26, stub_y=78)
    rl_sheet = compose_2x2(dirs_from_south(rl_s), 168)
    save_rsi(
        f"{ROOT}/space_turret_republic_light.rsi",
        168,
        rl_sheet,
        "RAO-400 twin: Republic spptank turret + railgun barrels kitbash for The Darkest Hour (Siege)",
    )
    preview("space_turret_republic_light", rl_s, rl_sheet)


if __name__ == "__main__":
    main()
