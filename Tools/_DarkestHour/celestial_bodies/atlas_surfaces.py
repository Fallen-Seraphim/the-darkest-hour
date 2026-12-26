"""Bake TDH atlas globes. Requires NumPy and Pillow. Top half is albedo,
bottom half is elevation, cloud opacity and water mask in RGB channels."""
from pathlib import Path
import json, sys
import re
import numpy as np
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[3]
OUT = ROOT / 'Resources/Textures/_DarkestHour/Atlas'
# Archive index, landscape, lowlands, highlands, sea, continent frequency,
# sea level, snow latitude, cloud cover. Negative sea level denotes dry ground.
ARCHIVE = """earth earth 55644b caa276 16375c 4 .49 .83 .38
luna mare 504b50 c1bdb5 000000 3 -1 2 0
mars canyon 873c29 e99558 000000 3 -1 .945 .08
titan lakes 85492b eab54f 322320 6 .35 2 .66
venus gas b46739 f9df9c 000000 2 -1 2 1
mercury crater 494250 bba491 000000 9 -1 2 0
gagarin basin 264f35 b89d60 133c72 3 .49 .79 .31
secundus rift 377065 d2bc85 174659 5 .46 .68 .43
atlantis chain 256448 e2c37b 084483 6 .585 .84 .33
sunnyflair plains 719036 eac364 22758c 3 .41 .88 .14
sirius reefs 237069 f9cd84 064674 9 .62 .95 .27
procyon frost 294962 a9dbde 112959 5 .5 .29 .28
vega jungle 103a30 94ae40 073044 4 .455 .91 .53
altair mesa 743828 ecc281 263e4d 4 .32 .96 .49
forten frost 4c5076 cad9fe 242542 6 .39 .44 .53
nikolaevsk rift 313846 916e59 2d4860 7 .35 .59 .18
aurelia reefs 44682d d4bc59 0a6a87 3 .535 .93 .19
ariana chain 315d3b c2d16d 0d3765 11 .59 .88 .46
angels basin 35503c b59e63 103571 4 .5 .72 .35
paria ore 1e252f 795442 000000 3 -1 .92 .13
vyshina mesa 68524b d6bf9a 000000 6 -1 .86 .09
sigitaria plains 79662e ecbf62 294550 4 .395 .86 .23
passion jungle 437535 c5c359 076374 3 .54 .98 .29
kane veins 263645 72a5ac 000000 7 -1 2 0
alpha frost 415b89 d1e6fb 11223d 4 .34 .18 .27
balion twins 27442c d9b878 0d3161 3 .51 .79 .31
solaris rift 675432 c2a563 123c54 4 .445 .84 .23
ezro mare 361857 bb7bde 000000 6 -1 2 0
shine veins 652e2a d57846 000000 4 -1 2 0
dornan peaks 465270 a2a5b1 000000 8 -1 .42 .09
zoiland chain 155557 7fb771 202954 4 .54 .81 .63
elijah basin 505e50 c2b892 263e73 5 .485 .62 .38
miola canyon 794730 deb272 000000 6 -1 .93 .16
roneiro rift 414470 999cbd 102856 3 .495 .72 .54
elei crater 3f3637 947962 000000 8 -1 2 0
fuks veins 534447 ab967a 000000 5 -1 2 0
sw632 gas 3a205c e8a1b7 000000 6 -1 2 1
tarrau plains 655831 d5b865 2a5e69 5 .409 .84 .21
utopia city 404853 9eaa99 113a57 5 .455 .79 .28
ozur mesa 6a3633 d7a358 000000 3 -1 .96 .26
sky peaks 22464c 789e55 0f3761 6 .565 .89 .33
memoria mare 464452 b5aba2 000000 4 -1 2 0
argonian lakes 702d2b df875a 26414d 4 .44 .86 .36
argeitar veins 512335 dd724b 000000 6 -1 2 0
reylan crater 745b55 e7c699 000000 3 -1 2 0"""
WALDEN = """val18-a canyon 602c23 e4a356
val18-b lava 211d25 814231
val18-d reefs 22625b c7c76a
val18-e jungle 184234 97b655
val18-e1 mare 383741 c6bcba
val18-e2 crater 584c44 e4d7b8
val18-f gas 275345 e5c77a
val18-f1 veins 744332 c09154
val18-f2 crater 685b61 d2b6ab
val18-f3 frost 526579 afc6d6
val18-g frost 48587c a1cee7
val7-a crater 574c45 bfac91
val7-b peaks 304666 81a2b9
val7-b1 mare 4a5565 97b5c8
val7-b2 crater 555467 c6d2e7
val7-c frost 306996 bde7fe
val7-d gas 4f729f c0e7f2
val7-d1 veins 21577b ade5f4
val7-d2 crater 445980 cbdcf7
val7-d3 rift 3a475e cce9fa
val7-d4 mare 5b6187 c6c4db
val7-e frost 5d6b7b c8dbe0
val24-1 veins 49474c d8cbb5
val24-2 gas 863f31 fed99b
val24-2a mare 693d34 d0a571
val24-2b canyon 45302f b56d46
val24-2c crater 433a47 bca59c
val24-2d veins 394058 9bafa3
val24-2e mesa 644c3a c5a46d
val24-2f rift 544d4f b8b0ad
val24-2g frost 49465e 829fc4
val24-3 gas 27447e 72d0ed
val24-3a veins 3f6169 a2cfdb
val24-3b crater 4c5476 bbc9ea
val24-3c frost 634e6d b9b7dc
val24-4 crater 52495b c2bed6"""


