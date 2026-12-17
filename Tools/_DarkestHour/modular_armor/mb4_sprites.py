#!/usr/bin/env python3
"""Спрайты МБ-4 (переработка 2026-12-03, рисунок автора — Fallen Seraphim).

V2/V4: Imp Ve-Yu/ИТМ OD plates + black undersuit; ONC Prodigy dusty; Rep USMC/CBRN woodland.
V3 (2026-12-17): clean tank+gasmask helmets (TWE L1 + M40 read); weapons fully redrawn (not retints).
V4 final: Imp plates are OD (NOT white). Black undersuit under modules for ALL factions.

Слои (каждый — свой state в RSI, все по 4 направления):
  * экзоскелет (`equipped-OUTERCLOTHING`) — комбинезон и рама; под снятыми пластинами виден комбинезон;
  * пластины торса, рук и ног (`torso`, `arm_left`, ... ) и их состояния `_damaged` / `_broken`;
  * правый наплечник цвета отряда (`patch`, `_damaged`, `_broken` — в оттенках серого, красится кодом);
  * спецсистемы (`special_*`, свой RSI на фракцию);
  * шлем — отдельный предмет головы (`equipped-head` + светящиеся линзы `equipped-head-unshaded`).

Классы: МБ-4, МБ-4Т, МБ-4Л, МБ-3Р, МБ-4КП (все утверждены автором 2026-12-03).

Запуск из корня репозитория:
    python3 Tools/_DarkestHour/modular_armor/mb4_sprites.py
"""
import hashlib
import json
import os

from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '..', '..', '..'))
TEX = os.path.join(ROOT, 'Resources/Textures/_DarkestHour/Clothing')
OUT_OUTER = os.path.join(TEX, 'OuterClothing/ModularArmor/MB4')
OUT_HEAD = os.path.join(TEX, 'Head/ModularArmor/MB4')
OUT_BACK = os.path.join(TEX, 'Back/Backpacks/MB4')
COPYRIGHT = 'made by Fallen Seraphim'
LICENSE = 'CC-BY-SA-3.0'

S, N, E, W = range(4)
PARTS = ['torso', 'arm_left', 'arm_right', 'leg_left', 'leg_right']
PLATE = set('WwvgG')
SUIT = set('KkDd')
DARKER = {'W': 'v', 'w': 'g', 'v': 'g', 'g': 'G', 'G': 'd', 'd': 'D', 'D': 'k', 'k': 'K', 'K': 'K'}


def rgb(h):
    h = h.lstrip('#')
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (255,)


# Палитра — от рисунка автора (кластеры его цветов).
# Undersuit under modular plates is BLACK for every faction (plates carry faction color).
BLACK_SUIT = {
    'd': '#3a3a40', 'D': '#26262c', 'k': '#16161a', 'K': '#0a0a0c',
}

PALETTES = {
    # Empire — Ve-Yu PMC / Three Worlds Shock (ИТМ): OD plates over BLACK undersuit. Amber lenses.
    'imp': {
        'W': '#7a8468', 'w': '#687058', 'v': '#565e48', 'g': '#454c3a', 'G': '#343a2c',
        **BLACK_SUIT,
        'Y': '#e8a820', 'Q': '#c88818', 'R': '#c82828', 'O': '#e6821e', 'C': '#50c8e6', 'P': '#ffffff',
    },
    # Republic — USMC / US CBRN: woodland olive plates over BLACK undersuit.
    'rep': {
        'W': '#6e8448', 'w': '#5a6e3a', 'v': '#4a5c30', 'g': '#3a4a28', 'G': '#2e3a20',
        **BLACK_SUIT,
        'Y': '#7ef05a', 'Q': '#5ac878', 'R': '#c82828', 'O': '#e6821e', 'C': '#50c8e6', 'P': '#ffffff',
    },
    # ONC — Prodigy: GREY plates over BLACK undersuit (not beige).
    'onk': {
        'W': '#c4c8ce', 'w': '#aeb4bc', 'v': '#949aa4', 'g': '#787e88', 'G': '#5c626c',
        **BLACK_SUIT,
        'Y': '#9ff07a', 'Q': '#7ac85a', 'R': '#c82828', 'O': '#e6821e', 'C': '#50c8e6', 'P': '#ffffff',
    },
}
# Slightly cooler grey accents on opposite limbs for ONC readability.
ONK_GREY = dict(PALETTES['onk'], W='#b0b6be', w='#9aa0a8', v='#808690', g='#666c76', G='#4e545e')
PART_PALETTES = {'onk': {'arm_left': ONK_GREY, 'leg_right': ONK_GREY}}
HELMET_PALETTES = {}  # all factions use main palette; tank+gasmask helmets


def enrich_onk_detail(body):
    """Extra rivets, panel seams and pouch mouths — ONC-only detail pass on pre-V5 grids."""
    out = {}
    for d, g in body.items():
        g = copyg(g)
        for y in range(10, 22):
            for x in range(32):
                ch = g[y][x]
                if ch in 'Ww' and (x + y * 3) % 6 == 0:
                    g[y][x] = 'v'
                elif ch in 'Ww' and (x * 2 + y) % 8 == 0:
                    g[y][x] = 'g'
                elif ch in 'vg' and (x + y) % 9 == 0:
                    g[y][x] = 'G'
        # Mag-pouch mouths / buckle dots
        for y in (17, 18, 19, 20):
            for x in range(32):
                if g[y][x] in 'DdKk' and x % 4 == 1:
                    g[y][x] = 'K'
                elif g[y][x] in 'Ww' and y == 18 and x % 5 == 2:
                    g[y][x] = 'd'
        # Shin / thigh panel seams
        for y in (24, 25, 28):
            for x in range(32):
                if g[y][x] in 'Ww' and x % 3 == 0:
                    g[y][x] = 'v'
        out[d] = g
    return out


def part_pal(fac, part, pal):
    return PART_PALETTES.get(fac, {}).get(part, pal)
GLOW = set('YQC')  # светятся (unshaded)


def grid(rows):
    """rows: {y: (x0, 'chars')} -> 32x32 список строк."""
    g = [['.'] * 32 for _ in range(32)]
    for y, (x0, s) in rows.items():
        for i, ch in enumerate(s):
            if ch != '.':
                assert 0 <= x0 + i < 32, (y, x0, s)
                g[y][x0 + i] = ch
    return g


def mirror(g):
    """Запад из востока: зеркало по x (31 - x), как у человека в parts.rsi."""
    return [list(reversed(r)) for r in g]


def copyg(g):
    return [list(r) for r in g]


