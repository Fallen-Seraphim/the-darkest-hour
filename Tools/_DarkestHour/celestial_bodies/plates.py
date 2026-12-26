"""TDH astronomical plates, procedural 256px RSI masters. Run with Pillow."""
from pathlib import Path
from math import sin, cos, sqrt, exp, asin, atan2, pi
from random import Random
import json
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[3]
OUT = ROOT / 'Resources/Textures/_DarkestHour/Effects/celestial_bodies.rsi'
SIZE = 256
RADIUS = SIZE * .42  # DHCelestial.SpriteDiskRadiusFraction
PALETTES = {
    'star': ('star', 'ee5524 ffb443 fff8be'),
    'gas_giant': ('gas', '663a30 b77c59 f9d49e'),
    'planet': ('dry', '503f39 b98a65 eed4a1'),
    'moon': ('rock', '393841 86858b ddd6c9'),
    'asteroid': ('rock', '372c2a 837565 c9b9ac'),
    'ocean': ('water', '073267 137597 65e1db'),
    'scorched': ('rock', '431d1a 97543b d79969'),
    'ice_giant': ('gas', '19477d 4b9cab b3f2f1'),
    'volcanic': ('lava', '271921 523835 96715e'),
    'val18_star': ('star', 'f17527 ffd068 fffdec'),
    'val18_e': ('water', '0a2e58 126693 4ec8cf'),
    'val18_f': ('gas', '364939 7e9b65 f5cc7e'),
    'val7_star': ('star', '7897ed c1e5ff fffeff'),
    'val7_b': ('ice', '254258 81a9c5 f2fcff'),
    'val7_d': ('gas', '384e9a 649bd4 c7f4ff'),
    'val24_star': ('star', 'b42816 ff8428 ffe697'),
    'val24_2': ('gas', '733925 b36c3d f1ca8a'),
    'val24_2f': ('ore', '313438 728565 c0cd8b'),
    'val24_3': ('gas', '203964 4c829e 9aceee'),
}


def mix(a, b, weight):
    f = min(1., max(0., weight))
    return tuple(x + (y-x)*f for x,y in zip(a,b))


def noise(rng, size):
    field = Image.frombytes('L',(size,size),rng.randbytes(size*size))
    return field.resize((SIZE,SIZE), Image.Resampling.BICUBIC).load()


