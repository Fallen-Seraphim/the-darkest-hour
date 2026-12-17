#!/usr/bin/env python3
"""DarkestHour: значки отрядов в худе (8x8) и нашивка отряда на рукаве.

<<<<<<< HEAD
CMU/RuCM-стиль (2026-12-11): не плоская «плашка с буквой», а военный squad HUD-маркер —
цветной шеврон/щиток с буквой отряда, тёмный контур и яркая заливка (как hudsquad CM).
У командира — латунная окантовка и точка ранга.

Нашивка — белый лоскут на левом плече, клиент красит его в цвет отряда (DHSquadVisualsSystem).
Запуск из корня репозитория: python3 Tools/_DarkestHour/squads/build_icons.py
=======
CMU/RuCM-стиль: военный squad HUD-маркер — цветной щиток с шевронным остриём,
тёмная буква отряда; у командира — латунная окантовка и точка ранга.

Стороны (по 3 отряда):
  Republic — Alpha / Bravo / Charlie
  Empire   — Tau / Epsilon / Omega
  ONC/EK   — Foxtrot / Omicron / Golf

Нашивка — белый лоскут на левом плече (DHSquadVisualsSystem красит в цвет отряда).
Запуск из корня: python3 Tools/_DarkestHour/squads/build_icons.py
>>>>>>> origin/cursor/squad-icons-three-ef7c
"""
import json
import os
from PIL import Image, ImageDraw

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..', '..'))
ICONS = os.path.join(ROOT, 'Resources/Textures/_DarkestHour/Interface/Misc/squad_icons.rsi')
PATCH = os.path.join(ROOT, 'Resources/Textures/_DarkestHour/Mobs/squad_patch.rsi')
<<<<<<< HEAD
# Превью для Project media (не в RSI).
PREVIEW = os.environ.get(
    'DH_SQUAD_PREVIEW_DIR',
    '/cursor/stores/bc-3d9201c7-a773-4196-8995-8cea85d383d9/media/cmu-polish',
=======
PREVIEW = os.environ.get(
    'DH_SQUAD_PREVIEW_DIR',
    '/cursor/stores/bc-3d9201c7-a773-4196-8995-8cea85d383d9/media/faction-resprites/squad-icons',
>>>>>>> origin/cursor/squad-icons-three-ef7c
)

# отряд: (цвет hex, буква 5x5)
SQUADS = {
    # Republic — USMC/CBRN cue: cool blue / amber / violet
    'Alpha': ('5fb0ff', ['.###.', '#...#', '#####', '#...#', '#...#']),
    'Bravo': ('ffb347', ['####.', '#...#', '####.', '#...#', '####.']),
    'Charlie': ('c77dff', ['.####', '#....', '#....', '#....', '.####']),
    # Empire — Ve-Yu / ИТМ cue: alert red / cyan / brass
    'Tau': ('e8604a', ['#####', '..#..', '..#..', '..#..', '..#..']),
    'Epsilon': ('4ad0e8', ['#####', '#....', '####.', '#....', '#####']),
    'Omega': ('e8c84a', ['.###.', '#...#', '#...#', '.#.#.', '##.##']),
    # ONC / Expedition — Prodigy grey family + distinct HUD fills
    'Foxtrot': ('8eb4c8', ['#####', '#....', '####.', '#....', '#....']),
    'Omicron': ('c9a05a', ['.###.', '#...#', '#...#', '#...#', '.###.']),
    'Golf': ('7a9e6e', ['.####', '#....', '#.###', '#...#', '.####']),
}
INK = (18, 18, 20, 255)
EDGE = (28, 30, 34, 255)
BRASS = (220, 184, 92, 255)
WHITE = (245, 245, 248, 255)


def hexc(h):
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (255,)


def darken(c, f=0.55):
    return (int(c[0] * f), int(c[1] * f), int(c[2] * f), 255)


def icon(color, glyph, leader):
    """CM-style squad badge: rounded shield with chevron tip, letter, optional SL brass."""
    fill = hexc(color)
    shade = darken(fill, 0.62)
    frame = BRASS if leader else EDGE
    img = Image.new('RGBA', (8, 8), (0, 0, 0, 0))
    px = img.load()

<<<<<<< HEAD
    # Shield silhouette (military HUD marker, not a flat plate).
    # Rows y=0..7: taper at bottom like a chevron tip.
=======
>>>>>>> origin/cursor/squad-icons-three-ef7c
    solid = {
        0: range(1, 7),
        1: range(0, 8),
        2: range(0, 8),
        3: range(0, 8),
        4: range(0, 8),
        5: range(1, 7),
        6: range(2, 6),
        7: range(3, 5),
    }
    for y, xs in solid.items():
        for x in xs:
<<<<<<< HEAD
            # Outer rim
=======
>>>>>>> origin/cursor/squad-icons-three-ef7c
            edge_here = (
                x == xs.start or x == xs.stop - 1 or
                y == 0 or y == 7 or
                (y == 5 and x in (1, 6)) or
                (y == 6 and x in (2, 5))
            )
            if edge_here:
                px[x, y] = frame
            elif y >= 5:
                px[x, y] = shade
            else:
                px[x, y] = fill

<<<<<<< HEAD
    # Letter (5x5) centered in upper body
=======
>>>>>>> origin/cursor/squad-icons-three-ef7c
    for j, row in enumerate(glyph):
        for i, ch in enumerate(row):
            if ch == '#':
                px[1 + i, 1 + j] = INK

<<<<<<< HEAD
    # Squad leader: brass rank pip at tip
=======
>>>>>>> origin/cursor/squad-icons-three-ef7c
    if leader:
        px[3, 7] = BRASS
        px[4, 7] = BRASS
        px[3, 6] = WHITE
        px[4, 6] = WHITE

    return img


def patch():
    """Лоскут 2x2 на левом плече: юг, север, восток, запад (порядок направлений RSI)."""
    img = Image.new('RGBA', (32 * 4, 32), (0, 0, 0, 0))
    px = img.load()
    spots = [(21, 16), (8, 16), (15, 16), (15, 16)]  # S, N, E, W
    for d, (x, y) in enumerate(spots):
        if d == 3:
            continue
        for dx in range(2):
            for dy in range(2):
                px[32 * d + x + dx, y + dy] = (255, 255, 255, 255)
        for dx in range(2):
            px[32 * d + x + dx, y + 2] = (40, 40, 40, 160)
    return img


def write_preview(icons):
<<<<<<< HEAD
    """Большой лист превью для Project media/cmu-polish/."""
    os.makedirs(PREVIEW, exist_ok=True)
    # 7 squads × 2 (member/leader), 8×8 → scale ×8 with gap
    scale = 8
    gap = 4
    cols = 7
=======
    os.makedirs(PREVIEW, exist_ok=True)
    scale = 8
    gap = 4
    names = list(SQUADS.keys())
    cols = len(names)
>>>>>>> origin/cursor/squad-icons-three-ef7c
    rows = 2
    cell = 8 * scale + gap
    sheet = Image.new('RGBA', (cols * cell + gap, rows * cell + gap + 20), (24, 26, 30, 255))
    draw = ImageDraw.Draw(sheet)
<<<<<<< HEAD
    names = list(SQUADS.keys())
=======
>>>>>>> origin/cursor/squad-icons-three-ef7c
    for col, name in enumerate(names):
        for row, leader in enumerate((False, True)):
            src = icons[(name, leader)]
            big = src.resize((8 * scale, 8 * scale), Image.NEAREST)
            x = gap + col * cell
            y = gap + row * cell
            sheet.paste(big, (x, y), big)
<<<<<<< HEAD
            label = name + (' SL' if leader else '')
            draw.text((x, y + 8 * scale + 1), label, fill=(200, 200, 205, 255))
    path = os.path.join(PREVIEW, 'squad-icons-preview.png')
    sheet.save(path)
    # Individual large previews for a couple of squads
    for name in ('Alpha', 'Tau', 'Omega'):
=======
            draw.text((x, y + 8 * scale + 1), name + (' SL' if leader else ''), fill=(200, 200, 205, 255))
    path = os.path.join(PREVIEW, 'squad-icons-preview.png')
    sheet.save(path)

    # Per-squad large previews + color swatches
    for name, (color, _) in SQUADS.items():
>>>>>>> origin/cursor/squad-icons-three-ef7c
        for leader in (False, True):
            src = icons[(name, leader)]
            big = src.resize((8 * 16, 8 * 16), Image.NEAREST)
            tag = name.lower() + ('-leader' if leader else '')
            big.save(os.path.join(PREVIEW, f'squad-icon-{tag}.png'))
<<<<<<< HEAD
=======
        swatch = Image.new('RGBA', (64, 64), hexc(color))
        swatch.save(os.path.join(PREVIEW, f'squad-color-{name.lower()}.png'))

    # Faction overview strips
    factions = {
        'republic': ['Alpha', 'Bravo', 'Charlie'],
        'empire': ['Tau', 'Epsilon', 'Omega'],
        'onc': ['Foxtrot', 'Omicron', 'Golf'],
    }
    for faction, squad_names in factions.items():
        cell_f = 8 * 12 + 8
        strip = Image.new('RGBA', (len(squad_names) * cell_f + 8, cell_f * 2 + 24), (22, 24, 28, 255))
        d = ImageDraw.Draw(strip)
        for i, name in enumerate(squad_names):
            for row, leader in enumerate((False, True)):
                big = icons[(name, leader)].resize((8 * 12, 8 * 12), Image.NEAREST)
                x = 8 + i * cell_f
                y = 8 + row * cell_f
                strip.paste(big, (x, y), big)
            d.text((8 + i * cell_f, cell_f * 2 + 4), name, fill=(210, 210, 215, 255))
        strip.save(os.path.join(PREVIEW, f'squad-icons-{faction}.png'))

    # Colors list markdown for coordinator/user review
    lines = [
        '# Squad badges (3 per side)',
        '',
        '| Side | Squad | Color | Hex |',
        '| --- | --- | --- | --- |',
    ]
    side_of = {
        'Alpha': 'Republic', 'Bravo': 'Republic', 'Charlie': 'Republic',
        'Tau': 'Empire', 'Epsilon': 'Empire', 'Omega': 'Empire',
        'Foxtrot': 'ONC', 'Omicron': 'ONC', 'Golf': 'ONC',
    }
    for name, (color, _) in SQUADS.items():
        lines.append(f'| {side_of[name]} | {name} | `{color}` | #{color} |')
    lines.append('')
    lines.append('Previews: `squad-icons-preview.png`, `squad-icons-{republic,empire,onc}.png`,')
    lines.append('`squad-icon-<name>[-leader].png`, `squad-color-<name>.png`.')
    lines.append('')
    with open(os.path.join(PREVIEW, 'README.md'), 'w', encoding='utf-8') as f:
        f.write('\n'.join(lines) + '\n')
>>>>>>> origin/cursor/squad-icons-three-ef7c
    return path


def main():
    os.makedirs(ICONS, exist_ok=True)
    states = []
    icons = {}
    for name, (color, glyph) in SQUADS.items():
        for leader in (False, True):
            state = name + ('Leader' if leader else '')
            img = icon(color, glyph, leader)
            img.save(os.path.join(ICONS, state + '.png'))
            states.append({'name': state})
            icons[(name, leader)] = img
    with open(os.path.join(ICONS, 'meta.json'), 'w', encoding='utf-8') as f:
        json.dump({'version': 1, 'license': 'CC-BY-SA-3.0',
                   'copyright': 'Made for The Darkest Hour (Tools/_DarkestHour/squads/build_icons.py); CMU/RuCM-style squad HUD markers',
                   'size': {'x': 8, 'y': 8}, 'states': states}, f, indent=4, ensure_ascii=False)
        f.write('\n')

    # Remove retired Delta sprites if present
    for retired in ('Delta.png', 'DeltaLeader.png'):
        path = os.path.join(ICONS, retired)
        if os.path.isfile(path):
            os.remove(path)

    os.makedirs(PATCH, exist_ok=True)
    sheet = patch()
    sheet.save(os.path.join(PATCH, 'patch.png'))
    with open(os.path.join(PATCH, 'meta.json'), 'w', encoding='utf-8') as f:
        json.dump({'version': 1, 'license': 'CC-BY-SA-3.0',
                   'copyright': 'Made for The Darkest Hour (Tools/_DarkestHour/squads/build_icons.py)',
                   'size': {'x': 32, 'y': 32}, 'states': [{'name': 'patch', 'directions': 4}]}, f, indent=4,
                  ensure_ascii=False)
        f.write('\n')

    preview = write_preview(icons)
    print(f'Wrote squad icons + preview {preview}')


if __name__ == '__main__':
    main()