EXTRA = """jupiter gas a57657 f8e1b5 000000 6 -1 2 1
saturn gas b69261 ffe9b6 000000 4 -1 2 1
uranus gas 60bbcb a0e2e8 000000 2 -1 2 1
neptune gas 153992 638ae2 000000 3 -1 2 1
ceres crater 504e55 9a9696 000000 6 -1 2 0
io lava 9f6323 ebd66d 000000 7 -1 2 0
europa veins 986348 e5d4ad 000000 3 -1 2 0
ganymede rift 484139 b29f85 000000 8 -1 2 0
callisto crater 353137 997e69 000000 4 -1 2 0
titov mesa 704032 b0a27d 000000 5 -1 .7 .28
forest jungle 163732 77aa48 103669 6 .44 .81 .4
eiden peaks 70463a c3af9f 000000 4 -1 .69 .26
zoller lakes 225643 a1c166 104458 7 .43 .77 .36
ven frost 493e56 9baacd 000000 7 -1 .55 .11
fogg basin 414741 a89162 000000 4 -1 .64 .68"""


def companion_specs():
    # Keep the schematic orbit order in one place, in DHAtlasSurvey.
    source = (ROOT/'Content.Client/_DarkestHour/Lobby/DHAtlasSurvey.cs').read_text('utf8')
    colors = {'b':('crater','574644','b99980'), 'v':('lava','2a1c24','964a2c'),
              'g':('gas','8c5238','eed1a3'), 'i':('gas','274584','86cded'),
              'f':('frost','485166','aec9da')}
    for key,slots in re.findall(r'\["(\w+)"\] = new\([\d.]+, "([vbigf@+]+)"\)', source):
        for i,k in enumerate(slots,1):
            if k not in colors:
                continue
            kind,lo,hi = colors[k]
            yield [f'orbit-{key}-{i}',kind,lo,hi,'000000',3+i%6,-1,.45 if k=='f' else 2,0]


def clip(x):
    return np.clip(x, 0, 1)


def rgb(code):
    return np.array(list(bytes.fromhex(code)), dtype=np.float32) / 255


def blend(a, b, t):
    return a + (b-a)*clip(t)[..., None]


