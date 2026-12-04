#!/usr/bin/env python3
"""Карты «Сигнала бедствия» (решения автора 2026-12-04, claude/distress-signal.md).

- Авианосец ЭК — отдельный генератор build_onk_carrier.py.
- Колония — Saltern с очагом Растара: ядро в часовне, узлы в морге и у научного, спорангий, переработчик, трупы
  колонистов, точки появления выживших у мостика; мини-ЗП — закрытый ангар у западных шлюзов, куда садится «Мидуэй».
  → Resources/Maps/_DarkestHour/Distress/saltern_outbreak.yml (карта).

Запуск из корня репозитория:  python3 Tools/_DarkestHour/distress/build_maps.py
Клетки выбираются автоматически: ближайшая свободная клетка пола к заданной точке.
"""
import base64
import os
import re
import struct

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..', '..'))
OUT = os.path.join(ROOT, 'Resources/Maps/_DarkestHour/Distress')

# Не мешают ставить: трубы, кабели, вентиляция под полом, декали.
UNDERFLOOR = ('Cable', 'GasPipe', 'GasVent', 'GasPassiveVent', 'Disposal', 'AtmosDevice', 'AtmosFix', 'FloorDrain',
              'Decal')


def split_groups(text):
    """Текст карты → (шапка до групп, список групп «- proto: X ...», хвост)."""
    head, rest = text.split('\nentities:\n', 1)
    tail = ''
    if rest.rstrip().endswith('...'):
        rest = rest.rstrip()[:-3]
        tail = '...\n'
    groups = re.split(r'(?m)^(?=- proto: )', rest)
    return head + '\nentities:\n', [g for g in groups if g.strip()], tail


def group_proto(g):
    return g.split('\n', 1)[0][len('- proto: '):].strip().strip('"')


