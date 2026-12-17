"""Surface (ground-to-orbit) battery RSI = slate recolor of Imperial sheets.

Distinct from ONC colonial grey: darker concrete/steel for planetary PKO batteries.
Calibres match planetary anti-orbit (400 light / 700 heavy) on IG silhouettes.

Run from repo root::

    python3 Tools/_DarkestHour/destroyer/build_surface_battery_rsi.py
"""
from __future__ import annotations

import json
import os

import numpy as np
from PIL import Image

ROOT = "Resources/Textures/_DarkestHour/Structures/HeavyGuns"
MEDIA = "/cursor/stores/bc-3d9201c7-a773-4196-8995-8cea85d383d9/media/surface-battery"

IMP_HEAVY = f"{ROOT}/space_turret_medium.rsi"
IMP_LIGHT = f"{ROOT}/space_turret_light.rsi"

BAT_HEAVY = f"{ROOT}/space_turret_surface_heavy.rsi"
BAT_LIGHT = f"{ROOT}/space_turret_surface_light.rsi"

# Dark slate / bunker concrete (warm-dark, not ONC cool grey).
SLATE = np.array(
    [
        [28, 26, 24],
        [48, 46, 42],
        [72, 68, 62],
        [98, 92, 84],
        [124, 116, 106],
        [148, 140, 128],
    ],
    dtype=np.float64,
)

STEEL_DARK = np.array(
    [
        [14, 14, 14],
        [26, 26, 26],
        [40, 40, 38],
        [54, 52, 48],
    ],
    dtype=np.float64,
)


def ramp_pick(ramp: np.ndarray, t: float) -> np.ndarray:
    t = float(np.clip(t, 0.0, 1.0))
    x = t * (len(ramp) - 1)
    i = int(np.floor(x))
    j = min(i + 1, len(ramp) - 1)
    f = x - i
    return ramp[i] * (1 - f) + ramp[j] * f


def recolor(img: Image.Image) -> Image.Image:
    a = np.array(img.convert("RGBA"), dtype=np.float64)
    rgb = a[:, :, :3]
    alpha = a[:, :, 3]
    out = a.copy()

    opaque = alpha > 10
    if not np.any(opaque):
        return img

    lum = 0.299 * rgb[:, :, 0] + 0.587 * rgb[:, :, 1] + 0.114 * rgb[:, :, 2]
    cmax = rgb.max(axis=2)
    cmin = rgb.min(axis=2)
    sat = cmax - cmin

    accent = opaque & (rgb[:, :, 0] > rgb[:, :, 1] + 30) & (rgb[:, :, 0] > rgb[:, :, 2] + 30) & (sat > 40)
    dark = opaque & ~accent & (lum < 70)
    hull = opaque & ~accent & ~dark

    if np.any(dark):
        t = np.clip(lum[dark] / 70.0, 0, 1)
        for idx, ti in zip(np.argwhere(dark), t):
            y, x = idx
            out[y, x, :3] = ramp_pick(STEEL_DARK, float(ti))

    if np.any(hull):
        t = np.clip((lum[hull] - 40.0) / 200.0, 0, 1)
        for (y, x), ti in zip(np.argwhere(hull), t):
            out[y, x, :3] = ramp_pick(SLATE, float(ti))

    # Keep a muted amber status lamp so batteries read as ground emplacements.
    if np.any(accent):
        out[:, :, 0][accent] = np.clip(rgb[:, :, 0][accent] * 0.75 + 40, 0, 255)
        out[:, :, 1][accent] = np.clip(rgb[:, :, 1][accent] * 0.55 + 20, 0, 255)
        out[:, :, 2][accent] = np.clip(rgb[:, :, 2][accent] * 0.25, 0, 255)

    out[:, :, 3] = alpha
    return Image.fromarray(np.clip(out, 0, 255).astype(np.uint8), "RGBA")


def write_rsi(src_rsi: str, dst_rsi: str, size: int, copyright: str) -> Image.Image:
    os.makedirs(dst_rsi, exist_ok=True)
    sheet = recolor(Image.open(os.path.join(src_rsi, "turret.png")))
    assert sheet.size == (size * 2, size * 2), (sheet.size, size)
    sheet.save(os.path.join(dst_rsi, "turret.png"))
    meta = {
        "version": 1,
        "license": "CC-BY-SA-3.0",
        "copyright": copyright,
        "size": {"x": size, "y": size},
        "states": [{"name": "turret", "directions": 4}],
    }
    with open(os.path.join(dst_rsi, "meta.json"), "w", encoding="utf-8") as f:
        json.dump(meta, f, indent=4)
        f.write("\n")
    print("wrote", dst_rsi, sheet.size)
    return sheet


def preview(name: str, sheet: Image.Image, size: int) -> None:
    os.makedirs(MEDIA, exist_ok=True)
    sheet.crop((0, 0, size, size)).save(f"{MEDIA}/{name}-south.png")
    sheet.save(f"{MEDIA}/{name}-sheet.png")
    print("preview", f"{MEDIA}/{name}-{{south,sheet}}.png")


def main() -> None:
    heavy = write_rsi(
        IMP_HEAVY,
        BAT_HEAVY,
        208,
        "Surface battery 700 mm twin: slate recolor of Imperial IG-570 for The Darkest Hour",
    )
    preview("space_turret_surface_heavy", heavy, 208)

    light = write_rsi(
        IMP_LIGHT,
        BAT_LIGHT,
        160,
        "Surface battery 400 mm triple: slate recolor of Imperial IG-300 for The Darkest Hour",
    )
    preview("space_turret_surface_light", light, 160)


if __name__ == "__main__":
    main()
