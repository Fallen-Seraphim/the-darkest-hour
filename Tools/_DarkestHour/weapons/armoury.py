"""TDH armoury. Original pixel masters, using the project's Art and hand poses.
Run with Pillow. Keep RSI state names in sync with gun visualizers.
"""
import json
from pathlib import Path
from PIL import Image, ImageDraw

import build
import emplacements
from attachments_v2 import stamp
from guns import Gun, box_mag, drum, grip, guard
from pixart import Art, PAL, render

ROOT = Path(__file__).resolve().parents[3]
OUT = ROOT / 'Resources/Textures/_DarkestHour/Objects/Weapons/Guns'
METAL = '1234'
SHELL = 'abcd'
DARK = '0123'

# Furniture, inset panels and identification marks, shadow to rim.
PAINT = {
    'emp': '756f66 b5b2a7 e5e2d7 fffdf3 8a4c10 c78210 ffb713 ffd349',
    'rep': '41432c 626544 898a60 b6b887 57402c 856344 b29166 ddc394',
    'onk': '303a50 43596b 627e95 a3b8c5 743d28 a65e38 d59153 f3c382',
    'lav': '493437 734245 b45247 f99474 656264 96908a d2c9b9 fff6dc',
    'corp': '253448 36577a 53789b 91adc7 586773 899ba9 b6d6d6 e5ffff',
    'zga': '354047 5b6661 85948b c6d1bc 285958 3b8d87 53caba a2f7e5',
    'rmp': '48302b 744536 9b6343 d0945c 3e4343 5a676b 82949c b3c1cd',
}
for group, ramp in PAINT.items():
    colours = '10131b 222832 363f4b 566371 8693a0 c4cdd3 ' + ramp
    PAL[group] = dict(PAL['rep'], **dict(zip('012345abcduvxy', (tuple(bytes.fromhex(c)) for c in colours.split()))))

# Profile, stock, distance to muzzle, handguard length, magazine, character details.
# Each profile is drawn on its own pixel grid. Positive X points towards the muzzle.
MODELS = {
    'emp': {
        'ir17':      'slab 39 10 heavy bridge brake',
        'ir17k':     'wire 31 7 heavy flat brake',
        'ir17d':     'thumb 50 14 short flat bipod brake',
        'ir17r':     'slab 54 21 heavy bridge coil',
        'ir7':       'fold 34 8 curve flat',
        'img17l':    'wire 32 7 stick hush',
        'img17t':    'slab 39 12 box carry fins bipod',
        'imsh17':    'thumb 37 10 drum flat tube',
        'impsh17p':  'fold 39 9 none pump tube',
        'imp17':     'pistol 23 0 heel armour',
        'launcher_imp': 'fold 46 12 none bridge cylinder',
        'ifl17':     'wire 30 7 tank flame',
    },
    'rep': {
        'rar_m11_1': 'fold 38 11 curve flat',
        'rar_m11_1k':'wire 31 7 curve flat',
        'rar_m11_1d':'thumb 49 15 short flat bipod',
        'rar_m11_2': 'fold 40 10 heavy cheek',
        'rar_m11_3': 'thumb 39 12 short hush',
        'rar_m11r':  'fold 53 20 curve coil',
        'ramg_m14_1':'wire 39 10 box carry bipod',
        'ramg_m14_2':'slab 40 11 box fins brake bipod',
        'raptor_m12_16':'wire 32 8 stick bridge',
        'rmar_as_m15_18':'thumb 40 7 heavy brake bipod',
        'rmad_as_m15_17':'slab 39 9 short cheek',
        'rmad_in_m91_19':'bull 52 15 heavy hush',
        'rpr_m9_02': 'fold 30 6 stick fore',
        'launcher_rep':'fold 30 6 none pump tube',
        'rfl13':     'fold 30 6 tank flame',
    },
    'onk': {
        'fs2a': 'wood 51 12 banana gas bayonet',
        'fs2e': 'wire 36 8 short gas',
        'fs2s': 'fold 32 6 banana gas',
        'fs2r': 'wood 52 19 curve gas coil',
        'fs2t': 'wood 55 15 box fins carry bipod',
        'ds3a': 'thumb 54 14 short gas cheek',
        'ds3r': 'thumb 55 22 short coil cheek',
        'abz9': 'pistol 18 0 heel compact',
    },
    'rmp': {'rmpr0919':'wire 32 7 stick gas', 'rmpr6239':'wood 40 9 banana gas'},
    'lav': {
        'lavr55':'bull 48 13 curve bridge fore', 'lavr61':'bull 39 10 heavy flat',
        'lavr90':'thumb 55 13 short scope', 'lavsmg23':'bull 32 7 stick bridge',
        'lavmg14':'slab 30 6 box carry',
    },
    'corp': {
        'vympel':'bull 37 9 curve fore', 'wspr':'wood 39 8 short hush',
        'ravenger':'fold 49 14 curve carry', 'mk58':'pistol 20 0 heel classic',
        'fl9':'wood 30 7 tank flame', 'compact':'wire 30 7 tank flame cuff',
        'kl1':'pistol 22 0 none beam', 'kr3':'bull 49 18 none beam',
    },
    'zga': {
        'tit_mg10':'bull 49 14 heavy bridge', 'tit_r15':'wood 39 9 banana gas',
        'alt_r16':'thumb 52 15 short cheek bipod', 'pro_lr17':'slab 54 20 none beam',
        'pro_r12':'bull 56 13 heavy brake bipod', 'pro_amr16':'thumb 55 20 heavy coil brake',
        'ear20':'wire 48 15 none beam carry',
    },
}
VARIANTS = {'ir17d':'ir17', 'ir17k':'ir17', 'rar_m11_1d':'rar_m11_1', 'rar_m11_1k':'rar_m11_1'}


