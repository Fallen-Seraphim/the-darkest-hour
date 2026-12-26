"""Original reinforcement sprites. Run from repository root with Pillow."""
from pathlib import Path
import sys, json
from PIL import Image,ImageDraw,ImageFont
tools=Path(__file__).resolve().parents[1]
sys.path[:0]=[str(tools/'weapons'),str(tools/'modular_armor')]
import armoury as guns
import mb4_field as mb

import mb4_sprites as m
base=Path('Resources/Textures/_DarkestHour')
folder=base/'Clothing/Reserves'
folder.mkdir(exist_ok=True,parents=True)
Path('bin').mkdir(exist_ok=True)
ramps={'guard':'818592 444653 2c2d37 1d2027 11131b dcb15e 936837 ff542c',
       'lav':'ffffff e5e2fa 8662c7 5c378f 2b1f40 ad77ff 7143aa e3baff',
       'raid':'cfb89e 907967 63554f 3c3638 251f24 f43a39 a32f2b ff713d'}
mb.COLOURS.update(ramps)
preview=Image.new('RGB',(456,230),'#111925')
pen=ImageDraw.Draw(preview)
def save(path,states,size=32):
    path.mkdir(exist_ok=True,parents=True)
    meta=dict(version=1,license='CC-BY-SA-3.0',copyright='Original TDH reinforcement insignia and kit',size=dict(x=size,y=size),states=[])
    for key,img in states.items():
        state={'name':key}
        if img.width==size*2:state['directions']=4
        meta['states'].append(state)
        img.save(path/(key+'.png'))
    (path/'meta.json').write_text(json.dumps(meta,indent=2)+'\n','utf8')

# Keep MB-4 mechanics and plate masks. Render new ceramic and unit markings.
def export(path,states):
    save(path.with_name(path.name.replace('imp_','guard_')),states)
mb.save=export
mb.COLOURS['imp']=ramps['guard']
for idx,model in enumerate(['mb4','mb4l','mb4t']):
    views=mb.build('imp',model)
    for i,img in enumerate(views[2:]):
        preview.paste(img,(6+34*i,15+idx*38),img)
pen.text((10,2),'PRAETORIAN / MB-4',fill='#efca80')
# Fixed cut armour only. Preserve every worn state and species mask of the issued gear.
from PIL import ImageOps
def uniform_variant(src,j,unit):
    dest=folder/unit/(j+'.rsi')
    dest.mkdir(exist_ok=True,parents=True)
    meta=json.loads((src/'meta.json').read_text('utf-8-sig'))
    meta['copyright']+='; TDH reserve unit colours and markings. Source: '+src.relative_to(Path('Resources/Textures')).as_posix()
    (dest/'meta.json').write_text(json.dumps(meta,indent=2)+'\n','utf8')
    corporate=unit=='lav'
    fabric='Uniform' in j
    if corporate:
        ramp='090812 171520 252335 453557 7248ad a07cdd e0ddf8 fbfaff' if not fabric else '090912 13101a 292336 37284f 584075 8d69bf d5d0ee ffffff'
        if 'Heavy' in j or 'Commando' in j:ramp='08070d 121018 201e2b 332547 643f92 805cb5 d8d3ec ffffff'
    else:
        ramp='0b0c0b 1c1c18 37362b 555240 736747 998360 c9a977 f0dfb5'
        if 'Heavy' in j or 'Leader' in j:ramp='0c0c0d 1b1b1c 2e2f2c 454339 635541 876e52 b99e78 e9cf9c'
    colours=[tuple(bytes.fromhex(c)) for c in ramp.split()]
    for state in meta['states']:
        name=state['name']
        srcframe=Image.open(src/(name+'.png')).convert('RGBA')
        atlas=Image.new('RGBA',srcframe.size)
        for y in range(atlas.height):
            for x in range(atlas.width):
                r,g,b,a=srcframe.getpixel((x,y))
                if not a:continue
                l=(r*3+g*6+b)//10
                c=colours[sum(l>v for v in (18,39,62,88,122,157,197))]
                xx,yy=x%32,y%32
                if corporate:
                    if r>b*1.35 and r>100 or ('Head' in j and yy==5 and l>60):
                        c=(179,111,250)
                    if 'Medic' in j and r>g*1.6:c=(255,93,123)
                    if 'Outer' in j and yy in (11,12) and l>80:c=colours[7 if yy==11 else 5]
                else:
                    # Worn cloth armbands and helmet recognition bands.
                    if (('Uniform' in j and (xx<12 or xx>=20) and yy in (12,13)) or
                        ('Head' in j and yy==5) or ('Outer' in j and yy in (12,13) and xx<=14)) and l>25:
                        c=(min(255,l+102),35,38)
                atlas.putpixel((x,y),(*c,a))
        atlas.save(dest/(name+'.png'))
    return dest

