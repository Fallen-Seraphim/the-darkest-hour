"""Kitbash Republic RAO-400 / RAO-700 space turret RSI only.

Matches the good Imperial technique (unflipped railgun barrels seated into the
cupola front; South authored then NEAREST-rotated for North; East/West composed
from matching source dirs). Does **not** touch Imperial IG-570/IG-300 sheets.

Run from repo root::

    python3 Tools/_DarkestHour/destroyer/build_republic_turret_rsi.py
"""
from __future__ import annotations

import json
import os

import numpy as np
from PIL import Image

ROOT = "Resources/Textures/_DarkestHour/Structures/HeavyGuns"
SPP = "Resources/Textures/_RMC14/Structures/Vehicles/spptank.rsi"
MEDIA = "/cursor/stores/bc-3d9201c7-a773-4196-8995-8cea85d383d9/media/siege-turrets"

# Dir index in 2×2 RSI sheet: 0=S, 1=N, 2=E, 3=W
# "Front" unit vector in image space ( +Y down ).
FRONT = {
    0: (0, 1),   # South
    1: (0, -1),  # North
    2: (1, 0),   # East
    3: (-1, 0),  # West
}
# Lateral unit (right relative to facing).
RIGHT = {
    0: (1, 0),
    1: (-1, 0),
    2: (0, 1),
    3: (0, -1),
}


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