def floor_tiles(text):
    tm = {int(k): v for k, v in re.findall(r'(?m)^  (\d+): (\S+)$', text.split('\nentities:\n')[0].split('tilemap:')[1])}
    out = set()
    for ind, data in re.findall(r'ind: (-?\d+,-?\d+)\n\s+tiles: (\S+)', text):
        cx, cy = map(int, ind.split(','))
        raw = base64.b64decode(data)
        size = len(raw) // 256
        for i in range(256):
            tid = struct.unpack_from('<i', raw, i * size)[0]
            name = tm.get(tid, 'Space')
            if name not in ('Space', 'Lattice'):
                out.add((cx * 16 + i % 16, cy * 16 + i // 16))
    return out


def occupied(groups, grid_uid):
    occ = set()
    for g in groups:
        p = group_proto(g)
        if not p or p.startswith(UNDERFLOOR):
            continue
        for m in re.finditer(r'parent: (\d+)\n(?:\s+rot: [^\n]+\n)?\s+pos: (-?[\d.]+),(-?[\d.]+)', g):
            if int(m.group(1)) == grid_uid:
                occ.add((int(float(m.group(2)) // 1), int(float(m.group(3)) // 1)))
    return occ


class Placer:
    def __init__(self, text, grid_uid):
        self.head, self.groups, self.tail = split_groups(text)
        self.grid = grid_uid
        self.floor = floor_tiles(text)
        self.occ = occupied(self.groups, grid_uid)
        self.uid = max(int(u) for u in re.findall(r'uid: (\d+)', text)) + 1
        self.added = {}

    def free_near(self, x, y):
        best = None
        for (tx, ty) in self.floor:
            if (tx, ty) in self.occ:
                continue
            d = (tx - x) ** 2 + (ty - y) ** 2
            if best is None or d < best[0] or (d == best[0] and (tx, ty) < best[1]):
                best = (d, (tx, ty))
        assert best, (x, y)
        return best[1]

    def put(self, proto, x, y, rot=None, extra=(), exact=False):
        tx, ty = (x, y) if exact else self.free_near(x, y)
        self.occ.add((tx, ty))
        lines = ['  - uid: %d' % self.uid, '    components:', '    - type: Transform', '      parent: %d' % self.grid]
        if rot:
            lines.append('      rot: %s rad' % rot)
        lines.append('      pos: %s,%s' % (tx + 0.5, ty + 0.5))
        lines.extend(extra)
        self.added.setdefault(proto, []).append('\n'.join(lines))
        self.uid += 1
        return tx, ty

    def add_tiles(self, tiles):
        """Новые тайлы гриду: tiles — {(x, y): имя тайла}. Тайлмап дополняется, чанки пересобираются."""
        tm = {v: int(k) for k, v in re.findall(r'(?m)^  (\d+): (\S+)$', self.head.split('tilemap:')[1])}
        for name in sorted(set(tiles.values())):
            if name not in tm:
                new_id = max(tm.values()) + 1
                tm[name] = new_id
                self.head = self.head.replace('\nentities:\n', '\n  %d: %s\nentities:\n' % (new_id, name), 1)
        grid_start = self.groups[0].index('uid: %d\n' % self.grid)
        block = self.groups[0]
        chunks = {}
        for m in re.finditer(r'        (-?\d+),(-?\d+):\n          ind: -?\d+,-?\d+\n          tiles: (\S+)\n', block[grid_start:]):
            chunks[(int(m.group(1)), int(m.group(2)))] = bytearray(base64.b64decode(m.group(3)))
        for (x, y), name in tiles.items():
            key = (x // 16, y // 16)
            raw = chunks.setdefault(key, bytearray(struct.pack('<iBBB', 0, 0, 0, 0) * 256))
            size = len(raw) // 256
            i = (x % 16) + (y % 16) * 16
            raw[i * size:i * size + 4] = struct.pack('<i', tm[name])
            if size > 4:
                raw[i * size + 4:i * size + size] = bytes(size - 4)
        def repl(m):
            key = (int(m.group(1)), int(m.group(2)))
            data = chunks.pop(key)
            return '        %d,%d:\n          ind: %d,%d\n          tiles: %s\n' % (key[0], key[1], key[0], key[1],
                                                                              base64.b64encode(bytes(data)).decode())
        tail = re.sub(r'        (-?\d+),(-?\d+):\n          ind: -?\d+,-?\d+\n          tiles: (\S+)\n', repl,
                      block[grid_start:])
        extra = ''.join('        %d,%d:\n          ind: %d,%d\n          tiles: %s\n          version: 7\n'
                        % (cx, cy, cx, cy, base64.b64encode(bytes(d)).decode()) for (cx, cy), d in sorted(chunks.items()))
        tail = tail.replace('      chunks:\n', '      chunks:\n' + extra, 1)
        self.groups[0] = block[:grid_start] + tail
        self.floor |= set(tiles)

    def rename(self, old, new):
        """Заменить прототип у всех сущностей группы (например, запертые стыковочные шлюзы — на обычные)."""
        self.groups = [('- proto: %s\n' % new) + g.split('\n', 1)[1] if group_proto(g) == old else g
                       for g in self.groups]

    def remove(self, protos):
        self.groups = [g for g in self.groups if group_proto(g) not in protos]
        self.occ = occupied(self.groups, self.grid)

    def text(self):
        groups = list(self.groups)
        for proto, ents in self.added.items():
            groups.append('- proto: %s\n  entities:\n%s\n' % (proto, '\n'.join(ents)))
        body = ''.join(g if g.endswith('\n') else g + '\n' for g in groups)
        count = len(re.findall(r'(?m)^  - uid: ', body))
        head = re.sub(r'entityCount: \d+', 'entityCount: %d' % count, self.head)
        return head + body + self.tail


def saltern():
    src = os.path.join(ROOT, 'Resources/Maps/saltern.yml')
    text = open(src, encoding='utf-8').read()
    pl = Placer(text, 31)
    # Очаг: ядро и переработчик в часовне, спорангий в коридоре, узлы — морг и научный.
    pl.put('DHRastarCore', -36, 8)
    pl.put('DHRastarProcessor', -37, 5)
    pl.put('DHRastarSporangium', -31, 9)
    pl.put('DHRastarNode', 13, -15)
    pl.put('DHRastarNode', -14, -21)
    for x, y in [(-35, 6), (-38, 9), (-34, 10), (-33, 4), (-39, 3), (-36, 3)]:
        pl.put('SalvageHumanCorpseSpawner', x, y)
    for x, y in [(12, -16), (14, -17), (15, -15)]:
        pl.put('SalvageHumanCorpseSpawner', x, y)
    # Мини-ЗП (решение автора 2026-12-04): закрытый ангар у западных стыковочных шлюзов — «Мидуэй» садится внутрь,
    # нижний ярус встаёт на пол ангара (DHLandingZone.indoor), рампа выходит прямо в ангар.
    hx0, hy0, hx1, hy1 = -73, -6, -46, 24
    tiles = {}
    for x in range(hx0, hx1 + 1):
        for y in range(hy0, hy1 + 1):
            inner = hx0 < x < hx1 and hy0 < y < hy1
            tiles[(x, y)] = 'FloorDark' if inner and abs(x + 59.5) < 10 and abs(y - 9.5) < 13 else 'FloorSteel'
    assert not (set(tiles) & pl.floor), 'ангар налезает на станцию'
    pl.add_tiles(tiles)
    doors = {(hx1, y) for y in (0, 2, 8, 10)}
    for x in range(hx0, hx1 + 1):
        for y in range(hy0, hy1 + 1):
            if x in (hx0, hx1) or y in (hy0, hy1):
                pl.put('AirlockGlass' if (x, y) in doors else 'WallReinforced', x, y, exact=True)
            else:
                pl.put('AtmosFixAirMarker', x, y, exact=True)
                pl.occ.discard((x, y))
    for x in range(hx0 + 2, hx1 - 1, 5):
        pl.put('AlwaysPoweredWallLight', x, hy1 - 1, exact=True)
        pl.put('AlwaysPoweredWallLight', x, hy0 + 1, rot=3.141592653589793, exact=True)
    pl.rename('AirlockExternalGlassShuttleEmergencyLocked', 'AirlockExternalGlass')
    pl.put('DHLandingZonePad', -60, 9, exact=True,
           extra=('    - type: DHLandingZone', '      zoneName: Saltern mini-LZ', '      indoor: true'))

    # Поражённые из лобби (решение автора 2026-12-04) — у ядра в часовне.
    for x, y in [(-34, 8), (-35, 9), (-38, 7), (-37, 9)]:
        pl.put('SpawnPointDHDistressStricken', x, y)
    pl.put('SpawnPointDHDistressRastarMind', -36, 7)

    # Выжившие забаррикадировались у мостика.
    for _ in range(3):
        pl.put('SpawnPointDHDistressSurvivor', 5, 19)
    return pl.text()


def main():
    os.makedirs(OUT, exist_ok=True)
    open(os.path.join(OUT, 'saltern_outbreak.yml'), 'w', encoding='utf-8').write(saltern())
    print('ok')


if __name__ == '__main__':
    main()
