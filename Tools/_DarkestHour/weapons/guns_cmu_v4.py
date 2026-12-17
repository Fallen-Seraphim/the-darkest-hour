#!/usr/bin/env python3
"""V4 weapons: sample RMC14/CMU gun RSI structure, remap to faction palettes, bake DH RSIs.

Does NOT recolor old DH guns. Uses RMC-14 gun icons as hard craft references
(silhouette, density, outline language), then faction-tints + light unique marks.

Empire: white / black / yellow
ONC: grey (серые)
Republic: coyote + green gunmetal

Run from repo root:
  python3 Tools/_DarkestHour/weapons/guns_cmu_v4.py
"""
import json
import os
import shutil
import sys
import tempfile
from collections import Counter

from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '..', '..', '..'))
sys.path.insert(0, HERE)
import build  # noqa: E402
import guns_factions as gf  # noqa: E402

RMC = os.environ.get(
    'RMC_GUNS',
    '/tmp/rmc14-guns/Resources/Textures/_RMC14/Objects/Weapons/Guns',
)
OUT = os.path.join(ROOT, 'Resources/Textures/_DarkestHour/Objects/Weapons/Guns')
GUN_STATES = {'icon', 'base', 'bolt-open', 'mag-0'}

# Our gun → (RMC relative icon path, faction)
# Chosen for silhouette variety matching role (rifle/smg/lmg/shotgun/pistol/rail≈long).
MAP = {
    # Empire — white/black/yellow remap of CMU-dense rifles
    'ir17': ('Rifles/type73.rsi/icon.png', 'emp'),
    'ir17r': ('Snipers/l112.rsi/icon.png', 'emp'),  # long rail stand-in
    'img17l': ('SMGs/m63.rsi/icon.png', 'emp'),
    'img17t': ('LMGs/m60.rsi/icon.png', 'emp'),
    'imp17': ('Pistols/m1911.rsi/icon.png', 'emp'),
    'imsh17': ('Shotguns/m890.rsi/icon.png', 'emp'),
    'impsh17p': ('Shotguns/l49.rsi/icon.png', 'emp'),
    # Republic — coyote USMC
    'rar_m11_1': ('Rifles/L83A3.rsi/icon.png', 'rep'),
    'rar_m11r': ('Snipers/l112.rsi/icon.png', 'rep'),
    'rar_m11_2': ('Rifles/ar10.rsi/icon.png', 'rep'),
    'rar_m11_3': ('Rifles/m54cmk1.rsi/icon.png', 'rep'),
    'ramg_m14_1': ('LMGs/m60.rsi/icon.png', 'rep'),
    'ramg_m14_2': ('LMGs/mar50.rsi/icon.png', 'rep'),
    'raptor_m12_16': ('Shotguns/m890.rsi/icon.png', 'rep'),
    'rmar_as_m15_18': ('Snipers/l112.rsi/icon.png', 'rep'),
    'rmad_as_m15_17': ('Rifles/mar40.rsi/icon.png', 'rep'),
    'rmad_in_m91_19': ('Rifles/type73.rsi/icon.png', 'rep'),
    'rpr_m9_02': ('Pistols/l54.rsi/icon.png', 'rep'),
    # ONC — grey Prodigy (dense CMU rifles, not soft m54c classic)
    'fs2a': ('Rifles/type73.rsi/icon.png', 'onk'),
    'fs2s': ('SMGs/m63.rsi/icon.png', 'onk'),
    'fs2r': ('Snipers/l112.rsi/icon.png', 'onk'),
    'fs2t': ('LMGs/m60.rsi/icon.png', 'onk'),
    'fs2e': ('SMGs/fp9000.rsi/icon.png', 'onk'),
    'ds3a': ('Rifles/L83A3.rsi/icon.png', 'onk'),
    'ds3r': ('Snipers/l112.rsi/icon.png', 'onk'),
    'abz9': ('Pistols/m1911.rsi/icon.png', 'onk'),
}

def lum(p):
    return (p[0] + p[1] + p[2]) / 3.0


