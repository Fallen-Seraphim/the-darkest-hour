#!/usr/bin/env python3
"""V4 modular helmets: CMU M40 gasmask + TWE/IVAS/CLF shell composite.

Silhouette must read as противогаз + шлем: round glass lenses, side filter,
helmet dome over the mask — not neon robot eyes.

Run from repo root:
  python3 Tools/_DarkestHour/modular_armor/helmets_v4.py
"""
import json
import os

from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..', '..'))
CMU = os.path.join(ROOT, 'Resources/Textures/_CMU14/Clothing')
OUT = os.path.join(ROOT, 'Resources/Textures/_DarkestHour/Clothing/Head/ModularArmor/MB4')
COPYRIGHT = 'Composite from CMU14 HAZOPS/TWE/CCAF/CLF (CC-BY-SA-3.0); faction recolor for TDH'
LICENSE = 'CC-BY-SA-3.0'

MASK = os.path.join(CMU, 'HAZOPS/M40gasmask.rsi/equipped-MASK.png')
SHELLS = {
    'mb4': os.path.join(CMU, 'TWE/l1ballistic_black.rsi/equipped-HELMET.png'),
    'mb4t': os.path.join(CMU, 'CCAF/ivashelmet.rsi/equipped-HELMET.png'),
    'mb4l': os.path.join(CMU, 'TWE/l1ballistic_black.rsi/equipped-HELMET.png'),
    'mb3r': os.path.join(CMU, 'CLF_Commandos/clfspechelmet.rsi/equipped-HELMET.png'),
    'mb4kp': os.path.join(CMU, 'CCAF/ivashelmet.rsi/equipped-HELMET.png'),
}

# Mild faction tints. Lenses stay glass-like (muted), not neon.
FACTIONS = {
    'imp': {  # Ve-Yu / ИТМ OD shell, amber glass (user V2 ref)
        'od_shell': True,
        'shell_mul': (0.85, 0.95, 0.55),
        'shell_add': (28, 36, 10),
        'mask_mul': (0.95, 0.95, 0.98),
        'lens': [(200, 120, 40), (170, 95, 28), (120, 70, 20)],  # amber/orange lenses
        'filter_mul': (1.05, 1.0, 0.95),
    },
    'onk': {  # Prodigy cool GREY (not beige)
        'shell_mul': (1.18, 1.20, 1.26),
        'shell_add': (16, 18, 24),
        'mask_mul': (0.98, 1.0, 1.04),
        'lens': [(100, 120, 110), (75, 95, 85), (55, 70, 65)],
        'filter_mul': (1.08, 1.10, 1.14),
    },
    'rep': {  # USMC / US CBRN woodland
        'shell_mul': (0.75, 1.05, 0.45),
        'shell_add': (15, 30, 5),
        'mask_mul': (1.05, 0.95, 0.8),
        'lens': [(70, 105, 65), (55, 85, 50), (40, 65, 40)],
        'filter_mul': (1.2, 1.05, 0.8),
    },
}

# Known M40 lens colours (from source RSI)
LENS_COLORS = {(88, 93, 77, 255), (104, 110, 91, 255), (56, 59, 49, 255), (40, 42, 35, 255)}


def clamp(v):
    return max(0, min(255, int(round(v))))


def tint_rgb(rgb, mul, add=(0, 0, 0)):
    return tuple(clamp(rgb[i] * mul[i] + add[i]) for i in range(3))


