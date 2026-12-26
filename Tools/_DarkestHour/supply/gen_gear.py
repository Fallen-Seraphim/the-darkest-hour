#!/usr/bin/env python3
"""Продвинутое карго, часть 3 (решение автора 2026-12-04, по образцу RuCM/RMC-14).

Спецпатроны (зажигательные, трассирующие, экспансивные — патрон, пуля, коробка, магазин), увеличенные магазины,
версии оружия (марксманская и карабин у каждой стороны), направленная мина, подсумки. Пишет прототипы, спрайты
подсумков и мины, русские названия. Запуск из корня репозитория:
    python3 Tools/_DarkestHour/supply/gen_gear.py
"""
import json
import os

from PIL import Image, ImageDraw

AMMO = 'Resources/Prototypes/_DarkestHour/Entities/Objects/Weapons/Guns/Ammunition/special.yml'
VARIANTS = 'Resources/Prototypes/_DarkestHour/Entities/Objects/Weapons/Guns/variants.yml'
GEAR = 'Resources/Prototypes/_DarkestHour/Entities/Objects/Misc/field_gear.yml'
TEX = 'Resources/Textures/_DarkestHour/Objects/Misc/field_gear.rsi'
RU = 'Resources/Locale/ru-RU/ss14-ru/prototypes/_DarkestHour/Weapons/special_ammo.ftl'

CAL = {
    '556x45': dict(fac='Rep', cart='DHBaseCartridge556x45', mag='DHMagazine556x45Base', mag_name='RAR-M-11', mag_cap=30,
                   box='_Mono/Objects/Weapons/Guns/Ammunition/Boxes/5.56x45mm.rsi', box_cap=60, tag='DHCartridge556x45',
                   p=25.9, contra='BaseSecurityContraband', label='5.56x45mm', std='FMG',
                   variants=['I', 'T']),
    '762x51': dict(fac='Rep', cart='DHBaseCartridge762x51', mag='DHMagazine762x51Base', mag_name='RAR-M-11-2', mag_cap=20,
                   box='_Mono/Objects/Weapons/Guns/Ammunition/Boxes/7.62x51mm.rsi', box_cap=40, tag='DHCartridge762x51',
                   p=40.5, contra='BaseSecurityContraband', label='7.62x51mm', std='FMG',
                   variants=['I', 'T']),
    '842x54': dict(fac='Imp', cart='DHBaseCartridge842x54', mag='DHMagazine842x54Base', mag_name='IR-17', mag_cap=20,
                   box='_Mono/Objects/Weapons/Guns/Ammunition/Boxes/7.62x54mmR.rsi', box_cap=40, tag='DHCartridge842x54',
                   p=50.6, contra='BaseSyndicateContraband', label='8.42x54mm Imp', std='ImpS',
                   variants=['T', 'X']),
    '104x16': dict(fac='Imp', cart='DHBaseCartridge104x16', mag='DHMagazine104x16Base', mag_name='IMG-17L', mag_cap=20,
                   box='_Mono/Objects/Weapons/Guns/Ammunition/Boxes/4.6x30mm.rsi', box_cap=60, tag='DHCartridge104x16',
                   p=31.5, contra='BaseSyndicateContraband', label='10.4x16mm Imp', std='ImpB',
                   variants=['I', 'X']),
}
# вариант: (суффикс id, en, ru, en описание, ru описание, цвет кончика)
VAR = {
    'I': ('INC', 'incendiary', 'зажигательный', 'Incendiary: sets the target alight.', 'Зажигательный: поджигает цель.', '#ff6e52'),
    'T': ('TR', 'tracer', 'трассирующий', 'Tracer: a bright streak shows where the burst goes; a little weaker.',
          'Трассирующий: яркий след показывает, куда идёт очередь; чуть слабее.', '#9dff7a'),
    'X': ('EXP', 'expanding', 'экспансивный', 'Expanding: devastating against unarmoured targets, poor against armour.',
          'Экспансивный: страшен по небронированным, слаб против брони.', '#d8d8d8'),
}
TRACER = {'Rep': '#9dff7a', 'Imp': '#ff4a4a'}


