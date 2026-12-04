"""Рисовалка гранат сторон (DarkestHour): ручные 30-мм, 40-мм выстрелы, пачки, ящики, гранатомёты. 32×32."""
from PIL import Image, ImageDraw

S = 32
OUT = (24, 24, 22, 255)


def sh(c, k):
    return tuple(max(0, min(255, int(v * k))) for v in c[:3]) + (255,)


def outline(im):
    """Тёмный контур по краю непрозрачного."""
    px = im.load()
    w, h = im.size
    res = im.copy()
    rp = res.load()
    for y in range(h):
        for x in range(w):
            if px[x, y][3]:
                continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < w and 0 <= ny < h and px[nx, ny][3] > 100:
                    rp[x, y] = OUT
                    break
    return res


# Цвет полосы по типу (как маркировка CM/RuCM)
BAND = {
    'frag': (214, 176, 46), 'he': (200, 60, 50), 'incendiary': (230, 120, 30), 'smoke': (230, 230, 230),
    'wp': (240, 240, 200), 'flash': (90, 150, 230), 'gas': (130, 190, 80), 'foam': (150, 150, 160),
    'signal': (230, 60, 160), 'at': (190, 40, 36), 'starshell': (240, 220, 120), 'flechette': (120, 200, 220),
}

EMPIRE = dict(body=(104, 110, 118), accent=(214, 176, 46))
REPUBLIC = dict(body=(104, 112, 70), accent=(232, 232, 220))