def noise(rng, n, x, y, z):
    # Interpolate a periodic lattice on the unit sphere.
    field = rng.random((32,32,32), dtype=np.float32) - .5
    def axis(p):
        a = n*p
        f = a-np.floor(a)
        return np.floor(a).astype(np.int32) % 32, f*f*(3-2*f)
    i,u = axis(x)
    j,v = axis(y)
    k,w = axis(z)
    def row(j,k):
        return field[i,j,k]*(1-u)+field[(i+1)%32,j,k]*u
    def plane(k):
        return row(j,k)*(1-v)+row((j+1)%32,k)*v
    return plane(k)*(1-w)+plane((k+1)%32)*w


def earth_mask(size):
    # Natural Earth, 1:110m land (public domain, naturalearthdata.com).
    mask = Image.new('L',(2*size,size))
    draw = ImageDraw.Draw(mask)
    land = json.loads(Path(__file__).with_name('ne_110m_land.geojson').read_text('utf8'))
    for feature in land['features']:
        geom = feature['geometry']
        polygons = geom['coordinates']
        for polygon in ([polygons] if geom['type']=='Polygon' else polygons):
            for i,ring in enumerate(polygon):
                draw.polygon([((a+180)*(2*size-1)/360,(90-b)*(size-1)/180) for a,b in ring],int(i==0))
    return np.asarray(mask)


# Monorail junctions, coastal road fans and urban districts on the survey sphere.
CITY_WORLDS = {'vega', 'angels', 'balion', 'solaris', 'alpha'}


