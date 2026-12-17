#!/usr/bin/env python3
"""Faction loadout gear: backpacks + webbing belts for Imp / ONC / Rep.

Styles: Emp Ve-Yu OD/black/ochre; ONC Prodigy grey; Rep USMC coyote.
Writes RSI under Resources/Textures/_DarkestHour/Clothing/{Back,Belt}/Factions/

Run from repo root:
  python3 Tools/_DarkestHour/modular_armor/loadout_gear.py
"""
import json
import os

from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..', '..'))
OUT_BACK = os.path.join(ROOT, 'Resources/Textures/_DarkestHour/Clothing/Back/Backpacks/Factions')
OUT_BELT = os.path.join(ROOT, 'Resources/Textures/_DarkestHour/Clothing/Belt/Factions')
COPY = 'Drawn for The Darkest Hour faction loadouts (V4)'
LICENSE = 'CC-BY-SA-3.0'

# palettes: body, dark, light, accent, pouch
PAL = {
    # Ve-Yu / ИТМ — OD pack body, black pouches, ochre trim
    'imp': {
        'body': (104, 112, 88, 255), 'dark': (28, 28, 32, 255), 'mid': (122, 132, 104, 255),
        'accent': (220, 170, 40, 255), 'pouch': (40, 40, 46, 255), 'strap': (20, 20, 24, 255),
    },
    # Prodigy grey
    'onk': {
        'body': (120, 122, 124, 255), 'dark': (48, 50, 52, 255), 'mid': (150, 152, 154, 255),
        'accent': (90, 180, 200, 255), 'pouch': (70, 72, 74, 255), 'strap': (30, 32, 34, 255),
    },
    # USMC / CBRN coyote
    'rep': {
        'body': (150, 122, 78, 255), 'dark': (60, 48, 32, 255), 'mid': (176, 148, 104, 255),
        'accent': (70, 110, 50, 255), 'pouch': (90, 72, 48, 255), 'strap': (40, 32, 22, 255),
    },
}


def blank():
    return Image.new('RGBA', (32, 32), (0, 0, 0, 0))


def put(im, x, y, c):
    if 0 <= x < 32 and 0 <= y < 32:
        im.putpixel((x, y), c)


def fill_rect(im, x0, y0, x1, y1, c):
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            put(im, x, y, c)


def outline_rect(im, x0, y0, x1, y1, c):
    for x in range(x0, x1 + 1):
        put(im, x, y0, c); put(im, x, y1, c)
    for y in range(y0, y1 + 1):
        put(im, x0, y, c); put(im, x1, y, c)


def pack_icon(pal, medic=False):
    im = blank()
    # body
    fill_rect(im, 10, 8, 21, 24, pal['body'])
    outline_rect(im, 10, 8, 21, 24, pal['dark'])
    fill_rect(im, 11, 9, 20, 10, pal['mid'])  # top lid highlight
    # side pouches
    fill_rect(im, 7, 12, 9, 20, pal['pouch'])
    fill_rect(im, 22, 12, 24, 20, pal['pouch'])
    outline_rect(im, 7, 12, 9, 20, pal['dark'])
    outline_rect(im, 22, 12, 24, 20, pal['dark'])
    # straps
    fill_rect(im, 12, 6, 13, 8, pal['strap'])
    fill_rect(im, 18, 6, 19, 8, pal['strap'])
    # sparse accent (Emp yellow / ONC cyan / Rep green) — few pixels
    put(im, 15, 11, pal['accent'])
    put(im, 16, 11, pal['accent'])
    if medic:
        # red cross
        fill_rect(im, 14, 15, 17, 16, (200, 40, 40, 255))
        fill_rect(im, 15, 14, 16, 17, (200, 40, 40, 255))
    return im


