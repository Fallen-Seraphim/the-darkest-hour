"""Kitbash Republic RAO-400 / RAO-700 space turret RSI from spptank hull + railgun.

SS14 4-dir states are a 2×2 sheet (South/North / East/West). Run from repo root::

    python3 Tools/_DarkestHour/destroyer/build_republic_turret_rsi.py
"""
from __future__ import annotations

import json
import os

from PIL import Image

ROOT = "Resources/Textures/_DarkestHour/Structures/HeavyGuns"
SPP = "Resources/Textures/_RMC14/Structures/Vehicles/spptank.rsi"


def split_2x2(path: str, cell: int) -> list[Image.Image]:
    img = Image.open(path).convert("RGBA")
    assert img.size == (cell * 2, cell * 2), (path, img.size, cell)
    order = [(0, 0), (cell, 0), (0, cell), (cell, cell)]
    return [img.crop((x, y, x + cell, y + cell)) for x, y in order]


def compose_2x2(dirs: list[Image.Image], size: int) -> Image.Image:
    sheet = Image.new("RGBA", (size * 2, size * 2), (0, 0, 0, 0))
    positions = [(0, 0), (size, 0), (0, size), (size, size)]
    for d, (x, y) in zip(dirs, positions):
        sheet.paste(d, (x, y))
    return sheet


def scale_nearest(img: Image.Image, size: int) -> Image.Image:
    return img.resize((size, size), Image.NEAREST)


def paste_center(canvas: Image.Image, sprite: Image.Image, ox: int = 0, oy: int = 0) -> None:
    cx = canvas.size[0] // 2 + ox - sprite.size[0] // 2
    cy = canvas.size[1] // 2 + oy - sprite.size[1] // 2
    canvas.alpha_composite(sprite, (cx, cy))


def build(size: int, barrels: int, hull_px: int, barrel_px: int, offsets: list[tuple[int, int]],
          hull: list[Image.Image], rail: list[Image.Image]) -> Image.Image:
    out_dirs = []
    for di in range(4):
        cell = Image.new("RGBA", (size, size), (0, 0, 0, 0))
        paste_center(cell, scale_nearest(hull[di], hull_px), 0, size // 16)
        for ox, oy in offsets[:barrels]:
            paste_center(cell, scale_nearest(rail[di], barrel_px), ox, oy)
        out_dirs.append(cell)
    return compose_2x2(out_dirs, size)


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


def main() -> None:
    hull = split_2x2(f"{SPP}/tank_turret_0.png", 128)
    rail = split_2x2(f"{SPP}/railgun_0.png", 128)
    heavy = build(208, 2, 160, 140, [(-30, -48), (30, -48)], hull, rail)
    light = build(168, 2, 128, 112, [(-24, -36), (24, -36)], hull, rail)
    save_rsi(
        f"{ROOT}/space_turret_republic_heavy.rsi",
        208,
        heavy,
        "RAO-700 twin: Republic spptank turret + railgun barrels kitbash for The Darkest Hour (Siege)",
    )
    save_rsi(
        f"{ROOT}/space_turret_republic_light.rsi",
        168,
        light,
        "RAO-400 twin: Republic spptank turret + railgun barrels kitbash for The Darkest Hour (Siege)",
    )


if __name__ == "__main__":
    main()
