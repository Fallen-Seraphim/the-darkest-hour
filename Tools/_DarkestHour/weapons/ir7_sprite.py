#!/usr/bin/env python3
"""IR-7 — Imperial carbine matching user V2 photo IR-17 style.

Black body, white/grey slotted handguard, white cheek rest + optic.
Higher craft density (rails, seams, screws, compensator) while keeping silhouette.

Run from repo root:
  python3 Tools/_DarkestHour/weapons/ir7_sprite.py
"""
import json
import os
import shutil

from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..', '..'))
OUT = os.path.join(ROOT, 'Resources/Textures/_DarkestHour/Objects/Weapons/Guns')
COPY = 'Drawn for The Darkest Hour IR-7 (Ve-Yu / ИТМ, IR-17 photo style)'
LICENSE = 'CC-BY-SA-3.0'

K = (10, 10, 12, 255)
B0 = (24, 24, 28, 255)
B1 = (42, 42, 48, 255)
B2 = (68, 68, 76, 255)
B3 = (96, 96, 106, 255)
W0 = (160, 160, 168, 255)
W1 = (214, 214, 220, 255)
W2 = (240, 240, 244, 255)
Y = (230, 200, 40, 255)
R = (180, 40, 40, 255)
G = (60, 160, 70, 255)


def blank(w=48, h=32):
    return Image.new('RGBA', (w, h), (0, 0, 0, 0))


def put(im, x, y, c):
    if 0 <= x < im.width and 0 <= y < im.height:
        im.putpixel((x, y), c)


def fill(im, x0, y0, x1, y1, c):
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            put(im, x, y, c)


def hline(im, x0, x1, y, c):
    for x in range(x0, x1 + 1):
        put(im, x, y, c)


def vline(im, x, y0, y1, c):
    for y in range(y0, y1 + 1):
        put(im, x, y, c)


def draw_ir7():
    """Detailed IR-17 photo silhouette: white polymer furniture, black steel body."""
    im = blank(48, 32)

    # --- skeleton stock + white cheek ---
    fill(im, 1, 9, 12, 18, B1)
    hline(im, 1, 12, 9, K)
    hline(im, 1, 12, 18, K)
    vline(im, 1, 9, 18, K)
    # white cheek pad
    fill(im, 3, 10, 11, 13, W1)
    fill(im, 3, 10, 11, 11, W2)
    hline(im, 3, 11, 13, W0)
    put(im, 4, 11, W2)
    put(im, 8, 11, B2)  # hinge rivet
    # hollow stock window
    fill(im, 4, 14, 9, 17, (0, 0, 0, 0))
    hline(im, 4, 9, 14, B0)
    vline(im, 4, 14, 17, B0)
    vline(im, 9, 14, 17, B0)
    # butt pad
    fill(im, 1, 10, 2, 17, B0)
    put(im, 1, 11, B2)
    put(im, 1, 16, B2)

    # --- receiver (black steel, stepped) ---
    fill(im, 12, 8, 29, 15, B1)
    fill(im, 13, 9, 28, 10, B3)   # top highlight
    fill(im, 13, 14, 28, 15, B0)  # lower shadow
    hline(im, 12, 29, 8, K)
    hline(im, 12, 29, 15, K)
    vline(im, 12, 8, 15, K)
    vline(im, 29, 8, 15, K)
    # dust cover / ejection seam
    hline(im, 18, 24, 10, B0)
    hline(im, 18, 24, 11, B2)
    put(im, 19, 11, Y)  # bolt indicator
    put(im, 20, 11, Y)
    # fire selector + LEDs
    put(im, 14, 10, R)
    put(im, 15, 10, G)
    # receiver seams / screws
    vline(im, 17, 9, 13, B0)
    vline(im, 25, 9, 13, B0)
    put(im, 13, 14, B3)
    put(im, 24, 14, B3)
    put(im, 28, 10, B3)
    # ochre band (sparse Emp mark)
    hline(im, 26, 28, 12, Y)
    hline(im, 26, 28, 13, (180, 150, 30, 255))

    # --- top rail + white optic ---
    hline(im, 14, 28, 7, B2)
    for x in range(14, 29, 2):
        put(im, x, 7, B3)
    fill(im, 16, 5, 21, 7, W1)
    fill(im, 17, 4, 20, 5, W2)
    hline(im, 16, 21, 7, W0)
    put(im, 18, 5, B0)  # lens
    put(im, 19, 5, B1)
    put(im, 17, 6, B2)  # mount screw

    # --- pistol grip ---
    fill(im, 13, 16, 17, 22, B1)
    fill(im, 14, 16, 16, 21, B2)
    vline(im, 13, 16, 22, K)
    vline(im, 17, 16, 21, K)
    hline(im, 13, 17, 22, K)
    # grip texture
    put(im, 14, 18, B0)
    put(im, 15, 19, B0)
    put(im, 14, 20, B0)
    # trigger guard
    hline(im, 17, 19, 16, B0)
    vline(im, 19, 16, 18, B0)
    put(im, 18, 17, B3)  # trigger

    # --- magazine ---
    fill(im, 20, 16, 24, 24, B0)
    fill(im, 21, 16, 23, 17, B2)
    hline(im, 20, 24, 16, K)
    hline(im, 20, 24, 24, K)
    vline(im, 20, 16, 24, K)
    vline(im, 24, 16, 24, K)
    hline(im, 21, 23, 19, B1)
    hline(im, 21, 23, 21, B1)
    put(im, 22, 23, B2)  # mag base

    # --- white/grey slotted handguard (defining IR-17 photo look) ---
    fill(im, 30, 9, 39, 15, W1)
    fill(im, 30, 9, 39, 10, W2)
    fill(im, 30, 14, 39, 15, W0)
    hline(im, 30, 39, 9, K)
    hline(im, 30, 39, 15, K)
    vline(im, 30, 9, 15, K)
    vline(im, 39, 9, 15, K)
    # cooling slots (3–4 clear vertical cuts)
    for x in (32, 34, 36, 38):
        vline(im, x, 11, 13, B0)
        put(im, x, 11, K)
        put(im, x, 13, K)
    # underside rail stub
    hline(im, 32, 37, 16, B1)
    put(im, 34, 16, B3)

    # --- muzzle / compensator ---
    fill(im, 40, 10, 45, 14, B1)
    fill(im, 40, 10, 45, 11, B2)
    hline(im, 40, 45, 10, K)
    hline(im, 40, 45, 14, K)
    vline(im, 45, 10, 14, K)
    # slotted muzzle brake
    vline(im, 42, 10, 11, B0)
    vline(im, 44, 10, 11, B0)
    put(im, 43, 12, B3)
    put(im, 41, 13, B0)

    # front sight post
    put(im, 38, 7, B2)
    put(im, 38, 6, B3)
    put(im, 38, 5, G)

    return im