def hand_empire(kind):
    """Имперская: цилиндр с плоской крышкой, рифлёный, предохранительная скоба сбоку."""
    im = Image.new('RGBA', (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    body = EMPIRE['body'] + (255,)
    if kind in ('smoke', 'gas', 'signal', 'foam', 'flash'):
        body = sh(body, 1.15)
    d.rounded_rectangle([11, 10, 20, 26], 2, fill=body)
    d.line([(12, 11), (12, 25)], fill=sh(body, 1.35))
    d.line([(19, 11), (19, 25)], fill=sh(body, 0.7))
    if kind in ('frag', 'he', 'wp'):
        for y in range(13, 25, 3):
            d.line([(12, y), (19, y)], fill=sh(body, 0.78))
    d.rectangle([11, 16, 20, 18], fill=BAND[kind] + (255,))
    d.rectangle([11, 23, 20, 23], fill=EMPIRE['accent'] + (255,))
    # запал и скоба
    d.rectangle([13, 6, 18, 9], fill=(150, 150, 150, 255))
    d.line([(14, 6), (17, 6)], fill=(200, 200, 200, 255))
    d.line([(19, 7), (22, 9), (22, 18)], fill=(170, 170, 170, 255))
    d.ellipse([10, 3, 14, 7], outline=(200, 200, 200, 255))
    return outline(im)


def hand_republic(kind):
    """Республиканская: яйцо с рёбрами, запал-рычаг сверху."""
    im = Image.new('RGBA', (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    body = REPUBLIC['body'] + (255,)
    if kind in ('smoke', 'gas', 'signal', 'foam', 'flash'):
        d.rounded_rectangle([11, 10, 20, 26], 3, fill=sh(body, 1.1))
        d.line([(12, 12), (12, 24)], fill=sh(body, 1.4))
    else:
        d.ellipse([9, 10, 22, 27], fill=body)
        d.arc([10, 11, 21, 26], 120, 240, fill=sh(body, 1.4))
        if kind in ('frag', 'he', 'wp'):
            for x in (13, 16, 19):
                d.line([(x, 11), (x, 26)], fill=sh(body, 0.75))
            d.line([(10, 18), (21, 18)], fill=sh(body, 0.75))
    d.rectangle([10, 20, 21, 21], fill=BAND[kind] + (255,))
    d.point((15, 14), fill=REPUBLIC['accent'] + (255,))
    d.point((16, 14), fill=REPUBLIC['accent'] + (255,))
    d.rectangle([13, 6, 18, 10], fill=(140, 140, 130, 255))
    d.line([(18, 7), (21, 9), (21, 17)], fill=(170, 170, 160, 255))
    d.ellipse([9, 3, 13, 7], outline=(200, 200, 190, 255))
    return outline(im)


def at_grenade(side):
    """Ручная противотанковая: корпус-воронка и рукоять со стабилизатором."""
    im = Image.new('RGBA', (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    body = (side['body'] if side is REPUBLIC else (70, 74, 80)) + (255,)
    d.polygon([(10, 6), (21, 6), (19, 14), (12, 14)], fill=body)
    d.line([(11, 7), (13, 13)], fill=sh(body, 1.4))
    d.rectangle([10, 9, 21, 10], fill=BAND['at'] + (255,))
    d.rectangle([14, 14, 17, 27], fill=(120, 96, 64, 255))
    d.line([(15, 15), (15, 26)], fill=(150, 124, 84, 255))
    d.rectangle([13, 27, 18, 28], fill=(80, 80, 80, 255))
    return outline(im)


def molotov():
    im = Image.new('RGBA', (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    glass = (90, 140, 80, 230)
    d.rounded_rectangle([11, 13, 20, 27], 3, fill=glass)
    d.rectangle([14, 7, 17, 13], fill=glass)
    d.rectangle([12, 18, 19, 26], fill=(200, 140, 40, 220))
    d.line([(15, 3), (16, 8)], fill=(220, 210, 180, 255), width=2)
    d.point((15, 2), fill=(255, 160, 40, 255))
    return outline(im)


def ied():
    im = Image.new('RGBA', (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.rounded_rectangle([9, 12, 22, 25], 2, fill=(140, 120, 90, 255))
    d.rectangle([9, 16, 22, 18], fill=(70, 70, 70, 255))
    d.rectangle([12, 9, 16, 12], fill=(60, 60, 60, 255))
    d.line([(16, 10), (20, 6)], fill=(200, 40, 40, 255))
    d.line([(14, 10), (11, 5)], fill=(40, 90, 200, 255))
    return outline(im)


def round40(side, kind):
    """40-мм выстрел: латунная гильза, головка с цветом типа."""
    im = Image.new('RGBA', (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    brass = (176, 140, 64, 255)
    d.rectangle([11, 17, 20, 26], fill=brass)
    d.line([(12, 18), (12, 25)], fill=sh(brass, 1.3))
    d.rectangle([10, 26, 21, 27], fill=sh(brass, 0.8))
    head = (side['body'] if side is REPUBLIC else (88, 92, 98)) + (255,)
    d.rounded_rectangle([11, 8, 20, 17], 4, fill=head)
    d.line([(12, 10), (12, 16)], fill=sh(head, 1.35))
    d.rectangle([11, 13, 20, 14], fill=BAND[kind] + (255,))
    d.point((15, 8), fill=(200, 200, 200, 255))
    return outline(im)


def packet(side, kind):
    """Пачка на 3: картонная коробка с окошком и цветной маркировкой."""
    im = Image.new('RGBA', (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    card = (side['body'][0] + 30, side['body'][1] + 26, side['body'][2] + 10, 255)
    d.rectangle([6, 11, 25, 25], fill=card)
    d.polygon([(6, 11), (10, 7), (29, 7), (25, 11)], fill=sh(card, 1.2))
    d.polygon([(25, 11), (29, 7), (29, 21), (25, 25)], fill=sh(card, 0.8))
    d.rectangle([8, 13, 23, 15], fill=BAND[kind] + (255,))
    for i in range(3):
        d.ellipse([8 + i * 5, 18, 12 + i * 5, 22], fill=sh(side['body'] + (255,), 0.9))
    d.rectangle([8, 23, 23, 23], fill=side['accent'] + (255,))
    return outline(im)


def box25(side, kind):
    """Защищённый ящик на 25: металл, ручки, цветная полоса."""
    im = Image.new('RGBA', (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    metal = (side['body'] if side is REPUBLIC else (86, 90, 96)) + (255,)
    d.rectangle([3, 12, 26, 26], fill=metal)
    d.polygon([(3, 12), (8, 7), (31, 7), (26, 12)], fill=sh(metal, 1.25))
    d.polygon([(26, 12), (31, 7), (31, 21), (26, 26)], fill=sh(metal, 0.75))
    d.rectangle([3, 16, 26, 18], fill=BAND[kind] + (255,))
    d.rectangle([12, 21, 17, 23], fill=(60, 60, 60, 255))
    d.rectangle([5, 24, 24, 24], fill=side['accent'] + (255,))
    return outline(im)


def launcher(side, underbarrel=False):
    """Гранатомёт 40-мм (барабанный у Империи, помповый у Республики) или подствольник 30-мм — вид сбоку."""
    w = 48 if not underbarrel else 32
    im = Image.new('RGBA', (w, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    metal = (70, 74, 80, 255) if side is EMPIRE else (84, 90, 58, 255)
    if underbarrel:
        d.rectangle([4, 13, 27, 18], fill=metal)
        d.line([(4, 14), (27, 14)], fill=sh(metal, 1.4))
        d.rectangle([12, 18, 15, 23], fill=sh(metal, 0.8))
        d.rectangle([2, 12, 4, 19], fill=(40, 40, 40, 255))
        d.rectangle([20, 12, 22, 12], fill=side['accent'] + (255,))
        return outline(im)
    d.rectangle([20, 11, 45, 15], fill=metal)
    d.line([(20, 12), (45, 12)], fill=sh(metal, 1.4))
    if side is EMPIRE:
        d.ellipse([12, 8, 24, 20], fill=sh(metal, 1.1))
        for a in range(6):
            import math
            x = 18 + 4 * math.cos(a * math.pi / 3)
            y = 14 + 4 * math.sin(a * math.pi / 3)
            d.ellipse([x - 1, y - 1, x + 1, y + 1], fill=(40, 40, 40, 255))
    else:
        d.rectangle([12, 10, 24, 17], fill=sh(metal, 1.1))
        d.rectangle([28, 15, 38, 18], fill=(110, 90, 60, 255))
    d.polygon([(2, 12), (12, 11), (12, 17), (4, 22), (2, 20)], fill=(90, 72, 50, 255) if side is REPUBLIC else sh(metal, 0.8))
    d.rectangle([14, 17, 17, 24], fill=sh(metal, 0.7))
    d.rectangle([30, 10, 32, 10], fill=side['accent'] + (255,))
    return outline(im)


def primed(im):
    """Взведённая: красный огонёк у запала."""
    im = im.copy()
    d = ImageDraw.Draw(im)
    d.rectangle([15, 4, 16, 5], fill=(255, 60, 40, 255))
    d.point((14, 4), fill=(255, 160, 120, 255))
    return im


def shot(size):
    """Граната в полёте (вид сверху): маленький цилиндр."""
    im = Image.new('RGBA', (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    r = 2 if size == 30 else 3
    d.rounded_rectangle([16 - r, 16 - r * 2, 15 + r, 15 + r * 2], 2, fill=(110, 110, 104, 255))
    d.line([(16 - r, 16 - r * 2 + 1), (16 - r, 15 + r * 2 - 1)], fill=(160, 160, 150, 255))
    d.point((15, 16 - r * 2), fill=(255, 200, 120, 255))
    return outline(im)
