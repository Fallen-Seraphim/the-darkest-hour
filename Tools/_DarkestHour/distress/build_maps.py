#!/usr/bin/env python3
"""Карты «Сигнала бедствия» (решения автора 2026-12-04, claude/distress-signal.md).

- Корвет ЭК ОНК — из ванильного ERT-Large-Med-Sec: переименован, убраны символы NT и тюремное, добавлены точки
  появления должностей ЭК, консоль снабжения с телепадом, стартовые ящики и пульт кобальтовой торпеды.
  → Resources/Maps/_DarkestHour/Distress/ek_corvette.yml (грид; грузит DHDistressRuleSystem).
- Колония — Saltern с очагом Растара: ядро в часовне, узлы в морге и у научного, спорангий, переработчик, трупы
  колонистов, точки появления выживших у мостика.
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

    def put(self, proto, x, y, rot=None):
        tx, ty = self.free_near(x, y)
        self.occ.add((tx, ty))
        lines = ['  - uid: %d' % self.uid, '    components:', '    - type: Transform', '      parent: %d' % self.grid]
        if rot:
            lines.append('      rot: %s rad' % rot)
        lines.append('      pos: %s,%s' % (tx + 0.5, ty + 0.5))
        self.added.setdefault(proto, []).append('\n'.join(lines))
        self.uid += 1
        return tx, ty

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


def corvette():
    src = os.path.join(ROOT, 'Resources/Maps/Shuttles/AdminSpawn/ERT-Large-Med-Sec.yml')
    text = open(src, encoding='utf-8').read().replace('name: NT-Hygieia', 'name: ONK EC Steadfast')
    pl = Placer(text, 1)
    pl.remove({'PosterLegitNanotrasenLogo', 'PosterContrabandInterdyne', 'WardrobePrisonFilled',
               'CrateSecurityTrackingMindshieldImplants', 'BoxHandcuff', 'BoxZiptie', 'PlushieLizard', 'PlushieSlime'})
    # Точки появления: командир и интендант — у мостика (нос, верх), остальные — в среднем отсеке.
    spawns = [('DHEKPlatoonCommander', 1, -1, 11), ('DHEKSergeant', 2, 0, 10), ('DHEKRifleman', 6, -2, 2),
              ('DHEKMachinegunner', 2, 1, 2), ('DHEKMedic', 2, -2, -8), ('DHEKFlamer', 2, 2, -8),
              ('DHEKEngineer', 2, 1, -3), ('DHEKQuartermaster', 1, 2, 10), ('DHEKPilot', 1, 0, 13)]
    for job, n, x, y in spawns:
        for _ in range(n):
            pl.put('SpawnPoint' + job, x, y)
    pl.put('SpawnPointObserver', 0, 0)
    pl.put('SpawnPointLatejoin', -2, 0)
    pl.put('SpawnPointLatejoin', 2, 0)
    # Снабжение и стартовые ящики — в кормовом отсеке.
    pl.put('DHEKComputerCargoOrders', 2, -9)
    pl.put('CargoTelepad', 0, -10)
    for crate in ('DHEKCrateRAS', 'DHEKCrateRAS', 'DHEKCrateCBRN', 'DHEKCrateMedical'):
        pl.put(crate, -2, -9)
    pl.put('DHCobaltTorpedoConsole', -2, 12)
    return pl.text()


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
    # Выжившие забаррикадировались у мостика.
    for _ in range(3):
        pl.put('SpawnPointDHDistressSurvivor', 5, 19)
    return pl.text()


def main():
    os.makedirs(OUT, exist_ok=True)
    open(os.path.join(OUT, 'ek_corvette.yml'), 'w', encoding='utf-8').write(corvette())
    open(os.path.join(OUT, 'saltern_outbreak.yml'), 'w', encoding='utf-8').write(saltern())
    print('ok')


if __name__ == '__main__':
    main()