def plate(name, seed):
    style, codes = PALETTES[name]
    a,b,c = [tuple(bytes.fromhex(code)) for code in codes.split()]
    rng = Random(seed)
    low, medium, detail, grain, fine, vapour, weather = [noise(rng,n) for n in (6,13,28,73,222,10,36)]
    result = Image.new('RGBA',(SIZE,SIZE))
    pix = result.load()
    impact = Image.new('L',(SIZE,SIZE),128)
    marks = ImageDraw.Draw(impact)
    if style in ('rock','ore'):
        for i in range(75):
            x,y = rng.randrange(20,236),rng.randrange(20,236)
            radius = int(2+16*rng.random()**4)
            marks.ellipse((x-radius,y-radius,x+radius,y+radius),fill=96,outline=190)
            marks.ellipse((x-radius+1,y-radius+1,x+radius-1,y+radius-1),outline=61)
            marks.arc((x-radius,y-radius,x+radius,y+radius),0,100,fill=221)
    crater = impact.load()
    tilt = rng.uniform(-.32,.32)
    for j in range(SIZE):
        for i in range(SIZE):
            x,y = (i-127.5)/RADIUS, (j-127.5)/RADIUS
            r = sqrt(x*x+y*y)
            if name=='asteroid':
                r *= 1.10 + .07*sin(atan2(y,x)*5) + .04*cos(atan2(y,x)*7)
            if r>1:
                strength = 155 if style=='star' else 55 if style in ('water','gas','ice') else 0
                alpha = int(strength*exp(-(r-1)*(21 if style=='star' else 66)))
                if alpha>1:
                    pix[i,j] = (*c,alpha)
                continue
            z = sqrt(max(0,1-r*r))
            lat = y*cos(tilt) + x*sin(tilt)
            u,v = detail[i,j]/255, grain[i,j]/255
            w = fine[i,j]/255
            warp = (medium[i,j]-128)/255
            p = min(255,max(0,int(i+12*warp+6*(u-.5)+3*(v-.5))))
            q = min(255,max(0,int(j+10*(u-.5)+4*(v-.5)+1.8*(w-.5))))
            h = (.44*low[p,q]+.26*medium[p,q]+.15*detail[p,q]+.09*grain[i,j]+.06*fine[i,j])/255
            ridges = 1-abs(u*2-1)
            light = -.69*x-.41*y+.58*z
            rim = (1-z)**3
            glow = 0
            colour = mix(mix(a,b,3*h-.55),c,3*h-1.42)
            if style=='star':
                colour = mix(mix(a,b,v+.45*warp+.35),c,h*.74+w*.44-rim*.75)
                light = .81 + .18*z
            elif style=='gas':
                k = lat*42 + warp*1.6 + u*.9 + v*.3
                storm = sqrt(((x+.26)*.55)**2+(lat-.28)**2)
                bands = .5+.26*sin(k)+.11*sin(k*2.7)+.09*cos(k*5)+.07*sin(9*k)
                bands += .6*(h-.5)+.05*w
                bands += .36*sin(storm*134+warp*5)*max(0,1-storm*7)
                colour = mix(mix(a,b,bands*1.9),c,(bands-.4)*1.6)
            elif style=='water':
                coast = .49 if name=='val18_e' else .705
                depth = h-coast
                colour = mix(mix(a,b,1.2+depth*4),c,1+depth*24)
                if depth>0:
                    plains = mix((50,101,60),(163,158,92),depth*3+warp*.45)
                    colour = mix((233,218,162),plains,depth*44)
                    colour = mix(colour,(137,107,79),depth*4+ridges*.6-.72)
                colour = mix(colour,(224,245,251),12*(abs(lat)+.12*warp-.83))
            elif style=='ice':
                colour = mix(colour,(225,240,255),h*2-.5+ridges*.18)
                colour = mix(colour,(29,72,109),.56-abs(h-.47)*30)
            elif style=='lava':
                glow = max(0,1-abs(h-.52)*42)**2
                colour = mix(colour,(233,73,20),glow)
            elif style=='ore':
                colour = mix(colour,(157,215,101),max(0,1-abs(h-.5)*53)*ridges)
            if style in ('water','ice'):
                fog = (vapour[p,q]*.59+weather[p,q]*.29+fine[i,j]*.12)/255
                colour = mix(colour,(247,252,255),min(.91,4*(fog-.53)))
            if style!='star':
                contrast = (v-.5)*.24+(w-.5)*.12+(crater[i,j]-128)*.005
                if style!='gas':
                    contrast += (detail[i,j]-detail[max(i-1,0),max(j-1,0)])*.004
                light = .054+max(0,light+.13)**.74*(.92+contrast)
            shine = rim*max(0,light+.1)*(.67 if style in ('gas','water','ice') else .09)
            rgb = [int(max(0,min(255,m*light+k*shine+g*glow))) for m,k,g in zip(colour,(89,167,245),(249,79,6))]
            pix[i,j] = (*rgb,255)
    return result


if __name__ == '__main__':
    meta = json.loads((OUT/'meta.json').read_text('utf8'))
    assert {s['name'] for s in meta['states']} == set(PALETTES)
    meta['copyright'] = 'Original TDH plates from Tools/_DarkestHour/celestial_bodies/plates.py'
    sheet = Image.new('RGBA',(1024,1280),'#070f1a')
    labels = ImageDraw.Draw(sheet)
    for i,name in enumerate(PALETTES):
        disk = plate(name,4217+i)
        disk.save(OUT/(name+'.png'))
        x,y = i%4*256,i//4*256
        sheet.alpha_composite(disk,(x,y))
        labels.text((x+128,y+243),name.upper().replace('_','-'),anchor='mm',fill='#bbdbea',font_size=14)
    (OUT/'meta.json').write_text(json.dumps(meta,indent=2)+'\n',encoding='utf8')
    (ROOT/'bin').mkdir(exist_ok=True)
    sheet.save(ROOT/'bin/walden-plates.png')

