"""TDH field armour. Original 32px pixel masters, based on the author's MB-4 sketch.
Run with Pillow from any directory. Only updates existing faction RSI states.
"""
import json
from pathlib import Path
from PIL import Image
import mb4_sprites as m

# Rim, ceramic, mid, shade, edge, identification stripe, latch, optical glass.
COLOURS = {
    'imp': 'fffbea e8e4d7 c3bcad 948c81 554f4b ffc322 c78210 ffa21c',
    'rep': 'b8b88b 858863 666d4a 4c543a 343a29 e0ddc4 b18d57 48d9cb',
    'onk': 'c5d6e5 899cb3 62768e 445368 303b50 eff6ff c07d4f 69d9ff',
}
BASE = dict(zip('KkDdhtsLP', ('#0b0e14','#171c23','#272e36','#404b59','#85919a',
                              '#596571','#313c48','#ffefc0','#ffffff')))
MODELS = ['mb4','mb4l','mb4t','mb4kp','mb3r']


def palette(f):
    return {**BASE, **dict(zip('WwvgGABy', ('#'+c for c in COLOURS[f].split())))}


def stamp(g, x, y, *rows):
    for j, row in enumerate(rows):
        for i, c in enumerate(row):
            if c != '.':
                g[y+j][x+i] = c


def pair(g, x, y, *rows):
    stamp(g, x, y, *rows)
    stamp(g, 31-x-len(rows[0]), y, *(row[::-1] for row in rows))


def chassis(d, model, faction):
    side = d == m.E
    mask = m.human_mask(d)
    g = [['k' if y >= 10 and mask[y][x] else '.' for x in range(32)] for y in range(32)]
    if not side:
        pair(g, 7, 10, '...dtKDD','..hdtKKd','.tdKDtDK','KdKKDkdd','thKkDKDD',
             'dDKkKtdK','tkK.KkDK','hDK.KDdt','dKDKKkkK','tDKKdtDD','DKKkKdkK','.KK.KKtt')
        pair(g, 10, 22, '.dDktK','.tkDKK','.hdKk.','.tDkk.','.DKdK.','.thDK.',
             '.tkkK.','dtDDK.','hdddk.','KKKKK.')
        pair(g, 7, 15, 'hDk','dBK','KtK','htk','tDK','dkK')
        pair(g, 11, 24, 'thK','tDK','dBK','KtK','hdK','tdK')
        stamp(g, 14, 19, 'hBBh','DkkD')
        if d == m.N:
            stamp(g, 12, 10, 'KthhtDK','htdddth','dKtttKd','tKyyyKt','tKdddKt',
                  'dKhKhKd','dKtKtKd','KtdddDK','.KtttK.')
        else:
            stamp(g, 12, 12, 'htDKDth','KtdKdtK','.KKtKK.','.dtKtd.','.kDtDk.','.dtKtd.')
            stamp(g, 15, 13, 'y')
        if model == 'mb4t':
            pair(g, 6, 11, '.thD','htDK','tdKD','DKkk')
        if model == 'mb4l':
            pair(g, 8, 11, '..hK','.dKK','kKkD')
        if model == 'mb4kp':
            stamp(g, 20, 9, 'h','t','y')
        if model == 'mb3r':
            stamp(g, 11, 11, 'hhhKKKhhh','KBtdKdtBK')
    else:
        stamp(g, 11, 10, '..tdDDK.','KhdDKttd','tdKKtKkth','dytKtdKkd','dtKKddKtd',
              'ddKthKkDK','tdKdBKkdt','KKtKKDKkK','KthKtdKdtK','KtdKdkKKBK','.KDKKKtdK')
        stamp(g, 13, 21, 'dtdDKK','thKkDK','tdKDKK','hDktt','tDKtd','ddKBK','KttDK',
              'thDkK','tdKKDt','ddddtDK','KKKKKKK')
        if model == 'mb4t':
            stamp(g, 10, 11, 'ht','td','dt','Kd')
    anchor = {'imp':'A','rep':'B','onk':'y'}[faction]
    stamp(g, 12 if side else 10, 12, anchor)
    return g


