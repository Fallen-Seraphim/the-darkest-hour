"""Растар: «обрастание» спрайтов обликов (решение автора 2026-12-04) поверх перекраски Pathogen.
Кора с прожилками, мох кочками по верхним краям, свисающие корни, нити мицелия, цветки и бутоны, у каждого облика
своё: Таран — трутовики и кора, Охотник — шипы, Распылитель — цветки у мешка и пыльца, Спороносец — венец цветов.
Детали ставятся по маске силуэта с постоянным зерном на состояние и направление, чтобы не мерцали в анимации."""
import json, os, random, zlib
from PIL import Image

BARK = [(74, 52, 34), (92, 66, 42), (58, 40, 28)]
MOSS = [(96, 128, 52), (118, 150, 62), (78, 108, 44), (140, 168, 78)]
ROOT = [(70, 50, 32), (88, 62, 38)]
MYCEL = (226, 214, 180)
NOTE = "; overgrown (bark, moss, roots, mycelium, flowers) by Claude for The Darkest Hour"


def mark(rsi):
    """Пометка об обрастании в мете RSI (лицензия исходника сохраняется)."""
    path = os.path.join(rsi, "meta.json")
    meta = json.load(open(path))
    if "overgrown" not in meta.get("copyright", ""):
        meta["copyright"] = meta.get("copyright", "") + NOTE
        json.dump(meta, open(path, "w"), indent=2, ensure_ascii=False)


FLOWERS = [((236, 120, 170), (250, 220, 120)), ((250, 240, 205), (240, 190, 60)),
           ((190, 120, 230), (250, 230, 140)), ((240, 150, 190), (255, 245, 200))]
FUNGUS = [(214, 188, 140), (184, 152, 104), (240, 222, 180)]
THORN = (52, 36, 24)
POLLEN = [(250, 232, 120), (255, 246, 170)]

PROFILES = {
    "ram": dict(moss=0.6, roots=10, root_len=(3, 7), flowers=4, big=1, buds=4, mycel=4, fungus=6, thorns=0, pollen=0, bark=0.8),
    "hunter": dict(moss=0.3, roots=5, root_len=(2, 4), flowers=3, big=1, buds=2, mycel=3, fungus=0, thorns=14, pollen=0, bark=0.7),
    "sprayer": dict(moss=0.4, roots=6, root_len=(2, 5), flowers=7, big=2, buds=4, mycel=4, fungus=2, thorns=0, pollen=14, bark=0.6),
    "sporebearer": dict(moss=0.5, roots=9, root_len=(3, 7), flowers=12, big=3, buds=6, mycel=3, fungus=3, thorns=0, pollen=22, bark=0.5),
}


def lum(c):
    return (c[0] * 299 + c[1] * 587 + c[2] * 114) / 255000