def draw_base_with_mag(icon):
    base = icon.copy()
    mag0 = blank(icon.width, icon.height)
    fill(mag0, 20, 16, 24, 18, B0)
    hline(mag0, 20, 24, 16, K)
    return base, mag0


def write_rsi(name, icon):
    d = os.path.join(OUT, f'{name}.rsi')
    os.makedirs(d, exist_ok=True)
    base, mag0 = draw_base_with_mag(icon)
    icon.save(os.path.join(d, 'icon.png'))
    base.save(os.path.join(d, 'base.png'))
    mag0.save(os.path.join(d, 'mag-0.png'))
    bolt = base.copy()
    fill(bolt, 18, 10, 24, 11, B0)
    hline(bolt, 18, 24, 10, K)
    bolt.save(os.path.join(d, 'bolt-open.png'))
    meta = {
        'version': 1,
        'license': LICENSE,
        'copyright': COPY,
        'size': {'x': icon.width, 'y': icon.height},
        'states': [
            {'name': 'icon'}, {'name': 'base'},
            {'name': 'mag-0'}, {'name': 'bolt-open'},
        ],
    }
    with open(os.path.join(d, 'meta.json'), 'w') as f:
        json.dump(meta, f, indent=2)
        f.write('\n')
    print('wrote', d)


def write_inhands(name, icon):
    src = os.path.join(OUT, 'ir17_inhands.rsi')
    dst = os.path.join(OUT, f'{name}_inhands.rsi')
    if os.path.isdir(src):
        if os.path.isdir(dst):
            shutil.rmtree(dst)
        shutil.copytree(src, dst)
        meta_path = os.path.join(dst, 'meta.json')
        with open(meta_path) as f:
            meta = json.load(f)
        meta['copyright'] = COPY
        with open(meta_path, 'w') as f:
            json.dump(meta, f, indent=2)
            f.write('\n')
        print('inhands from ir17 →', dst)


def main():
    write_rsi('ir7', draw_ir7())
    write_inhands('ir7', None)


if __name__ == '__main__':
    main()