def pack_equipped_sheet(pal, medic=False):
    """2x2 directions — simplified back view."""
    sheet = Image.new('RGBA', (64, 64), (0, 0, 0, 0))
    for i in range(4):
        fr = blank()
        # S: pack behind body — only straps visible-ish; N: full pack
        if i == 1:  # north — pack facing camera
            fill_rect(fr, 10, 10, 21, 24, pal['body'])
            outline_rect(fr, 10, 10, 21, 24, pal['dark'])
            fill_rect(fr, 7, 13, 9, 20, pal['pouch'])
            fill_rect(fr, 22, 13, 24, 20, pal['pouch'])
            put(fr, 15, 12, pal['accent'])
            if medic:
                fill_rect(fr, 14, 16, 17, 17, (200, 40, 40, 255))
                fill_rect(fr, 15, 15, 16, 18, (200, 40, 40, 255))
        else:
            # straps + pack edge
            fill_rect(fr, 11, 11, 12, 22, pal['strap'])
            fill_rect(fr, 19, 11, 20, 22, pal['strap'])
            if i != 0:  # E/W side of pack
                fill_rect(fr, 13, 12, 18, 22, pal['body'])
                outline_rect(fr, 13, 12, 18, 22, pal['dark'])
        sheet.paste(fr, ((i % 2) * 32, (i // 2) * 32))
    return sheet


def belt_icon(pal, medic=False):
    im = blank()
    # belt band
    fill_rect(im, 6, 18, 25, 21, pal['dark'])
    fill_rect(im, 7, 19, 24, 20, pal['body'])
    # pouches hanging
    for x0 in (8, 13, 18, 22):
        fill_rect(im, x0, 21, x0 + 3, 26, pal['pouch'])
        outline_rect(im, x0, 21, x0 + 3, 26, pal['dark'])
        put(im, x0 + 1, 22, pal['mid'])
    put(im, 15, 19, pal['accent'])
    if medic:
        fill_rect(im, 14, 22, 17, 23, (200, 40, 40, 255))
        fill_rect(im, 15, 21, 16, 24, (200, 40, 40, 255))
    return im


def belt_equipped_sheet(pal, medic=False):
    sheet = Image.new('RGBA', (64, 64), (0, 0, 0, 0))
    for i in range(4):
        fr = blank()
        fill_rect(fr, 8, 20, 23, 22, pal['dark'])
        fill_rect(fr, 9, 20, 22, 21, pal['body'])
        for x0 in (9, 14, 18):
            fill_rect(fr, x0, 22, x0 + 3, 26, pal['pouch'])
        put(fr, 15, 20, pal['accent'])
        if medic:
            fill_rect(fr, 14, 23, 17, 24, (200, 40, 40, 255))
        sheet.paste(fr, ((i % 2) * 32, (i // 2) * 32))
    return sheet


def write_rsi(path, states, size=(32, 32)):
    os.makedirs(path, exist_ok=True)
    for f in list(os.listdir(path)):
        os.remove(os.path.join(path, f))
    meta_states = []
    for name, img, dirs in states:
        img.save(os.path.join(path, name + '.png'))
        st = {'name': name}
        if dirs == 4:
            st['directions'] = 4
        meta_states.append(st)
    meta = {'version': 1, 'license': LICENSE, 'copyright': COPY,
            'size': {'x': size[0], 'y': size[1]}, 'states': meta_states}
    with open(os.path.join(path, 'meta.json'), 'w') as fh:
        json.dump(meta, fh, indent=2)
        fh.write('\n')


def build():
    for fac, pal in PAL.items():
        write_rsi(os.path.join(OUT_BACK, f'{fac}_field_pack.rsi'), [
            ('icon', pack_icon(pal), 1),
            ('equipped-BACKPACK', pack_equipped_sheet(pal), 4),
        ])
        write_rsi(os.path.join(OUT_BACK, f'{fac}_medic_pack.rsi'), [
            ('icon', pack_icon(pal, medic=True), 1),
            ('equipped-BACKPACK', pack_equipped_sheet(pal, medic=True), 4),
        ])
        write_rsi(os.path.join(OUT_BELT, f'{fac}_webbing.rsi'), [
            ('icon', belt_icon(pal), 1),
            ('equipped-BELT', belt_equipped_sheet(pal), 4),
        ])
        write_rsi(os.path.join(OUT_BELT, f'{fac}_medic_belt.rsi'), [
            ('icon', belt_icon(pal, medic=True), 1),
            ('equipped-BELT', belt_equipped_sheet(pal, medic=True), 4),
        ])
        print('gear', fac)


if __name__ == '__main__':
    build()