def plates(d, model, fac):
    out = {key:m.grid({}) for key in m.PARTS}
    chest = out['torso']
    heavy, light = model == 'mb4t', model == 'mb4l'
    if d != m.E:
        back = d == m.N
        pair(chest, 11, 10, 'WwG..','wwwwg','wWwwv','vwwvv','Gvvgg','.GgGG',
             '.wwvg','.GggG','..wvg','..GgG')
        if back:
            stamp(chest,12,11,'Wwwwwwg','wGGGGGv','wvvvvvg','gGGGGGg','GvvvvvG')
            stamp(chest,14,13,'yyy' if fac=='onk' else 'ggg')
        else:
            stamp(chest,15,11,'G','G','G','G','K','G','K','G')
            stamp(chest,12,12, 'gg' if fac!='rep' else 'AA')
            stamp(chest,18,13,'B')
        if fac=='rep':
            pair(chest,11,11,'B.','G.','B.','G.','.B','.G','.B')
        if heavy:
            stamp(chest,11,11,'WWwwGwwWW','wAAAggAAv','vvggGggvv','GvvvGvvvG')
            pair(chest,11,15,'WwvvG','gvvgG','GggGG','wwwvG','GgggG')
        if light:
            for y in (16,18,19):
                chest[y] = ['.']*32
        if model=='mb4kp':
            stamp(chest,11,10,'AAA...AAA')
            stamp(chest,16,12,'AA','BA')
        if model=='mb3r':
            stamp(chest,11,11,'wwAAAwwww','vvgGGGgvv')
        stamp(chest,14,20,'gBg','GvG','.G.')
        for right in (True,False):
            flip = right == back
            arm, leg = m.grid({}), m.grid({})
            stamp(arm,7,10,'..Ww','.Www','AAvv','vgGG','Gvg.','.wg.','.G..','gwG','WvG','vgG','Gg.')
            if fac=='rep':
                stamp(arm,7,12,'AAA','ggg','AAv')
                arm[15]=['.']*32
            if heavy:
                stamp(arm,6,10,'..Www','.Wwww','AAAvv','wvvgg','GggGG','.wwvG')
            if light:
                for y in (14,15,17,20):
                    arm[y]=['.']*32
            if model=='mb4kp':
                stamp(arm,7,13,'AAA')
            if model=='mb3r':
                stamp(arm,7,14,'AA','gg','AA')
            stamp(leg,10,20,'.Wvg.','WwvG.','wvg.G','Gg.wg','.WwvG','.gvgG','.Ggg.','.Wvg.','.wvG.','.vgG.')
            if not back:
                stamp(leg,11,25, {'imp':'AAB','rep':'BBG','onk':'Wvg'}[fac],
                      {'imp':'ABG','rep':'BgG','onk':'vgG'}[fac])
            if light:
                for y in (21,22,23,28,29):
                    leg[y]=['.']*32
            if heavy:
                stamp(leg,10,22,'Wwwvg','wvggG','.wwwG','.Wwwg','.vgGG','.Wwvg')
            if model=='mb4kp':
                stamp(leg,11,22,'AB')
            if model=='mb3r':
                stamp(leg,11,27,'AAg')
            suffix='right' if right else 'left'
            out['arm_'+suffix] = [r[1:]+['.'] for r in m.mirror(arm)] if flip else arm
            out['leg_'+suffix] = [r[1:]+['.'] for r in m.mirror(leg)] if flip else leg
    else:
        stamp(chest,16,10,'Wvg.','wwvg','wwwvg','vwwvg','vvggG','ggGG.','wvgG','GggG','wvgG','ggGG')
        stamp(chest,11,11,'Ww','vg','gg','gG','GG')
        arm,leg=out['arm_right'],out['leg_right']
        stamp(arm,12,10,'.Www','Wwww','AAvv','vvgg','GvgG','.wg.','.Gg.','.Wvg','.wvg','.vgG','..Gg')
        stamp(leg,12,20,'.Wwvg','.wwvg','.vvgG','.Ggwg','.wvvG','.gvvg','..Ggg','.Wwvg','.wvgG','.vgG.')
        stamp(leg,17,25,'AB' if fac=='imp' else 'wg','Gg')
        if heavy:
            stamp(arm,11,11,'Wwwww','AAAvv','wvvgg','vgGGG')
            stamp(leg,12,22,'Wwwwg','wvvgG','Gvwwv')
            stamp(chest,19,15,'wv','vg','gg')
        if light:
            for y in (15,17,19,22,23,28):
                for grid in out.values():
                    grid[y]=['.']*32
        if model in ('mb4kp','mb3r'):
            stamp(arm,12,13 if model=='mb4kp' else 14,'AAA')
        if fac=='rep':
            stamp(arm,12,14,'AAA')
            stamp(chest,17,11,'B','G','B','G')
    return out

