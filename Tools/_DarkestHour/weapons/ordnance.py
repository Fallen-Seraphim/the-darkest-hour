"""Original 32 px TDH ordnance. Regenerate after updating weapon prototypes."""
from pathlib import Path
import json
import re
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[3]
PROTOS = ROOT/'Resources/Prototypes/_DarkestHour'
PREFIX = '_DarkestHour/Objects/Weapons/Guns'
OUT = ROOT/'Resources/Textures'/PREFIX
INK, BLACK, SHADE, MID, EDGE, LIGHT = '#0e121b','#1b222e','#303b4b','#505f70','#8394a3','#ccd5d6'
GOLD, BRASS, RED, BLUE = '#ffcb5b','#a97036','#eb5340','#66e4ff'
PAPER = '#efe3bf'
preview = []


class Tile:
    def __init__(self):
        self.im = Image.new('RGBA',(32,32))
        self.d = ImageDraw.Draw(self.im)

    def bar(self,x,y,w,h,c):
        self.d.rectangle((x,y,x+w-1,y+h-1),fill=c)

    def panel(self,x,y,w,h,c=MID,light=EDGE):
        self.bar(x,y,w,h,INK)
        self.bar(x+1,y+1,w-2,h-2,c)
        self.bar(x+1,y+1,w-2,1,light)
        self.bar(x+1,y+h-2,w-2,1,BLACK)


def save(path,states):
    path.mkdir(exist_ok=True,parents=True)
    for name,t in states.items():
        assert t.im.getbbox(), (path,name)
        t.im.save(path/(name+'.png'))
    meta=dict(version=1,license='CC-BY-SA-3.0',copyright='Original TDH ordnance pixel masters.',
              size=dict(x=32,y=32),states=[dict(name=n) for n in states])
    (path/'meta.json').write_text(json.dumps(meta,indent=2)+'\n',encoding='utf8')


def accent(cal):
    if cal in ('IR17R','842x54','104x16','145x114','14g'):
        return GOLD
    if cal.startswith(('558','10x44','476')):
        return '#9bc4e2'
    if cal.startswith(('755','762x90','10x33')):
        return '#f57e68'
    return '#a9b980'