def classify(p):
    """Rough material class from RMC pixel."""
    r, g, b, a = p
    if a < 20:
        return None
    L = lum(p)
    # accent red LED
    if r > 140 and r > g + 40 and r > b + 40:
        return 'led'
    # warm brown / polymer furniture (coyote, wood, tan)
    if r > b + 12 and r >= g - 5 and 35 < L < 190 and (r - b) > 15:
        return 'fur'
    # olive-tan polymer (some RMC stocks)
    if r > 60 and g > 50 and b < 70 and abs(r - g) < 35 and L < 160 and r > b + 10:
        return 'fur'
    # bright metal highlight
    if L > 160 and abs(r - g) < 25 and abs(g - b) < 25:
        return 'metal_hi'
    if L > 110:
        return 'metal'
    if L > 70:
        return 'metal_mid'
    if L > 40:
        return 'metal_lo'
    return 'outline'


# Faction remap: class → RGBA
PAL = {
    'emp': {  # white / black / yellow
        'outline': (12, 12, 14, 255),
        'metal_lo': (28, 28, 32, 255),
        'metal_mid': (52, 52, 60, 255),
        'metal': (78, 78, 88, 255),
        'metal_hi': (130, 130, 140, 255),
        'fur': (220, 220, 224, 255),       # white polymer
        'fur_hi': (242, 242, 244, 255),
        'fur_lo': (170, 170, 176, 255),
        'led': (230, 200, 40, 255),        # yellow
        'mark': (230, 200, 40, 255),
    },
    'onk': {  # grey
        'outline': (14, 14, 16, 255),
        'metal_lo': (32, 32, 34, 255),
        'metal_mid': (58, 58, 60, 255),
        'metal': (88, 88, 90, 255),
        'metal_hi': (140, 140, 142, 255),
        'fur': (100, 100, 102, 255),
        'fur_hi': (130, 130, 132, 255),
        'fur_lo': (70, 70, 72, 255),
        'led': (100, 200, 230, 255),
        'mark': (160, 120, 60, 255),
    },
    'rep': {  # coyote + green gunmetal
        'outline': (14, 16, 14, 255),
        'metal_lo': (30, 38, 34, 255),
        'metal_mid': (52, 64, 56, 255),
        'metal': (78, 94, 84, 255),
        'metal_hi': (120, 138, 124, 255),
        'fur': (150, 122, 78, 255),
        'fur_hi': (180, 150, 100, 255),
        'fur_lo': (110, 88, 54, 255),
        'led': (220, 48, 40, 255),
        'mark': (220, 48, 40, 255),
    },
}


def remap(src: Image.Image, faction: str) -> Image.Image:
    pal = PAL[faction]
    out = Image.new('RGBA', src.size, (0, 0, 0, 0))
    sp, op = src.load(), out.load()
    bbox = src.getbbox() or (0, 0, src.width, src.height)
    x0, y0, x1, y1 = bbox
    mid_x = (x0 + x1) // 2
    for y in range(src.height):
        for x in range(src.width):
            p = sp[x, y]
            kind = classify(p)
            if kind is None:
                continue
            L = lum(p)
            # Faction-biased furniture: stock/grip region (left of mid) mid-tones → fur
            if kind in ('metal', 'metal_mid', 'metal_hi') and x < mid_x - 2 and 55 < L < 170:
                if faction in ('emp', 'rep') and y > y0 + 2:
                    kind = 'fur'
            if kind == 'fur':
                c = pal['fur_hi'] if L > 120 else (pal['fur'] if L > 80 else pal['fur_lo'])
            elif kind == 'led':
                c = pal['led']
            else:
                c = pal[kind]
            op[x, y] = c
    # Empire: yellow mark band on upper receiver
    if faction == 'emp':
        yy = y0 + 2
        for x in range(x0 + 4, x1 - 2):
            if op[x, yy][3] and x % 2 == 0:
                op[x, yy] = pal['mark']
            if yy + 1 < src.height and op[x, yy + 1][3] and x % 4 == 0:
                op[x, yy + 1] = pal['mark']
    return out


