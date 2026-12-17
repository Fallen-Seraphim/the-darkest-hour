"""Atmosphere-layer sky (DHSky): soft dusk gradient + two scrolling cloud layers.

Looks: cool dusty blue aloft → peach mid → warm horizon gold; wispy cirrus far,
softer banked haze near. No neon / purple. Seamless tiles for parallax.

Also used on ops-zone / mapped planet surfaces (synced with hover atmosphere).

Run from the repository root:  python3 Tools/_DarkestHour/sky/build.py
Optional: --preview-dir DIR  writes overview + uniquely named plates.
"""
from __future__ import annotations

import argparse
import math
import os
import random
from datetime import datetime, timezone
from PIL import Image, ImageDraw, ImageFilter

OUT = "Resources/Textures/_DarkestHour/Parallaxes"
SIZE = 512


def lerp(a, b, t):
    return a + (b - a) * t


def lerp3(c0, c1, t):
    return tuple(int(lerp(c0[i], c1[i], t)) for i in range(3))


def seamless(draw_fn, blur, seed, clear=(255, 255, 255, 0)):
    """Draw on a 3x3 tiled canvas, blur, crop centre — result tiles without seams."""
    rnd = random.Random(seed)
    big = Image.new("RGBA", (SIZE * 3, SIZE * 3), clear)
    d = ImageDraw.Draw(big)
    shapes = draw_fn(rnd)
    for ox in (0, SIZE, SIZE * 2):
        for oy in (0, SIZE, SIZE * 2):
            for (x0, y0, x1, y1), color in shapes:
                d.ellipse((x0 + ox, y0 + oy, x1 + ox, y1 + oy), fill=color)
    big = big.filter(ImageFilter.GaussianBlur(blur))
    return big.crop((SIZE, SIZE, SIZE * 2, SIZE * 2))