def frame(sheet, i):
    return sheet.crop(((i % 2) * 32, (i // 2) * 32, (i % 2) * 32 + 32, (i // 2) * 32 + 32))


def load_shell_sheet(path):
    im = Image.open(path).convert('RGBA')
    if im.size == (64, 64):
        return im
    if im.size == (96, 96):
        sheet = Image.new('RGBA', (64, 64), (0, 0, 0, 0))
        # IVAS: 3x3 of 32 — take S,N from row0; E,W from row1
        mapping = [(0, 0), (1, 0), (0, 1), (1, 1)]
        for i, (c, r) in enumerate(mapping):
            fr = im.crop((c * 32, r * 32, c * 32 + 32, r * 32 + 32))
            sheet.paste(fr, ((i % 2) * 32, (i // 2) * 32))
        return sheet
    sheet = Image.new('RGBA', (64, 64), (0, 0, 0, 0))
    fr = im if im.size == (32, 32) else im.crop((0, 0, 32, 32))
    for i in range(4):
        sheet.paste(fr, ((i % 2) * 32, (i // 2) * 32))
    return sheet


def is_lens_pixel(p):
    if p[3] < 200:
        return False
    if p in LENS_COLORS:
        return True
    r, g, b, a = p
    # muted olive glass cluster
    return abs(r - g) < 25 and abs(g - b) < 25 and 45 < g < 130 and g >= r - 5


def is_filter_pixel(p, x, y):
    if p[3] < 200:
        return False
    r, g, b, a = p
    L = (r + g + b) / 3
    # canister: mid grey-brown, lower face, off-center
    return y >= 8 and (x <= 12 or x >= 19) and 35 < L < 100 and abs(r - b) < 40


def recolor_mask(src, fac):
    out = Image.new('RGBA', src.size, (0, 0, 0, 0))
    sp, op = src.load(), out.load()
    for y in range(32):
        for x in range(32):
            p = sp[x, y]
            if p[3] < 10:
                continue
            if is_lens_pixel(p):
                L = (p[0] + p[1] + p[2]) / 3
                c = fac['lens'][0] if L > 95 else (fac['lens'][1] if L > 70 else fac['lens'][2])
                op[x, y] = (*c, 255)
            elif is_filter_pixel(p, x, y):
                rgb = tint_rgb(p[:3], fac['filter_mul'])
                op[x, y] = (*rgb, 255)
            else:
                rgb = tint_rgb(p[:3], fac['mask_mul'])
                op[x, y] = (*rgb, 255)
    return out


def recolor_shell(src, fac):
    out = Image.new('RGBA', src.size, (0, 0, 0, 0))
    sp, op = src.load(), out.load()
    # Imp: map shell luminance onto OD Ve-Yu / ИТМ ramp (user V2 sheet — NOT white)
    od_ramp = [(122, 132, 104), (104, 112, 88), (86, 94, 72), (68, 76, 58), (52, 58, 44)]
    for y in range(32):
        for x in range(32):
            p = sp[x, y]
            if p[3] < 10:
                continue
            r, g, b, a = p
            # chin straps: darken toward mask tone
            if r > g + 25 and r > b + 25 and r > 50:
                op[x, y] = (clamp(r * 0.35), clamp(g * 0.35), clamp(b * 0.35), a)
                continue
            if fac.get('od_shell'):
                L = (r + g + b) / 3
                if L > 150:
                    c = od_ramp[0]
                elif L > 110:
                    c = od_ramp[1]
                elif L > 80:
                    c = od_ramp[2]
                elif L > 50:
                    c = od_ramp[3]
                else:
                    c = od_ramp[4]
                op[x, y] = (*c, 255)
                continue
            rgb = tint_rgb((r, g, b), fac['shell_mul'], fac['shell_add'])
            op[x, y] = (*rgb, 255)
    return out


def compose(mask_src, shell_src, fac):
    """Paint shell over mask but keep lenses + filter from mask."""
    mask = recolor_mask(mask_src, fac)
    shell = recolor_shell(shell_src, fac)
    out = mask.copy()
    mp0 = mask_src.load()
    sp = shell.load()
    op = out.load()
    for y in range(32):
        for x in range(32):
            hp = sp[x, y]
            if hp[3] < 10:
                continue
            raw = mp0[x, y]
            if is_lens_pixel(raw) or is_filter_pixel(raw, x, y):
                continue
            # Prefer shell for dome / ears / back; also fill empty space above mask
            if y <= 6 or (y <= 9 and (x <= 11 or x >= 20)) or raw[3] < 10:
                op[x, y] = hp
            elif y <= 8 and (x <= 12 or x >= 19):
                op[x, y] = hp
    return out


def glow_only(mask_src, fac):
    """Unshaded: soft lens glass only (not neon flood)."""
    out = Image.new('RGBA', (32, 32), (0, 0, 0, 0))
    sp, op = mask_src.load(), out.load()
    for y in range(32):
        for x in range(32):
            p = sp[x, y]
            if is_lens_pixel(p):
                L = (p[0] + p[1] + p[2]) / 3
                c = fac['lens'][0] if L > 95 else fac['lens'][1]
                # slightly brighter for unshaded layer
                op[x, y] = (clamp(c[0] * 1.15), clamp(c[1] * 1.15), clamp(c[2] * 1.15), 220)
    return out


def centered(img):
    bbox = img.getbbox()
    out = Image.new('RGBA', (32, 32), (0, 0, 0, 0))
    if not bbox:
        return out
    c = img.crop(bbox)
    # bias slightly upward so helmet sits like other head icons
    out.paste(c, ((32 - c.width) // 2, max(0, (32 - c.height) // 2 - 2)))
    return out


def make_sheet(frames):
    im = Image.new('RGBA', (64, 64), (0, 0, 0, 0))
    for i, f in enumerate(frames):
        im.paste(f, ((i % 2) * 32, (i // 2) * 32))
    return im


def write_rsi(path, states):
    os.makedirs(path, exist_ok=True)
    for f in os.listdir(path):
        os.remove(os.path.join(path, f))
    meta_states = []
    for name, img, dirs in states:
        img.save(os.path.join(path, name + '.png'))
        st = {'name': name}
        if dirs == 4:
            st['directions'] = 4
        meta_states.append(st)
    meta = {'version': 1, 'license': LICENSE, 'copyright': COPYRIGHT,
            'size': {'x': 32, 'y': 32}, 'states': meta_states}
    with open(os.path.join(path, 'meta.json'), 'w', encoding='utf-8') as fh:
        json.dump(meta, fh, indent=4)
        fh.write('\n')


def build():
    mask_sheet = Image.open(MASK).convert('RGBA')
    for fac, cols in FACTIONS.items():
        for cls, shell_path in SHELLS.items():
            shell_sheet = load_shell_sheet(shell_path)
            frames, glows = [], []
            for d in range(4):
                mf = frame(mask_sheet, d)
                sf = frame(shell_sheet, d)
                if cls == 'mb4l':
                    # lighter: trim lower shell bulk over cheeks
                    sp = sf.load()
                    for y in range(9, 32):
                        for x in range(13, 19):
                            sp[x, y] = (0, 0, 0, 0)
                frames.append(compose(mf, sf, cols))
                glows.append(glow_only(mf, cols))
            write_rsi(os.path.join(OUT, f'{fac}_{cls}_helmet.rsi'), [
                ('icon', centered(frames[0]), 1),
                ('icon-unshaded', centered(glows[0]), 1),
                ('equipped-head', make_sheet(frames), 4),
                ('equipped-head-unshaded', make_sheet(glows), 4),
            ])
            print('wrote', fac, cls)


if __name__ == '__main__':
    build()
