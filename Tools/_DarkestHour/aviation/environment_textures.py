#!/usr/bin/env python3
"""Space / atmosphere hull textures for Imperial aircraft and Midway-class dropship.

Aircraft: regrades existing top-down `base.png` into daylight atmosphere and vacuum space
liveries (`base` / `base_space`). Dropship: draws a compact exterior overview RSI used on the
tactical map and as a hangar reference.

Run from repo root:
  python3 Tools/_DarkestHour/aviation/environment_textures.py
"""
from __future__ import annotations

import json
import os
from pathlib import Path

from PIL import Image, ImageDraw, ImageEnhance, ImageFilter

ROOT = Path(__file__).resolve().parents[3]
AIRCRAFT = [
    ROOT / "Resources/Textures/_DarkestHour/Vehicles/Aircraft/attack_aircraft.rsi",
    ROOT / "Resources/Textures/_DarkestHour/Vehicles/Aircraft/fighter_aircraft.rsi",
    ROOT / "Resources/Textures/_DarkestHour/Vehicles/Aircraft/heavy_fighter_aircraft.rsi",
]
DROPSHIP = ROOT / "Resources/Textures/_DarkestHour/Vehicles/Dropship/exterior.rsi"
PREVIEW = Path(
    os.environ.get(
        "DH_AVIATION_PREVIEW",
        "/cursor/stores/bc-3d9201c7-a773-4196-8995-8cea85d383d9/media/aviation-textures",
    )
)


def ensure_state(meta_path: Path, name: str) -> None:
    meta = json.loads(meta_path.read_text())
    states = meta.setdefault("states", [])
    if not any(s.get("name") == name for s in states):
        # Insert base_space right after base when possible.
        idx = next((i for i, s in enumerate(states) if s.get("name") == "base"), None)
        entry = {"name": name}
        if idx is None:
            states.append(entry)
        else:
            states.insert(idx + 1, entry)
    meta_path.write_text(json.dumps(meta, indent=4) + "\n")


