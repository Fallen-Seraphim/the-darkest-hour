"""Прототипы модульной брони МБ-4 (переработка 2026-12-03, решения автора — claude/modular-armor.md):
экзоскелеты МБ-4 / МБ-4Т / МБ-4Л / МБ-3Р / МБ-4КП обеих сторон, их шлемы (отдельный предмет головы), пластины,
заглушки слотов конечностей, сборки для наборов, ранец для запасных пластин; плюс русские названия.

Запуск из корня репозитория:  python3 Tools/_DarkestHour/modular_armor/gen_yaml.py
Пишет Resources/Prototypes/_DarkestHour/Clothing/ModularArmor/mb4.yml и
Resources/Locale/ru-RU/ss14-ru/prototypes/_DarkestHour/Clothing/ModularArmor/mb4.ftl. Общие части (спецсистемы,
встроенное оружие, стойка обслуживания) — special.yml, вручную. Спрайты — mb4_sprites.py."""
import os

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..', '..'))
OUT = os.path.join(ROOT, 'Resources/Prototypes/_DarkestHour/Clothing/ModularArmor')
OUT_FTL = os.path.join(ROOT, 'Resources/Locale/ru-RU/ss14-ru/prototypes/_DarkestHour/Clothing/ModularArmor')
OUTER = '_DarkestHour/Clothing/OuterClothing/ModularArmor/MB4'
HEAD = '_DarkestHour/Clothing/Head/ModularArmor/MB4'
BACK = '_DarkestHour/Clothing/Back/Backpacks/MB4'

# МБ-4 — одна модель у обеих сторон: пластины встают на экзоскелет другой стороны, но остаются своего цвета.
COMPAT = 'mb4'

FACTIONS = {
    'imp': dict(Id='Imp', en='Imperial', ru='Империи', contra='BaseSyndicateContraband',
                plates='white', ru_plates='белые', suit='black', ru_suit='чёрного'),
    'rep': dict(Id='Rep', en='Republican', ru='Республики', contra='BaseTaskForceContraband',
                plates='green', ru_plates='зелёные', suit='khaki', ru_suit='цвета хаки'),
    # ОНК (решение автора 2026-12-04): пластины белые и серые вперемешку. Пока — карго ЭК в «Сигнале бедствия».
    'onk': dict(Id='Onk', en='ONK', ru='ОНК', contra='BaseSyndicateContraband',
                plates='white and grey', ru_plates='бело-серые', suit='dark olive', ru_suit='тёмно-оливкового'),
}