def bullet(cal, c, v):
    sid = VAR[v][0]
    p = c['p']
    if v == 'I':
        dmg = f'        Piercing: {p * 0.7:.1f}\n        Heat: {p * 0.3:.1f}'
        extra = '''  - type: IgniteOnCollide
    fireStacks: 0.3
  - type: PointLight
    enabled: true
    color: "#ff6a2a"
    radius: 1.5
    energy: 4.0
'''
    elif v == 'T':
        dmg = f'        Piercing: {p * 0.92:.1f}'
        extra = f'''  - type: PointLight
    enabled: true
    color: "{TRACER[c['fac']]}"
    radius: 2.0
    energy: 8.0
'''
    else:
        dmg = f'        Piercing: {p * 1.25:.1f}'
        extra = '''  - type: DHBallistics
    penetrationClass: 0
    armorPenetration: 0
    unarmoredMultiplier: 1.3
    armoredMultiplier: 0.55
'''
    return f'''- type: entity
  parent: BaseBullet
  id: DHBullet{cal}{sid}
  name: "bullet ({c['label']} {sid})"
  categories: [ HideSpawnMenu ]
  components:
  - type: Projectile
    damage:
      types:
{dmg}
{extra}'''


def entries():
    out = ['''# DarkestHour: спецпатроны и увеличенные магазины (решение автора 2026-12-04, по образцу RuCM/RMC-14).
# Сгенерировано Tools/_DarkestHour/supply/gen_gear.py — правьте там.
''']
    ru = ['# Сгенерировано Tools/_DarkestHour/supply/gen_gear.py — правьте там.', '']
    for cal, c in CAL.items():
        for v in c['variants']:
            sid, en, rn, den, drn, tip = VAR[v]
            out.append(bullet(cal, c, v))
            out.append(f'''- type: entity
  parent: {c['cart']}
  id: DHCartridge{cal}{sid}
  name: "cartridge ({c['label']} {sid})"
  description: "{den}"
  components:
  - type: CartridgeAmmo
    proto: DHBullet{cal}{sid}
  - type: Sprite
    layers:
    - state: base
      map: ["enum.AmmoVisualLayers.Base"]
    - state: tip
      map: ["enum.AmmoVisualLayers.Tip"]
      color: "{tip}"
''')
            out.append(f'''- type: entity
  parent: [ BaseItem, {c['contra']} ]
  id: DHAmmoBox{cal}{sid}
  name: "ammunition box ({c['label']} {sid})"
  description: "{c['box_cap']} rounds. {den}"
  components:
  - type: BallisticAmmoProvider
    mayTransfer: true
    whitelist:
      tags:
      - {c['tag']}
    proto: DHCartridge{cal}{sid}
    capacity: {c['box_cap']}
  - type: Item
    size: Small
  - type: ContainerContainer
    containers:
      ballistic-ammo: !type:Container
  - type: Sprite
    sprite: {c['box']}
    layers:
    - state: base
      map: ["enum.GunVisualLayers.Base"]
  - type: Appearance
''')
            out.append(f'''- type: entity
  parent: {c['mag']}
  id: DHMagazine{cal}{sid}
  name: "{c['mag_name']} magazine ({c['label']} {sid})"
  description: "{c['mag_cap']}-round magazine. {den}"
  components:
  - type: BallisticAmmoProvider
    proto: DHCartridge{cal}{sid}
''')
            lab = c['label'].replace(' Imp', '')
            ru += [f'ent-DHBullet{cal}{sid} = пуля ({lab} {sid})', '    .desc = { "" }',
                   f'ent-DHCartridge{cal}{sid} = патрон ({lab} {sid})', f'    .desc = {drn}',
                   f'ent-DHAmmoBox{cal}{sid} = коробка патронов ({lab} {sid})', f'    .desc = {c["box_cap"]} патронов. {drn}',
                   f'ent-DHMagazine{cal}{sid} = магазин {c["mag_name"]} ({lab} {sid})', f'    .desc = Магазин на {c["mag_cap"]} патронов. {drn}', '']
        # увеличенный магазин
        cap = int(c['mag_cap'] * 1.5)
        out.append(f'''- type: entity
  parent: {c['mag']}
  id: DHMagazine{cal}Extended
  name: "{c['mag_name']} extended magazine ({c['label']} {c['std']})"
  description: "{cap}-round extended magazine. Heavier and slower to change, but lasts half as long again."
  components:
  - type: BallisticAmmoProvider
    proto: DHCartridge{cal}{c['std']}
    capacity: {cap}
  - type: Item
    size: Normal
''')
        lab = c['label'].replace(' Imp', '')
        ru += [f'ent-DHMagazine{cal}Extended = увеличенный магазин {c["mag_name"]} ({lab} {c["std"]})',
               f'    .desc = Увеличенный магазин на {cap} патронов. Тяжелее и дольше меняется, но хватает в полтора раза дольше.', '']
    return out, ru