def mag(model,cal,capacity,steps):
    t=Tile()
    c=accent(cal)
    drum='Drum' in model
    box=model.startswith(('Box','Belt')) or model in ('FS2T','LAVMG14')
    slim=cal in ('9x19','10x24','104x16','755x23','476m')
    width=8 if slim else 13 if cal in ('127x105','145x114','189x110') else 11
    height=13 if capacity<=10 or 'Short' in model else 17 if capacity<=20 else 20 if capacity<=30 else 24
    curve=7 if model.startswith(('FS2','762x39')) else 4 if capacity>=30 and not slim else 2 if slim else 0
    curve=min(curve,height//3)
    family=0 if model.startswith(('FS','DS')) else 1 if model.startswith('LAV') else 2 if cal.startswith(('842','104','IR','127')) else 3
    shadow,steel,rim=[('#423b35','#786550','#b7a481'),('#343c33','#5c6952','#9da487'),
                      ('#42454d','#838790','#d1d1c8'),('#28303b','#48586a','#8495a6')][family]
    x,y=(32-width-curve)//2,(34-height)//2
    if drum:
        for i,col in enumerate((INK,EDGE,SHADE,BLACK,MID,SHADE)):
            t.d.ellipse((4+i,6+i,27-i,29-i),fill=col)
        t.panel(11,3,10,7)
        for i,j in [(8,16),(21,16),(14,10),(14,22)]:
            t.bar(i,j,3,2,BLACK)
        t.panel(12,14,8,7,BLACK)
        t.bar(14,16,4,2,c)
        x,y,width=11,3,10
    elif box:
        t.panel(4,10,24,16,SHADE)
        t.panel(6,7,20,6,MID)
        t.panel(8,13,16,10,'#4c584a' if cal.startswith('7') else MID)
        t.bar(8,16,16,2,c)
        for i in [9,20]:
            t.bar(i,11,3,14,BLACK)
            t.panel(i-1,15,5,5)
        if 'Belt' in model:
            t.bar(5,21,22,2,INK)
            for i in range(6,27,3):
                t.bar(i,21,1,2,BRASS)
        x,y,width=7,7,18
    else:
        def offset(j):
            return x+round(curve*(j/(height-1))**2)
        for j in range(height):
            dx=offset(j)
            t.bar(dx,y+j,width,1,INK)
            if j==0:continue
            t.bar(dx+1,y+j,width-2,1,shadow)
            t.bar(dx+1,y+j,width-4,1,steel)
            t.bar(dx+1,y+j,1,1,rim if j<height-4 else steel)
            if j<4:
                t.bar(dx+2,y+j,width-3,1,MID if j==1 else BLACK)
                t.bar(dx+width-3,y+j,1,1,EDGE)
            elif j==4:
                t.bar(dx,y+j,width,1,BLACK)
            elif j==5:
                t.bar(dx+1,y+j,width-2,1,rim)
            elif j<height-2:
                if slim:
                    t.bar(dx+3,y+j,2,1,INK if j%3==0 else shadow)
                elif family in (0,1):
                    t.bar(dx+3,y+j,width-6,1,BLACK if j%5==1 else shadow)
                    if j%5==2:t.bar(dx+3,y+j,width-6,1,rim)
                else:
                    for q in range(3,width-3,3):
                        t.bar(dx+q,y+j,2,1,shadow)
                        t.bar(dx+q+1,y+j,1,1,rim if j<height-4 else steel)
            if j==height-3 or ('Extended' in model and j==height-5):
                t.bar(dx+1,y+j,width-2,1,c)
        for k in range(width+2):
            bottom=y+height-2-(k*curve//(2*width))
            t.bar(offset(height-2)+k-1,bottom,1,4,INK)
            if 0<k<=width:t.bar(offset(height-2)+k-1,bottom+1,1,1,EDGE if k<4 else SHADE)
        t.bar(x+2,y+2,2,1,LIGHT)
        if model.endswith('R'):t.bar(x+1,y+3,4,1,BLUE)
    states={'base':t}
    for i in range(steps):
        layer=Tile()
        if box:
            for k in range(1+4*i//max(steps-1,1)):
                px=7+k*4
                layer.bar(px,4,4,6,INK)
                layer.bar(px+1,4,2,5,BRASS)
                layer.bar(px+1,5,1,3,GOLD)
                layer.bar(px+1,3,1,1,RED)
                layer.bar(px,7,3,1,SHADE)
        else:
            layer.bar(x+1,y-2,width-2,3,INK)
            layer.bar(x+2,y-2,width-5,2,BRASS)
            layer.bar(x+2,y-2,width-6,1,GOLD)
            layer.bar(x+width-3,y-1,2,1,'#da8853')
            layer.bar(x+2,y-2,1,1,PAPER)
            if not drum:
                for j in range(1+i*max(0,height-11)//max(steps-1,1)):
                    dx=offset(6+j)+width-4
                    layer.bar(dx,y+6+j,2,1,BLACK)
                    layer.bar(dx,y+6+j,1,1,BRASS if j%2 else GOLD)
            else:
                layer.bar(14,16,1+3*i//max(steps-1,1),1,GOLD)
        states['mag-'+str(i)]=layer
    im=t.im.copy()
    im.alpha_composite(layer.im)
    preview.append(im)
    return states


def carton(cal,colour,index):
    t=Tile()
    t.panel(3,8,26,17,'#87694c','#dfbf83')
    t.bar(4,11,24,2,'#614534')
    t.bar(5,9,22,1,'#f1d59e')
    t.bar(6,10,2,13,BLACK)
    t.bar(24,10,2,13,BLACK)
    t.bar(9,12,14,10,PAPER)
    t.bar(9,12,14,2,colour)
    t.bar(9,20,14,2,accent(cal))
    for j in range(4):
        t.bar(10+j*2,15,1,4 if index & (1<<j) else 2,BLACK)
    t.bar(19,15,3,4,colour)
    t.bar(20,15,1,1,INK)
    return t


def attachment(n):
    t=Tile()
    if n.startswith('optic'):
        if n=='opticholo':
            t.panel(9,8,14,13,BLACK)
            t.bar(12,11,8,7,'#24576b')
            t.bar(13,11,1,6,BLUE)
            t.bar(16,14,1,1,RED)
            t.panel(7,19,18,5)
        else:
            power=int(n[5:-1])
            length={2:11,3:14,4:17,8:22,16:28}[power]
            x=(32-length)//2
            t.panel(10,18,12,5,SHADE)
            t.panel(x,12,length,7,SHADE)
            t.panel(x,11,5,9)
            t.panel(13,9,5,5,MID)
            t.bar(14,10,3,1,GOLD)
            h=10 if power<8 else 13
            t.panel(32-x-6,16-h//2,7,h,SHADE)
            t.bar(30-x,18-h//2,2,h-4,'#2683a6')
            t.bar(31-x,18-h//2,1,3,BLUE)
            for i in range(x+6,25-x,4):
                t.bar(i,12,1,7,BLACK)
    elif n in ('laser','light','gyro'):
        t.panel(10,9,12,5)
        t.panel(6,12,19,10,SHADE)
        t.panel(19,11,7,12)
        t.bar(23,13,2,7,{'light':PAPER,'laser':RED,'gyro':BLUE}[n])
        t.bar(9,15,6,2,BLACK)
        t.bar(10,15,2,1,RED if n=='laser' else LIGHT)
    elif n in ('vgrip','agrip','handstop'):
        t.panel(8,7,16,6)
        height={'handstop':6,'agrip':11,'vgrip':15}[n]
        for j in range(height):
            x=12+(j//2 if n=='agrip' else 0)
            t.bar(x,12+j,8,1,INK)
            t.bar(x+1,12+j,6,1,SHADE if j%3 else MID)
            t.bar(x+1,12+j,1,1,EDGE)
        t.bar(x-1,12+height,10,2,BLACK)
    elif n=='bipod':
        t.panel(11,6,10,7)
        for i in range(14):
            for d in (-1,1):
                x=14+d*(3+i//2)
                t.bar(x,12+i,4,1,INK)
                t.bar(x+1,12+i,2,1,MID)
                if i==13:t.bar(x-1,26,6,2,BLACK)
    elif n=='stock':
        t.panel(4,9,6,16)
        t.panel(8,10,19,5)
        t.panel(21,8,7,9,SHADE)
        for i in range(12):
            t.bar(8+i,22-i//2,3,2,SHADE)
    elif n in ('imp','rep'):
        t.panel(6,8,17,5)
        t.panel(3,12,26,10,SHADE)
        t.panel(10,12,13,10,'#d7d1bc' if n=='imp' else '#7c8456')
        for i in range(12,23,3):
            t.bar(i,14,1,5,BLACK)
        t.bar(5,14,2,5,GOLD if n=='imp' else PAPER)
    else:
        w={'suppressed':24,'longbarrel':28,'ext_barrel':20,'flashhider':12,'compensator':15,'muzzlebrake':18}[n]
        x=(32-w)//2
        t.panel(x,13,w,6)
        t.panel(x+3,11 if w<26 else 12,w-3,10 if w<26 else 8,SHADE)
        t.bar(x+4,13,w-6,1,EDGE)
        if n in ('longbarrel','ext_barrel'):
            t.panel(x+w-6,11,6,10,MID)
        elif n=='suppressed':
            for j in (x+5,x+7,x+w-4):t.bar(j,12,1,8,BLACK)
        else:
            for j in range(x+5,x+w-1,3):
                t.bar(j,12,2,6 if n=='muzzlebrake' else 4,INK)
    # Side lighting and stepped, diagonal inventory silhouettes.
    if n.startswith('optic') and n!='opticholo':
        t.bar(x+1,13,3,1,LIGHT)
        t.bar(14,10,3,1,EDGE)
        t.bar(16,14,1,1,BLUE)
        t.bar(12,20,8,2,BLACK)
        for i in (12,18):t.bar(i,20,2,1,EDGE)
        t.bar(27-x,14,2,4,BLACK)
        t.bar(30-x,17,1,2,'#357383')
    if n in ('laser','gyro','light'):
        for i in (7,9,11):t.bar(i,18,1,3,MID)
        t.bar(14,14,4,6,'#65654e' if n=='light' else BLACK)
        t.bar(15,15,2,1,LIGHT)
        t.bar(20,13,1,7,BLACK)
        t.bar(24,14,1,2,PAPER)
    if n in ('agrip','vgrip','handstop','bipod','stock'):
        t.bar(13,9,6,2,BLACK)
        t.bar(14,9,1,1,LIGHT)
        t.bar(17,9,1,1,EDGE)
    if n=='agrip':
        t.d.line((9,12,16,21),fill=BLACK,width=2)
        t.d.line((10,12,16,20),fill=MID)
    if n=='suppressed':
        for k in range(10,21,3):
            t.bar(k,15,2,3,BLACK)
            t.bar(k,18,2,1,MID)
    if n not in ('bipod','vgrip','handstop','agrip','opticholo'):
        t.im=t.im.rotate(35,resample=Image.Resampling.NEAREST)
    preview.append(t.im)
    return t

def generate():
    blocks=re.compile(r'(?ms)^- type: entity\n.*?(?=^- type: |\Z)')
    data={}
    for path in PROTOS.rglob('*.yml'):
        s=path.read_text('utf8')
        for b in blocks.findall(s):
            m=re.search(r'^  id: (DH\w+)',b,re.M)
            if m and m[1].startswith(('DHCartridge','DHBaseCartridge','DHMagazine','DHAmmoBox')):
                data[m[1]]=(path,b)
    edits={}
    boxes={}
    for uid,(path,b) in data.items():
        new=b
        parent=re.search(r'^  parent: (\w+)',b,re.M)
        if uid.startswith('DHMagazine') and uid.endswith(('Base','Extended')):
            name=uid[10:].removesuffix('Base')
            base=data[parent[1]][1] if name.endswith('Extended') else b
            cal=re.search(r'    - DHCartridge(\w+)',base)[1]
            cap=int(re.search(r'    capacity: (\d+)',b)[1])
            count=re.search(r'    steps: (\d+)',base)
            steps=int(count[1]) if count else 2
            target='Magazines/'+name.lower()
            save(OUT/'FieldAmmo'/(target+'.rsi'),mag(name,cal,cap,steps))
            if not count:
                new=new.replace('  - type: Appearance','''    - state: mag-1
      map: ["enum.GunVisualLayers.Mag"]
  - type: MagazineVisuals
    magState: mag
    steps: 2
    zeroVisible: false
  - type: Appearance''')
                new=re.sub(r'^    color: .*\n','',new,flags=re.M)
        elif uid.startswith('DHAmmoBox'):
            ammo=re.search(r'    proto: (DHCartridge\w+)',b)[1]
            spec=data[ammo][1]
            cal=re.search(r'  parent: DHBaseCartridge(\w+)',spec)[1]
            target='Boxes/'+cal.lower()
            kind=ammo[11+len(cal):].lower()
            colour=re.search(r'color: "(#\w+)"',spec)
            group=boxes.setdefault(target,{})
            group[kind]=carton(cal,colour[1] if colour else {'slug':BLUE,'flech':'#80ae68','shot':RED}.get(kind,BRASS),len(group)+1)
            # The new carton includes its printed marking; remove legacy colour overlays.
            new=re.sub(r'    layers:\n(?:    .+\n)+',
                       '    layers:\n    - state: '+kind+'\n      map: ["enum.GunVisualLayers.Base"]\n',new,count=1)
        else:
            continue
        sprite='    sprite: '+PREFIX+'/FieldAmmo/'+target+'.rsi'
        if '    sprite:' in new:
            new=re.sub(r'^    sprite: .*',sprite,new,flags=re.M)
        else:
            new=new.replace('  components:\n','  components:\n  - type: Sprite\n'+sprite+'\n',1)
        if new!=b:
            edits.setdefault(path,{})[b]=new
    for target,group in boxes.items():
        save(OUT/'FieldAmmo'/(target+'.rsi'),group)
        preview.append(next(iter(group.values())).im)
    for path in [OUT/'Attachments/attachments.rsi',OUT.parent/'Grenades/underbarrel.rsi']:
        states=json.loads((path/'meta.json').read_text('utf8'))['states']
        save(path,{s['name']:attachment(s['name']) for s in states})
    for path,changes in edits.items():
        text=blocks.sub(lambda m:changes.get(m[0],m[0]),path.read_text('utf8'))
        path.write_text(text,encoding='utf8')
    canvas=Image.new('RGBA',(384,32*((len(preview)+11)//12)),'#657484')
    for i,img in enumerate(preview):
        canvas.alpha_composite(img,(i%12*32,i//12*32))
    (ROOT/'bin').mkdir(exist_ok=True)
    canvas.resize((1152,canvas.height*3),Image.Resampling.NEAREST).save(ROOT/'bin/ordnance.png')


if __name__=='__main__':
    generate()