# Модели (решения автора 2026-11-11 и 2026-12-03). module — класс своих пластин; plates — какие встают; fall — урон от
# падения и аварии; sealed — держит давление (и даёт шлему герметизацию).
MODELS = {
    'MB4': dict(name='MB-4', ru='МБ-4', exo='Medium', module='Light', plates=['Composite', 'Light'], speed=1.0,
                load=0.7, melee=1.25, sealed=True, special=True, weight=14, price=4000, fall=1.0, sprite='mb4',
                en='A sealed medium exoskeleton over a %(suit)s pressure suit. Takes MB-4 and MB-4L plates and carries '
                   'them exactly: the wearer moves as if unarmoured. A special system mounts on the back power unit.',
                ru_desc='Герметичный средний экзоскелет поверх %(ru_suit)s комбинезона. Берёт пластины МБ-4 и МБ-4Л '
                        'и несёт их ровно: носитель двигается как без брони. На спинной силовой блок ставится '
                        'спецсистема.',
                helmet_en='A hooded helmet with a black face plate, two lenses and an integrated gas mask. Seals the '
                          'suit.',
                helmet_ru='Каска-капюшон с чёрной лицевой пластиной, двумя линзами и встроенным противогазом. '
                          'Герметизирует костюм.'),
    'MB4T': dict(name='MB-4T', ru='МБ-4Т', exo='Heavy', module='Heavy', plates=['Heavy'], speed=0.9, load=0.55,
                 melee=1.5, sealed=True, special=True, weight=24, price=6000, fall=1.0, sprite='mb4t',
                 en='A sealed heavy exoskeleton with massive actuators over a %(suit)s pressure suit. Takes only MB-4T '
                    'plates; slower, but it carries most of the gear and hits hard in melee.',
                 ru_desc='Герметичный тяжёлый экзоскелет с мощными приводами поверх %(ru_suit)s комбинезона. Берёт '
                         'только пластины МБ-4Т; медленнее, зато берёт на себя большую часть снаряжения и сильно бьёт '
                         'в ближнем бою.',
                 helmet_en='A tall heavy helmet with a T-shaped visor and cheek filters. Seals the suit.',
                 helmet_ru='Высокий тяжёлый шлем с Т-образным визором и фильтрами на щеках. Герметизирует костюм.'),
    'MB4L': dict(name='MB-4L', ru='МБ-4Л', exo='Light', module='Composite', plates=['Composite'], speed=1.05,
                 load=0.85, melee=1.1, sealed=False, special=False, weight=8, price=2500, fall=1.0, sprite='mb4l',
                 en='A light open-frame exoskeleton. Takes only MB-4L composite plates, carries itself and them and '
                    'even quickens the step. Not sealed; no mount for a special system.',
                 ru_desc='Лёгкий открытый экзоскелет. Берёт только композитные пластины МБ-4Л, несёт себя и их сам и '
                         'даже слегка ускоряет шаг. Не герметичен, спецсистему не поставить.',
                 helmet_en='A helmet with a narrow visor band over a gas mask. The MB-4L is not sealed.',
                 helmet_ru='Каска с узким визором-полосой поверх противогаза. МБ-4Л не герметичен.'),
    'MB3R': dict(name='MB-3R', ru='МБ-3Р', exo='Light', module='Recon', plates=['Recon'], speed=1.05, load=0.85,
                 melee=1.1, sealed=False, special=True, weight=8, price=3000, fall=1.0, sprite='mb3r',
                 en='A reconnaissance exoskeleton of the previous series: small plates, quiet actuators and a back '
                    'mount for a special system. Takes only MB-3R plates. Not sealed.',
                 ru_desc='Разведывательный экзоскелет прошлой серии: мелкие пластины, тихие приводы и крепление '
                         'спецсистемы на спине. Берёт только пластины МБ-3Р. Не герметичен.',
                 helmet_en='A low helmet with a flip-down monocular, an antenna and a compact respirator. Not sealed.',
                 helmet_ru='Низкий шлем с откидным монокуляром, антенной и компактным респиратором. Не герметичен.'),
    'MB4KP': dict(name='MB-4KP', ru='МБ-4КП', exo='Light', module='Pilot', plates=['Pilot'], speed=1.0, load=0.85,
                  melee=1.1, sealed=True, special=True, weight=10, price=4500, fall=0.5, sprite='mb4kp',
                  en='A space pilot\'s pressure suit on a light exoskeleton: a neck seal ring, a flight harness and a '
                     'life support unit. Takes only MB-4KP plates. Halves the damage of falls and crashes.',
                  ru_desc='Гермокостюм космического пилота на лёгком экзоскелете: гермокольцо, подвесная система и '
                          'блок жизнеобеспечения. Берёт только пластины МБ-4КП. Урон от падения и аварии — вдвое '
                          'меньше.',
                  helmet_en='A round pressure helmet with a wide tinted visor and lamps. Seals the suit.',
                  helmet_ru='Круглый гермошлем с широким тонированным визором и фонарями. Герметизирует костюм.'),
}