VERSIONS = [
    # id, родитель, en имя, ru имя, en описание, ru описание, компоненты
    ('DHWeaponRifleRARM111D', 'DHWeaponRifleRARM111', 'RAR-M-11-1D', 'RAR-M-11-1D',
     'Marksman version of the RAR-M-11-1: free-floating barrel and match trigger. Semi-automatic only, hits harder and groups tighter. Uses 5.56x45mm.',
     'Марксманская версия RAR-M-11-1: вывешенный ствол и спортивный спуск. Только одиночный огонь, бьёт сильнее и кучнее. Патрон 5.56x45 мм.',
     '''  - type: Gun
    fireRate: 4
    selectedMode: SemiAuto
    availableModes:
    - SemiAuto
    minAngle: 2
    maxAngle: 24
  - type: DHGunDamageMultiplier
    multiplier: 1.2
'''),
    ('DHWeaponRifleRARM111K', 'DHWeaponRifleRARM111', 'RAR-M-11-1K', 'RAR-M-11-1K',
     'Carbine version of the RAR-M-11-1: short barrel and folding stock for vehicle crews and close quarters. Fires faster, a little weaker and less accurate. Uses 5.56x45mm.',
     'Карабин на базе RAR-M-11-1: короткий ствол и складной приклад — для экипажей и ближнего боя. Стреляет быстрее, чуть слабее и разброс больше. Патрон 5.56x45 мм.',
     '''  - type: Gun
    fireRate: 9
    minAngle: 6
    maxAngle: 46
  - type: DHGunDamageMultiplier
    multiplier: 0.9
  - type: Item
    size: Large
'''),
    ('DHWeaponRifleIR17D', 'DHWeaponRifleIR17', 'IR-17D', 'IR-17D',
     'Marksman version of the IR-17: long barrel and match trigger. Semi-automatic only, hits harder and groups tighter. Uses 8.42x54mm.',
     'Марксманская версия IR-17: длинный ствол и спортивный спуск. Только одиночный огонь, бьёт сильнее и кучнее. Патрон 8.42x54 мм.',
     '''  - type: Gun
    fireRate: 3
    selectedMode: SemiAuto
    availableModes:
    - SemiAuto
    minAngle: 2
    maxAngle: 22
  - type: DHGunDamageMultiplier
    multiplier: 1.2
'''),
    ('DHWeaponRifleIR17K', 'DHWeaponRifleIR17', 'IR-17K', 'IR-17K',
     'Carbine version of the IR-17: short barrel for boarding and assault teams. Fires faster, a little weaker and less accurate. Uses 8.42x54mm.',
     'Карабин на базе IR-17: короткий ствол — для абордажных и штурмовых групп. Стреляет быстрее, чуть слабее и разброс больше. Патрон 8.42x54 мм.',
     '''  - type: Gun
    fireRate: 6.5
    minAngle: 5
    maxAngle: 42
  - type: DHGunDamageMultiplier
    multiplier: 0.9
  - type: Item
    size: Large
'''),
]