def cityscape(name, lat, lon, color, water, clouds, grain):
    def local(longitude, latitude):
        u = np.degrees(lon)-longitude
        return (u+180)%360-180, -np.degrees(lat)-latitude

    lights = np.zeros_like(lat)
    districts = np.zeros_like(lat)
    if name == 'alpha':
        # One polar junction on the equator. Azimuthal equidistant coordinates
        # keep each radial rail aligned with the hub across the curved surface.
        x = np.cos(lat)*np.sin(lon)
        y = -np.sin(lat)
        z = np.cos(lat)*np.cos(lon)
        r = np.arccos(np.clip(z,-1,1))
        angle = np.arctan2(y,x)
        def line(distance, width):
            return clip(1.42-abs(distance)/width)
        rings = [(.056,.0037),(.108,.0046),(.124,.0025),(.185,.004),(.232,.003),(.243,.0023)]
        for radius,width in rings:
            lights = np.maximum(lights,line(r-radius,width)*.94)
        for i,azimuth in enumerate([4,27,42,69,99,127,148,174,197,225,249,277,293,321,342]):
            theta = angle-np.radians(azimuth)
            length = 1.33+.56*np.sin(2.4*i)
            radial = line(np.sin(theta)*r,.0024)*clip(60*np.cos(theta))
            lights = np.maximum(lights,radial*clip((length-r)*4)*.83)
        districts = clip((.248-r)*106)*clip(.69+grain*.39+.21*np.sin(92*angle))
        lights = np.maximum(lights,clip(1.1-r*78))
        lights += districts*clip(.12+grain*.52)*.64
        color *= (.66+.34*abs(y))[...,None]
    elif name == 'angels':
        u,v = local(-37,-6)
        r = np.hypot(u,v)
        angle = np.arctan2(v,u)
        front = clip((v+.16)*3)*(1-water)
        # Quays, radial boulevards and ring roads around the port.
        blocks = clip((10.4-r+grain*.8)*2)*front
        grid = np.maximum(np.cos(u*7.9+v*1.2),np.cos(v*10.8-u*1.9))
        boulevards = clip(1-abs(np.sin(angle*15))*r*1.3)
        belts = clip(1-abs(np.sin(r*1.32))*2.7)
        districts = blocks*(.84+.16*grid)
        lights = blocks*clip(.12+.32*grid+.72*belts+.85*boulevards+grain*.6)
        for i in range(9):
            a = .16+i*.35
            dx = u*np.cos(a)+v*np.sin(a)
            dy = v*np.cos(a)-u*np.sin(a)+.002*dx*dx*np.sin(i*3+.4+dx*.17)
            span = clip(dx-3)*clip(34-i%3*3-dx)*front
            highway = clip(1-abs(dy)*2.5)
            pipe = clip(1-abs(dy-.85)*4)
            pumps = clip(1-abs(np.sin(dx*1.5))*2)
            lights = np.maximum(lights,span*(highway*.85+pipe*(.45+.55*pumps)))
            districts = np.maximum(districts,span*clip(1-abs(dy)*.95))
        lights = np.maximum(lights,front*clip(1-abs(v-.42)*2)*clip(12-abs(u)))
    else:
        towns = {'vega':[(-1,-8,3.8)],'solaris':[(80,-8,4.6)],
                 'balion':[(-82,-11,.86),(-74,-13,1.56)]}
        for longitude, latitude, size in towns[name]:
            u,v = local(longitude,latitude)
            r = np.hypot(u,v)/size
            angle = np.arctan2(v,u)
            streets = np.maximum(np.cos(u*5+v),np.cos(v*5-u))
            if name=='balion' and size<1:
                r = np.maximum(abs(u),abs(v))/size
                pattern = .13*clip(.38+.45*np.cos(r*13)+.25*streets)
            elif name=='solaris':
                r += .14*np.sin(7*angle)+.1*grain
                pattern = clip(.42+.35*streets+.48*np.cos(8*angle)+.39*np.cos(r*6))
            elif name=='vega':
                r = np.hypot(u+.7*v,1.3*v)/size+.23*np.sin(angle*5)+.22*grain
                pattern = clip(.22+.53*streets+.21*np.sin(4*u)+.28*grain)
            else:
                r += .19*np.sin(angle*6)+.14*grain
                pattern = .48*clip(.19+.58*streets+.18*np.cos(r*13)+grain*.4)
            center = clip(4-r*3)*(1-water)
            districts = np.maximum(districts,center)
            lights = np.maximum(lights,center*pattern)
        if name=='balion':
            u,v = local(-82,-11)
            lights = np.maximum(lights,clip(1-abs(v+u*.25)*4)*clip(u)*clip(8-u)*.13)
    color = blend(color,rgb('352f39'),clip(districts)*.81)
    color = blend(color,rgb('ffc345'),clip(lights*1.24))
    color = blend(color,rgb('ffebaa'),clip((lights-.86)*4))
    return color, clouds*(1-.83*clip(lights+districts))