sets={}
for line in Path(__file__).with_name('reserve_sources.txt').read_text('utf8').splitlines():
    j,src=line.split()
    unit='lav' if j.startswith('DHLAV') else 'raid'
    sets[j]=uniform_variant(Path('Resources/Textures')/src,j,unit)
for column,(unit,prefix,looks) in enumerate([
    ('LA-V','DHLAVPmcClothing',[('Uniform','OuterArmorLight','HeadHelmet'),('UniformCommander','OuterArmorHeavy','HeadHelmetCommander'),('UniformSpecialist','OuterArmorHeavy','HeadHelmetSpecialist')]),
    ('LFFC','DHLFClothing',[('UniformFighter','OuterVestLight','HeadHelmetLight'),('UniformLeader','OuterVestHeavy','HeadHelmet'),('UniformCommando','OuterVest','HeadHelmet')])],1):
    x=column*151
    pen.text((x+8,2),unit,fill='#c298ff' if column==1 else '#ff6361')
    for idx,look in enumerate(looks):
        suit=Image.new('RGBA',(64,64))
        for item,slot in zip(look,['INNERCLOTHING','OUTERCLOTHING','HELMET']):
            worn=Image.open(sets[prefix+item]/('equipped-'+slot+'.png')).convert('RGBA')
            suit.alpha_composite(worn)
        for i in range(4):
            u,v=i%2*32,i//2*32
            img=suit.crop((u,v,u+32,v+32))
            preview.paste(img,(x+6+i*34,15+38*idx),img)

masks=guns.build.body_mask(guns.ROOT),guns.build.body_mask(guns.ROOT,32,0)
for k,ramp in [('lav','271c40 543284 8154bd c4a0ff 837d9b a7acc7 e5dff2 fffaff'),
               ('raid','29252b 483d40 66534b 938178 6f1827 a3282e db3d32 ff7660'),
               ('guard','12141a 21242d 353a45 535565 6a472b b1854a eabc62 ffdf99')]:
    guns.PAL[k]=dict(guns.PAL['emp'],**dict(zip('abcduvxy',[tuple(bytes.fromhex(c)) for c in ramp.split()])))
specs={
 'sr1':('fs2a','fold 46 12 curve flat brake'),
 'sr2':('fs2s','wire 32 7 short flat hush'),
 'sr3s':('fs2r','thumb 52 15 short scope bipod'),
 'sr4':('fs2t','slab 53 14 box carry fins bipod'),
 'guard17':('ir17','slab 39 12 heavy bridge brake'),
 'guard17k':('ir17','wire 32 7 heavy flat hush'),
 'guard17r':('ir17r','slab 54 21 heavy bridge coil'),
 'guard17t':('img17t','slab 39 12 box carry fins bipod')}
for i,(gid,(template,spec)) in enumerate(specs.items()):
    guns.VARIANTS[gid]=template
    img=guns.generate(gid,'raid' if i<4 else 'guard',spec,masks)['icon']
    x=12+i%4*112;y=136+i//4*46
    preview.paste(img,(x,y),img)
    pen.text((x,y+30),gid.upper(),fill='#DADDE3')
for gid,spec in guns.MODELS['lav'].items():guns.generate(gid,'lav',spec,masks)
preview.resize((1368,690),Image.Resampling.NEAREST).save('bin/reserve-kit.png')