def overgrow_frame(im, prof, seed, sizes):
    w, h = im.size
    src = im.copy()
    s = src.load()
    p = im.load()
    rnd = random.Random(seed)
    body = lambda x, y: 0 <= x < w and 0 <= y < h and s[x, y][3] > 0
    empty = lambda x, y: 0 <= x < w and 0 <= y < h and s[x, y][3] == 0 and p[x, y][3] == 0
    pts = [(x, y) for y in range(h) for x in range(w) if s[x, y][3] > 0]
    if not pts:
        return im
    # Хитиновый блеск Pathogen → мох и кора: светлое приглушить во мшистое, тёмное — в кору с волокнами.
    top = min(y for _, y in pts)
    bot = max(y for _, y in pts)
    head = top + (bot - top) * 0.28
    for x, y in pts:
        c = s[x, y]
        l = lum(c)
        if l > 0.72:
            # Голова-купол — шапка мха с кочками; остальное светлое — светлый мох.
            if y <= head:
                m = MOSS[(x * 3 + y * 5 + rnd.randrange(2)) % len(MOSS)]
            else:
                m = MOSS[3] if (x + y) % 5 else MOSS[1]
            if l > 0.9 and rnd.random() < 0.15:
                m = (196, 206, 140)  # редкие блики
            p[x, y] = m + (c[3],)
        elif l < 0.45 and rnd.random() < prof["bark"]:
            b = BARK[(x * 7 + (y // 3) * 3) % len(BARK)]
            p[x, y] = b + (c[3],)
    # Мох кочками по верхнему краю (над силуэтом).
    tops = [(x, y) for x, y in pts if not body(x, y - 1)]
    for x, y in tops:
        if rnd.random() < prof["moss"] and empty(x, y - 1):
            p[x, y - 1] = rnd.choice(MOSS) + (255,)
            if rnd.random() < 0.35 and empty(x, y - 2):
                p[x, y - 2] = MOSS[1] + (255,)
        if rnd.random() < prof["moss"] * 0.6:
            p[x, y] = rnd.choice(MOSS) + (255,)
    # Свисающие корни с нижних краёв (не ниже рамки).
    bottoms = [(x, y) for x, y in pts if not body(x, y + 1) and y < h - 3]
    rnd.shuffle(bottoms)
    for x, y in bottoms[:prof["roots"]]:
        n = rnd.randint(*prof["root_len"])
        cx, cy = x, y + 1
        for i in range(n):
            if not (0 <= cx < w and 0 <= cy < h) or s[cx, cy][3] > 0:
                break
            p[cx, cy] = ROOT[i % 2] + (255,)
            cy += 1
            if rnd.random() < 0.3:
                cx += rnd.choice((-1, 1))
    # Шипы по боковым краям.
    sides = [(x, y) for x, y in pts if (not body(x - 1, y) or not body(x + 1, y))]
    rnd.shuffle(sides)
    for x, y in sides[:prof["thorns"]]:
        dx = -1 if not body(x - 1, y) else 1
        if empty(x + dx, y):
            p[x + dx, y] = THORN + (255,)
            if empty(x + 2 * dx, y - 1):
                p[x + 2 * dx, y - 1] = THORN + (255,)
    # Трутовики: светлые полочки на боках.
    rnd.shuffle(sides)
    for x, y in sides[:prof["fungus"]]:
        dx = -1 if not body(x - 1, y) else 1
        for k in range(rnd.randint(2, 3)):
            if empty(x + dx * (k // 2 + 1), y + (k % 2)):
                p[x + dx * (k // 2 + 1), y + (k % 2)] = FUNGUS[k % 3] + (255,)
    # Нити мицелия по телу.
    for _ in range(prof["mycel"]):
        x, y = rnd.choice(pts)
        for i in range(rnd.randint(3, 6)):
            if body(x, y):
                p[x, y] = MYCEL + (200,)
            x += rnd.choice((-1, 0, 1))
            y += rnd.choice((0, 1))
    # Цветки «плюсом» и бутоны.
    inner = [(x, y) for x, y in pts if body(x - 1, y) and body(x + 1, y) and body(x, y - 1) and body(x, y + 1)]
    for n in range(prof["flowers"]):
        if not inner:
            break
        # Первые цветки — на голове (вместо гладкого купола), дальше — где придётся.
        pool = [q for q in inner if q[1] <= head] if n < 2 else inner
        x, y = rnd.choice(pool or inner)
        petal, core = rnd.choice(FLOWERS)
        big = n < prof.get("big", 1)
        ring = ((1, 0), (-1, 0), (0, 1), (0, -1)) + (((1, 1), (-1, -1), (1, -1), (-1, 1)) if big else ())
        for dx, dy in ring:
            if 0 <= x + dx < w and 0 <= y + dy < h and (s[x + dx, y + dy][3] > 0 or big):
                p[x + dx, y + dy] = petal + (255,)
        if big:
            for dx, dy in ((2, 0), (-2, 0), (0, -2)):
                if 0 <= x + dx < w and 0 <= y + dy < h:
                    p[x + dx, y + dy] = tuple(max(0, v - 30) for v in petal) + (255,)
        p[x, y] = core + (255,)
    for _ in range(prof["buds"]):
        if not tops:
            break
        x, y = rnd.choice(tops)
        if empty(x, y - 1):
            p[x, y - 1] = FLOWERS[rnd.randrange(len(FLOWERS))][0] + (255,)
            p[x, y] = MOSS[2] + (255,)
    # Пыльца — редкие светлые точки вокруг силуэта.
    for _ in range(prof["pollen"]):
        x, y = rnd.choice(pts)
        x += rnd.randint(-3, 3)
        y += rnd.randint(-4, 1)
        if empty(x, y):
            p[x, y] = rnd.choice(POLLEN) + (170,)
    return im


def overgrow_rsi(rsi, kind):
    prof = PROFILES[kind]
    meta = json.load(open(os.path.join(rsi, "meta.json")))
    fw, fh = meta["size"]["x"], meta["size"]["y"]
    for st in meta["states"]:
        path = os.path.join(rsi, st["name"] + ".png")
        im = Image.open(path).convert("RGBA")
        cols = im.width // fw
        dirs = st.get("directions", 1)
        frames = len(st["delays"][0]) if "delays" in st else 1
        for d in range(dirs):
            for f in range(frames):
                i = d * frames + f
                box = ((i % cols) * fw, (i // cols) * fh, (i % cols) * fw + fw, (i // cols) * fh + fh)
                cell = im.crop(box)
                # Зерно — состояние и направление: детали не мерцают между кадрами анимации.
                seed = zlib.crc32(f"{kind}:{st['name']}:{d}".encode())
                im.paste(overgrow_frame(cell, prof, seed, (fw, fh)), box[:2])
        im.save(path)
    mark(rsi)


def bloom_rsi(rsi):
    """Цветок Поражённого: корешки с цветка спускаются на лицо и плечи."""
    meta = json.load(open(os.path.join(rsi, "meta.json")))
    st = next(s for s in meta["states"] if s["name"] == "equipped-HELMET")
    path = os.path.join(rsi, "equipped-HELMET.png")
    im = Image.open(path).convert("RGBA")
    fw, fh = meta["size"]["x"], meta["size"]["y"]
    cols = im.width // fw
    for d in range(st.get("directions", 1)):
        box = ((d % cols) * fw, (d // cols) * fh, (d % cols) * fw + fw, (d // cols) * fh + fh)
        cell = im.crop(box)
        p = cell.load()
        rnd = random.Random(zlib.crc32(f"bloom:{d}".encode()))
        pts = [(x, y) for y in range(fh) for x in range(fw) if p[x, y][3] > 0]
        if pts:
            bottom = max(y for _, y in pts)
            base = [(x, y) for x, y in pts if y >= bottom - 1]
            rnd.shuffle(base)
            for x, y in base[:4]:
                cx, cy = x, y + 1
                for i in range(rnd.randint(2, 5)):
                    if not (0 <= cx < fw and 0 <= cy < fh):
                        break
                    p[cx, cy] = (ROOT[i % 2] if i < 3 else MOSS[2]) + (255,)
                    cy += 1
                    if rnd.random() < 0.35:
                        cx += rnd.choice((-1, 1))
            # Мох и мелкие бутоны по краю цветка.
            tops = [(x, y) for x, y in pts if y > 0 and p[x, y - 1][3] == 0]
            for x, y in rnd.sample(tops, min(3, len(tops))):
                p[x, y - 1] = FLOWERS[rnd.randrange(4)][1] + (255,)
        im.paste(cell, box[:2])
    im.save(path)
    mark(rsi)
