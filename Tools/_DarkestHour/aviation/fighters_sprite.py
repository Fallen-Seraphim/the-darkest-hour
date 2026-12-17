"""Спрайты истребителя «Сапсан» (по образу F-5C) и тяжёлого истребителя «Беркут» (по образу F-35), вид сверху, нос вверх.

Решение автора 2026-12-03: к штурмовику «Кречет» добавляются истребитель (оружие и для бреющего, и для атмосферы,
4 подвески, без брони) и тяжёлый истребитель (без бреющего, 6 подвесок, только высокоточное). Гамма — как у штурмовика:
воронёная сталь, белые и чёрные полосы, золотая окантовка. Кабина — там же, где у штурмовика (кресло и фонарь общие по
геометрии): фонарь — состояния «canopy_open» и «canopy_closed», подвесы — «hp{узел}_{тип}» из спрайтов RMC-14.

Запуск из корня: python3 Tools/_DarkestHour/aviation/fighters_sprite.py"""
import json
import os
from PIL import Image, ImageDraw

S = 160
EDGE = (24, 26, 30, 255)
WHITE = (226, 228, 230, 255)
BLACK = (20, 21, 24, 255)
GOLD = (201, 162, 39, 255)
DARK = (30, 31, 35, 255)
TUB = (38, 40, 44, 255)
SCREEN = (90, 170, 120, 255)
AMBER = (214, 160, 52, 255)
NAV_R = (230, 70, 60, 255)
NAV_G = (90, 220, 120, 255)
NAV_W = (240, 240, 240, 255)

# Сапсан: светлая сталь; Беркут: тёмная «малозаметная» сталь.
STEEL = dict(body=(84, 90, 98, 255), light=(114, 120, 130, 255), lighter=(138, 144, 154, 255), dark=(58, 62, 68, 255),
             panel=(68, 72, 80, 255))
STEALTH = dict(body=(64, 68, 74, 255), light=(82, 87, 94, 255), lighter=(100, 106, 114, 255), dark=(46, 49, 54, 255),
               panel=(54, 57, 63, 255))