# Классы пластин (решение автора 2026-10-30, МБ-3Р и КП — 2026-12-03): прочность, вес пластины конечности (торс ×2),
# цена. Класс брони — DHModularArmor.Level.
CLASSES = {
    'Light': dict(model='MB4', hp=100, weight=1.5, price=300, level=2,
                  en='A light armour plate of the MB-4, protection class 2: stops ordinary rounds. Fits the MB-4 '
                     'exoskeleton; can be swapped in the field.',
                  ru='Лёгкая бронепластина МБ-4, класс защиты 2: держит обычные патроны. Встаёт на экзоскелет МБ-4, '
                     'меняется в поле.'),
    'Heavy': dict(model='MB4T', hp=260, weight=4.0, price=900, level=3,
                  en='A heavy armour plate of the MB-4T, protection class 3: only the heaviest armour-piercing rounds '
                     'get through. Fits the MB-4T only; quick to swap at an armour maintenance rack.',
                  ru='Тяжёлая бронепластина МБ-4Т, класс защиты 3: пробивают только тяжёлые бронебойные патроны. '
                     'Встаёт только на МБ-4Т; быстро меняется у стойки обслуживания брони.'),
    'Composite': dict(model='MB4L', hp=170, weight=2.5, price=700, level=1,
                      en='A composite armour plate of the MB-4L, protection class 1: layered plates that stop only '
                         'the weakest rounds. Fits the MB-4L and MB-4; can be swapped in the field.',
                      ru='Композитная бронепластина МБ-4Л, класс защиты 1: слоёные пластины держат только самые '
                         'слабые патроны. Встаёт на МБ-4Л и МБ-4, меняется в поле.'),
    'Recon': dict(model='MB3R', hp=140, weight=2.0, price=600, level=1,
                  en='A small armour plate of the MB-3R, protection class 1. Fits the MB-3R only; can be swapped in '
                     'the field.',
                  ru='Небольшая бронепластина МБ-3Р, класс защиты 1. Встаёт только на МБ-3Р, меняется в поле.'),
    'Pilot': dict(model='MB4KP', hp=140, weight=2.0, price=600, level=1,
                  en='A pressure-suit armour plate of the MB-4KP, protection class 1. Fits the MB-4KP only; can be '
                     'swapped in the field.',
                  ru='Бронепластина гермокостюма МБ-4КП, класс защиты 1. Встаёт только на МБ-4КП, меняется в поле.'),
}
HELMET_CLASS = 1

# slot: (state, item name, ru name, ru gender 0 m / 1 f, integrity multiplier, weight multiplier)
SLOTS = {
    'Torso': ('torso', 'torso plate', 'пластина торса', 1, 1.5, 2.0),
    'ArmLeft': ('arm_left', 'left arm guard', 'щиток левой руки', 0, 1.0, 1.0),
    'ArmRight': ('arm_right', 'right arm guard', 'щиток правой руки', 0, 1.0, 1.0),
    'LegLeft': ('leg_left', 'left leg guard', 'щиток левой ноги', 0, 1.0, 1.0),
    'LegRight': ('leg_right', 'right leg guard', 'щиток правой ноги', 0, 1.0, 1.0),
}
RU_ADJ = {'Light': ('лёгкий', 'лёгкая'), 'Heavy': ('тяжёлый', 'тяжёлая'), 'Composite': ('композитный', 'композитная'),
          'Recon': ('разведывательный', 'разведывательная'), 'Pilot': ('пилотский', 'пилотская')}

# Сборки для наборов: модель, пластины торса / рук / ног, спецсистема. Суффиксы прежние — по составу пластин
# (Composite — МБ-4Л, Standard — МБ-4 с композитным торсом, Light — МБ-4, Heavy — МБ-4Т).
PRESETS = {
    'Composite': ('MB4L', 'Composite', 'Composite', 'Composite', None),
    'CompositeAutoMed': ('MB4', 'Composite', 'Composite', 'Composite', 'DHArmorSpecialAutoMed'),
    'CompositeComms': ('MB4', 'Composite', 'Composite', 'Composite', 'DHArmorSpecialComms'),
    'Standard': ('MB4', 'Composite', 'Light', 'Light', None),
    'StandardAutoMed': ('MB4', 'Composite', 'Light', 'Light', 'DHArmorSpecialAutoMed'),
    'StandardStorage': ('MB4', 'Composite', 'Light', 'Light', 'DHArmorSpecialStorage'),
    'StandardTanks': ('MB4', 'Composite', 'Light', 'Light', 'DHArmorSpecialTankStorage'),
    'StandardComms': ('MB4', 'Composite', 'Light', 'Light', 'DHArmorSpecialComms'),
    'Light': ('MB4', 'Light', 'Light', 'Light', None),
    'LightAutoMed': ('MB4', 'Light', 'Light', 'Light', 'DHArmorSpecialAutoMed'),
    'LightFlamer': ('MB4', 'Light', 'Light', 'Light', 'DHArmorSpecialFlamer'),
    'LightShotgun': ('MB4', 'Light', 'Light', 'Light', 'DHArmorSpecialShotgun'),
    'Heavy': ('MB4T', 'Heavy', 'Heavy', 'Heavy', None),
    'HeavyAutoMed': ('MB4T', 'Heavy', 'Heavy', 'Heavy', 'DHArmorSpecialAutoMed'),
    'HeavyTanks': ('MB4T', 'Heavy', 'Heavy', 'Heavy', 'DHArmorSpecialTankStorage'),
    'Recon': ('MB3R', 'Recon', 'Recon', 'Recon', None),
    'ReconAutoMed': ('MB3R', 'Recon', 'Recon', 'Recon', 'DHArmorSpecialAutoMed'),
    'Pilot': ('MB4KP', 'Pilot', 'Pilot', 'Pilot', 'DHArmorSpecialLifeSupport'),
}

