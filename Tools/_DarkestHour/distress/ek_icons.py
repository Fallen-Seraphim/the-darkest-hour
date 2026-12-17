#!/usr/bin/env python3
"""Иконки должностей Экспедиционного Корпуса ОНК и выживших колонии (8x8, HUD и манифест).

Prodigy grey badge + 24-star cue (tiny star pip in the corner). Rank frame:
командир — латунь, сержант и интендант — сталь, остальные — тёмная. Выжившие — песочный значок.

Запуск из корня:  python3 Tools/_DarkestHour/distress/ek_icons.py [превью.png]
Пишет Resources/Textures/_DarkestHour/Interface/ek_job_icons.rsi.
Optional: DH_JOB_PREVIEW_DIR for Project media copies."""
import json
import os
import sys
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..', '..'))
OUT = os.path.join(ROOT, 'Resources/Textures/_DarkestHour/Interface/ek_job_icons.rsi')
PREVIEW_DIR = os.environ.get(
    'DH_JOB_PREVIEW_DIR',
    '/cursor/stores/bc-3d9201c7-a773-4196-8995-8cea85d383d9/media/faction-resprites/squad-icons',
)


def hexc(h):
    h = h.lstrip('#')
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (255,)


# Prodigy grey (ONC) + pale glyph; survivor sand
EK_FILL, EK_GLYPH = hexc('5a5e64'), hexc('f2f3f5')
SURV_FILL, SURV_GLYPH = hexc('8a7a58'), hexc('2a241a')
BRASS, STEEL = hexc('c9a24a'), hexc('9aa0a6')
# 24-star cue — small bright pip (not a full ring at 8×8)
STAR_PIP = hexc('e8eef2')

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
    # ONC Prodigy: 24-star cue as a single bright pip (top-right inner)
    if side == 'ek':
        px[6, 1] = STAR_PIP
    return im


def main():
    os.makedirs(OUT, exist_ok=True)
    states = []
    for name, glyph, side, frame in ICONS:
        icon(glyph, side, frame).save(os.path.join(OUT, name + '.png'))
        states.append({'name': name})
    with open(os.path.join(OUT, 'meta.json'), 'w', encoding='utf-8') as f:
        json.dump({'version': 1, 'license': 'CC-BY-SA-3.0',
                   'copyright': 'Made for The Darkest Hour (Tools/_DarkestHour/distress/ek_icons.py); ONC Prodigy grey + 24-star cue',
                   'size': {'x': 8, 'y': 8}, 'states': states}, f, indent=2, ensure_ascii=False)
        f.write('\n')

    scale = 12
    prev = Image.new('RGBA', (len(ICONS) * (8 * scale + 8) + 8, 8 * scale + 16), (40, 40, 40, 255))
    for i, (name, glyph, side, frame) in enumerate(ICONS):
        prev.alpha_composite(icon(glyph, side, frame).resize((8 * scale, 8 * scale), Image.NEAREST),
                             (8 + i * (8 * scale + 8), 8))
    if len(sys.argv) > 1:
        prev.save(sys.argv[1])
    os.makedirs(PREVIEW_DIR, exist_ok=True)
    prev.save(os.path.join(PREVIEW_DIR, 'role-icons-onc.png'))


if __name__ == '__main__':
    main()
