#!/usr/bin/env python3
"""ONC aircraft sprites (V4): Soviet-style fighter + strike, Eurofighter-like heavy.

Grey Prodigy palette + ONC symbolism (24-star circle cue on wing).
Writes under Resources/Textures/_DarkestHour/Vehicles/Aircraft/ONC/

Run from repo root:
  python3 Tools/_DarkestHour/aviation/onc_aircraft_sprite.py
"""
import json
import math
import os
import sys

from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import fighters_sprite as fs  # noqa: E402

S = fs.S
OUT = 'Resources/Textures/_DarkestHour/Vehicles/Aircraft/ONC'

# Prodigy grey
GREY = dict(
    body=(118, 120, 124, 255), light=(148, 150, 154, 255), lighter=(170, 172, 176, 255),
    dark=(78, 80, 84, 255), panel=(96, 98, 102, 255),
)
EDGE = fs.EDGE
NAV_R, NAV_G, NAV_W = fs.NAV_R, fs.NAV_G, fs.NAV_W
CYAN = (90, 180, 200, 255)


def onc_roundel(d, cx, cy, r=7):
    """Grey disc + ring of ~24 star dots (ONC symbolism)."""
    d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=(60, 62, 66, 255), outline=EDGE)
    d.ellipse([cx - r + 2, cy - r + 2, cx + r - 2, cy + r - 2], fill=(130, 132, 136, 255))
    for i in range(24):
        a = (i / 24.0) * 2 * math.pi
        x = int(round(cx + (r - 1.5) * math.cos(a)))
        y = int(round(cy + (r - 1.5) * math.sin(a)))
        d.point((x, y), fill=CYAN if i % 6 == 0 else (220, 220, 224, 255))
    d.ellipse([cx - 2, cy - 2, cx + 2, cy + 2], fill=(40, 42, 44, 255))