# --------------------------------------------------------------------------------------------------------------------
# Тела (y 10..31). Юг МБ-4 — рисунок автора.
# --------------------------------------------------------------------------------------------------------------------
BODY = {}
BODY['mb4'] = {
    # V4 redraw: Ve-Yu/Prodigy/USMC plate-carrier — round pauldrons, chest bands, clear mag-pouch row, shin plates.
    S: grid({
        10: (8, 'wwWWkDGvGDkWww'),
        11: (7, 'wWWWWkKDGDKkWwww'),
        12: (7, 'wWWvvKWWWWWKvvww'),
        13: (7, 'vKKKWWWWWwwwvKKK'),
        14: (7, 'wwWKWWWWwwwwvKwv'),
        15: (7, 'wWwKgWWWwwwvgKww'),
        16: (7, 'wWdKKKKKKKKKKKdw'),
        17: (7, 'wWd.KWWwWwWvK.dw'),
        # mag pouch row — vertical OD pouches with black mouths
        18: (7, 'wWWdKdDdKdDdKdww'),
        19: (7, 'wWddKdWwKdWvKddw'),
        20: (7, 'KWWdKdkkKdkkKdwK'),
        21: (8, 'ddKKKKGwGKKKKdd'),
        22: (10, 'KKWKKWKKvKK'),
        23: (11, 'KWKKWKKvk'),
        24: (11, 'KWdKWKDvK'),
        25: (11, 'KWWKKKwvK'),
        26: (11, 'KKGG.ggKk'),
        27: (11, 'KKgg.GGkK'),
        28: (11, 'KwwK.KwvK'),
        29: (10, 'DwWwK.KwwvD'),
        30: (9, 'dwWwwD.GwwwvG'),
        31: (9, 'DgKKgD.ggKKGd'),
    }),
    N: grid({
        10: (9, 'wWWkKKKKKkWwv'),
        11: (8, 'wWWKWWWWWWWKwwv'),
        12: (8, 'wWvKWWWgWWvKwwv'),
        13: (8, 'KKKWWWWgWwwvKKK'),
        14: (8, 'wwKWWWWgwwwvKwv'),
        15: (7, 'wWwKgWWWgwwvgKwwv'),
        16: (7, 'wWdKKKKKKKKKKKdwv'),
        17: (7, 'wWd.KKdGgGdKK.dwv'),
        18: (7, 'wWWdKKdGgGdKKdwwv'),
        19: (7, 'wWddKKKdGdKKKddwv'),
        20: (7, 'KWWdKKKKdKKKKdwvK'),
        21: (8, 'ddKKKKKKKKKKKdd'),
        22: (10, 'KKKKKKKKKKK'),
        23: (11, 'KWwK.KWwK'),
        24: (11, 'KWwK.KWwK'),
        25: (11, 'KvgK.KvgK'),
        26: (11, 'KKKK.KKKK'),
        27: (11, 'KWwK.KWwK'),
        28: (11, 'KWwK.KWvK'),
        29: (10, 'DwWwK.KwwvD'),
        30: (9, 'dwWwwD.GwwwvG'),
        31: (9, 'DgKKgD.ggKKGd'),
    }),
    E: grid({
        10: (14, 'KkkKD'),
        11: (11, 'wWWWWvKWv'),
        12: (10, 'wWWWWWvKWWv'),
        13: (10, 'wWWWWvgKWWv'),
        14: (10, 'KKKKKKKWWWv'),
        15: (11, 'KwWWvKgWvg'),
        16: (11, 'KwWWvKKKKK'),
        17: (11, 'KwWvdKwWvK'),
        18: (11, 'KwWWvKwwvK'),
        19: (11, 'KwWWvKKKKK'),
        20: (11, 'KKggKKwWvK'),
        21: (11, 'KKKKKKwvKK'),
        22: (12, 'KKKKKKKK'),
        23: (13, 'KWWwvK'),
        24: (13, 'KWWwvK'),
        25: (13, 'KWwwvK'),
        26: (13, 'KGggGK'),
        27: (13, 'KKgGKK'),
        28: (13, 'KwWwvK'),
        29: (12, 'DwWWwvKD'),
        30: (12, 'dwWwwwwvG'),
        31: (12, 'DgKKKgggGd'),
    }),
}


# МБ-4Т — тяжёлый: шире наплечники, цельный пресс с вентиляцией, широкие бёдра, большие наколенники.
BODY['mb4t'] = {
    S: grid({
        10: (8, 'wWWWKDGvGDKWwwv'),
        11: (7, 'wWWWWKKDGDKKWwwwv'),
        12: (7, 'wWWvKWWWWWWWKwwwv'),
        13: (7, 'vwwgKWWWWWwwKgvvg'),
        14: (7, 'KwWKWWWWwwwwvKwvK'),
        15: (7, 'KwWKgWWWwwwvgKwvK'),
        16: (7, 'KwWdKKKKKKKKKdwvK'),
        17: (7, 'KwWdKWWWwwwvKdwvK'),
        18: (7, 'KwWdKWGWGwGvKdwvK'),
        19: (7, 'KWWWKWWWwwwvKwwvv'),
        20: (7, 'KWWWKKgWwwgKKwwvv'),
        21: (8, 'KDDKKKKKKKKKDDK'),
        22: (10, 'KKKKKKKKKKK'),
        23: (10, 'KWWwK.KWwvK'),
        24: (10, 'KWWwK.KWwvK'),
        25: (10, 'KvggK.KvggK'),
        26: (10, 'GWWvG.GWwvG'),
        27: (10, 'KGGGK.KGGGK'),
        28: (10, 'KWWwK.KWwvK'),
        29: (9, 'DwWWwK.KwWwvD'),
        30: (9, 'dwWwwD.GwwwvG'),
        31: (9, 'DgKKgD.ggKKGd'),
    }),
    N: grid({
        10: (8, 'wWWWKKKKKKKWwwv'),
        11: (7, 'wWWWKWWWWWWWKwwwv'),
        12: (7, 'wWWvKWWWgWWvKwwwv'),
        13: (7, 'vwwgKWGGGGGvKgvvg'),
        14: (7, 'KwWKKGDYDDDGKKwvK'),
        15: (7, 'KwWKKGDDDDDGKKwvK'),
        16: (7, 'KwWdKGGGGGGGKdwvK'),
        17: (7, 'KwWdKKdGgGdKKdwvK'),
        18: (7, 'KwWdKKdGgGdKKdwvK'),
        19: (7, 'KWWWKKKdGdKKKwwvv'),
        20: (7, 'KWWWKKKKdKKKKwwvv'),
        21: (8, 'KDDKKKKKKKKKDDK'),
        22: (10, 'KKKKKKKKKKK'),
        23: (10, 'KWWwK.KWwvK'),
        24: (10, 'KWWwK.KWwvK'),
        25: (10, 'KvggK.KvggK'),
        26: (10, 'KKKKK.KKKKK'),
        27: (10, 'KWWwK.KWwvK'),
        28: (10, 'KWWwK.KWwvK'),
        29: (9, 'DwWWwK.KwWwvD'),
        30: (9, 'dwWwwD.GwwwvG'),
        31: (9, 'DgKKgD.ggKKGd'),
    }),
    E: grid({
        10: (13, 'KkkKD'),
        11: (10, 'wWWWWWvKWWv'),
        12: (9, 'wWWWWWWvKWWWv'),
        13: (9, 'vwWWWWvgKWWWv'),
        14: (9, 'KKKKKKKKKWWWv'),
        15: (10, 'KwWWWvKgWWvg'),
        16: (10, 'KwWWWvKKKKKK'),
        17: (10, 'KwWWvdKWWwvK'),
        18: (10, 'KWWWWvKWGwvK'),
        19: (10, 'KWWWWvKWWwvK'),
        20: (10, 'KKggKKKKgKKK'),
        21: (11, 'KKKKKKKKKK'),
        22: (12, 'KKKKKKKKK'),
        23: (12, 'KWWWwwvK'),
        24: (12, 'KWWWwwvK'),
        25: (12, 'KvgggvgK'),
        26: (12, 'GWWWwwvG'),
        27: (12, 'KGGGGGGK'),
        28: (12, 'KwWWwwvK'),
        29: (11, 'DwWWWwvKD'),
        30: (11, 'dwWWwwwwvG'),
        31: (11, 'DgKKKKgggGd'),
    }),
}