def pistol(gid, f, length, features):
    x = (48-length)//2
    tip = x+length
    a = Art()
    grip(a, x+4, 16, 8, 5, 3, DARK)
    guard(a, x+8, x+13, 20, 17)
    a.bevel(x+2, 14, tip-2, 16, METAL)
    a.bevel(x, 10, tip-1, 14, SHELL if 'classic' not in features else METAL, right=True)
    a.hline(x+1, tip-2, 13, '2').hline(x+7, x+11, 11, '0')
    a.hline(x+1, x+3, 9, '2').dot(tip-3, 9, '3')
    for i in range(x+1, x+6, 2):
        a.vline(i, 11, 13, '1')
    for i in range(4):
        a.hline(x+5-i//2, x+7-i//2, 18+i, 'b' if i%2 else 'a')
    a.dot(x+5,16,'R').dot(x+4,23,'4')
    a.bevel(tip-2,11,tip,14,DARK).dot(tip-1,11,'5')
    if 'armour' in features:
        a.bevel(tip-7, 11, tip-2, 16, SHELL).vline(tip-4, 11, 16, 'y')
        a.hline(tip-7, tip-1, 17, '1').bevel(tip-2, 10, tip, 15, DARK)
    if 'beam' in features:
        a.bevel(tip-9, 9, tip, 16, DARK).bevel(tip-8, 11, tip-2, 14, SHELL)
        a.hline(tip-7,tip-3,12,'B').vline(tip,11,14,'G')
    mag = Art() if 'beam' in features else Art().bevel(x,23,x+6,25,DARK).dot(x+1,25,'x')
    bolt = Art().bevel(x+6,10,x+12,13,DARK).hline(x+7,x+11,12,'0').dot(x+7,11,'5')
    return Gun(gid,f,'pistol',a,mag,bolt,(tip,12),(x+2,x+10,10),(tip-5,17),(x,12),48)


def stock(a, x, r, style):
    # One-pixel steps on the comb and heel keep the silhouette legible at 1x.
    a.bevel(x+1, 13, r, 15, DARK).vline(x, 13, 20, '0')
    a.vline(x+1, 13, 19, '3').dot(x+1, 20, '1')
    if style=='wire':
        a.erase(x+2, 15, r-1, 15).hline(x+2, r, 17, '2')
        a.bevel(r-2, 13, r-1, 17, DARK).dot(r-2, 14, '5')
        return
    if style=='wood':
        a.shade_poly([(x+1,14),(r-3,13),(r,13),(r,16),(x+1,20)],'uvxy')
        a.hline(x+2,r-5,15,'v').dot(x+2,18,'0').dot(r-2,14,'x')
        return
    if style=='bull':
        a.bevel(x+1,12,r+3,18,SHELL).vline(x+1,13,19,'a').dot(x+3,16,'1')
        return
    if style=='thumb':
        a.bevel(x+1,12,r,14,SHELL).hline(x+1,r,18,'1').hline(x+2,r-2,17,'a')
        a.vline(r-1,14,18,'2').dot(x+2,16,'a').dot(x+1,18,'4')
        return
    a.shade_poly([(x+1,13),(x+3,12),(r-3,12),(r-2,15),(x+2,19),(x+1,19)],SHELL)
    a.hline(x+2,r-4,14,'a').dot(x+3,16,'1').dot(x+2,17,'b')
    if style=='fold':
        a.vline(r-2,12,16,'2').dot(r-2,14,'5').hline(r-1,r,13,'1')
    else:
        a.vline(x+3,12,15,'x').dot(x+4,12,'y').dot(x+3,16,'u')


def receiver(a, f, r, front, h, style, features):
    # Thin stamped lower, separate upper rail, contrasting fasteners and selector.
    a.bevel(r,11,front+1,16,METAL,left=True)
    a.hline(r,front,16,'0').hline(r+1,front-1,15,'2')
    a.bevel(front,12,h,15,SHELL,right=True)
    a.hline(front,h,16,'0')
    if style=='bull':
        a.bevel(r-2,11,front,16,SHELL).hline(r-2,front,16,'1')
        a.hline(r-1,front-5,15,'a').dot(r,13,'1')
    if f=='emp':
        a.shade_poly([(r,11),(front+1,11),(front+1,13),(r+4,14),(r,13)],SHELL)
        a.vline(front-1,11,14,'x').dot(front-1,11,'y')
        a.hline(front+1,h-1,12,'d').dot(h-1,14,'x')
        a.hline(r+2,r+4,15,'a').dot(front-3,15,'x')
    elif f=='rep':
        a.bevel(r,11,front,14,SHELL)
        a.hline(r+1,front-1,14,'a').hline(front-2,front+2,15,'v')
        a.hline(front+1,h-1,12,'y').vline(front,12,14,'a')
        a.dot(front-1,15,'y').dot(r+2,15,'4')
    elif f in ('onk','rmp'):
        a.bevel(r+1,11,front,14,METAL).hline(r,front,15,'1')
        a.dot(r+2,15,'x').dot(r+5,15,'4').hline(front+1,h-1,15,'v')
        a.hline(r+3,r+7,14,'1').dot(r+3,14,'4')
    else:
        a.bevel(r,11,front,14,SHELL).hline(r+1,front-1,14,'x')
    for i in range(front+2,h,2):
        a.dot(i,13,'1').dot(i,14,'a')
    a.hline(r+2,r+7,13,'0').hline(r+3,r+5,13,'3').dot(r+1,12,'5')
    a.dot(r+7,12,'1').dot(r+8,12,'4')
    rail=11
    if 'gas' in features:
        a.hline(front,h+2,11,'3').vline(h+2,11,14,'2')
        a.vline(h+1,11,13,'4').hline(r+6,front,10,'2')
        a.vline(max(h+2,front+3),10,12,'1')
    else:
        a.hline(r,h-1,10,'0')
        for i in range(r,h,2):
            a.dot(i,10,'3')
        rail=10
    if 'bridge' in features or 'carry' in features:
        rail=7
        a.bevel(r+1,7,front,8,DARK)
        a.vline(r+1,8,10,'2').vline(front-1,8,10,'2').dot(front-2,9,'a')
        a.hline(r+2,front-2,7,'b').dot(front-1,8,'x')
    if 'flat' in features and f=='rep':
        a.vline(h-1,9,12,'2').dot(h-2,9,'4')
    if 'cheek' in features:
        a.bevel(r-9,10,r-2,12,SHELL).hline(r-8,r-4,11,'b')
    if 'scope' in features:
        a.bevel(r,7,r+12,9,DARK).bevel(r+10,6,r+14,10,METAL).dot(r+14,8,'B')
        a.hline(r+3,r+8,10,'1')
    return rail


def barrel(a,h,end,features):
    # Three rows of steel: rim, cool midtone, deep lower edge.
    a.hline(h+1,end,12,'4').hline(h+1,end,13,'2').hline(h+1,end,14,'0')
    a.vline(h+1,12,14,'1').dot(h+1,12,'3')
    a.bevel(end-2,12,end,15,DARK,right=True).dot(end-2,12,'5')
    if 'gas' in features:
        a.vline(end-3,10,14,'1').dot(end-4,10,'3').dot(end-3,12,'4')
    if 'hush' in features:
        a.bevel(h,11,end,15,DARK,right=True).hline(h+1,end-1,12,'4')
        a.vline(h+2,11,15,'1').dot(end-1,13,'3')
    if 'brake' in features:
        a.bevel(end-3,11,end,15,METAL,right=True)
        a.vline(end-2,12,14,'0').dot(end-1,12,'1').dot(end-1,14,'1')
    if 'bayonet' in features:
        a.vline(end-5,14,17,'2').hline(end-5,end+4,17,'3').hline(end-3,end+2,18,'5')
        a.dot(end+3,17,'5')
    if 'tube' in features:
        a.bevel(h-1,15,end-2,17,METAL)


def design(gid, f, spec, width):
    style, length, reach, feed, *features = spec.split()
    length, reach = int(length), int(reach)
    if style == 'pistol':
        return pistol(gid, f, length, features)
    length=min(length,width-9) if width>32 else length
    x = max(1,min((width-length)//2, width-length-8))
    end = x+length-1
    bull = style == 'bull'
    r = x + (5 if bull else 8 if length<=32 else 10 if length<=42 else 13)
    pivot = r + (10 if bull else 1)
    front = pivot+8
    h = min(front+reach, end-(6 if 'brake' in features else 5))
    a = Art()
    stock(a,x,r,style)
    grip(a,pivot,16,6,3,2,DARK)
    guard(a,pivot+3,pivot+7,19,16)
    a.hline(pivot,pivot+1,18,'3').dot(pivot-1,21,'4')
    if bull:
        a.hline(pivot+1,front,21,'1').vline(front,16,21,'2')
    rail=receiver(a,f,r,front,h,style,features)
    a.dot(pivot+2,15,'R')
    if gid in ('ir17d','rar_m11_1d','ds3a','ds3r','alt_r16','rmad_as_m15_17'):
        a.hline(r-1,r+5,10,'1').dot(r+2,10,'4')
        a.hline(front+1,h-1,15,'a').dot(h-1,15,'4')
    if gid in ('rmar_as_m15_18','pro_r12','pro_amr16'):
        a.bevel(front+1,12,h,15,DARK)
        for vent in range(front+2,h,3):
            a.hline(vent,vent+1,13,'0').dot(vent,12,'4')
    if gid=='rar_m11_3':
        a.hline(r+1,front-3,11,'y').dot(r+4,15,'G')
    barrel(a,h,end,features)
    if 'fore' in features:
        grip(a,h-3,16,4,2,-1,SHELL)
    if 'pump' in features:
        a.bevel(front+1,14,h+1,17,DARK)
        for i in range(front+2,h+2,2):
            a.vline(i,15,16,'4')
    if 'bipod' in features:
        a.hline(h-5,h+2,17,'2').hline(h-6,h+1,18,'1').dot(h+1,17,'5')
    if 'fins' in features:
        for i in range(front+2,end-3,2):
            a.vline(i,11,15,'2').dot(i,12,'4')
    if 'coil' in features or 'beam' in features:
        a.bevel(front+1,11,h,16,DARK).hline(front+2,h-1,13,'B')
        for i in range(front+2,h-1,3):
            a.vline(i,12,15,'O' if 'coil' in features else 'c').vline(i+1,12,15,'u').dot(i,12,'Y')
        a.bevel(h-1,11,h+1,16,METAL).dot(h,13,'B')
        if 'beam' in features:
            a.bevel(h+2,11,end,15,SHELL).vline(end,12,14,'B')
            a.bevel(front-3,16,front+3,20,DARK).hline(front-2,front+2,18,'B')
            a.hline(r+2,r+6,13,'B')
    if 'cylinder' in features:
        a.bevel(front-2,10,h-1,21,DARK,left=True,right=True)
        for y in (11,14,17):
            a.bevel(front,y,h-3,y+2,METAL).dot(front-1,y+1,'x')
        a.bevel(h,11,end,16,METAL)
    if 'flame' in features:
        a.bevel(h-2,11,end-1,16,DARK).hline(h-1,end-2,15,'x')
        a.hline(front,end,18,'3').vline(end,16,18,'Y')
        a.bevel(r,9,front-1,11,SHELL).dot(r+2,10,'O')
    if 'cuff' in features:
        a.erase(0,0,r+2,31).erase(0,18,front-1,31)
        a.bevel(r+1,14,front,20,DARK).hline(r+3,front,18,'x')
        a.bevel(r+1,9,front,13,SHELL).dot(r+4,11,'O')
    mx = r+1 if bull else front
    mag = Art()
    if feed=='box':
        mag.bevel(mx-1,17,mx+7,23,DARK,left=True,right=True).bevel(mx,18,mx+6,21,SHELL)
        mag.vline(mx+2,18,23,'1').hline(mx+3,mx+6,20,'a')
        for i in range(mx,mx+6,2):
            mag.vline(i,15,17,'Y')
    elif feed=='drum':
        mag=drum(mx+3,20,5)
    elif feed=='tank':
        mag.bevel(mx-1,17,mx+5,25,METAL,left=True,right=True).rect(mx,19,mx+4,22,'r').hline(mx,mx+4,19,'O')
    elif feed!='none':
        w,height,curve={'stick':(3,9,1),'short':(4,5,0),'heavy':(5,7,1),'curve':(4,7,2),'banana':(4,8,4)}[feed]
        mag=box_mag(mx,16,w,height,curve)
        mag.hline(mx+curve,mx+curve+w,16+height,'1').dot(mx+1,19,'x')
        if feed=='heavy':
            mag.vline(mx+2,18,22,'3').vline(mx+4,18,22,'3').hline(mx+2,mx+5,22,'2')
        if feed=='curve':
            mag.hline(mx+2,mx+5,22,'a').dot(mx+1,20,'4')
        if feed=='banana':
            mag.hline(mx, mx+1,20,'3').vline(mx,17,20,'4')
            mag.hline(mx+4,mx+8,23,'v')
    bolt=Art().rect(r+2,11,r+7,13,'0').vline(r+2,11,13,'5').dot(r+3,12,'3')
    return Gun(gid,f,'rifle',a,mag,bolt,(end+1,13),(r,front,rail),(h-2,17),(r,13),width)


def mount(state, gun):
    if state in ('stock','gyro'):
        return build.stamp(state,gun)
    x,y=gun.muzzle
    if state in ('longbarrel','ext_barrel'):
        a=Art().bevel(x-1,y-1,x+6,y+1,DARK)
        return a.bevel(x+5,y-1,x+7,y+2,METAL,right=True).dot(x+5,y,'0')
    if state=='suppressed':
        a=Art().bevel(x-3,y-2,x+4,y+2,DARK,right=True)
        a.hline(x-2,x+3,y-1,'4').hline(x-2,x+3,y+1,'1')
        return a.vline(x-1,y-2,y+2,'1').dot(x+2,y,'3')
    a=stamp(state,gun)
    if state.startswith('optic'):
        left,_,right,bottom=a.bounds()
        a.hline(left+2,right-2,bottom,'0')
    return a


def sheet(frames):
    canvas=Image.new('RGBA',(64,32*((len(frames)+1)//2)))
    for i, frame in enumerate(frames):
        canvas.paste(frame,(32*(i%2),32*(i//2)))
    return canvas


def read(path):
    return json.loads((path/'meta.json').read_text('utf-8-sig'))


def write(path, meta, images):
    path.mkdir(exist_ok=True,parents=True)
    for state in meta['states']:
        name=state['name']
        img=images[name]
        width=meta['size']['x']
        height=meta['size']['y']
        frames=sum(map(len,state['delays'])) if 'delays' in state else state.get('directions',1)
        assert img.width % width == img.height % height == 0, (path,name)
        assert img.width*img.height == frames*width*height, (path,name)
        for y in range(0,img.height,height):
            for x in range(0,img.width,width):
                assert img.crop((x,y,x+width,y+height)).getbbox(), (path,name,x,y)
        img.save(path/(name+'.png'))
    meta['copyright']='Original TDH armoury pixel art, using the TDH weapon pose templates and attachment masters.'
    meta['license']='CC-BY-SA-3.0'
    (path/'meta.json').write_text(json.dumps(meta,indent=2)+'\n',encoding='utf8')


def held(g, name, masks):
    if name=='sling':
        name='equipped-BACKPACK'
    pistol=name in build.TPL_PISTOL and g.kind=='pistol'
    tpl=build.TPL_PISTOL if pistol else build.TPL_RIFLE
    ref,lo,hi=(22,.9,1.22) if pistol else (40,.75,1.12)
    if pistol and name.startswith('equipped-'):
        # Rear and near hip profiles are absent from the legacy Viper poses.
        tpl={name:list(tpl[name])}
        tpl[name][1]=dict(cx=12,cy=20,angle=-110,length=6)
        tpl[name][2]=dict(cx=16,cy=20,angle=-75,length=6)
    return sheet(build.worn(g,g.full(),tpl[name],ref,lo,hi,*masks,wielded=name.startswith('wielded')))


def pilot():
    frames=[]
    for i in [0,1,2,1,0,2]:
        a=Art().hline(28,30,17,'O').vline(30,15-i,17,'Y').dot(30,16,'W').dot(29,15-i,'O')
        frames.append(render(a,PAL['emp'],(32,32),outline=False))
    return sheet(frames)


def generate(gid,f,spec,masks):
    folder=OUT
    if gid.startswith('launcher'):
        folder=OUT.parent/'Grenades'
    if gid in ('ifl17','rfl13','fl9','compact'):
        folder=OUT/'Flamers'
    template=VARIANTS.get(gid,'ifl17' if folder==OUT/'Flamers' else gid)
    meta=read(folder/(template+'.rsi'))
    width=meta['size']['x']
    if gid in ('ir17d','rar_m11_1d'):
        width=meta['size']['x']=64
    g=design(gid,f,spec,width)
    images={}

    def draw(art, palette):
        x,y,u,v=art.bounds()
        assert 0<=x<=u<width and 0<=y<=v<32,(gid,name,art.bounds())
        return render(art,palette,(width,32),outline=False)
    for state in meta['states']:
        name=state['name']
        if state.get('directions')==4:
            images[name]=held(g,name,masks)
        elif name=='lit':
            images[name]=pilot()
        elif name in ('icon','base','mag-0','bolt-open'):
            art={'base':g.base,'mag-0':g.mag,'icon':g.full(),'bolt-open':g.base.copy().stamp(g.bolt_open)}[name]
            images[name]=draw(art,PAL[f])
        else:
            images[name]=draw(mount(name,g),PAL['corp'])
    if width==32 and not any(s['name']=='equipped-SUITSTORAGE' for s in meta['states']):
        meta['states'].append(dict(name='equipped-SUITSTORAGE',directions=4))
        images['equipped-SUITSTORAGE']=held(g,'equipped-SUITSTORAGE',masks)
    write(folder/(gid+'.rsi'),meta,images)
    if width!=32:
        handmeta=read(folder/(template+'_inhands.rsi'))
        hands={s['name']:held(g,s['name'],masks) for s in handmeta['states']}
        write(folder/(gid+'_inhands.rsi'),handmeta,hands)
        images.update(hands)
    return images


def support(rows,masks):
    for fn in (emplacements.rspmg,emplacements.ihmg):
        gid,f,views,packed=fn()
        path=OUT/'Emplacements'/(gid+'.rsi')
        # Reinforced sight bridge, spade grips and feed covers on the deployed mount.
        for d,y in [('S',6),('N',10)]:
            panel=views[d][0]
            panel.bevel(11,y,13,y+4,SHELL).bevel(18,y,20,y+4,SHELL)
            panel.hline(13,18,y,'d').hline(14,17,y+1,'1').dot(16,y+1,'B')
            panel.dot(12,y+2,'x').dot(19,y+2,'x')
        for panel in [packed,views['E'][0]]:
            panel.bevel(5,10,14,13,SHELL).hline(7,12,12,'1').dot(8,12,'4')
            panel.vline(6,10,13,'x').dot(13,11,'5')
            panel.hline(7,13,7,'4').vline(7,8,10,'2').vline(13,8,10,'2')
            if f=='rep':
                panel.bevel(15,10,19,14,'uvxy').vline(17,11,13,'1')
        images={'folded':render(packed,PAL[f],(32,32))}
        for k,state in enumerate(('deployed','ammo','heat')):
            images[state]=sheet([render(a,PAL[f],(32,32),outline=k!=2) for a in emplacements.dirs(views,k)])
        g=Gun(gid,f,'rifle',packed)
        for state in ('inhand-left','inhand-right','equipped-BACKPACK'):
            images[state]=held(g,state,masks)
        write(path,read(path),images)
        rows[gid]={'icon':images['deployed'].crop((0,32,32,64))}


def detail(rows):
    names=['ir17','ir17k','ir17d','rar_m11_1','rar_m11_1k','rar_m11_1d','fs2a','fs2s','ds3a']
    panel=Image.new('RGBA',(202,32*len(names)),'#19212c')
    pen=ImageDraw.Draw(panel)
    for i,name in enumerate(names):
        y=i*32
        imgs=rows[name]
        pen.rectangle((0,y,201,y+30),fill='#566475' if i//3%2 else '#647284')
        pen.rectangle((0,y,51,y+30),fill='#2d3948')
        pen.text((3,y+10),name.upper().replace('_','-'),font_size=8,fill='#e8f0f7')
        gun=imgs['icon']
        panel.alpha_composite(gun,(53+(62-gun.width)//2,y))
        assembled=gun.copy()
        for mod in ['optic4x','suppressed','agrip']:
            if mod in imgs:
                assembled.alpha_composite(imgs[mod])
        panel.alpha_composite(assembled,(112+(62-gun.width)//2,y))
        panel.alpha_composite(imgs['wielded-inhand-right'].crop((0,0,32,32)),(169,y))
    panel.resize((808,32*len(names)*4),Image.Resampling.NEAREST).save(ROOT/'bin/rifle-detail.png')


def preview(rows):
    cells=4
    canvas=Image.new('RGBA',(cells*76,((len(rows)+cells-1)//cells)*44),'#1c232e')
    pen=ImageDraw.Draw(canvas)
    for i,(name,imgs) in enumerate(rows.items()):
        x,y=i%cells*76,i//cells*44
        icon=imgs['icon']
        pen.rectangle((x+1,y+1,x+74,y+42),fill='#778491')
        pen.rectangle((x+1,y+31,x+74,y+42),fill='#293342')
        pen.text((x+5,y+31),{'launcher_imp':'IGM-40','launcher_rep':'RGM-40','rfl13':'RFL-M-13','compact':'FL / ARM'}.get(name,name.upper().replace('_','-')),fill='#cfdae2',font_size=8)
        canvas.alpha_composite(icon,(x+(76-icon.width)//2,y))
    canvas.resize((canvas.width*4,canvas.height*4),Image.Resampling.NEAREST).save(ROOT/'bin/armoury.png')


if __name__=='__main__':
    (ROOT/'bin').mkdir(exist_ok=True)
    masks=build.body_mask(ROOT),build.body_mask(ROOT,32,0)
    rows={gid:generate(gid,f,spec,masks) for f,group in MODELS.items() for gid,spec in group.items()}
    support(rows,masks)
    preview(rows)
    detail(rows)
    print(len(rows),'weapon profiles')