def bake(seed, spec):
    name,kind,lo,hi,sea,freq,line,snow,air = spec
    freq,line,snow,air = map(float,(freq,line,snow,air))
    rng = np.random.default_rng(seed+347)
    size = 1024 if name in ("alpha","balion") else 512 if name in CITY_WORLDS or name in ('earth','luna','venus','mercury','mars','titan','jupiter','saturn','uranus','neptune','ezro') else 256
    lat,lon = np.mgrid[-np.pi/2:np.pi/2:complex(size),-np.pi:np.pi:complex(2*size)].astype(np.float32)
    y = np.sin(lat)
    x,z = np.cos(lat)*np.sin(lon),np.cos(lat)*np.cos(lon)
    warp = noise(rng,4,x,y,z)
    q = (x+warp*.18,y+noise(rng,5,x,y,z)*.19,z+warp*.13)
    a,b,c,d,e,g = [noise(rng,freq*k,*q) for k in (.52,1,2.4,5,11,26)]
    ridge = 1-abs(c*2)
    raw = .48*a+.25*b+.13*c+.08*d+.045*e+.025*g
    h = .5+raw
    crack = abs(b+.16*d+.08*e)
    if kind=='earth':
        land = earth_mask(size)
        h = np.where(land,np.maximum(.51,.57+raw*.38),np.minimum(.47,.31+raw*.46))
    if kind=='twins':
        h = .49+.17*np.cos(lon*2+3.1+warp)*np.cos(lat)+raw*.55-.12*y*y
    if kind=='basin':
        h -= .25*np.exp(-14*((x+.25)**2+(y-.1)**2))*clip(z*3)
    if kind in ('rift','canyon'):
        h -= .23*np.exp(-((y+.34*x-.09+warp*.28)*14)**2)
    if kind=='chain':
        h = .48+raw*.87+.08*np.sin(8*x+5*y+warp*3)
    if kind=='mesa':
        h += .045*np.tanh(5*np.sin(h*38))
    if kind=='peaks':
        h += .16*(ridge-.4)
    if kind in ('mare','crater'):
        for i in range(58 if kind=='crater' else 17):
            direction = rng.normal(size=3)
            u,v,w = direction/np.linalg.norm(direction)
            radius = rng.uniform(.025,.16) if i else .3
            dist = (1-u*x-v*y-w*z)*2/radius**2
            h += .13*clip(1-abs(dist-1)*3)-.109*clip((1-dist)*3)
    # A different geological landmark per named body. Use a spherical cap,
    # never a planar decal crossing the seam.
    if kind=='ore':
        seam = x*.52-y*.78+.11+warp*.31+.09*c
        h = .46+raw*.87+.08*np.tanh(12*seam)+.06*np.cos(49*seam)
        h -= .25*np.exp(-((seam-.21)*24)**2)
    elif kind not in ('earth','gas') and not name.startswith('orbit-'):
        dx,dy = .52*np.cos(seed*2.39),.37*np.sin(seed*1.07)
        radius = .14+.055*(seed%5)
        dist = 2*(1-x*dx-y*dy-z*np.sqrt(1-dx**2-dy**2))/radius**2
        if name=='mercury':
            h += .105*np.cos(17*dist)*clip(1-dist*.48)-.11*clip(1-dist)
        elif kind in ('mare','crater'):
            h += .15*clip(1-abs(dist-1)*3)-.19*clip((1-dist)*3)
            if name in ('luna','val18-e1','val24-2b'):
                ray = np.cos((11+seed%9)*np.arctan2(y-dy,x-dx)+c*3)
                h += .045*clip(1-dist*.29)*clip(dist-1)*ray
            elif seed%2:
                h -= .12*clip(1-abs(x*.41-y*.83+warp*.13)*19)
        else:
            fault = dist + 1.4*warp + .5*b
            h += .16*np.sin((seed%4+1)*fault)*clip(1-dist*.45)
    if name=='ezro':
        fissure = np.minimum(abs(a+.42*c+.11*e),abs(warp-.17+b*.27+.05*g))
        h -= .39*clip(1-fissure*23)
    if name=='mars':
        h -= .24*clip(1-abs(y-.15+.07*c+.03*e)*40)*clip(2-abs(x+.15)*4)*clip(z*4)
    if name=='angels':
        # South shore of the capital. The port is centred on the shoreline.
        u,v = np.degrees(lon)+37, -np.degrees(lat)+6
        quay = clip((16-abs(u))*.25)*clip((10-abs(v))*.25)
        h = h*(1-quay)+quay*(line+.075*np.tanh(v*2)+.015*d)
    h = clip(h)
    color = blend(rgb(lo),rgb(hi),(h-.25)*2+e*.29+g*.15)
    if kind=='earth':
        color = blend(color,rgb('3d5a39'),clip(1-abs(y)*3+a))
        color = blend(color,rgb('d3ad70'),clip(1-abs(y+.37)*6+b)*clip(z*3))
    if kind=='twins':
        color = blend(color,rgb('205b43'),clip(-x*2)*.74)
    if kind in ('veins','frost','lava'):
        color = blend(color,rgb('ff5b12' if kind=='lava' else '10334a'),clip(1-crack*36))
    if kind=='ore':
        copper = clip((np.cos(seam*49+2*b)+.4*d-.48)*2)
        color = blend(color,rgb('db7739'),copper*clip(.56+a+b))
        color = blend(color,rgb('41938d'),clip(1-abs(seam-.21)*38))
    if kind=='city':
        grid = np.maximum(np.cos(lon*123),np.cos(lat*193))
        color += (clip((grid-.8)*5)*clip(1-abs(h-line-.045)*13))[...,None]*.24
    water = clip((line-h)*170)
    if line>0:
        color = blend(color,rgb('e3cc97'),clip(1-abs(h-line)*92))
        ocean = blend(rgb(sea)*.47,rgb(sea),clip(1+(h-line)*4))
        ocean = blend(ocean,rgb('39c8b3' if kind!='lakes' else 'a47448'),clip(1+(h-line)*23)**2)
        color = blend(color,ocean,water)
    frost = clip((abs(y)+.17*b+.09*d-snow)*10)
    if kind=='frost':
        frost = np.maximum(frost,clip((h-.42)*3))*(.67+.33*clip(crack*28))
    color = blend(color,rgb('dfedff'),frost)
    if name=='ezro':
        color = blend(color,rgb('170b30'),clip(1-fissure*22))
        color = blend(color,rgb('ef92ff'),clip(1-fissure*110))
    if name=='earth':
        for longitude,latitude in [(-74.65,40.35),(37.617,55.75),(-149,64.5),(120,31),(2,49),(77,28),(139,36),(-46,-23)]:
            dx = np.sin(lon-np.radians(longitude))*np.cos(lat)
            dy = lat+np.radians(latitude)
            distance = np.hypot(dx,dy)+.009*g
            grid = np.maximum(np.cos(dx*367),np.cos(dy*317))
            ruins = clip(1.5-distance*18+e)*land*clip(np.cos(lon-np.radians(longitude))*4)
            color = blend(color,rgb('29262a'),ruins)
            color = blend(color,rgb('ffac56'),ruins*clip((grid-.6)*3)*clip(.32+2*g))
            if longitude==-149:
                crater = distance+.008*d+(np.cos(lon-np.radians(longitude))<0)
                rim = clip(1-abs(crater-.051)*115)
                pit = clip((.052-crater)*160)
                h += .23*rim-.28*pit
                color = blend(color,rgb('392d32'),pit)
                color = blend(color,rgb('c18c63'),rim)
        h = clip(h)
    slope = np.roll(h,1,1)-np.roll(h,-1,1)+np.roll(h,1,0)-np.roll(h,-1,0)
    color *= (1+np.clip(slope*2.7,-.43,.5)*(1-water)+.11*g)[...,None]
    clouds = clip((noise(rng,9,x+warp*.4,y,z)+.45*d+.29*g+air-.51)*2.6) if air else np.zeros_like(y)
    if kind=='gas':
        latitudes = y*freq*5+warp*2+c*.54+e*.18
        cx,cy,width = {'venus':(.6,-.21,.54),'sw632':(-.4,.28,.7),
                       'val18-f':(-.15,.22,.52),'val7-d':(.48,.4,.86),
                       'val24-2':(-.28,-.35,.61),'val24-3':(.06,-.12,.91),'jupiter':(-.21,.36,.53),
                       'saturn':(.54,-.74,.81),'uranus':(.52,-.85,.94),
                       'neptune':(-.36,.41,.69)}.get(name,(.51*np.sin(seed),.41*np.cos(seed),.7))
        storm = np.sqrt(((x-cx)*width)**2+(y-cy)**2)
        bands = .5+.26*np.sin(latitudes)+.14*np.sin(latitudes*3)+.09*np.sin(latitudes*7)+.21*d
        bands += clip(1-storm*5)*np.sin(storm*94+warp*2)*.55*clip(z*4)
        if name=='venus':
            bands = .68+.21*np.sin(10*y+5*a+2*c)+.12*d+.06*e
        if name in ('saturn','uranus','neptune'):
            bands = .56+(bands-.5)*(.24 if name=='uranus' else .52)+.18*z-.18*y*y
        color = blend(rgb(lo),rgb(hi),bands)
        if name=='jupiter':
            color = blend(color,rgb('b54929'),clip((.13-storm+.019*e)*27)*clip(z*5)*(.8+.19*np.sin(storm*151)))
        if name=='neptune':
            color = blend(color,rgb('142364'),clip((.12-storm)*26)*clip(z*5))
        clouds = clip(bands)
    if name in CITY_WORLDS:
        color,clouds = cityscape(name,lat,lon,color,water,clouds,g)
    # Store colour in sRGB and physical channels with matching GPU decode.
    data = np.stack([h,clouds,water],axis=-1)
    packed = np.vstack([clip(color),np.where(data<.0031308,12.92*data,1.055*data**(1/2.4)-.055)])
    for half in (packed[:size],packed[size:]):
        half[:, -1] = half[:, 0]
        half[0] = half[0].mean(axis=0)
        half[-1] = half[-1].mean(axis=0)
    if name.startswith('orbit-'):
        packed = packed[::2,::2].copy()
        packed[:, -1] = packed[:, 0]
    Image.fromarray((clip(packed)*255+.5).astype(np.uint8)).save(OUT/(name+'.png'))
    return color,clouds


