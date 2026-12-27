"""Build the three HQ contracts. Run at repository root with Pillow."""
from pathlib import Path
import re,json
from PIL import Image,ImageDraw
root=Path('Resources/Prototypes/_DarkestHour')
def read(p):return p.read_text('utf-8-sig')
def write(p,s):p.write_text(s,'utf8')
out=[]
def emit(s):out.append(s.strip()+'\n')
def entity(i,parent,name,components):
    emit(f"""- type: entity
  parent: {parent}
  id: {i}
  name: {name}
  components:
{components}""")
gear=''.join(read(p) for p in (root/'Clothing/ModularArmor').glob('*.yml'))
# Preset modules as well as worn chassis use the dark ceramic finish.
for model,kind in [('MB4','Standard'),('MB4L','Composite'),('MB4T','Heavy')]:
    suit='DHClothingOuterModularImp'+kind
    modules=re.search('  id: '+suit+r'\n.*?    startingModules:\n((?:      \w+: \w+\n)+)',gear,re.S)[1]
    path='_DarkestHour/Clothing/OuterClothing/ModularArmor/MB4/guard_'+model.lower()+'.rsi'
    for slot,parent in re.findall(r'(\w+): (\w+)',modules):
        plate=parent.split('Module')[1].split('Imp')[0].lower()
        orig=path.replace(model.lower()+'.rsi',plate+'.rsi')
        uid='DHGuard'+parent
        modules=modules.replace(parent,uid)
        if uid not in ''.join(out):
            entity(uid,parent,'Praetorian '+plate.upper()+' · '+slot,f"""  - type: Sprite
    sprite: {orig}
  - type: DHArmorModule
    equippedRsi: {orig}""")
    entity('DHGuard'+model,suit,'Praetorian '+model,f"""  - type: Sprite
    sprite: {path}
  - type: Clothing
    sprite: {path}
  - type: DHModularArmor
    patchRsi: {path}
    startingModules:
{modules}""")
    head='_DarkestHour/Clothing/Head/ModularArmor/MB4/guard_'+model.lower()+'_helmet.rsi'
    entity('DHGuardHelmet'+model,'DHClothingHeadHelmet'+model+'Imp','Praetorian '+model+' helmet',f"""  - type: Sprite
    sprite: {head}
  - type: Clothing
    sprite: {head}""")

for id,parent,label,rate in [
 ('SR1','SR1Base','SR-1',7),('SR2','SR2Base','SR-2',8.2),
 ('SR3S','SR3SBase','SR-3',1.2),('SR4','SR4Base','SR-4',8.4),
 ('Guard17','RifleIR17','IR-17 Praetoria',5.7),('Guard17K','RifleIR17K','IR-17K Praetoria',7.2),
 ('Guard17R','RifleIR17R','IR-17R Praetoria',0.26),('Guard17T','LMGIMG17T','IMG-17T Praetoria',7.8)]:
    path='_DarkestHour/Objects/Weapons/Guns/'+id.lower()
    entity('DHWeapon'+id,'DHWeapon'+parent,label,f"""  - type: Sprite
    sprite: {path}.rsi
  - type: Clothing
    sprite: {path}_inhands.rsi
  - type: Item
    sprite: {path}_inhands.rsi
  - type: Gun
    fireRate: {rate}""")

# No module slots. Keep the Front's own fatigues, field vests and pads.
for heavy in [False,True]:
    size='Heavy' if heavy else 'Light'
    parent='DHLAVPmcClothingOuterArmor'+size
    path='_DarkestHour/Clothing/Reserves/raid/DHLFClothingOuterVest'+size+'.rsi'
    entity('DHRaidVest'+size,parent,'LFFC '+size+' assault vest',f"""  - type: Sprite
    sprite: {path}
  - type: Clothing
    sprite: {path}""")
    entity('DHRaidHelmet'+size,'DHLFClothingHeadHelmet'+('' if heavy else 'Light'),'LFFC '+size+' field helmet',f"""  - type: DHPartArmor
    parts: [ Head ]
    armorClass: {2 if heavy else 1}""")