def fit_to_canvas(im: Image.Image, size) -> Image.Image:
    """Place CMU 32x32 (or 64x32) art onto DH canvas, preserving pixel scale."""
    W, H = size
    canvas = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    if im.width > W or im.height > H:
        # rare: scale down nearest
        im = im.resize((min(im.width, W), min(im.height, H)), Image.NEAREST)
    x = (W - im.width) // 2
    y = (H - im.height) // 2
    canvas.alpha_composite(im, (x, y))
    return canvas


def blank_like(size):
    return Image.new('RGBA', size, (0, 0, 0, 0))


def write_gun_pngs(gid, faction, src_rel):
    path = os.path.join(RMC, src_rel)
    if not os.path.exists(path):
        # try alternate
        alt = src_rel.replace('/classic.rsi', '.rsi')
        path = os.path.join(RMC, alt)
    if not os.path.exists(path):
        print('MISSING', gid, src_rel)
        return False
    src = Image.open(path).convert('RGBA')
    remapped = remap(src, faction)
    rsi = os.path.join(OUT, gid + '.rsi')
    if not os.path.isdir(rsi):
        print('no rsi', gid)
        return False
    meta = json.load(open(os.path.join(rsi, 'meta.json')))
    size = (meta['size']['x'], meta['size']['y'])
    # Fit CMU craft into existing DH canvas (keeps attachment overlay sizes valid)
    if size[0] >= 48 and src.width == 32:
        canvas = Image.new('RGBA', size, (0, 0, 0, 0))
        x0 = 4 if size[0] == 48 else 8
        canvas.alpha_composite(remapped, (x0, (size[1] - remapped.height) // 2))
        if size[0] == 64:
            front = remapped.crop((src.width - 6, 0, src.width, src.height))
            canvas.alpha_composite(front, (x0 + src.width - 1, (size[1] - remapped.height) // 2))
            canvas.alpha_composite(front, (x0 + src.width + 5, (size[1] - remapped.height) // 2))
        icon = canvas
    else:
        icon = fit_to_canvas(remapped, size)

    icon.save(os.path.join(rsi, 'icon.png'))
    icon.save(os.path.join(rsi, 'base.png'))
    bolt = icon.copy()
    bp = bolt.load()
    for y in range(size[1]):
        for x in range(size[0] // 3, size[0] // 2):
            p = bp[x, y]
            if p[3] > 200 and lum(p) > 60:
                bp[x, y] = (max(0, p[0] - 40), max(0, p[1] - 40), max(0, p[2] - 40), 255)
                break
    bolt.save(os.path.join(rsi, 'bolt-open.png'))
    if os.path.exists(os.path.join(rsi, 'mag-0.png')):
        mag = blank_like(size)
        mp = mag.load()
        bx0, by0 = size[0] // 3, size[1] // 2 + 2
        for y in range(by0, min(size[1], by0 + 8)):
            for x in range(bx0, bx0 + 4):
                mp[x, y] = PAL[faction]['metal_lo']
        mag.save(os.path.join(rsi, 'mag-0.png'))
    return True


def rebuild_inhands(ids):
    """Rebuild inhand RSI from guns.py definitions (silhouette approx) — keep functional worn sprites."""
    build.SLOTS.update(gf.SLOTS)
    tmp = tempfile.mkdtemp()
    body_s, body_n = build.body_mask(ROOT), build.body_mask(ROOT, 32, 0)
    for gid in ids:
        if gid not in build.GUNS:
            continue
        build.build_gun(build.GUNS[gid], tmp, body_s, body_n)
        src = os.path.join(tmp, gid + '_inhands.rsi')
        dst = os.path.join(OUT, gid + '_inhands.rsi')
        if os.path.isdir(src) and os.path.isdir(dst):
            for f in os.listdir(src):
                if f.endswith('.png') or f == 'meta.json':
                    shutil.copy(os.path.join(src, f), os.path.join(dst, f))
    shutil.rmtree(tmp)


def main():
    assert os.path.isdir(RMC), f'RMC guns missing at {RMC}; clone RMC-14 Guns textures first'
    done = []
    for gid, (rel, fac) in MAP.items():
        if write_gun_pngs(gid, fac, rel):
            done.append(gid)
            print('cmu-v4', gid, '←', rel, fac)
    rebuild_inhands(done)
    print('done', len(done))


if __name__ == '__main__':
    main()