def dusk_base():
    """Vertical dusk gradient: dusty blue → peach → horizon gold (ops-zone atmo look)."""
    top = (118, 148, 186)       # dusty denim
    mid = (186, 168, 158)       # soft peach-grey
    bottom = (214, 148, 92)     # warm horizon
    glow = (236, 178, 110)      # soft gold pocket
    im = Image.new("RGB", (SIZE, SIZE))
    px = im.load()
    for y in range(SIZE):
        t = y / (SIZE - 1)
        if t < 0.45:
            c = lerp3(top, mid, t / 0.45)
        else:
            c = lerp3(mid, bottom, (t - 0.45) / 0.55)
        # slight horizontal warm bias toward lower-right (sun below horizon)
        for x in range(SIZE):
            hx = (x / (SIZE - 1) - 0.35) ** 2
            hy = max(0.0, (t - 0.55) / 0.45)
            warm = hy * (1.0 - min(1.0, hx * 1.8)) * 0.35
            r = int(lerp(c[0], glow[0], warm))
            g = int(lerp(c[1], glow[1], warm))
            b = int(lerp(c[2], glow[2], warm * 0.85))
            # very soft grain so the plate is not flat plastic
            n = ((x * 37 + y * 17) % 13) - 6
            px[x, y] = (
                max(0, min(255, r + n // 3)),
                max(0, min(255, g + n // 4)),
                max(0, min(255, b + n // 5)),
            )
    # soft high haze bands
    haze = seamless(high_haze, 36, 41, clear=(200, 190, 180, 0))
    out = im.convert("RGBA")
    out.alpha_composite(haze)
    return out


def high_haze(rnd):
    shapes = []
    for _ in range(90):
        x, y = rnd.uniform(0, SIZE), rnd.uniform(0, SIZE)
        r = rnd.uniform(40, 130)
        tone = rnd.choice([(210, 200, 195), (190, 185, 195), (220, 205, 185)])
        shapes.append(((x - r, y - r * 0.35, x + r, y + r * 0.35), tone + (55,)))
    return shapes


def cirrus(count, stretch, alpha):
    """Wispy streak clouds (far layer)."""

    def fn(rnd):
        shapes = []
        for _ in range(count):
            cx, cy = rnd.uniform(0, SIZE), rnd.uniform(0, SIZE)
            angle = rnd.uniform(-0.35, 0.35)
            for _ in range(rnd.randint(8, 16)):
                r = rnd.uniform(8, 28)
                dx = rnd.uniform(-stretch, stretch)
                dy = rnd.uniform(-r * 0.4, r * 0.4) + dx * angle
                shade = rnd.randint(228, 248)
                a = int(alpha * rnd.uniform(0.55, 1.0))
                shapes.append(
                    (
                        (cx + dx - r * 1.8, cy + dy - r * 0.35, cx + dx + r * 1.8, cy + dy + r * 0.35),
                        (shade, shade - 2, shade - 8, a),
                    )
                )
        return shapes

    return fn


def bank_clouds(count, rmin, rmax, alpha):
    """Softer horizontal cloud banks (near layer)."""

    def fn(rnd):
        shapes = []
        for _ in range(count):
            cx, cy = rnd.uniform(0, SIZE), rnd.uniform(0, SIZE)
            for _ in range(rnd.randint(6, 12)):
                r = rnd.uniform(rmin, rmax)
                x = cx + rnd.uniform(-rmax * 1.8, rmax * 1.8)
                y = cy + rnd.uniform(-rmax * 0.45, rmax * 0.45)
                # warmer near horizon tones
                warm = rnd.random()
                if warm > 0.65:
                    color = (250, 228, 200, alpha)
                else:
                    shade = rnd.randint(232, 250)
                    color = (shade, shade - 4, shade - 12, alpha)
                shapes.append(((x - r, y - r * 0.45, x + r, y + r * 0.45), color))
        return shapes

    return fn


def write_previews(preview_dir: str, base: Image.Image, far: Image.Image, near: Image.Image):
    os.makedirs(preview_dir, exist_ok=True)
    stamp = datetime.now(timezone.utc).strftime("%Y%m%d-%H%M%S")
    # composite: base + far + near (how DHSky layers stack)
    comp = base.copy()
    comp.alpha_composite(far)
    comp.alpha_composite(near)
    overview = os.path.join(preview_dir, "atmosphere-clouds-overview.png")
    unique = os.path.join(preview_dir, f"atmosphere-clouds-v2-dusk-ops-{stamp}.png")
    # side strip: base | far | near | composite
    strip = Image.new("RGBA", (SIZE * 4 + 24, SIZE + 16), (24, 22, 20, 255))
    for i, im in enumerate([base, far, near, comp]):
        strip.paste(im, (8 + i * (SIZE + 4), 8), im if im.mode == "RGBA" else None)
    strip.save(overview)
    # uniquely named full composite plate
    plate = Image.new("RGBA", (SIZE + 48, SIZE + 96), (28, 26, 24, 255))
    plate.paste(comp, (24, 24), comp)
    d = ImageDraw.Draw(plate)
    d.text((24, SIZE + 36), "DHSky v2 — ops-zone dusk atmosphere", fill=(220, 210, 195, 255))
    d.text((24, SIZE + 56), stamp + " UTC", fill=(160, 150, 140, 255))
    plate.save(unique)
    # also save layer solos with unique names
    base.save(os.path.join(preview_dir, f"atmosphere-sky-base-v2-{stamp}.png"))
    far.save(os.path.join(preview_dir, f"atmosphere-clouds-far-v2-{stamp}.png"))
    near.save(os.path.join(preview_dir, f"atmosphere-clouds-near-v2-{stamp}.png"))
    print("previews:", overview, unique)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument(
        "--preview-dir",
        default=None,
        help="Optional directory for overview + uniquely named preview plates",
    )
    args = parser.parse_args()

    os.makedirs(OUT, exist_ok=True)

    base = dusk_base()
    far = seamless(cirrus(14, 70, 100), 7, 11)
    near = seamless(bank_clouds(7, 28, 70, 155), 11, 23)

    base_path = os.path.join(OUT, "sky_desert_base.png")
    far_path = os.path.join(OUT, "sky_desert_clouds_far.png")
    near_path = os.path.join(OUT, "sky_desert_clouds_near.png")
    base.save(base_path)
    far.save(far_path)
    near.save(near_path)

    with open(os.path.join(OUT, "attributions.yml"), "w", encoding="utf-8") as f:
        f.write(
            '- files: ["sky_desert_base.png", "sky_desert_clouds_far.png", "sky_desert_clouds_near.png"]\n'
            '  license: "CC-BY-SA-3.0"\n'
            '  copyright: "Made for The Darkest Hour (Tools/_DarkestHour/sky/build.py) — dusk ops-zone atmosphere v2"\n'
            '  source: "https://github.com/SecondFallenSeraphim/the-darkest-hour"\n'
        )

    if args.preview_dir:
        write_previews(args.preview_dir, base, far, near)

    print("wrote", base_path, far_path, near_path)


if __name__ == "__main__":
    main()