# МБ-3Р — разведка: лёгкий, без наплечников и пресса. Маленькие накладки на плечах, нагрудник, наручи,
# набедренники и наколенники; на поясе подсумки; мягкие ботинки.
BODY['mb3r'] = {
    S: grid({
        10: (11, 'KkDGvGDkK'),
        11: (8, 'kWwKkWWWWWkKwvk'),
        12: (8, 'WwvKWWWWWWvKwvg'),
        13: (8, 'KgkKWWWwwwvKkGK'),
        14: (8, 'KDkKgWWwwvgKkDK'),
        15: (7, 'KKDkKKgvvvgKKkDKK'),
        16: (7, 'KwWvKDDDDDDDKwvgK'),
        17: (7, 'KwWvKdDdKdDdKwvgK'),
        18: (7, 'KwWvKdDdKdDdKwvgK'),
        19: (7, 'KDkkKKKKKKKKKkkDK'),
        20: (7, 'KDkKKkkkKkkkKKkDK'),
        21: (8, 'kk.KKKKKKKKK.kk'),
        22: (10, 'KKKKKKKKKKK'),
        23: (11, 'KWwK.KWvK'),
        24: (11, 'KWwK.KWvK'),
        25: (11, 'KDkK.KkDK'),
        26: (11, 'KWWK.KWWK'),
        27: (11, 'KgvK.KvgK'),
        28: (11, 'KDkK.KkDK'),
        29: (10, 'DkKkK.KkKkD'),
        30: (9, 'dkkkkD.Dkkkkd'),
        31: (9, 'DDKKDD.DDKKDD'),
    }),
    N: grid({
        10: (11, 'KkDDDDDkK'),
        11: (8, 'kWwKkDDDDDkKwvk'),
        12: (8, 'WwvKWWWgWWvKwvg'),
        13: (8, 'KgkKWWWgwwvKkGK'),
        14: (8, 'KDkKgWWgwvgKkDK'),
        15: (7, 'KKDkKKKdDdKKKkDKK'),
        16: (7, 'KwWvKDDDDDDDKwvgK'),
        17: (7, 'KwWvKdDdKdDdKwvgK'),
        18: (7, 'KwWvKdDdKdDdKwvgK'),
        19: (7, 'KDkkKKKKKKKKKkkDK'),
        20: (7, 'KDkKKkkkKkkkKKkDK'),
        21: (8, 'kk.KKKKKKKKK.kk'),
        22: (10, 'KKKKKKKKKKK'),
        23: (11, 'KDkK.KkDK'),
        24: (11, 'KDkK.KkDK'),
        25: (11, 'KkkK.KkkK'),
        26: (11, 'KDDK.KDDK'),
        27: (11, 'KkkK.KkkK'),
        28: (11, 'KDkK.KkDK'),
        29: (10, 'DkKkK.KkKkD'),
        30: (9, 'dkkkkD.Dkkkkd'),
        31: (9, 'DDKKDD.DDKKDD'),
    }),
    E: grid({
        10: (14, 'KkDDK'),
        11: (12, 'WwvkKWWv'),
        12: (11, 'kWwvkKWWWv'),
        13: (11, 'KgvkkKWWwv'),
        14: (11, 'KDkkkKgWvg'),
        15: (11, 'KDkDkKKgvK'),
        16: (11, 'KwWWvKDDDK'),
        17: (11, 'KwWWvKdDdK'),
        18: (11, 'KwWvgKdDdK'),
        19: (11, 'KDkkKKKKKK'),
        20: (11, 'KDkkKkkkkK'),
        21: (11, 'KKKKKKkkKK'),
        22: (12, 'KKKKKKKK'),
        23: (13, 'KWWwvK'),
        24: (13, 'KWwwvK'),
        25: (13, 'KDkkDK'),
        26: (13, 'KWWWvK'),
        27: (13, 'KgvvgK'),
        28: (13, 'KDkkDK'),
        29: (12, 'DkKkkkKD'),
        30: (12, 'dkkkkkkkD'),
        31: (12, 'DDKKKKDDD'),
    }),
}

# МБ-4КП — космический пилот: гермокостюм с гермокольцом воротника, блок управления жизнеобеспечением на груди
# (индикаторы), подвесная система, оранжевые полосы, белые перчатки и магнитные ботинки.
BODY['mb4kp'] = {
    S: grid({
        10: (11, 'GvwWWWwvG'),
        11: (8, 'wWvKKDDDDDKKwwv'),
        12: (8, 'WWvKWWWWWWvKwwg'),
        13: (8, 'vgKKWKCOCKvKKgv'),
        14: (8, 'KDKKWKKKKKvKKDK'),
        15: (7, 'KDkKKWWWwwwvKKkDK'),
        16: (7, 'KOOKKDDDGDDDKKOOK'),
        17: (7, 'KwWvKDwWWwvDKwwvK'),
        18: (7, 'KwWvKDWWwwvDKwwvK'),
        19: (7, 'KWWvKDgwwvgDKwwvK'),
        20: (7, 'KWWWKKKKKKKKKwwvK'),
        21: (8, 'KK.KKDKKKDKK.KK'),
        22: (10, 'KKKKKKKKKKK'),
        23: (11, 'KWWK.KWvK'),
        24: (11, 'KWwK.KwvK'),
        25: (11, 'KDOK.KODK'),
        26: (11, 'KGGK.KGGK'),
        27: (11, 'KWwK.KWvK'),
        28: (11, 'KgvK.KvgK'),
        29: (10, 'GWWWK.KWWwG'),
        30: (9, 'GWWwvG.GWwwvG'),
        31: (9, 'KDDDDK.KDDDDK'),
    }),
    N: grid({
        10: (11, 'GvwWWWwvG'),
        11: (8, 'wWvKKDDDDDKKwwv'),
        12: (8, 'WWvKWWWgWWvKwwg'),
        13: (8, 'vgKKWWWgWwvKKgv'),
        14: (8, 'KDKKWWWgwwvKKDK'),
        15: (7, 'KDkKKgWWgwvgKKkDK'),
        16: (7, 'KOOKKDDDDDDDKKOOK'),
        17: (7, 'KwWvKKDkDkDKKwwvK'),
        18: (7, 'KwWvKKkDkDkKKwwvK'),
        19: (7, 'KWWvKKKKKKKKKwwvK'),
        20: (7, 'KWWWKKKKKKKKKwwvK'),
        21: (8, 'KK.KKKKKKKKK.KK'),
        22: (10, 'KKKKKKKKKKK'),
        23: (11, 'KDkK.KkDK'),
        24: (11, 'KDkK.KkDK'),
        25: (11, 'KDOK.KODK'),
        26: (11, 'KkkK.KkkK'),
        27: (11, 'KWwK.KWvK'),
        28: (11, 'KgvK.KvgK'),
        29: (10, 'GWWWK.KWWwG'),
        30: (9, 'GWWwvG.GWwwvG'),
        31: (9, 'KDDDDK.KDDDDK'),
    }),
    E: grid({
        10: (14, 'GvwWG'),
        11: (12, 'wWvKKDDK'),
        12: (11, 'wWWvKKWWWv'),
        13: (11, 'vgvKKKWWCK'),
        14: (11, 'KDkKKKWWKK'),
        15: (11, 'KDkKKKWwvK'),
        16: (11, 'KOOOKDDGDK'),
        17: (11, 'KwWWvKwWvK'),
        18: (11, 'KwWWvKWwvK'),
        19: (11, 'KWWWvKgwvK'),
        20: (11, 'KWWWWKKKKK'),
        21: (11, 'KKKKKKKKKK'),
        22: (12, 'KKKKKKKK'),
        23: (13, 'KWWwvK'),
        24: (13, 'KWwwvK'),
        25: (13, 'KOOODK'),
        26: (13, 'KGGGGK'),
        27: (13, 'KWWwvK'),
        28: (13, 'KgvvgK'),
        29: (12, 'GWWWwvG'),
        30: (12, 'GWWWWwwvG'),
        31: (12, 'KDDDDDDDK'),
    }),
}