def main():
    OUT.mkdir(exist_ok=True,parents=True)
    records = [row.split() for row in ARCHIVE.splitlines()]
    for i,row in enumerate(WALDEN.splitlines()):
        name,kind,lo,hi = row.split()
        water = {'val18-d':.62,'val18-e':.5}.get(name,-1)
        snow = .48 if name.startswith('val7-b') else .79 if kind in ('frost','jungle','reefs') else 2
        air = .4 if water>0 or name in ('val7-b','val18-b') else 0
        records.append([name,kind,lo,hi,'103c72',3+i%6,water,snow,air])
    records.extend(row.split() for row in EXTRA.splitlines())
    sheet = Image.new('RGB',(9*132,11*148),'#081425')
    pen = ImageDraw.Draw(sheet)
    y,x = np.mgrid[-1:1:116j,-1:1:116j]
    z = np.sqrt(clip(1-x*x-y*y))
    u = ((np.arctan2(x,z)/np.pi+1)*255.5).astype(int)
    v = ((np.arcsin(y)/np.pi+.5)*255).astype(int)
    for i,spec in enumerate(records):
        if '--cities' in sys.argv and spec[0] not in CITY_WORLDS:
            continue
        if '--solar' in sys.argv and spec[0] not in 'earth luna mars titan venus mercury ezro jupiter saturn uranus neptune'.split():
            continue
        color,clouds = bake(i,spec)
        if spec[1]!='gas':
            color = blend(color,np.ones(3),clouds*.65)
        light = .12+.9*clip(-.63*x-.42*y+.66*z)
        disk = clip(clip(color[v*(len(color)//256),u*(len(color)//256)])*np.sqrt(light[...,None]))
        disk[z==0] = rgb('081425')
        left,top = i%9*132,i//9*148
        sheet.paste(Image.fromarray((disk*255).astype(np.uint8)),(left+8,top+6))
        pen.text((left+66,top+133),spec[0],fill='#d3e2ec',anchor='mm')
    if '--solar' in sys.argv or '--cities' in sys.argv:
        return
    for i,spec in enumerate(companion_specs()):
        bake(1000+i,spec)
    (ROOT/'bin').mkdir(exist_ok=True)
    sheet.save(ROOT/'bin/atlas-surfaces.png')


if __name__ == '__main__':
    main()