roles={'Commander':('командир','commander',[12,45,63,30,30,18]),
       'Medic':('медик','medic',[12,12,63,63,12,12]),
       'Technician':('боевой техник','combat technician',[27,27,14,12,24,48]),
       'Specialist':('специалист','specialist',[12,18,45,45,18,12]),
       'Gunner':('пулемётчик','machine gunner',[21,63,42,63,21,0]),
       'Rifleman':('стрелок','rifleman',[0,12,30,51,33,0])}
ranks={
'Guard':[('Преторианец','Прет.','Praetorian','Ptn.'),('Флаг-преторианец','Фл-прет.','Flag Praetorian','FP.'),('Гранд-преторианец','Гр-прет.','Grand Praetorian','GP.')],
'Lav':[('Контрактник','Контр.','Contractor','Ctr.'),('Старший контрактник','Ст. контр.','Senior Contractor','Sr. Ctr.'),('Командир группы','КГ','Team Leader','TL')],
'Raid':[('Рядовой','Ряд.','Private','Pvt.'),('Ефрейтор','Ефр.','Corporal','Cpl.'),('Комиссар','Ком.','Commissar','Com.')]}
locales=[{},{}]
icons={};badges={}
for unit,side,code,allied,access,colour,freq,ru,en in [
 ('Guard','Empire','я','Syndicate, DHImperialCommand, DHImperialAux, DHImperialIntel, DHImperialSupply','DHImperial, DHImperialTransport, DHImperialCarrier, NuclearOperative, SyndicateAgent','#E1B770',152.1,'Преторианская гвардия','Praetorian Guard'),
 ('Lav','Republic','ё','DHRepublic, DHRepublicCommand, DHRepublicAux, DHRepublicIntel, DHRepublicSupply','DHRepublic, DHRepublicTransport, DHLAVanguard','#BB8AFF',152.3,'ЧВК LA-V','LA-V PMC'),
 ('Raid','Expedition','ъ','DHExpeditionCorps, DHExpeditionCorpsCommand, DHExpeditionCorpsAux, DHExpeditionCorpsIntel, DHExpeditionCorpsSupply','DHExpeditionCorps, DHExpeditionCorpsTransport, DHExpeditionCorpsCarrier','#F85149',152.5,'Рейдовая группа ОФСК','LFFC raiding party')]:
    radio='DHReserve'+unit
    key='dh-reserve-'+side.lower()
    emit(f"""- type: radioChannel
  id: {radio}
  name: {key}
  keycode: '{code}'
  frequency: {freq}
  color: "{colour}"
  longRange: true""")
    entity(radio+'Key','EncryptionKey',en+' key',f"""  - type: EncryptionKey
    channels: [ {radio}, {allied} ]
    defaultChannel: {radio}
  - type: Sprite
    layers:
    - state: crypt_gray
    - state: nano_label""")
    entity(radio+'Headset','ClothingHeadset',en+' headset',f"""  - type: Sprite
    sprite: Clothing/Ears/Headsets/base.rsi
  - type: ContainerFill
    containers:
      key_slots:
      - {radio}Key""")
    for n,rank in enumerate(ranks[unit]):
        prefix='dh-rank-reserve-'+unit.lower()+str(n)
        for k,loc in enumerate(locales):
            loc[prefix]=rank[k*2];loc[prefix+'-prefix']=rank[k*2+1]
        rid=radio+str(n)
        emit(f"""- type: rank
  id: {rid}
  name: {prefix}
  prefix: {prefix}-prefix
  paygrade: {unit.upper()}{n+1}
  insignia:
    sprite: _DarkestHour/Clothing/Insignia/reserve.rsi
    state: {rid}""")
        badge=Image.new('RGBA',(64,64))
        d=ImageDraw.Draw(badge)
        for x,y in [(10,12),(32+19,12),(17,44),(32+13,44)]:
            d.rectangle((x,y,x+2,y+3),fill='#151522')
            for i in range(n+1):d.point((x+1,y+i),fill=colour)
        badges[rid]=badge
    for role,(rname,ename,pixels) in roles.items():
        if unit=='Guard' and role=='Technician' or unit=='Lav' and role=='Gunner':continue
        uid=radio+role
        title='dh-reserve-'+unit.lower()+'-'+role.lower()
        degree=2 if role=='Commander' else 0 if role in ('Rifleman','Gunner') else 1
        for k,loc in enumerate(locales):
            loc[key]=[ru,en][k]
            loc[title]=[ru+' · '+rname,en+' · '+ename][k]
            loc[title+'-desc']=[f'{ranks[unit][degree][0]}. Ваша сторона — '+{'Guard':'Первая Империя','Lav':'Республика','Raid':'ОНК'}[unit]+f'. Посадите «Мидвей» и поддержите союзников. Канал группы — :{code}.',f'{ranks[unit][degree][2]}. Support the {side}. Land the Midway and join allied troops. Team radio :{code}.'][k]
        icon=Image.new('RGBA',(8,8))
        d=ImageDraw.Draw(icon)
        d.rectangle((0,0,7,7),fill='#11121A',outline=colour)
        for x,y in {'Guard':[(0,7),(7,7)],'Raid':[(0,0),(7,0)],'Lav':[(0,0),(0,7),(7,0),(7,7)]}[unit]:icon.putpixel((x,y),(0,0,0,0))
        for y,bits in enumerate(pixels):
            for x in range(6):
                if bits&(32>>x):d.point((x+1,y+1),fill='#faf9ff' if y<3 else colour)
        icons[uid]=icon
        emit(f"""- type: jobIcon
  parent: JobIcon
  id: JobIcon{uid}
  icon:
    sprite: /Textures/_DarkestHour/Interface/Misc/reserve_icons.rsi
    state: {uid}
  jobName: {title}""")
        rights=access+(', '+{'Guard':'DHImperialCommand','Raid':'DHExpeditionCorpsCommand','Lav':'DHRepublicCommand'}[unit] if degree==2 else '')
        entity(uid+'Tags','DHDogtags',en+' tags',f"""  - type: IdCard
    jobTitle: {title}
    jobIcon: JobIcon{uid}
  - type: Access
    tags: [ {rights} ]""")
        skill={'Medic':'Medical: 2, DHSkillSurgery: 1','Technician':'Engineering: 2, DHSkillDemolitions: 1','Commander':'Command: 2','Specialist':'HeavyWeapons: 2','Gunner':'HeavyWeapons: 2','Rifleman':'Vehicles: 1'}[role]
        emit(f"""- type: randomHumanoidSettings
  id: {uid}
  randomizeName: true
  components:
  - type: Rank
    rank: {radio}{degree}
  - type: DHSkills
    skills: {{ DHSkillPiloting: 1, DHSkill{skill} }}
  - type: Loadout
    prototypes: [ {uid}Gear ]
  - type: AntagImmune""")
        equipment={'ears':radio+'Headset','id':uid+'Tags'}
        base=''
        contents=[]
        if unit=='Lav':
            # Reuse the contract squad's role kits. No capture flag or independent objectives.
            base='  parent: DHLAVSquad'+{'Specialist':'Sniper','Rifleman':'Operative'}.get(role,role)+'Gear\n'
        else:
            guard=unit=='Guard'
            medic=role=='Medic'
            faction='DHImperial' if guard else 'DHOnc'
            equipment.update(shoes='DHClothingShoesBoots'+('Imperial' if guard else 'Onc'),
                gloves='DHImperialClothingHandsGlovesCombat' if guard else 'ClothingHandsGlovesFingerless',
                belt=faction+'ClothingBelt'+('MedicFilled' if medic else 'ToolFilled' if role=='Technician' else 'WebbingAssault'),
                back=faction+'ClothingBackpack'+('Medic' if medic else ''),
                pocket1='FlashlightSeclite',pocket2='DHWeaponPistolIMP17' if guard else 'DHWeaponPistolRaid')
            if guard:
                model={'Gunner':'MB4T','Specialist':'MB4L'}.get(role,'MB4')
                equipment.update(jumpsuit='DHImperialClothingUniformCommando',head='DHGuardHelmet'+model,outerClothing='DHGuard'+model)
                weapon,mag={'Gunner':('Guard17T','Drum842x54ImpR'),'Medic':('Guard17K','842x54ImpR'),
                            'Specialist':('Guard17R','IR17RR')}.get(role,('Guard17','842x54ImpR'))
            else:
                variant='Light' if medic else 'Heavy'
                uniform={'Commander':'Leader','Medic':'Specialist','Rifleman':'Fighter'}.get(role,'Commando')
                equipment.update(jumpsuit='DHLFClothingUniform'+uniform,head='DHRaidHelmet'+variant,outerClothing='DHRaidVest'+variant,
                    mask='ClothingMaskBandRed',armLeft='DHLAFrontShoulderPads',armRight='DHLAFrontShoulderPads',legLeft='DHLAFrontKneePads',legRight='DHLAFrontKneePads')
                weapon,mag={'Gunner':('SR4','SR4'),'Specialist':('SR3S','SR3S'),'Medic':('SR2','SR2'),
                            'Technician':('SR2','SR2')}.get(role,('SR1','SR1'))
            equipment['suitstorage']='DHWeapon'+weapon
            contents=['DHIFAKFilled']+['DHMagazine'+mag]*(3 if role=='Gunner' or medic else 4)
            if not guard:
                contents=['DHIFAKFilled']+['DHMagazine'+mag+k for k in ['FMJ','AP','I','HP'][:len(contents)-1]]
            contents+={
              'Commander':['Binoculars','DHAttachmentKitRifle'],
              'Medic':['HandheldHealthAnalyzer','DHFieldSurgeryKitFilled','DHBloodPackFull','DHPainkillerAutoinjector'],
              'Technician':['WelderIndustrial','Shovel','DHSandbagsEmpty25','DHBarbedWire10'],
              'Specialist':['Binoculars',*(['DHBatteryIR17R'] if guard else []),'DHAttachmentKitMarksman'],
              'Gunner':['DHAttachmentKitSupport'],'Rifleman':['DHAttachmentKitRifle','Handcuffs']}[role]
        body=''.join(f'    {k}: {v}\n' for k,v in equipment.items())
        if contents:body+='  storage:\n    back:\n'+''.join('    - '+item+'\n' for item in contents)
        emit(f"""- type: startingGear
{base}  id: {uid}Gear
  equipment:
{body}""")
for path,items,size in [('Interface/Misc/reserve_icons',icons,8),('Clothing/Insignia/reserve',badges,32)]:
    folder=Path('Resources/Textures/_DarkestHour')/(path+'.rsi')
    folder.mkdir(exist_ok=True,parents=True)
    states=[]
    for name,img in items.items():
        state={'name':name}
        if size==32:state['directions']=4
        states.append(state)
        img.save(folder/(name+'.png'))
    write(folder/'meta.json',json.dumps(dict(version=1,license='CC-BY-SA-3.0',copyright='The Darkest Hour reserve insignia',size=dict(x=size,y=size),states=states),indent=2)+'\n')
write(root/'ThirdParty/reserves.yml','# Generated by Tools/_DarkestHour/supply/reserves.py\n'+'\n'.join(out))
for k,locale in enumerate(['ru-RU','en-US']):
    write(Path('Resources/Locale')/locale/'_DarkestHour/reserve_units.ftl',''.join(f'{key} = {value}\n' for key,value in locales[k].items()))