def segmented(body, step, phase):
    """МБ-4Л (композитные пластины): силуэт МБ-4, пластины разбиты вертикальными швами комбинезона (ноги — поперёк)."""
    out = {}
    for d, g in body.items():
        g = copyg(g)
        for y in range(13, 32):
            for x in range(32):
                if g[y][x] in PLATE and ((x if y < 22 else y) + phase) % step == 0:
                    g[y][x] = 'D'
        out[d] = g
    return out


# --------------------------------------------------------------------------------------------------------------------
# Шлемы (y 2..10). V3: clean tanker dome + ear cups + integrated gas mask (dual lenses, side filter, chin).
# Drawn with absolute grid() so silhouette stays readable in-game (TWE L1 + M40 CBRN read).
# --------------------------------------------------------------------------------------------------------------------
def hgrid(rows):
    return grid({y: (8 + x, s) for y, (x, s) in ((y, (len(r) - len(r.lstrip('.')), r.strip('.'))) for y, r in rows.items())})


# V3 tank+gasmask — absolute 32x32 grids (no hgrid strip/re-center mush).
HELMETS = {
    'mb4': {
        # Front: TWE-like tanker dome + hanging ear pads; M40 dual round lenses; side filter cans; chin cup.
        S: grid({
            2: (11, 'wwWWWWwv'),
            3: (10, 'wWWWWWWWwv'),
            4: (9, 'dWWWWWWWWWwd'),
            5: (8, 'dWKk......kWWd'),
            6: (8, 'dv.kYYkkYYk.vd'),
            7: (8, 'dv.kDk..kDk.vd'),
            8: (9, 'gkDDggggDDkg'),
            9: (10, 'DKKDGGDKKD'),
            10: (11, 'gKKKKKKg'),
        }),
        N: grid({
            2: (11, 'wwWWWWwv'),
            3: (10, 'wWWWWWWWwv'),
            4: (9, 'dWWWWWWWWWwd'),
            5: (8, 'dWWWWWWWWWWwd'),
            6: (8, 'dvvwwwwwwwvvd'),
            7: (8, 'dvvvvvvvvvvvd'),
            8: (9, 'gvvvvvvvvvg'),
            9: (10, 'DKKDDDDKKD'),
            10: (11, 'gKKKKKKg'),
        }),
        E: grid({
            2: (12, 'wwWWWWv'),
            3: (11, 'wWWWWWWwv'),
            4: (10, 'dWWWWWWWwd'),
            5: (10, 'dWWw....kK'),
            6: (9, 'dvWWwkYYkKk'),
            7: (9, 'dvvwwkDkDkg'),
            8: (10, 'gvvDgggDKD'),
            9: (11, 'DKKKDDKK'),
            10: (12, 'gKKKKKg'),
        }),
    },
    'mb4t': {
        S: grid({
            1: (10, 'wwWWWWWWwv'),
            2: (9, 'wWWWWWWWWWwv'),
            3: (8, 'dWWWWWWWWWWWwd'),
            4: (7, 'dWWWWWWWWWWWWWwd'),
            5: (7, 'dWKk........kWWd'),
            6: (7, 'dv.kYYkkYYkk.vd'),
            7: (7, 'dv.kDk..kDk..vd'),
            8: (8, 'gkDDggggggDDkg'),
            9: (9, 'DKKDGGGGDKKD'),
            10: (10, 'gKKKKKKKKg'),
        }),
        N: grid({
            1: (10, 'wwWWWWWWwv'),
            2: (9, 'wWWWWWWWWWwv'),
            3: (8, 'dWWWWWWWWWWWwd'),
            4: (7, 'dWWWWWWWWWWWWWwd'),
            5: (7, 'dWWWWWWWWWWWWWwd'),
            6: (7, 'dvvwwwwwwwwwwvvd'),
            7: (7, 'dvvvvvvvvvvvvvd'),
            8: (8, 'gvvvvvvvvvvvg'),
            9: (9, 'DKKDDDDDDKKD'),
            10: (10, 'gKKKKKKKKg'),
        }),
        E: grid({
            1: (11, 'wWWWWWWv'),
            2: (10, 'wWWWWWWWwv'),
            3: (9, 'dWWWWWWWWWd'),
            4: (9, 'dWWWWWWWWWd'),
            5: (9, 'dWWw......kK'),
            6: (8, 'dvWWwkYYkkKk'),
            7: (8, 'dvvwwkDkDDkg'),
            8: (9, 'gvvDggggDKD'),
            9: (10, 'DKKKDDDDKK'),
            10: (11, 'gKKKKKKKg'),
        }),
    },
    'mb4l': {
        S: grid({
            3: (11, 'wwWWWWwv'),
            4: (10, 'dWWWWWWWwd'),
            5: (9, 'dWKk....kWWd'),
            6: (9, 'dv.kYYkYYk.vd'),
            7: (9, 'dv.kDk.kDk.vd'),
            8: (10, 'gkDDggDDkg'),
            9: (10, 'DKKDGGDKKD'),
            10: (11, 'gKKKKKKg'),
        }),
        N: grid({
            3: (11, 'wwWWWWwv'),
            4: (10, 'dWWWWWWWwd'),
            5: (9, 'dWWWWWWWWWwd'),
            6: (9, 'dvvwwwwwwvvd'),
            7: (9, 'dvvvvvvvvvvd'),
            8: (10, 'gvvvvvvvvg'),
            9: (10, 'DKKDDDDKKD'),
            10: (11, 'gKKKKKKg'),
        }),
        E: grid({
            3: (12, 'wwWWWWv'),
            4: (11, 'dWWWWWWwd'),
            5: (10, 'dWWw...kKk'),
            6: (10, 'dvWWkYYkKk'),
            7: (10, 'dvvwkDkDkg'),
            8: (11, 'gvDgggDKD'),
            9: (12, 'DKKDDKK'),
            10: (12, 'gKKKKKg'),
        }),
    },
    'mb3r': {
        S: grid({
            1: (21, 'K'),
            2: (11, 'wwWWWWwvK'),
            3: (10, 'wWWWWWWWwv'),
            4: (9, 'dWWWWWWWWWwd'),
            5: (9, 'dWKk....kWWd'),
            6: (9, 'dv.kYYkYYk.vd'),
            7: (9, 'dv.kDk.kDk.vd'),
            8: (10, 'gkDDggDDkg'),
            9: (10, 'DKKDGGDKKD'),
            10: (11, 'gKKKKKKg'),
        }),
        N: grid({
            1: (10, 'K'),
            2: (10, 'KwwWWWWwv'),
            3: (10, 'KwWWWWWWWwv'),
            4: (9, 'KdWWWWWWWWWwd'),
            5: (9, 'dWWWWWWWWWwd'),
            6: (9, 'dvvwwwwwwvvd'),
            7: (9, 'dvvvvvvvvvvd'),
            8: (10, 'gvvvvvvvvg'),
            9: (10, 'DKKDDDDKKD'),
            10: (11, 'gKKKKKKg'),
        }),
        E: grid({
            1: (16, 'K'),
            2: (12, 'wKWWWWv'),
            3: (11, 'wWWWWWWwv'),
            4: (10, 'dWWWWWWWwd'),
            5: (10, 'dWWw...kKk'),
            6: (10, 'dvWWkYYkKk'),
            7: (10, 'dvvwkDkDkg'),
            8: (11, 'gvDgggDKD'),
            9: (12, 'DKKDDKK'),
            10: (12, 'gKKKKKg'),
        }),
    },
    'mb4kp': {
        S: grid({
            2: (11, 'wwWWWWwv'),
            3: (10, 'wWWWWWWWwv'),
            4: (9, 'CdWWWWWWWWdC'),
            5: (9, 'dWKQQQQQQKWd'),
            6: (9, 'dv.kYYkYYk.vd'),
            7: (9, 'dv.kDk.kDk.vd'),
            8: (10, 'gkDDggDDkg'),
            9: (10, 'gKvvvvvvKg'),
            10: (11, 'gKKKKKKg'),
        }),
        N: grid({
            2: (11, 'wwWWWWwv'),
            3: (10, 'wWWWWWWWwv'),
            4: (9, 'CdWWWWWWWWdC'),
            5: (9, 'dWWWWWWWWWwd'),
            6: (9, 'dvvwwwwwwvvd'),
            7: (9, 'dvvvvvvvvvvd'),
            8: (10, 'gvvvvvvvvg'),
            9: (10, 'gKvvvvvvKg'),
            10: (11, 'gKKKKKKg'),
        }),
        E: grid({
            2: (12, 'wwWWWWv'),
            3: (11, 'wWWWWWWwv'),
            4: (10, 'dWWWWWWKC'),
            5: (10, 'dWWWKQQQK'),
            6: (10, 'dvWWkYYkQ'),
            7: (10, 'dvvwkDkDk'),
            8: (11, 'gvDgggDKD'),
            9: (12, 'gKvvvvKg'),
            10: (12, 'gKKKKKg'),
        }),
    },
}