# Надеть экзоскелет — 8 с, снять — 5 с; шлем — 3 / 2 с; на другого — дольше на столько же (stripDelay).
EXO_EQUIP, EXO_UNEQUIP = 8, 5
HELMET_EQUIP, HELMET_UNEQUIP = 3, 2


def exo_id(f, m):
    return 'DHClothingOuterExo%s%s' % (m, FACTIONS[f]['Id'])


def helmet_id(f, m):
    return 'DHClothingHeadHelmet%s%s' % (m, FACTIONS[f]['Id'])


def module_id(f, cls, slot):
    return 'DHArmorModule%s%s%s' % (CLASSES[cls]['model'], FACTIONS[f]['Id'], slot)


def cover_id(f, slot):
    return 'DHArmorCover%s%s' % (FACTIONS[f]['Id'], slot)


def preset_id(f, preset):
    return 'DHClothingOuterModular%s%s' % (FACTIONS[f]['Id'], preset)


def rsi(f, m):
    return '%s/%s_%s.rsi' % (OUTER, f, MODELS[m]['sprite'])


def q(s):
    return s.replace('"', '\\"')


def covers_block(f):
    return '\n'.join('      %s: %s' % (s, cover_id(f, s)) for s in ('ArmLeft', 'ArmRight', 'LegLeft', 'LegRight'))