def onc_fighter():
    """Soviet light fighter vibe (MiG-21-ish: delta, spine intake)."""
    c = GREY
    im = Image.new('RGBA', (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    # delta wing
    wing = [(80, 55), (28, 115), (32, 122), (80, 118)]
    fs.both(d, wing, fill=c['body'])
    fs.both(d, [(80, 55), (28, 115), (30, 117), (80, 62)], fill=c['light'])
    # fuselage needle
    d.polygon([(76, 18), (84, 18), (88, 130), (72, 130)], fill=c['body'])
    d.polygon([(77, 18), (83, 18), (85, 70), (75, 70)], fill=c['light'])
    # nose cone
    d.polygon([(80, 8), (84, 18), (76, 18)], fill=c['dark'])
    d.point((80, 8), fill=NAV_W)
    # spine intake bump
    d.ellipse([74, 48, 86, 78], fill=c['dark'])
    d.ellipse([76, 50, 84, 76], fill=c['panel'])
    # twin fins
    d.polygon([(74, 118), (70, 148), (76, 148), (78, 122)], fill=c['dark'])
    d.polygon([(86, 118), (90, 148), (84, 148), (82, 122)], fill=c['dark'])
    # nozzles
    d.ellipse([73, 128, 79, 138], fill=(70, 60, 50, 255))
    d.ellipse([81, 128, 87, 138], fill=(70, 60, 50, 255))
    d.point((26, 112), fill=NAV_R)
    d.point((134, 112), fill=NAV_G)
    onc_roundel(d, 50, 100, 6)
    onc_roundel(d, 110, 100, 6)
    fs.pylons(d, (48, 64, 96, 112), 108, 124, c)
    fs.cockpit(d)
    return fs.outline(im)


def onc_attack():
    """Soviet strike / Su-25-ish: straight wing, twin engines on wing roots."""
    c = GREY
    im = Image.new('RGBA', (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    # straight wing
    wing = [(78, 72), (22, 88), (20, 108), (78, 108)]
    fs.both(d, wing, fill=c['body'])
    fs.both(d, [(78, 72), (22, 88), (24, 92), (78, 80)], fill=c['light'])
    # engines under wing roots
    for x0 in (58, 94):
        d.ellipse([x0, 96, x0 + 14, 118], fill=c['dark'])
        d.ellipse([x0 + 2, 98, x0 + 12, 116], fill=c['panel'])
        d.ellipse([x0 + 4, 112, x0 + 10, 122], fill=(70, 60, 50, 255))
    # fat armored fuselage
    d.polygon([(72, 22), (88, 22), (92, 130), (68, 130)], fill=c['body'])
    d.polygon([(74, 22), (86, 22), (88, 70), (72, 70)], fill=c['light'])
    d.polygon([(80, 10), (88, 22), (72, 22)], fill=c['dark'])
    # twin vertical tails
    d.polygon([(70, 120), (64, 150), (72, 150), (74, 124)], fill=c['dark'])
    d.polygon([(90, 120), (96, 150), (88, 150), (86, 124)], fill=c['dark'])
    # horizontal stab
    d.rectangle([55, 138, 105, 146], fill=c['body'])
    d.point((24, 90), fill=NAV_R)
    d.point((136, 90), fill=NAV_G)
    onc_roundel(d, 42, 96, 6)
    onc_roundel(d, 118, 96, 6)
    fs.pylons(d, (40, 54, 106, 120), 100, 116, c)
    fs.cockpit(d)
    return fs.outline(im)


def onc_heavy():
    """Eurofighter-like heavy fighter: canards + delta, grey ONC."""
    c = GREY
    im = Image.new('RGBA', (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    # canards
    canard = [(78, 48), (58, 58), (58, 66), (78, 60)]
    fs.both(d, canard, fill=c['light'])
    # delta main wing
    wing = [(80, 62), (26, 118), (30, 128), (80, 120)]
    fs.both(d, wing, fill=c['body'])
    fs.both(d, [(80, 62), (26, 118), (28, 120), (80, 70)], fill=c['light'])
    # blended fuselage
    d.polygon([(74, 16), (86, 16), (92, 136), (68, 136)], fill=c['body'])
    d.polygon([(76, 16), (84, 16), (88, 80), (72, 80)], fill=c['light'])
    d.polygon([(80, 6), (86, 16), (74, 16)], fill=c['dark'])
    # twin canted fins (Eurofighter)
    d.polygon([(72, 118), (62, 152), (70, 152), (76, 124)], fill=c['dark'])
    d.polygon([(88, 118), (98, 152), (90, 152), (84, 124)], fill=c['dark'])
    # nozzles
    d.ellipse([70, 132, 78, 146], fill=(70, 60, 50, 255))
    d.ellipse([82, 132, 90, 146], fill=(70, 60, 50, 255))
    d.point((28, 116), fill=NAV_R)
    d.point((132, 116), fill=NAV_G)
    onc_roundel(d, 48, 102, 7)
    onc_roundel(d, 112, 102, 7)
    fs.pylons(d, (42, 56, 72, 88, 104, 118), 112, 128, c)
    fs.cockpit(d)
    return fs.outline(im)


def main():
    os.makedirs(OUT, exist_ok=True)
    note = (' Hardpoint stores from RMC-14 dropship munitions (CC-BY-SA-3.0). '
            'ONC hull drawn for The Darkest Hour V4.')
    fs.build(f'{OUT}/onc_fighter.rsi', onc_fighter(), (48, 64, 96, 112), 124, False,
             'ONC light fighter (Soviet delta) for The Darkest Hour.' + note)
    fs.build(f'{OUT}/onc_attack.rsi', onc_attack(), (40, 54, 106, 120), 116, False,
             'ONC strike aircraft (Soviet Su-25 vibe) for The Darkest Hour.' + note)
    fs.build(f'{OUT}/onc_heavy_fighter.rsi', onc_heavy(), (42, 56, 72, 88, 104, 118), 128, False,
             'ONC heavy fighter (Eurofighter-like, grey + 24-star roundel) for The Darkest Hour.' + note)
    print('ONC aircraft ok')


if __name__ == '__main__':
    main()