def helmet_grids(cls):
    h = HELMETS[cls]
    g = {d: h[d] for d in (S, N, E)}
    g[W] = mirror(g[E])
    return g


# --------------------------------------------------------------------------------------------------------------------
# Разбивка на слои
# --------------------------------------------------------------------------------------------------------------------
def part_of(d, x, y):
    if y <= 9:
        return 'helmet'
    if d in (S, N):
        right_screen_left = d == S
        if y <= 21:
            if x <= 10:
                return 'arm_right' if right_screen_left else 'arm_left'
            if x >= 20:
                return 'arm_left' if right_screen_left else 'arm_right'
            return 'torso'
        if x <= 14:
            return 'leg_right' if right_screen_left else 'leg_left'
        if x >= 16:
            return 'leg_left' if right_screen_left else 'leg_right'
        return 'torso'
    # Восток: правая рука/нога спереди. Запад — зеркало востока, спереди левые.
    xx = x if d == E else 31 - x
    near = 'right' if d == E else 'left'
    far = 'left' if d == E else 'right'
    if y <= 21:
        return 'arm_' + near if xx <= 15 else 'torso'
    return 'leg_' + near if xx <= 15 else 'leg_' + far


def full_body(cls_body):
    b = dict(cls_body)
    b[W] = mirror(b[E])
    return b


_HUMAN = {}


