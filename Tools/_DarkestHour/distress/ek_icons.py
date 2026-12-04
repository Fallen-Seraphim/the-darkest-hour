#!/usr/bin/env python3
"""Иконки должностей Экспедиционного Корпуса ОНК и выживших колонии (8x8, HUD и манифест), решение автора 2026-12-04.
Серый значок корпуса (правка автора 2026-12-04) с глифом 6x6; рамка — по старшинству: командир — латунь, сержант и интендант — сталь,
остальные — тёмная. Выжившие — песочный значок.

Запуск из корня:  python3 Tools/_DarkestHour/distress/ek_icons.py [превью.png]
Пишет Resources/Textures/_DarkestHour/Interface/ek_job_icons.rsi."""
import json
import os
import sys
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..', '..'))
OUT = os.path.join(ROOT, 'Resources/Textures/_DarkestHour/Interface/ek_job_icons.rsi')


def hexc(h):
    h = h.lstrip('#')
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (255,)


EK_FILL, EK_GLYPH = hexc('5c6066'), hexc('f2f3f5')
SURV_FILL, SURV_GLYPH = hexc('8a7a58'), hexc('2a241a')
BRASS, STEEL = hexc('c9a24a'), hexc('9aa0a6')

G = {
    # командир: звезда над шевроном
    'commander': ['..##..', '.####.', '..##..', '......', '#....#', '.####.'],
    # сержант: два шеврона
    'sergeant': ['#....#', '.#..#.', '..##..', '#....#', '.#..#.', '..##..'],
    # стрелок: прицел
    'rifleman': ['..##..', '......', '##..##', '##..##', '......', '..##..'],
    # пулемётчик: лента патронов
    'machinegunner': ['#.#.#.', '#.#.#.', '#.#.#.', '#.#.#.', '######', '######'],
    # медик: крест
    'medic': ['..##..', '..##..', '######', '######', '..##..', '..##..'],
    # огнемётчик-санитар: пламя
    'flamer': ['..#...', '..##..', '.###..', '.####.', '######', '.####.'],
    # инженер-сапёр: заряд с фитилём
    'engineer': ['....#.', '...#..', '.####.', '######', '######', '.####.'],
    # интендант: ящик
    'quartermaster': ['######', '##..##', '#.##.#', '#.##.#', '##..##', '######'],
    # пилот: самолёт сверху
    'pilot': ['..##..', '..##..', '######', '..##..', '..##..', '.####.'],
    # выживший: фонарь
    'survivor': ['..##..', '.####.', '.#..#.', '.####.', '..##..', '..##..'],
}

ICONS = [
    ('ek_platoon_commander', 'commander', 'ek', BRASS),
    ('ek_sergeant', 'sergeant', 'ek', STEEL),
    ('ek_rifleman', 'rifleman', 'ek', None),
    ('ek_machinegunner', 'machinegunner', 'ek', None),
    ('ek_medic', 'medic', 'ek', None),
    ('ek_flamer', 'flamer', 'ek', None),
    ('ek_engineer', 'engineer', 'ek', None),
    ('ek_quartermaster', 'quartermaster', 'ek', STEEL),
    ('ek_pilot', 'pilot', 'ek', None),
    ('survivor', 'survivor', 'surv', None),
]


def darker(c, k=0.6):
    return tuple(int(v * k) for v in c[:3]) + (255,)


def icon(glyph, side, frame):
    fill, ink = (EK_FILL, EK_GLYPH) if side == 'ek' else (SURV_FILL, SURV_GLYPH)
    frame = frame or darker(fill)
    im = Image.new('RGBA', (8, 8), frame)
    px = im.load()
    for y in range(6):
        for x in range(6):
            px[x + 1, y + 1] = ink if G[glyph][y][x] == '#' else fill
    return im


def main():
    os.makedirs(OUT, exist_ok=True)
    states = []
    for name, glyph, side, frame in ICONS:
        icon(glyph, side, frame).save(os.path.join(OUT, name + '.png'))
        states.append({'name': name})
    json.dump({'version': 1, 'license': 'CC-BY-SA-3.0', 'copyright': 'made by Fallen Seraphim',
               'size': {'x': 8, 'y': 8}, 'states': states}, open(os.path.join(OUT, 'meta.json'), 'w'), indent=2)
    if len(sys.argv) > 1:
        scale = 12
        prev = Image.new('RGBA', (len(ICONS) * (8 * scale + 8) + 8, 8 * scale + 16), (40, 40, 40, 255))
        for i, (name, glyph, side, frame) in enumerate(ICONS):
            prev.alpha_composite(icon(glyph, side, frame).resize((8 * scale, 8 * scale), Image.NEAREST),
                                 (8 + i * (8 * scale + 8), 8))
        prev.save(sys.argv[1])


if __name__ == '__main__':
    main()
