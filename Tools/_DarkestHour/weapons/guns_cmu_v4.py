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
# DISJOINT silhouette families per faction (not recolors of one frame set).
# Emp = bullpup/carry-handle · Rep = flat-top USMC AR · ONC = AK/UDLR blocky
MAP = {
    # Empire — type73 / m63 / m60 / m1911 / m890 / l112 family
    'ir17': ('Rifles/type73.rsi/icon.png', 'emp'),
    'ir17r': ('Snipers/l112.rsi/icon.png', 'emp'),
    'img17l': ('SMGs/m63.rsi/icon.png', 'emp'),
    'img17t': ('LMGs/m60.rsi/icon.png', 'emp'),
    'imp17': ('Pistols/m1911.rsi/icon.png', 'emp'),
    'imsh17': ('Shotguns/m890.rsi/icon.png', 'emp'),
    'impsh17p': ('Shotguns/l49.rsi/icon.png', 'emp'),
    # Republic — L83 / ar10 / m54c / m46c / l54 / mou53 / abr40 (USMC flat-tops)
    'rar_m11_1': ('Rifles/L83A3.rsi/icon.png', 'rep'),
    'rar_m11r': ('Rifles/abr40.rsi/icon.png', 'rep'),  # distinct long silhouette vs Emp l112
    'rar_m11_2': ('Rifles/ar10.rsi/icon.png', 'rep'),
    'rar_m11_3': ('Rifles/m54cmk1.rsi/icon.png', 'rep'),
    'ramg_m14_1': ('Rifles/m46c.rsi/icon.png', 'rep'),  # SAW-ish carbine, not Emp m60
    'ramg_m14_2': ('Rifles/m20a.rsi/icon.png', 'rep'),
    'raptor_m12_16': ('Shotguns/mou53.rsi/icon.png', 'rep'),
    'rmar_as_m15_18': ('Rifles/l42a.rsi/icon.png', 'rep'),
    'rmad_as_m15_17': ('Rifles/cr16.rsi/icon.png', 'rep'),
    'rmad_in_m91_19': ('Rifles/kp71.rsi/icon.png', 'rep'),
    'rpr_m9_02': ('Pistols/l54.rsi/icon.png', 'rep'),
    # ONC — mar40 / Type77 / mar30 / mar50 / type64 / type23 / handcannon (AK/UDLR)
    'fs2a': ('Rifles/mar40.rsi/icon.png', 'onk'),
    'fs2s': ('SMGs/type64.rsi/icon.png', 'onk'),
    'fs2r': ('Rifles/Type77.rsi/icon.png', 'onk'),
    'fs2t': ('LMGs/mar50.rsi/icon.png', 'onk'),
    'fs2e': ('SMGs/mp27.rsi/icon.png', 'onk'),
    'ds3a': ('Rifles/mar30.rsi/icon.png', 'onk'),
    'ds3r': ('Rifles/xm40.rsi/base.png', 'onk'),  # no icon.png in upstream
    'abz9': ('Pistols/handcannon.rsi/icon.png', 'onk'),
    # ONC shotgun-adjacent spare (if RSI present later): type23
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
        # LEDs stay dark metal — yellow is rare trim only (see remap mark)
        'led': (52, 52, 60, 255),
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


def remap(src: Image.Image, faction: str, yellow_trim: bool = True) -> Image.Image:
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
    # Empire: yellow ONLY as rare trim — 2–3 accent pixels on icon-scale art
    if faction == 'emp' and yellow_trim and src.width <= 64 and src.height <= 32:
        marks = 0
        cx = (x0 + x1) // 2
        for yy in range(y0 + 1, min(y1, y0 + 6)):
            for xx in (cx, cx + 1, cx - 1, cx + 3):
                if marks >= 3:
                    break
                if 0 <= xx < src.width and op[xx, yy][3] > 200:
                    op[xx, yy] = pal['mark']
                    marks += 1
            if marks >= 3:
                break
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
    # Prefer remapped RMC mag-0 on the same canvas as the body (not a solid rect).
    # Skip RMC mags that are full-gun silhouettes or bars to the muzzle — those look
    # like an orange/grey muzzle-flash tip under MagazineVisuals. Leave a blank and
    # let fix_gun_mod_overlays.py draw a procedural box mag.
    if os.path.exists(os.path.join(rsi, 'mag-0.png')):
        src_dir = os.path.dirname(path)
        rmc_mag = os.path.join(src_dir, 'mag-0.png')
        if os.path.exists(rmc_mag):
            rem_mag = remap(Image.open(rmc_mag).convert('RGBA'), faction, yellow_trim=False)
            if size[0] >= 48 and rem_mag.width == 32:
                mag = Image.new('RGBA', size, (0, 0, 0, 0))
                x0 = 4 if size[0] == 48 else 8
                mag.alpha_composite(rem_mag, (x0, (size[1] - rem_mag.height) // 2))
            else:
                mag = fit_to_canvas(rem_mag, size)
            bb = mag.getbbox()
            nont = sum(1 for p in mag.getdata() if p[3] > 0) if bb else 0
            tip_x = None
            base_bb = icon.getbbox()
            if base_bb:
                tip_x = base_bb[2]
            bad = (
                not bb
                or nont >= 100
                or (tip_x is not None and bb[2] >= tip_x - 3)
                or ((bb[2] - bb[0]) >= 14 and (bb[3] - bb[1]) <= 7 and nont >= 40)
            )
            if bad:
                blank_like(size).save(os.path.join(rsi, 'mag-0.png'))
            else:
                mag.save(os.path.join(rsi, 'mag-0.png'))
        else:
            blank_like(size).save(os.path.join(rsi, 'mag-0.png'))
    return True


WORN_CANDIDATES = [
    'inhand-left.png', 'inhand-right.png',
    'wielded-inhand-left.png', 'wielded-inhand-right.png',
    'equipped-BACKPACK.png', 'equipped-SUITSTORAGE.png',
    'equipped-BELT.png', 'equipped-BACK.png',
]


def rsi_dir_for(src_rel):
    """Resolve RMC .rsi directory from an icon/base path."""
    path = os.path.join(RMC, src_rel)
    if not os.path.exists(path):
        path = os.path.join(RMC, src_rel.replace('/classic.rsi', '.rsi'))
    return os.path.dirname(path)


def write_worn(gid, faction, src_rel):
    """Bake worn/inhand RSI from matching RMC states (same craft + faction remap)."""
    src_dir = rsi_dir_for(src_rel)
    dst = os.path.join(OUT, gid + '_inhands.rsi')
    if not os.path.isdir(dst):
        os.makedirs(dst, exist_ok=True)
    # Keep existing meta state list if present; else build from what we find
    meta_path = os.path.join(dst, 'meta.json')
    if os.path.exists(meta_path):
        meta = json.load(open(meta_path))
        wanted = [s['name'] + '.png' for s in meta['states']]
    else:
        wanted = list(WORN_CANDIDATES)
        meta = {
            'version': 1, 'license': 'CC-BY-SA-3.0',
            'copyright': 'RMC-14 craft remapped for The Darkest Hour',
            'size': {'x': 32, 'y': 32}, 'states': [],
        }

    written = []
    backpack = None
    for name in WORN_CANDIDATES:
        src_png = os.path.join(src_dir, name)
        if not os.path.exists(src_png):
            continue
        rem = remap(Image.open(src_png).convert('RGBA'), faction, yellow_trim=False)
        # Normalize to 64x64 sheet (2x2 of 32)
        if rem.size != (64, 64):
            sheet = Image.new('RGBA', (64, 64), (0, 0, 0, 0))
            if rem.width == 32 and rem.height == 32:
                for i in range(4):
                    sheet.alpha_composite(rem, ((i % 2) * 32, (i // 2) * 32))
            else:
                sheet.alpha_composite(rem.resize((64, 64), Image.NEAREST))
            rem = sheet
        rem.save(os.path.join(dst, name))
        written.append(name)
        if name == 'equipped-BACKPACK.png':
            backpack = rem

    # Fill missing equipped slots DH expects
    if 'equipped-SUITSTORAGE.png' in wanted and not os.path.exists(os.path.join(dst, 'equipped-SUITSTORAGE.png')):
        if backpack is not None:
            backpack.save(os.path.join(dst, 'equipped-SUITSTORAGE.png'))
            written.append('equipped-SUITSTORAGE.png')
    if 'equipped-BELT.png' in wanted and not os.path.exists(os.path.join(dst, 'equipped-BELT.png')):
        # pistols: reuse inhand-left sheet as belt stand-in if needed
        ih = os.path.join(dst, 'inhand-left.png')
        if os.path.exists(ih):
            shutil.copy(ih, os.path.join(dst, 'equipped-BELT.png'))
            written.append('equipped-BELT.png')

    # Rebuild meta states from written + prior names that still exist
    states = []
    seen = set()
    for s in meta.get('states', []):
        png = s['name'] + '.png'
        if os.path.exists(os.path.join(dst, png)):
            states.append({'name': s['name'], 'directions': 4})
            seen.add(s['name'])
    for png in written:
        name = png[:-4]
        if name not in seen and os.path.exists(os.path.join(dst, png)):
            states.append({'name': name, 'directions': 4})
            seen.add(name)
    meta['states'] = states
    meta['size'] = {'x': 32, 'y': 32}
    meta['copyright'] = 'RMC-14 craft remapped for The Darkest Hour (V4)'
    with open(meta_path, 'w') as fh:
        json.dump(meta, fh, indent=2)
        fh.write('\n')
    return bool(written)


def main():
    assert os.path.isdir(RMC), f'RMC guns missing at {RMC}; clone RMC-14 Guns textures first'
    done = []
    for gid, (rel, fac) in MAP.items():
        if write_gun_pngs(gid, fac, rel):
            worn_ok = write_worn(gid, fac, rel)
            done.append(gid)
            print('cmu-v4', gid, '←', rel, fac, 'worn' if worn_ok else 'worn-MISS')
    print('done', len(done))


if __name__ == '__main__':
    main()