def helmet(d, model, fac):
    g = m.grid({})
    if d == m.E:
        stamp(g,10,1,'...Wwwwg','..Wwwwwwg','.WwvAAvvvg','.wvvgvvvgg',
              '.ggGggKKKKK','.vGdGKyyyyK','.gGdtKvggG','.GGdkKgvgG','..GKKKtBtk','......GKG')
        if fac=='rep':
            stamp(g,17,1,'..d','.wK','gKd','htK')
            stamp(g,15,8,'KkddK','KkkK')
        if model=='mb4t':
            stamp(g,10,4,'Wv','vg','gg','GG')
        if model=='mb4kp':
            stamp(g,11,1,'t','t','t','y')
    else:
        stamp(g,9,1,'....Wwwwg','..Wwwwwwwwg','.Wwwwwwwvvvg','.wwvvvvvvvvg',
              '.ggggggggggG','.GgggggggggG','.GgggggggggG','..GGGGGGGGG','...GKKKKKG')
        if d==m.S:
            stamp(g,10,5,'GKKKKKKKKKG','gKyyyyyyyKg','gKByyGyyBKg',
                  'GdtKgwgKtdG','KtBKgvgKBtK','.KK.GgG.KK')
            if fac=='rep':
                stamp(g,10,8,'GdKkdddkkdG','.KKkkkkkKK.','...KKKKK...')
        else:
            stamp(g,11,6,'GgvvvvvgG','gKKtttKKg','GtgGGGgtG','.GKKKKKG')
        if fac=='imp':
            stamp(g,10,4,'AAAAAAAAAAA')
        if fac=='onk':
            stamp(g,15,1,'A','A','A','A')
        if fac=='rep':
            stamp(g,11,3,'vggwwgvgw','gwvgvgwgv')
            if d==m.S:
                stamp(g,14,1,'htd','KtK','htd','KKK')
        if model=='mb4t':
            stamp(g,9,4,'WvvvvvvvvvvvG')
            pair(g,9,5,'wg','vg','gg','GG')
        if model=='mb4kp':
            stamp(g,10,3,'AAAAAAAAAAA')
            stamp(g,10,1,'h','t','y')
    if model=='mb4l':
        for y in (8,9,10):
            g[y]=['.']*32
    if model=='mb3r':
        stamp(g,13,3,'ddddd','KyyyK')
    return g


def save(path, states):
    path = Path(path)
    meta = path / 'meta.json'
    data = json.loads(meta.read_text(encoding='utf8'))
    assert {s['name'] for s in data['states']} == set(states), path
    for s in data['states']:
        name = s['name']
        size = 64 if s.get('directions') == 4 else 32
        assert states[name].size == (size,size), (path,name)
        states[name].save(path / (name+'.png'))
    if 'Composite from CMU14' in data['copyright']:
        data['copyright'] = 'The Darkest Hour, original pixel art based on the MB-4 sketch by Fallen Seraphim'
        meta.write_text(json.dumps(data,indent=4)+'\n',encoding='utf8')