def outline(im):
    a = im.split()[3]
    out = Image.new('RGBA', im.size, (0, 0, 0, 0))
    w, h = im.size
    for y in range(h):
        for x in range(w):
            if a.getpixel((x, y)) == 0 and any(
                    0 <= x + dx < w and 0 <= y + dy < h and a.getpixel((x + dx, y + dy)) > 0
                    for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                out.putpixel((x, y), EDGE)
    out.alpha_composite(im)
    return out


def mirror(points):
    return [(S - x, y) for x, y in points]


def both(d, points, **kw):
    d.polygon(points, **kw)
    d.polygon(mirror(points), **kw)


def cockpit(d):
    """Кабина изнутри — та же геометрия, что у штурмовика (фонарь ложится поверх пилота)."""
    d.ellipse([72, 30, 88, 62], fill=EDGE)
    d.ellipse([73, 31, 87, 61], fill=TUB)
    d.rectangle([75, 34, 85, 37], fill=DARK)
    d.point((77, 35), fill=SCREEN)
    d.point((80, 35), fill=AMBER)
    d.point((83, 35), fill=SCREEN)
    d.line([(74, 42), (74, 54)], fill=(60, 62, 66, 255))
    d.line([(86, 42), (86, 54)], fill=(60, 62, 66, 255))
    d.rectangle([77, 44, 83, 57], fill=EDGE)
    d.rectangle([78, 45, 82, 56], fill=(60, 52, 40, 255))
    d.rectangle([78, 41, 82, 44], fill=EDGE)
    d.rectangle([79, 42, 81, 43], fill=(200, 160, 40, 255))


def pylons(d, xs, y0, y1, c):
    for x in xs:
        d.rectangle([x - 2, y0, x + 2, y1], fill=DARK)
        d.rectangle([x - 1, y0 + 1, x + 1, y1 - 1], fill=c['dark'])
        d.line([(x - 3, (y0 + y1) // 2), (x + 3, (y0 + y1) // 2)], fill=BLACK)


# ------------------------------------------------------------------ Сапсан (F-5C)

FIGHTER_PYLONS = (46, 62, 98, 114)


def fighter():
    c = STEEL
    im = Image.new('RGBA', (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)

    # крыло: тонкое трапециевидное, небольшая стреловидность по передней кромке, законцовки с пусковыми рельсами
    wing = [(74, 70), (30, 96), (28, 104), (74, 104)]
    both(d, wing, fill=c['body'])
    both(d, [(74, 70), (30, 96), (31, 99), (74, 76)], fill=c['light'])                    # передняя кромка
    for x in (40, 56):
        d.line([(x, 93 - (x - 30) // 3), (x, 103)], fill=c['panel'])
        d.line([(S - x, 93 - (x - 30) // 3), (S - x, 103)], fill=c['panel'])
    for x0 in (24, 132):                                                                  # рельсы на законцовках
        d.rectangle([x0, 88, x0 + 4, 108], fill=c['dark'])
        d.rectangle([x0 + 1, 89, x0 + 3, 107], fill=WHITE)
        d.rectangle([x0 + 1, 89, x0 + 3, 91], fill=BLACK)
    d.point((26, 87), fill=NAV_R)
    d.point((134, 87), fill=NAV_G)
    # полосы и ромбы на крыле
    for x0 in (36, 120):
        d.line([(x0, 98), (x0 + 4, 98)], fill=WHITE)
        d.line([(x0, 100), (x0 + 4, 100)], fill=BLACK)
    for cx in (52, 108):
        d.polygon([(cx, 94), (cx + 4, 98), (cx, 102), (cx - 4, 98)], fill=GOLD)
        d.point((cx, 98), fill=BLACK)

    # наплывы крыла (LERX) вдоль фюзеляжа
    both(d, [(73, 48), (66, 66), (66, 72), (74, 72)], fill=c['light'])

    # горизонтальное оперение
    both(d, [(76, 126), (54, 140), (54, 145), (76, 142)], fill=c['body'])
    both(d, [(76, 126), (54, 140), (55, 141), (76, 129)], fill=c['light'])
    for x0 in (55, 101):
        d.rectangle([x0, 141, x0 + 3, 144], fill=WHITE)

    # фюзеляж: длинный «игольчатый» нос, два двигателя сзади
    body = [(80, 4), (83, 14), (86, 30), (88, 48), (89, 70), (89, 120), (88, 148), (72, 148), (71, 120), (71, 70),
            (72, 48), (74, 30), (77, 14)]
    d.polygon(body, fill=c['body'])
    d.polygon([(80, 4), (77, 14), (74, 30), (72, 48), (71, 70), (71, 120), (72, 148), (78, 148), (78, 14)],
              fill=c['light'])
    d.polygon([(80, 4), (82, 12), (78, 12)], fill=BLACK)                                  # ПВД и радиопрозрачный нос
    d.line([(80, 0), (80, 4)], fill=c['lighter'])
    d.polygon([(76, 20), (84, 20), (85, 24), (75, 24)], fill=WHITE)                       # носовая полоса
    d.line([(75, 25), (85, 25)], fill=GOLD)
    for y in (66, 96, 120):
        d.line([(72, y), (88, y)], fill=c['panel'])
    d.line([(80, 64), (80, 112)], fill=c['dark'])                                         # гаргрот

    # воздухозаборники по бокам за кабиной
    for x_in, x_out in ((71, 64), (89, 96)):
        d.polygon([(x_in, 50), (x_out, 54), (x_out, 68), (x_in, 68)], fill=c['dark'])
        d.polygon([(x_in, 50), (x_out, 54), (x_out, 57), (x_in, 54)], fill=BLACK)

    # киль (сверху — узкая полоса) и сопла
    d.rectangle([79, 112, 81, 150], fill=c['dark'])
    d.line([(80, 113), (80, 149)], fill=c['lighter'])
    d.rectangle([79, 140, 81, 146], fill=WHITE)
    for x in (74, 86):
        d.ellipse([x - 4, 146, x + 4, 154], fill=DARK)
        d.ellipse([x - 2, 148, x + 2, 152], fill=(70, 60, 50, 255))
    d.point((80, 151), fill=NAV_W)

    pylons(d, FIGHTER_PYLONS, 96, 112, c)
    cockpit(d)
    return outline(im)


# ------------------------------------------------------------------ Беркут (F-35)

HEAVY_PYLONS = (30, 44, 58, 102, 116, 130)


def heavy():
    c = STEALTH
    im = Image.new('RGBA', (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)

    # крыло: трапеция, передняя кромка стреловидна, задняя — чуть вперёд
    wing = [(60, 62), (12, 104), (12, 116), (60, 118)]
    both(d, wing, fill=c['body'])
    both(d, [(60, 62), (12, 104), (13, 107), (60, 68)], fill=c['light'])
    both(d, [(60, 116), (12, 114), (12, 116), (60, 118)], fill=c['dark'])                 # закрылки
    d.point((13, 103), fill=NAV_R)
    d.point((147, 103), fill=NAV_G)
    for x0 in (20, 136):                                                                  # полосы у законцовок
        d.line([(x0, 102 - (x0 - 12) // 5 if x0 < 80 else 102), (x0, 115)], fill=WHITE)
        d.line([(x0 + 2, 101 if x0 < 80 else 101), (x0 + 2, 115)], fill=BLACK)
    for cx in (40, 120):
        d.polygon([(cx, 96), (cx + 5, 101), (cx, 106), (cx - 5, 101)], fill=GOLD)
        d.polygon([(cx, 98), (cx + 3, 101), (cx, 104), (cx - 3, 101)], fill=BLACK)

    # цельноповоротные стабилизаторы
    both(d, [(62, 124), (36, 138), (36, 150), (62, 148)], fill=c['body'])
    both(d, [(62, 124), (36, 138), (37, 140), (62, 128)], fill=c['light'])

    # широкий несущий фюзеляж: ромбовидный нос, кили по бокам, одно сопло
    body = [(80, 6), (86, 18), (92, 34), (100, 50), (102, 62), (102, 122), (96, 140), (88, 146), (72, 146), (64, 140),
            (58, 122), (58, 62), (60, 50), (68, 34), (74, 18)]
    d.polygon(body, fill=c['body'])
    d.polygon([(80, 6), (74, 18), (68, 34), (60, 50), (58, 62), (58, 122), (64, 140), (72, 146), (78, 146), (78, 8)],
              fill=c['light'])
    d.polygon([(80, 6), (83, 14), (77, 14)], fill=BLACK)
    for y in (64, 92, 120):
        d.line([(60, y), (100, y)], fill=c['panel'])
    d.line([(80, 64), (80, 136)], fill=c['dark'])
    d.polygon([(74, 22), (86, 22), (88, 27), (72, 27)], fill=WHITE)
    d.line([(72, 28), (88, 28)], fill=GOLD)

    # воздухозаборники-«кареты» по бокам кабины
    for x_in, x_out in ((70, 58), (90, 102)):
        d.polygon([(x_in, 40), (x_out, 50), (x_out, 66), (x_in, 60)], fill=c['dark'])
        d.polygon([(x_in, 40), (x_out, 50), (x_out, 53), (x_in, 44)], fill=BLACK)

    # два развалённых киля (сверху — косые полосы)
    for x0, dx in ((66, -4), (94, 4)):
        d.polygon([(x0, 112), (x0 + dx, 140), (x0 + dx + 3, 140), (x0 + 3, 112)], fill=c['dark'])
        d.line([(x0 + 1, 114), (x0 + dx + 1, 138)], fill=c['lighter'])
        d.line([(x0 + dx, 134), (x0 + dx + 3, 134)], fill=WHITE)

    # сопло
    d.ellipse([74, 142, 86, 156], fill=DARK)
    d.ellipse([77, 145, 83, 153], fill=(70, 60, 50, 255))
    d.point((80, 156), fill=NAV_W)

    pylons(d, HEAVY_PYLONS, 104, 120, c)
    cockpit(d)
    return outline(im)


# ------------------------------------------------------------------ общее: фонарь, тень, подвесы

def canopy_open():
    im = Image.new('RGBA', (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    dy = 28
    d.ellipse([72, 30 + dy, 88, 62 + dy], outline=EDGE)
    d.ellipse([73, 31 + dy, 87, 61 + dy], fill=(52, 78, 104, 170), outline=(70, 75, 82, 255))
    d.line([(76, 36 + dy), (77, 44 + dy)], fill=(230, 245, 255, 150))
    d.ellipse([72, 30, 88, 62], outline=EDGE)
    return im


def canopy_closed(gold):
    """Фонарь закрыт; у Беркута — золотое напыление, как у F-35."""
    im = Image.new('RGBA', (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.ellipse([72, 30, 88, 62], fill=EDGE)
    glass = (120, 96, 40, 255) if gold else (44, 52, 62, 255)
    inner = (146, 118, 52, 255) if gold else (52, 62, 74, 255)
    d.ellipse([73, 31, 87, 61], fill=glass, outline=(70, 75, 82, 255))
    d.ellipse([75, 33, 85, 59], fill=inner)
    d.line([(76, 37), (76, 43)], fill=(200, 190, 150, 255) if gold else (120, 132, 146, 255))
    return im


def shadow(h):
    a = h.split()[3]
    sh = Image.new('RGBA', (S, S), (0, 0, 0, 0))
    sh.putalpha(a.point(lambda v: 90 if v else 0))
    return sh


RMC = 'Resources/Textures/_RMC14/Objects/'
# тип → (rsi, состояние, последняя строка самого боеприпаса — ниже тележка, повернуть носом вверх)
STORE_SOURCES = {
    'bomb_he': ('dropship_ammo_64.rsi', 'jdam', 52, True),
    'bomb_cluster': ('dropship_ammo_64.rsi', 'cluster', 51, True),
    'bomb_napalm': ('dropship_ammo_64.rsi', 'napalm', 50, True),
    'bomb_magnesium': ('dropship_ammo_64.rsi', 'jdami', 52, True),
    'bomb_guided': ('dropship_ammo_64.rsi', 'paveway', 50, True),
    'missile_at': ('dropship_ammo_64.rsi', 'single', 50, True),
    'missile_he': ('dropship_ammo_64.rsi', 'banshee', 49, True),
    'cannon_pod': ('dropship_attachments.rsi', '30mm_cannon', 36, False),
    'drop_tank': ('Resources/Textures/_DarkestHour/Objects/Aviation/drop_tank.rsi', 'icon', 54, True),
    # новое (2026-12-03)
    'missile_arm': ('dropship_ammo_64.rsi', 'harpoon', 50, True),
    'bomb_bunker': ('dropship_ammo_64.rsi', 'fatty', 52, True),
    'bomb_glide': ('dropship_ammo_64.rsi', 'chubby', 52, True),
    'missile_tb': ('dropship_ammo_64.rsi', 'bansheem', 50, True),
    'recon_pod': ('dropship_attachments.rsi', 'fuel_enhancer', 40, False),
    'jammer_pod': ('dropship_attachments.rsi', 'cooling_system', 40, False),
}


def store(kind, x, bottom):
    rsi, state, last_row, rotate = STORE_SOURCES[kind]
    src = Image.open((rsi if rsi.startswith('Resources/') else RMC + rsi) + '/' + state + '.png').convert('RGBA')
    src = src.crop((0, 0, src.size[0], last_row + 1))
    box = src.getbbox()
    if box is None:
        return Image.new('RGBA', (S, S), (0, 0, 0, 0))
    src = src.crop(box)
    if rotate:
        src = src.rotate(90, expand=True)
    src = src.resize((max(1, src.size[0] // 2), max(1, src.size[1] // 2)), Image.NEAREST)
    im = Image.new('RGBA', (S, S), (0, 0, 0, 0))
    im.alpha_composite(src, (x - src.size[0] // 2, bottom - src.size[1]))
    return im


def build(out, hull, pylon_xs, bottom, gold, copyright_text):
    os.makedirs(out, exist_ok=True)
    hull.save(out + '/base.png')
    shadow(hull).save(out + '/shadow.png')
    canopy_open().save(out + '/canopy_open.png')
    canopy_closed(gold).save(out + '/canopy_closed.png')
    states = [{'name': 'base'}, {'name': 'shadow'}, {'name': 'canopy_open'}, {'name': 'canopy_closed'}]
    for i, x in enumerate(pylon_xs):
        for kind in STORE_SOURCES:
            store(kind, x, bottom).save(out + f'/hp{i}_{kind}.png')
            states.append({'name': f'hp{i}_{kind}'})
    json.dump({
        'version': 1,
        'license': 'CC-BY-SA-3.0',
        'copyright': copyright_text,
        'size': {'x': S, 'y': S},
        'states': states,
    }, open(out + '/meta.json', 'w'), indent=4)


STORES_NOTE = (' Hardpoint stores (hp*) are downscaled dropship_ammo_64 and dropship_attachments sprites taken from cmss13 via '
               'RMC-14 (CC-BY-SA-3.0); the drop tank is drawn for The Darkest Hour.')

if __name__ == '__main__':
    build('Resources/Textures/_DarkestHour/Vehicles/Aircraft/fighter_aircraft.rsi', fighter(), FIGHTER_PYLONS, 114, False,
          'Drawn for The Darkest Hour (2026-12-03): Imperial fighter after F-5 Tiger II.' + STORES_NOTE)
    build('Resources/Textures/_DarkestHour/Vehicles/Aircraft/heavy_fighter_aircraft.rsi', heavy(), HEAVY_PYLONS, 122, True,
          'Drawn for The Darkest Hour (2026-12-03): Imperial heavy fighter after F-35 Lightning II.' + STORES_NOTE)
    print('ok')