def human_mask(d):
    """Силуэт человека (parts.rsi) — комбинезон закрывает его целиком, кожа не просвечивает."""
    if not _HUMAN:
        base = os.path.join(ROOT, 'Resources/Textures/Mobs/Species/Human/parts.rsi')
        for dd in range(4):
            m = [[False] * 32 for _ in range(32)]
            for part in ('head_m', 'torso_m', 'l_arm', 'r_arm', 'l_hand', 'r_hand', 'l_leg', 'r_leg', 'l_foot',
                         'r_foot'):
                im = Image.open(os.path.join(base, part + '.png')).convert('RGBA')
                fr = im.crop(((dd % 2) * 32, (dd // 2) * 32, (dd % 2) * 32 + 32, (dd // 2) * 32 + 32)).load()
                for y in range(32):
                    for x in range(32):
                        if fr[x, y][3]:
                            m[y][x] = True
            _HUMAN[dd] = m
    return _HUMAN[d]


def split(body, exo_style):
    """Тело -> экзоскелет (комбинезон с рамой) + пластины по частям."""
    layers = {p: {} for p in PARTS}
    exo = {}
    for d in range(4):
        g = body[d]
        ex = [['.'] * 32 for _ in range(32)]
        hm = human_mask(d)
        for y in range(10, 32):
            for x in range(32):
                if hm[y][x] and g[y][x] == '.':
                    ex[y][x] = 'K'
        parts = {p: [['.'] * 32 for _ in range(32)] for p in PARTS}
        for y in range(10, 32):
            for x in range(32):
                ch = g[y][x]
                if ch == '.':
                    continue
                p = part_of(d, x, y)
                if ch in PLATE and p in parts:
                    parts[p][y][x] = ch
                    ex[y][x] = 'k'
                elif ch in PLATE:
                    ex[y][x] = 'k'
                elif ch in SUIT:
                    ex[y][x] = ch
                else:  # детали (индикаторы, пряжки) — на пластинах торса
                    parts['torso' if p not in parts else p][y][x] = ch
                    ex[y][x] = 'k'
        frame(d, ex, exo_style)
        exo[d] = ex
        for p in PARTS:
            layers[p][d] = parts[p]
    return exo, layers


def frame(d, ex, style):
    """Рама экзоскелета: стойки по рукам и ногам (suit letters — always black undersuit)."""
    strut = 'K' if style != 'light' else 'D'
    joint = 'k' if style != 'light' else 'd'
    for limb in ('arm', 'leg'):
        for side in ('left', 'right'):
            p = limb + '_' + side
            ys = range(11, 21) if limb == 'arm' else range(22, 29)
            for y in ys:
                xs = [x for x in range(32) if ex[y][x] != '.' and part_of(d, x, y) == p]
                if len(xs) < 3:
                    continue
                c = xs[len(xs) // 2]
                ex[y][c] = strut
                if style == 'heavy' and len(xs) >= 4:
                    ex[y][xs[len(xs) // 2 - 1]] = 'd'
            jy = 15 if limb == 'arm' else 26
            xs = [x for x in range(32) if ex[jy][x] != '.' and part_of(d, x, jy) == p]
            if len(xs) >= 3:
                ex[jy][xs[len(xs) // 2]] = joint
    # Хребет и силовой блок на спине.
    if d == N:
        for y in range(11, 21):
            ex[y][15] = strut
        ex[13][15] = joint
        ex[17][15] = joint


def damage(layer, part, level):
    """Повреждения: трещины, нагар, сколы. Детерминированный узор на каждую часть."""
    out = {}
    for d, g in layer.items():
        g = copyg(g)
        for y in range(32):
            for x in range(32):
                ch = g[y][x]
                if ch not in PLATE:
                    continue
                hsh = int(hashlib.md5(f'{part}:{d}:{x}:{y}'.encode()).hexdigest()[:4], 16) / 65535
                if level == 'broken' and hsh < 0.12:
                    g[y][x] = '.'  # скол — виден комбинезон экзоскелета
                elif hsh < (0.14 if level == 'damaged' else 0.28):
                    g[y][x] = DARKER[ch]
                    if hsh < 0.06:
                        g[y][x] = 'd'  # нагар
                elif level == 'broken' and hsh > 0.9:
                    g[y][x] = 'D'  # трещина
        out[d] = g
    return out


# --------------------------------------------------------------------------------------------------------------------
# Спецсистемы, нашивка, ранец
# --------------------------------------------------------------------------------------------------------------------
def special_grids(name):
    """Спецсистема сидит на спине: видна сзади и сбоку; спереди — только то, что торчит над плечами."""
    def back(rows):
        return grid(rows)
    packs = {
        'automed': ({11: (12, 'KvvvvvK'), 12: (12, 'KvwRwvK'), 13: (12, 'KvRRRvK'), 14: (12, 'KvwRwvK'),
                     15: (12, 'KvvvvvK'), 16: (12, 'KDDCDDK')}, {12: (8, 'Kvv'), 13: (8, 'KRv'), 14: (8, 'Kvv'),
                                                                  15: (8, 'KDC')}, {}),
        'storage': ({12: (11, 'KDDDDDDDK'), 13: (11, 'KdddddddK'), 14: (11, 'KdDDGDDdK'), 15: (11, 'KdddddddK'),
                     16: (11, 'KdddddddK'), 17: (11, 'KKKKKKKKK')}, {12: (7, 'KDDK'), 13: (7, 'KddK'),
                                                                      14: (7, 'KdGK'), 15: (7, 'KddK'),
                                                                      16: (7, 'KKKK')}, {}),
        'tanks': ({10: (12, 'O...O'), 11: (11, 'KGGKKGGK'), 12: (11, 'KgGKKgGK'), 13: (11, 'KgGKKgGK'),
                   14: (11, 'KgGKKgGK'), 15: (11, 'KgGKKgGK'), 16: (11, 'KgGKKgGK'), 17: (11, 'KGGKKGGK')},
                  {10: (8, 'O'), 11: (7, 'KGGK'), 12: (7, 'KgGK'), 13: (7, 'KgGK'), 14: (7, 'KgGK'),
                   15: (7, 'KgGK'), 16: (7, 'KGGK')}, {9: (20, 'O'), 10: (20, 'G')}),
        'shotgun': ({7: (20, 'K'), 8: (20, 'K'), 9: (19, 'KK'), 10: (18, 'KDK'), 11: (12, 'KDDDDDK'),
                     12: (12, 'KdGGGdK'), 13: (12, 'KdddddK'), 14: (12, 'KKKKKKK')},
                    {6: (10, 'K'), 7: (10, 'K'), 8: (10, 'K'), 9: (9, 'KD'), 10: (8, 'KDK'), 11: (7, 'KDDK'),
                     12: (7, 'KdGK'), 13: (7, 'KKKK')}, {7: (10, 'K'), 8: (10, 'K'), 9: (10, 'K')}),
        'flamer': ({11: (12, 'KRRRRRK'), 12: (12, 'KROOORK'), 13: (12, 'KRRRRRK'), 14: (12, 'KRRRRRK'),
                    15: (12, 'KRRRRRK'), 16: (12, 'KKGGGKK'), 17: (14, 'KDK')},
                   {11: (7, 'KRRK'), 12: (7, 'KROK'), 13: (7, 'KRRK'), 14: (7, 'KRRK'), 15: (7, 'KKGK'),
                    16: (9, 'D'), 17: (10, 'D')}, {}),
        'lifesupport': ({11: (12, 'KvvvvvK'), 12: (12, 'KCvGvCK'), 13: (12, 'KvvGvvK'), 14: (12, 'KvvGvvK'),
                         15: (12, 'KCvGvCK'), 16: (12, 'KKKKKKK'), 9: (13, 'D...D'), 10: (13, 'D...D')},
                        {11: (8, 'KvK'), 12: (8, 'KCK'), 13: (8, 'KvK'), 14: (8, 'KvK'), 15: (8, 'KCK'),
                         16: (8, 'KKK'), 9: (10, 'D'), 10: (10, 'D')}, {}),
        'comms': ({12: (12, 'KDDDDDK'), 13: (12, 'KdGdYdK'), 14: (12, 'KdddddK'), 15: (12, 'KDDDDDK'),
                   16: (12, 'KKKKKKK'), 6: (17, 'K'), 7: (17, 'K'), 8: (17, 'K'), 9: (17, 'K'), 10: (17, 'K'),
                   11: (17, 'K')},
                  {12: (8, 'KDK'), 13: (8, 'KYK'), 14: (8, 'KdK'), 15: (8, 'KKK'), 6: (8, 'K'), 7: (8, 'K'),
                   8: (8, 'K'), 9: (8, 'K'), 10: (8, 'K'), 11: (8, 'K')}, {5: (11, 'K'), 6: (11, 'K'), 7: (11, 'K'),
                                                                          8: (11, 'K')}),
        'shield': ({11: (11, 'C.......C'), 12: (11, 'b.......b')},
                   {12: (18, 'bC'), 13: (18, 'Kb')},
                   {12: (14, 'bCb'), 13: (14, 'KbK')}),
        'cloak': ({12: (12, 'KDDDDDK'), 13: (12, 'KDCDCDK'), 14: (12, 'KDDGDDK'), 15: (12, 'KKKKKKK'),
                   8: (15, 'G'), 9: (15, 'G'), 10: (15, 'K'), 11: (15, 'K')},
                  {12: (8, 'KDK'), 13: (8, 'KCK'), 14: (8, 'KDK'), 15: (8, 'KKK'), 9: (9, 'G'), 10: (9, 'G'),
                   11: (9, 'K')}, {}),
    }
    n_rows, e_rows, s_rows = packs[name]
    g = {N: back(n_rows), E: back(e_rows), S: back(s_rows)}
    g[W] = mirror(g[E])
    return g


# Наплечник цвета отряда (решение автора 2026-12-03): весь правый наплечник перекрашивается. Слой — тот же наплечник
# в оттенках серого (свет и тени сохраняются), код красит его в цвет отряда (color слоя = умножение).
GRAY = {'W': '#ffffff', 'w': '#ececec', 'v': '#d4d4d4', 'g': '#b0b0b0', 'G': '#888888', 'd': '#5c5c5c',
        'D': '#3c3c3c', 'k': '#222222', 'K': '#101010'}
PAULDRON_MAX_Y = 13  # наплечник — верх правой руки, до локтевого шва


def patch_grids(arm_right):
    """Правый наплечник из слоя пластины правой руки (с её повреждениями): только пиксели плеча."""
    out = {}
    for d, g in arm_right.items():
        out[d] = [[ch if y <= PAULDRON_MAX_Y and ch in GRAY else '.' for ch in row] for y, row in enumerate(g)]
    return out


def module_pack_grids():
    """Ранец для запасных пластин: плоский короб с торчащими краями пластин."""
    n = grid({10: (11, 'wWWwWWvg'), 11: (10, 'KKKKKKKKKK'), 12: (10, 'KDDDDDDDDK'), 13: (10, 'KDddddddDK'),
              14: (10, 'KDdGGGGdDK'), 15: (10, 'KDddddddDK'), 16: (10, 'KDddddddDK'), 17: (10, 'KDDDDDDDDK'),
              18: (10, 'KKKKKKKKKK'), 19: (11, 'D......D')})
    e = grid({10: (8, 'wW'), 11: (7, 'KKKK'), 12: (7, 'KDDK'), 13: (7, 'KdDK'), 14: (7, 'KdGK'),
              15: (7, 'KdDK'), 16: (7, 'KdDK'), 17: (7, 'KDDK'), 18: (7, 'KKKK')})
    s = grid({10: (11, 'K.......K'), 11: (11, 'K.......K')})  # лямки
    g = {S: s, N: n, E: e, W: mirror(e)}
    icon = grid({8: (11, 'wWWwWWvg'), 9: (10, 'KKKKKKKKKK'), 10: (10, 'KDDDDDDDDK'), 11: (10, 'KDddddddDK'),
                 12: (10, 'KDdGGGGdDK'), 13: (10, 'KDddddddDK'), 14: (10, 'KDdDDDDdDK'), 15: (10, 'KDddddddDK'),
                 16: (10, 'KDddddddDK'), 17: (10, 'KDddddddDK'), 18: (10, 'KDDDDDDDDK'), 19: (10, 'KKKKKKKKKK'),
                 20: (11, 'DD....DD')})
    return g, icon


# --------------------------------------------------------------------------------------------------------------------
# Сборка
# --------------------------------------------------------------------------------------------------------------------
def classes():
    b4 = full_body(BODY['mb4'])
    b4t = full_body(BODY['mb4t'])
    return {
        # id: (тело, шлем, стиль рамы)
        'mb4': (b4, 'mb4', 'medium'),
        'mb4t': (b4t, 'mb4t', 'heavy'),
        'mb4l': (segmented(b4, 3, 0), 'mb4l', 'light'),
        'mb3r': (full_body(BODY['mb3r']), 'mb3r', 'light'),
        'mb4kp': (full_body(BODY['mb4kp']), 'mb4kp', 'medium'),
    }


SPECIALS = ['automed', 'storage', 'tanks', 'shotgun', 'flamer', 'lifesupport', 'comms', 'cloak']


def render(g, pal, only=None):
    im = Image.new('RGBA', (32, 32), (0, 0, 0, 0))
    px = im.load()
    for y in range(32):
        for x in range(32):
            ch = g[y][x]
            if ch == '.' or (only is not None and ch not in only):
                continue
            px[x, y] = rgb(pal[ch])
    return im


def sheet(frames):
    """4 направления в сетку 2x2 (юг, север, восток, запад) — как в RSI."""
    im = Image.new('RGBA', (64, 64), (0, 0, 0, 0))
    for i, f in enumerate(frames):
        im.paste(f, ((i % 2) * 32, (i // 2) * 32))
    return im


def centered(img):
    bbox = img.getbbox()
    out = Image.new('RGBA', (32, 32), (0, 0, 0, 0))
    if not bbox:
        return out
    c = img.crop(bbox)
    out.paste(c, ((32 - c.width) // 2, (32 - c.height) // 2))
    return out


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
    meta = {'version': 1, 'license': LICENSE, 'copyright': COPYRIGHT, 'size': {'x': 32, 'y': 32},
            'states': meta_states}
    with open(os.path.join(path, 'meta.json'), 'w', encoding='utf-8') as fh:
        json.dump(meta, fh, indent=4, ensure_ascii=False)
        fh.write('\n')


# --------------------------------------------------------------------------------------------------------------------
# ЭМБ-5 ассоциативного десантника ЗГА (перерисовка 2026-12-03): силуэт и стиль МБ-4 автора, белые пластины с голубыми
# полосами, тёмно-синий комбинезон; шлем в духе Max Tac — гладкий закрытый, по три голубых визора с каждой стороны,
# расставленных как глаза паука, в габаритах обычного шлема. Пехотный щит — отдельный модуль (special_shield).
# --------------------------------------------------------------------------------------------------------------------
OUT_EMB5_OUTER = os.path.join(TEX, 'OuterClothing/ModularArmor/EMB5')
OUT_EMB5_HEAD = os.path.join(TEX, 'Head/ModularArmor/EMB5')
EMB5_PAL = {
    'W': '#ffffff', 'w': '#e8eef5', 'v': '#cbd6e2', 'g': '#a6b4c6', 'G': '#7a899e',
    'd': '#2d3a50', 'D': '#222d3f', 'k': '#18202d', 'K': '#0d121a',
    'Y': '#7fdcff', 'Q': '#7fdcff', 'C': '#46d0ff', 'B': '#2f8fe0', 'b': '#3fb8ff',
    'R': '#c82828', 'O': '#e6821e', 'P': '#ffffff',
}
EMB5_HELMET = {
    S: {2: '.....wWWWv', 3: '....wWWWWWv', 4: '...wWWWWWWwv', 5: '...WYKWWWKYv', 6: '...wKYKWKYKv',
        7: '...vkKYKYKkg', 8: '....gKDDDKg', 9: '.....KDbDK'},
    N: {2: '.....wWWWv', 3: '....wWWWWWv', 4: '...wWWWWWWwv', 5: '...WWWWbWWwv', 6: '...wWWWbWwvg',
        7: '...vWWwbwvvg', 8: '....gvvbvvg', 9: '.....KDDDK'},
    E: {2: '.....wWWWv', 3: '....wWWWWWv', 4: '....wWWWWWWv', 5: '....wWWWYKKK', 6: '....wWWWKYKK',
        7: '....vWWwKKYKK', 8: '....gvWwvKDKb', 9: '.....gvvKbbK'},
}
EMB5_SPECIALS = SPECIALS + ['shield']
EMB5_STRIPES = (15, 18, 24, 29)  # голубые полосы по пластинам: низ нагрудника, наручи, бёдра, голени


def emb5_body():
    """Тело МБ-4 автора с голубыми полосами ЭМБ-5."""
    out = {}
    for d, g in full_body(BODY['mb4']).items():
        g = copyg(g)
        for y in EMB5_STRIPES:
            for x in range(32):
                if g[y][x] in 'Wwv':
                    g[y][x] = 'b' if g[y][x] == 'W' else 'B'
        out[d] = g
    return out


def emb5_helmet_grids():
    g = {d: hgrid(EMB5_HELMET[d]) for d in (S, N, E)}
    g[W] = mirror(g[E])
    return g


def build_emb5():
    pal = EMB5_PAL
    exo, layers = split(emb5_body(), 'medium')
    states = [('icon', centered(render(exo[S], pal)), 1),
              ('equipped-OUTERCLOTHING', sheet([render(exo[d], pal) for d in range(4)]), 4)]
    for p in PARTS:
        for lvl in ('', '_damaged', '_broken'):
            lay = layers[p] if not lvl else damage(layers[p], p, lvl[1:])
            states.append((p + lvl, sheet([render(lay[d], pal) for d in range(4)]), 4))
        states.append(('icon_' + p, centered(render(layers[p][S], pal)), 1))
    write_rsi(os.path.join(OUT_EMB5_OUTER, 'emb5.rsi'), states)

    hg = emb5_helmet_grids()
    hframes = [render(hg[d], pal) for d in range(4)]
    glow = [render(hg[d], pal, GLOW) for d in range(4)]
    write_rsi(os.path.join(OUT_EMB5_HEAD, 'emb5_helmet.rsi'), [
        ('icon', centered(hframes[S]), 1),
        ('icon-unshaded', centered_like(hframes[S], glow[S]), 1),
        ('equipped-head', sheet(hframes), 4),
        ('equipped-head-unshaded', sheet(glow), 4),
    ])

    sp_states = []
    for name in EMB5_SPECIALS:
        sg = special_grids(name)
        sp_states.append(('special_' + name, sheet([render(sg[d], pal) for d in range(4)]), 4))
        icon = sg[S] if name == 'shield' else sg[N]
        sp_states.append(('icon_' + name, centered(render(icon, pal)), 1))
    write_rsi(os.path.join(OUT_EMB5_OUTER, 'emb5_specials.rsi'), sp_states)
    return exo, layers, hg


def build():
    """Пишет все RSI, возвращает данные для превью."""
    preview = {}
    for fac, pal in PALETTES.items():
        for cls, (body, helm, style) in classes().items():
            body_use = enrich_onk_detail(body) if fac == 'onk' else body
            exo, layers = split(body_use, style)
            states = [('icon', centered(render(exo[S], pal)), 1),
                      ('equipped-OUTERCLOTHING', sheet([render(exo[d], pal) for d in range(4)]), 4)]
            for p in PARTS:
                for lvl in ('', '_damaged', '_broken'):
                    lay = layers[p] if not lvl else damage(layers[p], p, lvl[1:])
                    states.append((p + lvl, sheet([render(lay[d], part_pal(fac, p, pal)) for d in range(4)]), 4))
                states.append(('icon_' + p, centered(render(layers[p][S], part_pal(fac, p, pal))), 1))
            for lvl in ('', '_damaged', '_broken'):
                arm = layers['arm_right'] if not lvl else damage(layers['arm_right'], 'arm_right', lvl[1:])
                pg = patch_grids(arm)
                states.append(('patch' + lvl, sheet([render(pg[d], GRAY) for d in range(4)]), 4))
            write_rsi(os.path.join(OUT_OUTER, f'{fac}_{cls}.rsi'), states)

            # Helmets: V4 CMU composite written after build() via helmets_v4.py
            hg = helmet_grids(helm)
            preview[(fac, cls)] = (exo, layers, hg)

        sp_states = []
        for name in SPECIALS:
            sg = special_grids(name)
            sp_states.append(('special_' + name, sheet([render(sg[d], pal) for d in range(4)]), 4))
            sp_states.append(('icon_' + name, centered(render(sg[N], pal)), 1))
        write_rsi(os.path.join(OUT_OUTER, f'{fac}_specials.rsi'), sp_states)

        mg, micon = module_pack_grids()
        write_rsi(os.path.join(OUT_BACK, f'{fac}_module_pack.rsi'), [
            ('icon', render(micon, pal), 1),
            ('equipped-BACKPACK', sheet([render(mg[d], pal) for d in range(4)]), 4),
        ])
    preview[('emb5', 'emb5')] = build_emb5()
    # V4 helmets: CMU M40 gasmask + TWE/IVAS/CLF shell (overwrites grid helmets)
    import helmets_v4
    helmets_v4.build()
    return preview


def centered_like(base, img):
    """Смещает img так же, как centered() смещает base (для unshaded-иконки)."""
    bbox = base.getbbox()
    out = Image.new('RGBA', (32, 32), (0, 0, 0, 0))
    if not bbox:
        return out
    c = img.crop(bbox)
    out.paste(c, ((32 - c.width) // 2, (32 - c.height) // 2))
    return out


def compose(fac, cls, preview, d, damaged=None, special=None, patch=True, special2=None):
    pal = EMB5_PAL if fac == 'emb5' else PALETTES[fac]
    exo, layers, hg = preview[(fac, cls)]
    im = render(exo[d], pal)
    for p in PARTS:
        lay = layers[p] if not damaged else damage(layers[p], p, damaged)
        im.alpha_composite(render(lay[d], part_pal(fac, p, pal)))
    if patch:
        arm = layers['arm_right'] if not damaged else damage(layers['arm_right'], 'arm_right', damaged)
        pt = render(patch_grids(arm)[d], GRAY)
        px = pt.load()
        tint = patch if isinstance(patch, tuple) else (200, 50, 50)
        for y in range(32):
            for x in range(32):
                r, g, b, a = px[x, y]
                if a:
                    px[x, y] = (r * tint[0] // 255, g * tint[1] // 255, b * tint[2] // 255, a)
        im.alpha_composite(pt)
    for sp in (special, special2):
        if sp:
            im.alpha_composite(render(special_grids(sp)[d], pal))
    im.alpha_composite(render(hg[d], HELMET_PALETTES.get(fac, pal)))
    return im


if __name__ == '__main__':
    build()