def grade_atmosphere(src: Image.Image) -> Image.Image:
    """Warm daylight panels, slight haze — atmospheric flight / low pass."""
    im = src.convert("RGBA")
    rgb = im.convert("RGB")
    rgb = ImageEnhance.Color(rgb).enhance(1.08)
    rgb = ImageEnhance.Contrast(rgb).enhance(1.06)
    rgb = ImageEnhance.Brightness(rgb).enhance(1.04)
    # Warm sun wash.
    wash = Image.new("RGB", rgb.size, (255, 214, 170))
    rgb = Image.blend(rgb, wash, 0.07)
    out = rgb.convert("RGBA")
    out.putalpha(im.split()[3])
    # Soft underside shadow for ground-plane read.
    shadow = Image.new("RGBA", out.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(shadow)
    a = out.split()[3]
    bbox = a.getbbox()
    if bbox:
        x0, y0, x1, y1 = bbox
        d.ellipse([x0 + 6, y1 - 10, x1 - 6, y1 + 6], fill=(20, 24, 30, 55))
    shadow = shadow.filter(ImageFilter.GaussianBlur(3))
    composed = Image.alpha_composite(shadow, out)
    return composed


def grade_space(src: Image.Image) -> Image.Image:
    """Cold vacuum livery: higher contrast, specular glints, engine glow."""
    im = src.convert("RGBA")
    rgb = im.convert("RGB")
    rgb = ImageEnhance.Color(rgb).enhance(0.72)
    rgb = ImageEnhance.Contrast(rgb).enhance(1.22)
    rgb = ImageEnhance.Brightness(rgb).enhance(0.92)
    cold = Image.new("RGB", rgb.size, (140, 170, 210))
    rgb = Image.blend(rgb, cold, 0.12)
    out = rgb.convert("RGBA")
    alpha = im.split()[3]
    out.putalpha(alpha)

    # Specular rim + thruster bloom sampled from opaque hull pixels.
    glow = Image.new("RGBA", out.size, (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow)
    w, h = out.size
    # Rear thruster glow (nose is +Y / up in these sprites).
    for r, col in ((18, (90, 170, 255, 40)), (10, (160, 220, 255, 70)), (4, (230, 245, 255, 110))):
        gd.ellipse([w // 2 - r, h - 28 - r // 2, w // 2 + r, h - 10 + r // 2], fill=col)
    # Leading-edge specular streak.
    for y in range(h):
        for x in range(w):
            if alpha.getpixel((x, y)) < 200:
                continue
            # Brighten north-west facing edge samples.
            if x + 1 < w and y > 0 and alpha.getpixel((x + 1, y - 1)) < 40:
                cur = out.getpixel((x, y))
                out.putpixel(
                    (x, y),
                    (
                        min(255, cur[0] + 48),
                        min(255, cur[1] + 52),
                        min(255, cur[2] + 58),
                        cur[3],
                    ),
                )
    glow = glow.filter(ImageFilter.GaussianBlur(2))
    return Image.alpha_composite(out, glow)


def draw_dropship(kind: str) -> Image.Image:
    """Top-down Midway-style dropship silhouette (nose up)."""
    s = 192
    im = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    space = kind == "space"
    if space:
        hull, hull_l, hull_d, edge, accent, glass, glow = (
            (58, 66, 78, 255),
            (88, 100, 118, 255),
            (36, 42, 52, 255),
            (16, 18, 22, 255),
            (170, 200, 230, 255),
            (40, 70, 100, 220),
            (120, 190, 255, 255),
        )
    else:
        hull, hull_l, hull_d, edge, accent, glass, glow = (
            (92, 86, 78, 255),
            (122, 114, 102, 255),
            (60, 56, 50, 255),
            (28, 26, 24, 255),
            (201, 162, 39, 255),
            (70, 110, 130, 220),
            (255, 170, 80, 255),
        )

    # Wings / sponsons
    d.polygon([(28, 70), (70, 58), (122, 58), (164, 70), (164, 108), (122, 118), (70, 118), (28, 108)], fill=hull)
    d.polygon([(28, 70), (70, 58), (70, 68), (28, 78)], fill=hull_l)
    d.polygon([(164, 70), (122, 58), (122, 68), (164, 78)], fill=hull_l)
    # Fuselage
    d.rounded_rectangle([78, 36, 114, 158], radius=10, fill=hull_l, outline=edge, width=1)
    d.polygon([(86, 30), (106, 30), (114, 48), (78, 48)], fill=hull)
    # Cockpit glass
    d.ellipse([88, 40, 104, 58], fill=glass)
    # Cargo bay doors
    d.rectangle([84, 90, 108, 130], fill=hull_d, outline=edge)
    d.line([(96, 92), (96, 128)], fill=edge)
    # Engines
    for x0 in (34, 146):
        d.rounded_rectangle([x0, 78, x0 + 18, 132], radius=6, fill=hull_d, outline=edge)
        d.ellipse([x0 + 3, 126, x0 + 15, 140], fill=(10, 10, 12, 255))
        if space:
            d.ellipse([x0 + 5, 132, x0 + 13, 148], fill=(*glow[:3], 90))
        else:
            d.ellipse([x0 + 5, 132, x0 + 13, 146], fill=(*glow[:3], 70))
    # Markings
    d.rectangle([82, 72, 110, 76], fill=accent)
    d.rectangle([82, 78, 110, 80], fill=edge if not space else (220, 230, 240, 255))
    # Outline pass
    outline = Image.new("RGBA", im.size, (0, 0, 0, 0))
    a = im.split()[3]
    od = ImageDraw.Draw(outline)
    for y in range(s):
        for x in range(s):
            if a.getpixel((x, y)) == 0 and any(
                0 <= x + dx < s and 0 <= y + dy < s and a.getpixel((x + dx, y + dy)) > 0
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))
            ):
                od.point((x, y), fill=edge)
    outline.alpha_composite(im)
    if space:
        bloom = Image.new("RGBA", im.size, (0, 0, 0, 0))
        bd = ImageDraw.Draw(bloom)
        for x0 in (40, 152):
            bd.ellipse([x0 - 8, 128, x0 + 16, 156], fill=(100, 180, 255, 45))
        bloom = bloom.filter(ImageFilter.GaussianBlur(3))
        outline = Image.alpha_composite(outline, bloom)
    else:
        # Soft ground contact shadow
        sh = Image.new("RGBA", im.size, (0, 0, 0, 0))
        ImageDraw.Draw(sh).ellipse([48, 150, 144, 168], fill=(20, 18, 14, 50))
        sh = sh.filter(ImageFilter.GaussianBlur(2))
        outline = Image.alpha_composite(sh, outline)
    return outline


def write_dropship() -> list[Path]:
    DROPSHIP.mkdir(parents=True, exist_ok=True)
    paths = []
    for name in ("atmosphere", "space"):
        img = draw_dropship(name)
        path = DROPSHIP / f"{name}.png"
        img.save(path)
        paths.append(path)
    meta = {
        "version": 1,
        "license": "CC-BY-SA-3.0",
        "copyright": "Drawn for The Darkest Hour (2026-12-11): Midway-class dropship exterior, atmosphere and space liveries.",
        "size": {"x": 192, "y": 192},
        "states": [{"name": "atmosphere"}, {"name": "space"}],
    }
    (DROPSHIP / "meta.json").write_text(json.dumps(meta, indent=4) + "\n")
    return paths


def process_aircraft(rsi: Path) -> list[Path]:
    base = rsi / "base.png"
    if not base.exists():
        raise SystemExit(f"missing {base}")
    # Prefer untouched master for idempotent re-runs (not committed).
    master = rsi / "base_master.png"
    if not master.exists():
        Image.open(base).convert("RGBA").save(master)
    src = Image.open(master).convert("RGBA")

    atmo = grade_atmosphere(src)
    space = grade_space(src)
    atmo_path = rsi / "base.png"
    space_path = rsi / "base_space.png"
    atmo.save(atmo_path)
    space.save(space_path)
    ensure_state(rsi / "meta.json", "base_space")
    return [atmo_path, space_path]


def write_previews(aircraft_paths: list[Path], dropship_paths: list[Path]) -> list[Path]:
    PREVIEW.mkdir(parents=True, exist_ok=True)
    written: list[Path] = []
    for path in aircraft_paths + dropship_paths:
        dest = PREVIEW / f"{path.parent.name}-{path.stem}.png"
        Image.open(path).save(dest)
        written.append(dest)

    # Contact sheet
    sheets = []
    for rsi in AIRCRAFT:
        for stem in ("base", "base_space"):
            sheets.append(Image.open(rsi / f"{stem}.png").convert("RGBA"))
    for stem in ("atmosphere", "space"):
        sheets.append(Image.open(DROPSHIP / f"{stem}.png").convert("RGBA"))

    cell = 160
    cols = 4
    rows = (len(sheets) + cols - 1) // cols
    sheet = Image.new("RGBA", (cols * cell, rows * cell), (18, 20, 24, 255))
    for i, im in enumerate(sheets):
        x, y = (i % cols) * cell, (i // cols) * cell
        fitted = im.copy()
        fitted.thumbnail((cell - 8, cell - 8))
        ox = x + (cell - fitted.width) // 2
        oy = y + (cell - fitted.height) // 2
        sheet.alpha_composite(fitted, (ox, oy))
    contact = PREVIEW / "aviation-textures-contact.png"
    sheet.save(contact)
    written.append(contact)
    return written


def main() -> None:
    aircraft_out: list[Path] = []
    for rsi in AIRCRAFT:
        aircraft_out.extend(process_aircraft(rsi))
    dropship_out = write_dropship()
    previews = write_previews(aircraft_out, dropship_out)
    print("aircraft:")
    for p in aircraft_out:
        print(" ", p)
    print("dropship:")
    for p in dropship_out:
        print(" ", p)
    print("previews:")
    for p in previews:
        print(" ", p)


if __name__ == "__main__":
    main()