def versions():
    out = ['''# DarkestHour: версии оружия сторон (решение автора 2026-12-04, по образцу RuCM/RMC-14): марксманская и карабин.
# Сгенерировано Tools/_DarkestHour/supply/gen_gear.py — правьте там. Спрайты — Tools/_DarkestHour/weapons/armoury.py.
''']
    ru = []
    for pid, parent, en, rn, den, drn, comps in VERSIONS:
        model = ('ir17' if parent == 'DHWeaponRifleIR17' else 'rar_m11_1') + pid[-1].lower()
        sprite = '_DarkestHour/Objects/Weapons/Guns/' + model
        if '  - type: Item' not in comps:
            comps = comps.rstrip() + '\n  - type: Item\n'
        comps = comps.rstrip() + f'''
    sprite: {sprite}_inhands.rsi
  - type: Sprite
    sprite: {sprite}.rsi
  - type: Clothing
    sprite: {sprite}_inhands.rsi
'''
        out.append(f'''- type: entity
  parent: {parent}
  id: {pid}
  name: "{en}"
  description: "{den}"
  components:
{comps}''')
        ru += [f'ent-{pid} = {rn}', f'    .desc = {drn}', '']
    return out, ru


def draw_gear():
    def pouch(color, mark):
        im = Image.new('RGBA', (32, 32), (0, 0, 0, 0))
        d = ImageDraw.Draw(im)
        d.rounded_rectangle([8, 9, 24, 26], 2, fill=color)
        d.rectangle([8, 9, 24, 13], fill=tuple(max(0, v - 25) for v in color[:3]) + (255,))
        d.line([(9, 10), (23, 10)], fill=tuple(min(255, v + 30) for v in color[:3]) + (255,))
        d.rectangle([14, 12, 17, 15], fill=(60, 60, 50, 255))
        d.rectangle([12, 18, 19, 22], fill=mark)
        return outline(im)

    def claymore(armed):
        im = Image.new('RGBA', (32, 32), (0, 0, 0, 0))
        d = ImageDraw.Draw(im)
        d.polygon([(6, 14), (26, 14), (24, 22), (8, 22)], fill=(92, 104, 70, 255))
        d.line([(7, 15), (25, 15)], fill=(130, 144, 100, 255))
        d.line([(10, 22), (8, 27)], fill=(60, 60, 60, 255))
        d.line([(22, 22), (24, 27)], fill=(60, 60, 60, 255))
        d.rectangle([14, 11, 17, 13], fill=(70, 70, 70, 255))
        if armed:
            d.point((16, 12), fill=(255, 60, 40, 255))
        return outline(im)

    def outline(im):
        px = im.load()
        res = im.copy()
        rp = res.load()
        for y in range(32):
            for x in range(32):
                if px[x, y][3]:
                    continue
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    nx, ny = x + dx, y + dy
                    if 0 <= nx < 32 and 0 <= ny < 32 and px[nx, ny][3] > 100:
                        rp[x, y] = (24, 24, 22, 255)
                        break
        return res

    states = [('pouch_magazine', pouch((104, 112, 70, 255), (200, 170, 60, 255))),
              ('pouch_grenade', pouch((104, 112, 70, 255), (200, 60, 50, 255))),
              ('pouch_medical', pouch((150, 150, 150, 255), (220, 40, 40, 255))),
              ('claymore', claymore(False)), ('claymore-unshaded', claymore(True))]
    os.makedirs(TEX, exist_ok=True)
    meta = {'version': 1, 'license': 'CC-BY-SA-3.0', 'copyright': 'DarkestHour, generated by Tools/_DarkestHour/supply/gen_gear.py',
            'size': {'x': 32, 'y': 32}, 'states': []}
    for name, img in states:
        img.save(os.path.join(TEX, name + '.png'))
        meta['states'].append({'name': name})
    with open(os.path.join(TEX, 'meta.json'), 'w') as f:
        json.dump(meta, f)
        f.write('\n')