def strip_stub(hull: Image.Image, di: int, from_depth: int = 80) -> Image.Image:
    """Erase the single stub barrel protruding toward the facing direction."""
    a = np.array(hull)
    h, w = a.shape[:2]
    fx, fy = FRONT[di]
    # Walk from the rim inward along the facing axis and clear a tapering strip.
    if di == 0:  # South — clear bottom
        for y in range(from_depth, h):
            half = 8 + (y - from_depth) // 3
            a[y, max(0, w // 2 - half) : min(w, w // 2 + half + 1), 3] = 0
    elif di == 1:  # North — clear top
        for y in range(0, h - from_depth):
            half = 8 + (h - from_depth - 1 - y) // 3
            a[y, max(0, w // 2 - half) : min(w, w // 2 + half + 1), 3] = 0
    elif di == 2:  # East — clear right
        for x in range(from_depth, w):
            half = 8 + (x - from_depth) // 3
            a[max(0, h // 2 - half) : min(h, h // 2 + half + 1), x, 3] = 0
    else:  # West — clear left
        for x in range(0, w - from_depth):
            half = 8 + (w - from_depth - 1 - x) // 3
            a[max(0, h // 2 - half) : min(h, h // 2 + half + 1), x, 3] = 0
    return Image.fromarray(a)


def rail_crop(rail: Image.Image) -> Image.Image:
    a = np.array(rail)
    ys, xs = np.where(a[:, :, 3] > 10)
    return rail.crop((int(xs.min()), int(ys.min()), int(xs.max()) + 1, int(ys.max()) + 1))


def mount_plate(length: int, thickness: int, di: int) -> Image.Image:
    """Dark seat; long axis perpendicular to facing."""
    if di in (0, 1):
        w, h = length, thickness
    else:
        w, h = thickness, length
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    a = np.array(img)
    for y in range(h):
        for x in range(w):
            edge = x == 0 or y == 0 or x == w - 1 or y == h - 1
            a[y, x] = (30, 32, 36, 255) if edge else (48, 52, 58, 255)
    return Image.fromarray(a)


def paste(canvas: Image.Image, sprite: Image.Image, cx: float, cy: float) -> None:
    x = int(round(cx - sprite.size[0] / 2))
    y = int(round(cy - sprite.size[1] / 2))
    canvas.alpha_composite(sprite, (x, y))


def build_dir(
    size: int,
    hull: Image.Image,
    rail: Image.Image,
    di: int,
    barrels: int,
    hull_scale: float,
    barrel_scale: float,
    spacing: float,
    stub_depth: int = 78,
) -> Image.Image:
    hull_s = strip_stub(hull, di, from_depth=stub_depth)
    hs = max(8, int(round(128 * hull_scale)))
    hull_r = hull_s.resize((hs, hs), Image.NEAREST)

    # Native rail[di] already faces the correct way — do not re-rotate.
    crop = rail_crop(rail)
    bw = max(4, int(round(crop.size[0] * barrel_scale)))
    bh = max(8, int(round(crop.size[1] * barrel_scale)))
    barrel = crop.resize((bw, bh), Image.NEAREST)

    canvas = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    # Nudge hull slightly away from facing so barrels have room.
    fx, fy = FRONT[di]
    rx, ry = RIGHT[di]
    hull_cx = size / 2 - fx * size * 0.06
    hull_cy = size / 2 - fy * size * 0.06
    paste(canvas, hull_r, hull_cx, hull_cy)

    # Cupola front cut: stub_depth from the rear of the 128px hull sprite.
    # After scale, offset from hull center toward facing ≈ (stub_depth - 64) * scale.
    front_offset = (stub_depth - 64) * (hs / 128.0)
    front_cx = hull_cx + fx * front_offset
    front_cy = hull_cy + fy * front_offset

    # Barrel length along facing / thickness across.
    along_len = bh if di in (0, 1) else bw
    across = bw if di in (0, 1) else bh
    plate_len = spacing * (barrels - 1) + across + 10
    plate_th = max(6, along_len // 9)
    plate = mount_plate(int(plate_len), int(plate_th), di)
    # Seat plate into the hull front.
    plate_cx = front_cx - fx * plate_th * 0.35
    plate_cy = front_cy - fy * plate_th * 0.35
    paste(canvas, plate, plate_cx, plate_cy)

    # Barrel center: roots in plate, tips toward facing (~35% of length past plate).
    along = along_len * 0.35
    barrel_cx0 = plate_cx + fx * along
    barrel_cy0 = plate_cy + fy * along

    if barrels == 2:
        laterals = [-spacing / 2, spacing / 2]
    elif barrels == 3:
        laterals = [-spacing, 0, spacing]
    else:
        laterals = [0]

    for lat in laterals:
        paste(canvas, barrel, barrel_cx0 + rx * lat, barrel_cy0 + ry * lat)

    # Re-cover with cupola body (everything except the cleared stub zone) so
    # barrels emerge from under the front lip.
    cover = np.array(hull_r)
    if di == 0:
        keep = int(stub_depth * (hs / 128.0)) - 2
        cover[max(0, keep) :, :, 3] = 0
    elif di == 1:
        keep = hs - int(stub_depth * (hs / 128.0)) + 2
        cover[: max(0, keep), :, 3] = 0
    elif di == 2:
        keep = int(stub_depth * (hs / 128.0)) - 2
        cover[:, max(0, keep) :, 3] = 0
    else:
        keep = hs - int(stub_depth * (hs / 128.0)) + 2
        cover[:, : max(0, keep), 3] = 0
    paste(canvas, Image.fromarray(cover), hull_cx, hull_cy)

    return canvas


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


def build_variant(size: int, barrels: int, hull_scale: float, barrel_scale: float, spacing: float,
                  hulls: list[Image.Image], rails: list[Image.Image]) -> tuple[Image.Image, Image.Image]:
    # South authored carefully; North = rotate South (matches good Imperial).
    south = build_dir(size, hulls[0], rails[0], 0, barrels, hull_scale, barrel_scale, spacing)
    north = south.rotate(180, resample=Image.NEAREST)
    # East / West from matching source dirs (not rotates — same as good Imperial).
    east = build_dir(size, hulls[2], rails[2], 2, barrels, hull_scale, barrel_scale, spacing)
    west = build_dir(size, hulls[3], rails[3], 3, barrels, hull_scale, barrel_scale, spacing)
    sheet = compose_2x2([south, north, east, west], size)
    return south, sheet


def main() -> None:
    hulls = split_2x2(f"{SPP}/tank_turret_0.png")
    rails = split_2x2(f"{SPP}/railgun_0.png")

    # RAO-700 twin (heavy) — same footprint as IG-570
    rh_s, rh_sheet = build_variant(208, 2, 1.48, 2.35, 34, hulls, rails)
    save_rsi(
        f"{ROOT}/space_turret_republic_heavy.rsi",
        208,
        rh_sheet,
        "RAO-700 twin: Republic spptank turret + railgun barrels kitbash for The Darkest Hour (Siege)",
    )
    preview("space_turret_republic_heavy", rh_s, rh_sheet)

    # RAO-400 twin (light)
    rl_s, rl_sheet = build_variant(168, 2, 1.18, 1.9, 26, hulls, rails)
    save_rsi(
        f"{ROOT}/space_turret_republic_light.rsi",
        168,
        rl_sheet,
        "RAO-400 twin: Republic spptank turret + railgun barrels kitbash for The Darkest Hour (Siege)",
    )
    preview("space_turret_republic_light", rl_s, rl_sheet)


if __name__ == "__main__":
    main()
