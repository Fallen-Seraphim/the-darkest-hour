#!/usr/bin/env python3
"""IR-7 — Imperial carbine matching user V2 photo IR-17 style.

Black body, white/grey slotted handguard, white cheek rest + optic.
Writes ir7.rsi + ir7_inhands.rsi and registers via guns_cmu_v4-compatible layout.

Run from repo root:
  python3 Tools/_DarkestHour/weapons/ir7_sprite.py
"""
import json
import os
import shutil

from PIL import Image, ImageDraw

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..', '..'))
OUT = os.path.join(ROOT, 'Resources/Textures/_DarkestHour/Objects/Weapons/Guns')
COPY = 'Drawn for The Darkest Hour IR-7 (Ve-Yu / ИТМ, IR-17 photo style)'
LICENSE = 'CC-BY-SA-3.0'

# palette
K = (12, 12, 14, 255)       # outline
B0 = (28, 28, 32, 255)      # black body lo
B1 = (48, 48, 54, 255)      # mid
B2 = (72, 72, 80, 255)      # hi metal
W0 = (170, 170, 176, 255)   # grey polymer
W1 = (220, 220, 224, 255)   # white polymer
W2 = (242, 242, 244, 255)   # white hi
Y = (230, 200, 40, 255)     # sparse yellow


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
    """Side-view icon ~48×16 content in 48×32 canvas — matches IR-17 photo."""
    im = blank(48, 32)
    # skeleton stock + white cheek
    fill(im, 2, 10, 11, 17, B1)
    fill(im, 3, 11, 10, 12, W1)   # white cheek rest
    fill(im, 3, 13, 9, 14, W0)
    put(im, 4, 12, W2)
    # hollow stock cut
    fill(im, 5, 14, 8, 16, (0, 0, 0, 0))
    vline(im, 2, 10, 17, K)
    # receiver (black)
    fill(im, 12, 9, 28, 15, B1)
    fill(im, 13, 10, 27, 11, B2)
    hline(im, 13, 27, 14, B0)
    hline(im, 12, 28, 9, K)
    hline(im, 12, 28, 15, K)
    # white optic
    fill(im, 16, 7, 20, 9, W1)
    fill(im, 17, 6, 19, 7, W2)
    put(im, 18, 7, B0)  # lens
    # grip
    fill(im, 14, 16, 17, 21, B1)
    vline(im, 14, 16, 21, K)
    # mag
    fill(im, 20, 16, 23, 23, B0)
    hline(im, 20, 23, 18, B2)
    # white/grey slotted handguard
    fill(im, 29, 10, 38, 15, W1)
    fill(im, 29, 10, 38, 11, W2)
    for x in (31, 33, 35, 37):
        vline(im, x, 12, 14, B0)  # cooling slots
    vline(im, 29, 10, 15, K)
    vline(im, 38, 10, 15, K)
    # muzzle
    fill(im, 39, 11, 43, 14, B1)
    vline(im, 41, 11, 12, B2)
    vline(im, 43, 11, 14, K)
    # sparse yellow mark (~2 px)
    put(im, 15, 12, Y)
    put(im, 16, 12, Y)
    return im


def draw_base_with_mag(icon):
    """base = icon without mag; mag-0 = empty mag well hint."""
    base = icon.copy()
    # clear mag for base? keep mag on base like other DH guns; mag-0 is empty overlay
    mag0 = blank(icon.width, icon.height)
    # empty mag well shadow
    fill(mag0, 20, 16, 23, 18, B0)
    return base, mag0


def write_rsi(name, icon):
    d = os.path.join(OUT, f'{name}.rsi')
    os.makedirs(d, exist_ok=True)
    base, mag0 = draw_base_with_mag(icon)
    icon.save(os.path.join(d, 'icon.png'))
    base.save(os.path.join(d, 'base.png'))
    mag0.save(os.path.join(d, 'mag-0.png'))
    # bolt-open: slight chamber gap
    bolt = base.copy()
    fill(bolt, 18, 10, 22, 11, B0)
    bolt.save(os.path.join(d, 'bolt-open.png'))
    meta = {
        'version': 1,
        'license': LICENSE,
        'copyright': COPY,
        'size': {'x': icon.width, 'y': icon.height},
        'states': [
            {'name': 'icon'},
            {'name': 'base'},
            {'name': 'mag-0'},
            {'name': 'bolt-open'},
        ],
    }
    with open(os.path.join(d, 'meta.json'), 'w') as f:
        json.dump(meta, f, indent=2)
        f.write('\n')
    print('wrote', d)


def write_inhands(name, icon):
    """Minimal inhand sheets cloned from ir17_inhands if present, else stub."""
    src = os.path.join(OUT, 'ir17_inhands.rsi')
    dst = os.path.join(OUT, f'{name}_inhands.rsi')
    if os.path.isdir(src):
        if os.path.isdir(dst):
            shutil.rmtree(dst)
        shutil.copytree(src, dst)
        # recolor white furniture accents already match IR-7 style; touch meta
        meta_path = os.path.join(dst, 'meta.json')
        with open(meta_path) as f:
            meta = json.load(f)
        meta['copyright'] = COPY
        with open(meta_path, 'w') as f:
            json.dump(meta, f, indent=2)
            f.write('\n')
        print('inhands from ir17 →', dst)
    else:
        os.makedirs(dst, exist_ok=True)
        stub = blank(32, 32)
        stub.save(os.path.join(dst, 'inhand-left.png'))
        stub.save(os.path.join(dst, 'inhand-right.png'))
        with open(os.path.join(dst, 'meta.json'), 'w') as f:
            json.dump({
                'version': 1, 'license': LICENSE, 'copyright': COPY,
                'size': {'x': 32, 'y': 32},
                'states': [
                    {'name': 'inhand-left', 'directions': 4},
                    {'name': 'inhand-right', 'directions': 4},
                ],
            }, f, indent=2)


def main():
    icon = draw_ir7()
    write_rsi('ir7', icon)
    write_inhands('ir7', icon)


if __name__ == '__main__':
    main()