def gen_exo(f, m):
    F, M = FACTIONS[f], MODELS[m]
    d = dict(F, f=f, m=m, eid=exo_id(f, m), hid=helmet_id(f, m), rsi=rsi(f, m), name=M['name'],
             desc=q(M['en'] % F), plates=', '.join(M['plates']), exo=M['exo'], speed=M['speed'], load=M['load'],
             melee=M['melee'], special='true' if M['special'] else 'false', weight=M['weight'], price=M['price'],
             fall=M['fall'], compat=COMPAT, covers=covers_block(f), eq=EXO_EQUIP, uneq=EXO_UNEQUIP,
             specials='%s/%s_specials.rsi' % (OUTER, f), helmet_class=HELMET_CLASS,
             hrsi='%s/%s_%s_helmet.rsi' % (HEAD, f, M['sprite']), hdesc=q(M['helmet_en']),
             # Не от ClothingOuterHardsuitBase: у него выдвижной шлем (ToggleableClothing), а у МБ-4 шлем — отдельный.
             parent='ClothingOuterEVASuitBase, GeigerCounterClothing' if M['sealed']
             else 'ClothingOuterBase, AllowSuitStorageClothing',
             tags='    - Hardsuit\n    - WhitelistChameleon\n' if M['sealed'] else '    - WhitelistChameleon\n')
    out = ['''
- type: entity
  parent: [ %(parent)s, %(contra)s ]
  id: %(eid)s
  name: %(en)s %(name)s exoskeleton
  description: "%(desc)s"
  components:
  - type: Sprite
    sprite: %(rsi)s
    state: icon
  - type: Clothing
    sprite: %(rsi)s
    equipDelay: %(eq)s
    unequipDelay: %(uneq)s
    stripDelay: %(eq)s
  - type: Item
    size: Huge
    shape:
    - 0,0,3,3
  - type: DHWeight
    weight: %(weight)s
''' % d]
    if M['sealed']:
        out.append('''  - type: PressureProtection
    highPressureMultiplier: 0.1
    lowPressureMultiplier: 1000
  - type: ExplosionResistance
    damageCoefficient: 0.8
  # Физическую защиту дают только пластины (классы брони); комбинезон — от радиации и кислоты.
  - type: Armor
    modifiers:
      coefficients:
        Radiation: 0.6
        Caustic: 0.6
''')
    out.append('''  # Скорость задаёт модель экзоскелета (DHExoskeleton), пластины её не меняют.
  - type: ClothingSpeedModifier
    walkModifier: 1
    sprintModifier: 1
  - type: HeldSpeedModifier
  - type: DHExoskeleton
    class: %(exo)s
    plates: [ %(plates)s ]
    speed: %(speed)s
    loadFactor: %(load)s
    meleeMultiplier: %(melee)s
    special: %(special)s
    fallDamageMultiplier: %(fall)s
  # Пока экзоскелет надет, пластины рук и ног занимают слоты правой/левой руки и ноги (DHArmorLimbCover).
  # specialRsi и patchRsi — слои спецсистемы и нашивки отряда на персонаже (DHModularArmorVisualsSystem).
  - type: DHModularArmor
    faction: %(compat)s
    specialRsi: %(specials)s
    patchRsi: %(rsi)s
    covers:
%(covers)s
  - type: ContainerContainer
    containers:
      dh_armor_torso: !type:ContainerSlot {}
      dh_armor_armleft: !type:ContainerSlot {}
      dh_armor_armright: !type:ContainerSlot {}
      dh_armor_legleft: !type:ContainerSlot {}
      dh_armor_legright: !type:ContainerSlot {}
      dh_armor_special: !type:ContainerSlot {}
  - type: GroupExamine
  - type: Tag
    tags:
%(tags)s  - type: StaticPrice
    price: %(price)s
''' % d)

    # Шлем — отдельный предмет головы (решение автора 2026-12-03) со встроенным противогазом. База — шлем EVA, а не
    # шлем скафандра: у того нет Item, и снятый шлем нельзя было поднять.
    if M['sealed']:
        out.append('''
- type: entity
  parent: [ ClothingHeadEVAHelmetBase, %(contra)s ]
  id: %(hid)s
  name: %(en)s %(name)s helmet
  description: "%(hdesc)s"
  components:
  - type: Sprite
    sprite: %(hrsi)s
    state: icon
  - type: Clothing
    sprite: %(hrsi)s
    quickEquip: false
    slots: [ HEAD ]
    clothingVisuals:
      head:
      - state: equipped-head
      - state: equipped-head-unshaded
        shader: unshaded
    equipDelay: %(heq)s
    unequipDelay: %(huneq)s
    stripDelay: %(heq)s
  - type: PressureProtection
    highPressureMultiplier: 0.1
    lowPressureMultiplier: 1000
''' % dict(d, heq=HELMET_EQUIP, huneq=HELMET_UNEQUIP))
    else:
        out.append('''
- type: entity
  parent: [ ClothingHeadBase, %(contra)s ]
  id: %(hid)s
  name: %(en)s %(name)s helmet
  description: "%(hdesc)s"
  components:
  - type: Sprite
    sprite: %(hrsi)s
    state: icon
  - type: Clothing
    sprite: %(hrsi)s
    equipSound: /Audio/Mecha/mechmove03.ogg
    unequipSound: /Audio/Mecha/mechmove03.ogg
    quickEquip: false
    equipDelay: %(heq)s
    unequipDelay: %(huneq)s
    stripDelay: %(heq)s
    slots: [ HEAD ]
    clothingVisuals:
      head:
      - state: equipped-head
      - state: equipped-head-unshaded
        shader: unshaded
  - type: BreathMask
  - type: IngestionBlocker
  - type: IdentityBlocker
  - type: HideLayerClothing
  - type: GroupExamine
''' % dict(d, heq=HELMET_EQUIP, huneq=HELMET_UNEQUIP))
    out.append('''  - type: DHWeight
    weight: 1.5
  # Шлем защищает только голову (часть тела выбирают травмы), общей брони у него нет.
  - type: Armor
    modifiers:
      coefficients:
        Blunt: 1
        Slash: 1
        Piercing: 1
        Heat: 1
        Radiation: 1
  - type: DHPartArmor
    parts: [ Head ]
    armorClass: %(helmet_class)s
  # Встроенный противогаз занимает и слот маски (решение автора 2026-11-06).
  - type: DHIntegratedMask
  - type: SlotBlock
    slots: [ MASK ]
  - type: StaticPrice
    price: 400
''' % d)
    ftl = ['ent-%s = экзоскелет %s %s\n    .desc = %s\n' % (d['eid'], M['ru'], F['ru'], M['ru_desc'] % F),
           'ent-%s = шлем %s %s\n    .desc = %s\n' % (d['hid'], M['ru'], F['ru'], M['helmet_ru'])]
    return ''.join(out), ftl