def gear():
    rsi = '_DarkestHour/Objects/Misc/field_gear.rsi'
    out = [f'''# DarkestHour: полевое снаряжение (решение автора 2026-12-04, по образцу RuCM/RMC-14): направленная мина и подсумки.
# Сгенерировано Tools/_DarkestHour/supply/gen_gear.py — правьте там.

- type: entity
  parent: BaseLandMine
  id: DHClaymoreUnarmed
  name: directional mine
  description: "A directional fragmentation mine. Set it down, arm it, and whoever steps on it is cut down by a fan of fragments."
  components:
  - type: Sprite
    drawdepth: Items
    sprite: {rsi}
    layers:
    - state: claymore
    - state: claymore-unshaded
      shader: unshaded
      map: [ "enum.ToggleableVisuals.Layer" ]
  - type: ProjectileGrenade
    fillPrototype: PelletClusterLethal
    capacity: 30
  - type: ContainerContainer
    containers:
      cluster-payload: !type:Container
  - type: ExplodeOnTrigger
  - type: Explosive
    explosionType: Default
    maxIntensity: 4
    intensitySlope: 3
    totalIntensity: 20
    canCreateVacuum: false
  - type: DeleteOnTrigger

- type: entity
  suffix: armed
  parent: DHClaymoreUnarmed
  id: DHClaymore
  components:
  - type: ItemToggle
    activated: true
    onActivate: false
  - type: Armable
''']
    for pid, state, en, den, size, grid, tags in [
        ('DHPouchMagazine', 'pouch_magazine', 'magazine pouch', 'Holds four magazines.', 'Small', '0,0,3,1', None),
        ('DHPouchGrenade', 'pouch_grenade', 'grenade pouch', 'Holds four hand grenades.', 'Small', '0,0,3,1', 'HandGrenade'),
        ('DHPouchMedical', 'pouch_medical', 'medical pouch', 'Holds bandages, injectors and splints.', 'Small', '0,0,3,1', None)]:
        wl = f'''    whitelist:
      tags:
      - {tags}
''' if tags else ''
        out.append(f'''- type: entity
  parent: BaseStorageItem
  id: {pid}
  name: {en}
  description: "A belt pouch. {den}"
  components:
  - type: Sprite
    sprite: {rsi}
    state: {state}
  - type: Item
    size: {size}
  - type: Storage
    grid:
    - {grid}
    maxItemSize: Small
{wl}''')
    ru = ['ent-DHClaymoreUnarmed = направленная мина', '    .desc = Направленная осколочная мина. Поставьте, взведите — наступивший попадёт под веер осколков.', '',
          'ent-DHClaymore = { ent-DHClaymoreUnarmed }', '    .desc = { ent-DHClaymoreUnarmed.desc }', '    .suffix = взведена', '',
          'ent-DHPouchMagazine = подсумок для магазинов', '    .desc = Поясной подсумок на четыре магазина.', '',
          'ent-DHPouchGrenade = подсумок для гранат', '    .desc = Поясной подсумок на четыре ручные гранаты.', '',
          'ent-DHPouchMedical = медицинский подсумок', '    .desc = Поясной подсумок для бинтов, инъекторов и шин.', '']
    return out, ru


if __name__ == '__main__':
    a, ra = entries()
    v, rv = versions()
    g, rg = gear()
    draw_gear()
    for path, parts in ((AMMO, a), (VARIANTS, v), (GEAR, g)):
        os.makedirs(os.path.dirname(path), exist_ok=True)
        with open(path, 'w') as f:
            f.write('\n'.join(p.rstrip('\n') + '\n' for p in parts))
    os.makedirs(os.path.dirname(RU), exist_ok=True)
    with open(RU, 'w') as f:
        f.write('\n'.join(ra + rv + rg).rstrip() + '\n')
    print('ok')
