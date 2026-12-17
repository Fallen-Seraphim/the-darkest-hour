"""ONC space turret RSI = grey recolor of Imperial IG-570/IG-300 sheets.

Keeps silhouette/barrels identical; shifts hull into colonial ONC flat grey
(flag-grey palette). Does not modify Imperial RSI.

Run from repo root::

    python3 Tools/_DarkestHour/destroyer/build_onc_turret_rsi.py
"""
from __future__ import annotations

import json
import os

import numpy as np
from PIL import Image

ROOT = "Resources/Textures/_DarkestHour/Structures/HeavyGuns"
MEDIA = "/cursor/stores/bc-3d9201c7-a773-4196-8995-8cea85d383d9/media/onc-turrets"

IMP_HEAVY = f"{ROOT}/space_turret_medium.rsi"
IMP_LIGHT = f"{ROOT}/space_turret_light.rsi"

ONC_HEAVY = f"{ROOT}/space_turret_onc_medium.rsi"
ONC_LIGHT = f"{ROOT}/space_turret_onc_light.rsi"

# Flat colonial grey (ONC flag / Prodigy gear — cool mid greys).
GREY = np.array(
    [
        [42, 44, 48],
        [68, 72, 78],
        [96, 100, 108],
        [124, 128, 136],
        [152, 156, 164],
        [180, 184, 190],
    ],
    dtype=np.float64,
)

STEEL_DARK = np.array(
    [
        [16, 16, 18],
        [28, 28, 32],
        [42, 44, 48],
        [56, 58, 64],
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

    # Soften Imperial red accents into cool grey markers (ONC, no Imp yellow/red).
    accent = opaque & (sat > 35) & ((rgb[:, :, 0] > rgb[:, :, 1] + 20) | (rgb[:, :, 1] > rgb[:, :, 2] + 25))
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
            out[y, x, :3] = ramp_pick(GREY, float(ti))

    if np.any(accent):
        t = np.clip(lum[accent] / 220.0, 0, 1)
        for (y, x), ti in zip(np.argwhere(accent), t):
            out[y, x, :3] = ramp_pick(GREY, float(0.35 + 0.45 * ti))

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
        ONC_HEAVY,
        208,
        "ONC OGC-570 twin: grey recolor of Imperial IG-570 space turret for The Darkest Hour",
    )
    preview("space_turret_onc_medium", heavy, 208)

    light = write_rsi(
        IMP_LIGHT,
        ONC_LIGHT,
        160,
        "ONC OGC-300 triple: grey recolor of Imperial IG-300 space turret for The Darkest Hour",
    )
    preview("space_turret_onc_light", light, 160)


if __name__ == "__main__":
    main()