def gen(f):
    F = FACTIONS[f]
    out = []
    ftl = []
    for m in MODELS:
        yml, lines = gen_exo(f, m)
        out.append(yml)
        ftl += lines

    for part, slot_flag, state, pname, ru_part in (('ArmLeft', 'ARMS', 'arm_left', 'left arm plate', 'левой руки'),
                                                   ('ArmRight', 'ARMS', 'arm_right', 'right arm plate', 'правой руки'),
                                                   ('LegLeft', 'LEGS', 'leg_left', 'left leg plate', 'левой ноги'),
                                                   ('LegRight', 'LEGS', 'leg_right', 'right leg plate', 'правой ноги')):
        out.append('''
- type: entity
  parent: BaseItem
  id: %(cid)s
  name: MB-4 %(pname)s
  description: "A plate of the worn exoskeleton. It comes off together with the exoskeleton or when the plate is taken out; examine for its protection."
  categories: [ HideSpawnMenu ]
  components:
  - type: Sprite
    sprite: %(rsi)s
    state: icon_%(state)s
  - type: Item
    size: Normal
  # Вес пластины считается в экзоскелете.
  - type: DHWeight
    weight: 0
  # Саму пластину рисует экзоскелет; здесь — только место в слоте инвентаря.
  - type: Clothing
    slots: [ %(slot_flag)s ]
    clothingVisuals:
      %(slot)s: []
  - type: Unremoveable
    deleteOnDrop: true
  - type: DHArmorLimbCover
''' % dict(cid=cover_id(f, part), pname=pname, rsi=rsi(f, 'MB4'), state=state, slot_flag=slot_flag,
           slot=part[0].lower() + part[1:]))
        ftl.append('ent-%s = пластина %s МБ-4\n    .desc = Пластина надетого экзоскелета. Снимается вместе с '
                   'экзоскелетом или когда пластину вынимают; осмотрите, чтобы увидеть её защиту.\n'
                   % (cover_id(f, part), ru_part))

    for cls, C in CLASSES.items():
        M = MODELS[C['model']]
        for slot, (state, iname, ru_name, gender, mult, wmult) in SLOTS.items():
            hp = int(C['hp'] * mult)
            out.append('''
- type: entity
  parent: [ BaseItem, %(contra)s ]
  id: %(mid)s
  name: %(en)s %(name)s %(iname)s
  description: "%(desc)s"
  components:
  - type: Sprite
    sprite: %(rsi)s
    state: icon_%(state)s
  - type: Item
    size: %(size)s
  - type: DHWeight
    weight: %(weight)s
  - type: DHArmorModule
    slot: %(slot)s
    class: %(cls)s
    faction: %(compat)s
    maxIntegrity: %(hp)s
    integrity: %(hp)s
    equippedRsi: %(rsi)s
    equippedState: %(state)s
    damageStates: true
  - type: StaticPrice
    price: %(price)s
''' % dict(F, mid=module_id(f, cls, slot), name=M['name'], iname=iname, desc=q(C['en']), rsi=rsi(f, C['model']),
                state=state, size='Large' if cls == 'Heavy' else 'Normal', slot=slot, cls=cls, hp=hp,
                compat=COMPAT, weight=round(C['weight'] * wmult, 1), price=C['price']))
            ftl.append('ent-%s = %s %s %s %s\n    .desc = %s\n' % (module_id(f, cls, slot), ru_name, M['ru'],
                                                                F['ru'], '', C['ru']))

    for preset, (m, torso, arms, legs, special) in PRESETS.items():
        M = MODELS[m]
        for plate in {torso, arms, legs}:
            assert plate in M['plates'], (f, preset)
        assert special is None or M['special'], (f, preset)
        lines = [
            '      Torso: %s' % module_id(f, torso, 'Torso'),
            '      ArmLeft: %s' % module_id(f, arms, 'ArmLeft'),
            '      ArmRight: %s' % module_id(f, arms, 'ArmRight'),
            '      LegLeft: %s' % module_id(f, legs, 'LegLeft'),
            '      LegRight: %s' % module_id(f, legs, 'LegRight'),
        ]
        if special:
            lines.append('      Special: %s' % special)
        out.append('''
- type: entity
  parent: %(eid)s
  id: %(pid)s
  suffix: %(preset)s
  components:
  - type: DHModularArmor
    faction: %(compat)s
    specialRsi: %(specials)s
    patchRsi: %(rsi)s
    covers:
%(covers)s
    startingModules:
%(lines)s
''' % dict(eid=exo_id(f, m), pid=preset_id(f, preset), preset=preset, compat=COMPAT, covers=covers_block(f),
           specials='%s/%s_specials.rsi' % (OUTER, f), rsi=rsi(f, m), lines='\n'.join(lines)))
        ftl.append('ent-%s = { ent-%s }\n    .desc = { ent-%s.desc }\n' % (preset_id(f, preset), exo_id(f, m),
                                                                       exo_id(f, m)))

    # Ранец для запасных пластин (решение автора 2026-12-03): легче нести, пластины меняются быстрее.
    out.append('''
- type: entity
  parent: [ ClothingBackpack, %(contra)s ]
  id: DHClothingBackpackArmorPlates%(Id)s
  name: %(en)s MB-4 plate pack
  description: "A flat frame pack for spare MB-4 plates and special systems. Carries them closer to the body — lighter on the back — and keeps them at hand: plates are swapped faster while it is worn."
  components:
  - type: Sprite
    sprite: %(back)s/%(f)s_module_pack.rsi
    state: icon
  - type: Clothing
    sprite: %(back)s/%(f)s_module_pack.rsi
  - type: Storage
    maxItemSize: Large
    grid:
    - 0,0,5,3
    whitelist:
      components:
      - DHArmorModule
  - type: DHLoadBearing
    factor: 0.4
  - type: DHArmorModulePack
''' % dict(F, f=f, back=BACK))
    ftl.append('ent-DHClothingBackpackArmorPlates%s = ранец пластин МБ-4 %s\n    .desc = Плоский ранец-рама для '
               'запасных пластин МБ-4 и спецсистем. Держит их ближе к телу — спине легче — и под рукой: пока он '
               'надет, пластины меняются быстрее.\n' % (F['Id'], F['ru']))
    return ''.join(out), [l.replace('  \n', '\n').replace(' \n', '\n') for l in ftl]


def main():
    os.makedirs(OUT, exist_ok=True)
    os.makedirs(OUT_FTL, exist_ok=True)
    yml = ['# DarkestHour: модульная броня МБ-4 сторон (Империя, Республика, ОНК) (переработка 2026-12-03) — экзоскелеты, шлемы, пластины,\n'
           '# сборки для наборов, ранец пластин. Сгенерировано Tools/_DarkestHour/modular_armor/gen_yaml.py — правьте\n'
           '# генератор. Спрайты — mb4_sprites.py (рисунок автора, made by Fallen Seraphim).\n']
    ftl = []
    for f in FACTIONS:
        y, l = gen(f)
        yml.append(y)
        ftl += l
    with open(os.path.join(OUT, 'mb4.yml'), 'w', encoding='utf-8') as fh:
        fh.write(''.join(yml).rstrip('\n') + '\n')
    with open(os.path.join(OUT_FTL, 'mb4.ftl'), 'w', encoding='utf-8') as fh:
        fh.write('\n'.join(sorted(ftl)))


if __name__ == '__main__':
    main()