def build(fac, model):
    pal = palette(fac)
    exos, heads, parts = [], [], {p:{} for p in m.PARTS}
    for d in range(4):
        direction = m.E if d==m.W else d
        flip = m.mirror if d==m.W else m.copyg
        exos.append(m.render(flip(chassis(direction,model,fac)),pal))
        heads.append(flip(helmet(direction,model,fac)))
        for key, g in plates(direction,model,fac).items():
            if d==m.W:
                key = key.replace('right','near').replace('left','right').replace('near','left')
            parts[key][d]=flip(g)
    states={'icon':m.centered(exos[0]), 'equipped-OUTERCLOTHING':m.sheet(exos)}
    for p, grids in parts.items():
        states['icon_'+p]=m.centered(m.render(grids[0],pal))
        for lvl in ('','_damaged','_broken'):
            current = m.damage(grids,p,lvl[1:]) if lvl else grids
            states[p+lvl]=m.sheet([m.render(current[d],pal) for d in range(4)])
            if p=='arm_right':
                patch=[]
                for d in range(4):
                    mark=m.grid({})
                    for x,c in enumerate(current[d][13]):
                        if c!='.':
                            mark[13][x]='W' if c in 'WwvA' else 'g'
                    patch.append(m.render(mark,m.GRAY))
                states['patch'+lvl]=m.sheet(patch)
    save(Path(m.OUT_OUTER)/f'{fac}_{model}.rsi',states)
    helmets=[m.render(g,pal) for g in heads]
    lenses=[m.render(g,pal,only='yL') for g in heads]
    save(Path(m.OUT_HEAD)/f'{fac}_{model}_helmet.rsi',{
        'icon':m.centered(helmets[0]),'icon-unshaded':m.centered_like(helmets[0],lenses[0]),
        'equipped-head':m.sheet(helmets),'equipped-head-unshaded':m.sheet(lenses)})
    samples=[]
    for d in range(4):
        suit=exos[d].copy()
        suit.alpha_composite(helmets[d])
        for p in m.PARTS:
            suit.alpha_composite(m.render(parts[p][d],pal))
        samples.append(suit)
    return [exos[0],exos[1],*samples]


def build_pack(fac):
    pal = palette(fac)
    front, back, side = (m.grid({}) for _ in range(3))
    pair(front,10,10,'.kD','kD.','dK.','Bt.','kK.')
    stamp(back,9,9,'....KtttK....','..KWWwwwvvK..','.KwwwwwwwwgK.',
          '.KwvGGGGGvgK.','KKgvvvAvvvgKK','tDKkkKBKkkKdK','dKWwgKKKgwWKG',
          'dKvvgggggvvKG','tKvgGGGGGgvKG','KKgDKdddKDgKK','.KgtKtttKtgK.',
          '.KKKKKKKKKKK.')
    stamp(side,7,10,'.Kwwg','Kwwvg','Kvvvg','KdKKK','KthgK','KtvgK','KgvGK','KdvGK','KttGK','.KKKK')
    if fac == 'rep':
        stamp(back,8,8,'.KttttttttttK.','KtBBBGGBBBBBBtK','KBGgGgGgGgGgGBK','.KgggGGgggggK.')
        pair(back,11,11,'Bk','Gk','Bk','hk','Gk','Bk','Gk')
        stamp(side,7,8,'.KttK','KtBBg','KGggK','.KKKK')
    elif fac == 'onk':
        pair(back,8,11,'.tk','thd','WWw','wvg','tGK','wvg','wvg','BBG','GgK')
        stamp(back,14,11,'AAA','AAA','AAA')
        stamp(side,7,11,'KthK','KWWg','Kwvg','KtdG','Kwvg','Kwvg','KBBG','KggG')
    else:
        stamp(back,14,13,'AAA','AKA','AAA')
        pair(back,9,14,'KtK','KDK','KtK','KDK')
    frames = [m.render(g,pal) for g in (front,back,side,m.mirror(side))]
    save(Path(m.OUT_BACK)/f'{fac}_module_pack.rsi',
         {'icon':m.centered(frames[1]),'equipped-BACKPACK':m.sheet(frames)})
    return frames


def main():
    preview=Image.new('RGB',(6*34,15*35),'#222b37')
    demo=Image.new('RGB',(34*6,105),'#222b37')
    for row,fac in enumerate(COLOURS):
        pack=build_pack(fac)
        for i,model in enumerate(MODELS):
            for col,img in enumerate(build(fac,model)):
                preview.paste(img,(col*34+1,(row*5+i)*35+1),img)
                if i==0:
                    if col in (3,4):
                        img=img.copy()
                        img.alpha_composite(pack[col-2])
                    demo.paste(img,(col*34+1,row*35+1),img)

    dest=Path(m.ROOT)/'bin'
    dest.mkdir(exist_ok=True)
    preview.resize((816,2100),Image.Resampling.NEAREST).save(dest/'mb4-all.png')
    demo.resize((1224,630),Image.Resampling.NEAREST).save(dest/'mb4-standard.png')


if __name__ == '__main__':
    main()

