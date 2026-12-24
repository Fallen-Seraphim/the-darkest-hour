"""Original TDH field kit pixel masters. Run with Pillow after editing faction prototypes."""
import json
import re
from pathlib import Path
from PIL import Image
import mb4_sprites as m
from mb4_field import stamp, pair, palette

ROOT = Path(m.ROOT)
OUTPUT = ROOT / 'Resources/Textures/_DarkestHour/Clothing/FieldKit'
OFFICER = ('officer', 'command', 'service', 'staff', 'dress', 'tunic', 'greatcoat', 'lead', 'corporate')
FABRICS = {
    'snow': 'ffffff e7eef6 b5c6cf 8398aa 465367',
    'khaki': 'f8eaca d4ba8d aa8d60 786249 463a30',
    'desert': 'ffeed1 dfc59f c39973 98664c 684132',
    'jungle': 'aec88a 82995e 526940 394d32 233122',
    'grey': 'dfe2e4 989fa1 767a80 484d56 2d2e36',
    'green': 'b5ba89 838b62 596342 414930 303326',
    'black': '9caab6 566371 394552 212833 111620',
    'navy': 'a6bacf 526886 354866 25334e 131e37',
}


def has(name, words):
    return any(w in name for w in words)


def colours(f, name):
    p = palette(f)
    p.update(R='#c73939', O='#ff8526', C='#ffcd62')
    if f == 'rep' and has(name, OFFICER + ('formal',)):
        p.update(A='#ffc968', B='#b27d46')
        name = 'navy'
    for key, ramp in FABRICS.items():
        if key in name:
            p.update(zip('WwvgG', ['#'+v for v in ramp.split()]))
    if 'medic' in name or 'corpsman' in name:
        p['A'] = '#e1473c'
    if 'engineer' in name or 'tool' in name:
        p['A'] = '#ff992a'
    return p


def uniform(f, n, d):
    front, side = d == m.S, d == m.E
    coat = n.startswith('outer')
    dress = has(n, OFFICER)
    long = has(n, ('greatcoat', 'officercoat'))
    mask = m.human_mask(d)
    dark = f == 'imp' and not coat and not dress
    g = m.grid({})
    for y in range(10, 26 if long else 22 if coat else 29):
        for x in range(7, 24):
            if mask[y][x]:
                g[y][x] = 'k' if dark else 'G'
    if side:
        stamp(g, 11, 10, '..GggvgG', '.GvvwwvvG', 'GgvvvvwvG', 'GgvwvgvgG',
              'GgvwvgvgG', 'GggvggvwG', '.GgGggvgG', '.GgvvgvgG', '.KkkkkBAK',
              '.GgvvgvvG', '.GgvGgvvG')
        stamp(g, 13, 11, 'GwwwG', 'GvvvG', 'GAAgG', 'GvvvG', 'GgvgG', 'GgvvG', 'GgggG', 'GABBG', 'KkkkK')
        if not coat or long:
            stamp(g, 13, 21, 'GvwvgG', 'GggvgG', 'GvwvgG', 'GggggG', 'GvgggG')
        if not coat:
            stamp(g, 13, 26, 'GgvvgG', 'GggggG', 'KkkkK')
    else:
        pair(g, 7, 10, '...GwwGG', '..GwvwgG', '.GwvvvgG', '.GgvGvvv', '.GvvGggg', 'GgvGGvwv',
             'GvvG.gvg', 'GvgG.gvg', 'GABGKKkk', 'KkkKGvvv', '....Gvgv')
        if front:
            stamp(g, 13, 10, 'wkKkw', 'vwKwv', 'gvKvg', 'vgKgv', 'ggKgg', 'vvKvv', 'gvKvg', 'vvKvv', 'kBABk', 'vvKvv', 'vgKgv')
        else:
            stamp(g, 12, 11, 'vggGggv', 'wwvvvww', 'ggggggg', 'vvvgvvv', 'vvvgvvv', 'gvvgvvg', 'gvvgvvg', 'kkdtdkk')
        if not coat:
            pair(g, 11, 21, 'Gvwv', 'Ggvv', 'Gvgg', 'Gggv', 'Gvvv', 'Gggv', 'Gvgg', 'Kkkk')
        if long:
            pair(g, 10, 21, 'Ggvvg', 'Ggvvg', 'Ggvvg', 'Ggggg', 'KKBBB')
            stamp(g, 15, 21, 'K', 'K', 'K', 'K', 'K')

    if dark:
        g = [[c.translate(str.maketrans('WwvgG', 'htsDk')) for c in r] for r in g]
        if side:
            stamp(g, 13, 10, '.wwvG', 'WwwvG', 'AAAvG')
        else:
            pair(g, 8, 10, '..WwwvG', '.Wwwwwv', '.AAAvvg')
    elif f == 'onk':
        if side:
            stamp(g, 13, 12, 'AAvv', 'Ggvg')
        else:
            pair(g, 9, 11, 'wAAv', 'vgGg')
            if not front:
                stamp(g, 12, 12, 'wAAAAAw')
    elif not dress and not side:
        pair(g, 9, 12, 'vGgw', 'gg.G', 'wv..')
        stamp(g, 16, 16, 'gGw', 'vgG')
    if dress:
        if side:
            stamp(g, 13, 10, 'BAAAB', 'ggvgG')
            stamp(g, 13, 16, 'BAAB', 'ggvg', 'BAAB')
        else:
            pair(g, 9, 10, '.BAAB', 'Gggvg')
            pair(g, 7, 16, 'GABG', 'GggG', 'GABG')
            if front:
                stamp(g, 12, 11, 'GvWPWvG', 'vgWKwgv', 'vvgKgvv', 'vBvKvvv',
                      'vvvKvvv', 'vBvKvBv', 'vvvKvvv', 'KkkABkK')
                stamp(g, 16, 13, 'ARB' if has(n, ('senior','command','dress')) else 'Bw')
            if not coat:
                pair(g, 11, 21, 'B...', 'B...', 'B...', 'B...', 'B...', 'B...', 'B...')
        if dark:
            for y in range(11, 18):
                g[y] = ['d' if c == 'v' else c for c in g[y]]
    elif not side and front:
        pair(g, 12, 13, 'hhK' if dark else 'wwG', 'dkK' if dark else 'vgG')
    if 'medic' in n:
        stamp(g, 13 if side else 8, 12, 'PRP', 'RRR', 'PRP')
    if has(n, ('tanker','pmc','sec','mp','commando')):
        stamp(g, 13 if side else 9, 12, 'kAk', 'kkk')
        if not side:
            pair(g, 11, 24, 'KddK', 'KDDK')
    if has(n, ('jungle','desert','snow')):
        for y in range(12, 28):
            for x in range(8, 23):
                if g[y][x] in 'vgw' and (x//2 + y*3 + x//5) % 5 == 0:
                    g[y][x] = 'G' if y % 3 else 'w'
    if f == 'imp' and dress and not coat:
        for y in range(19, 29):
            g[y] = [c.translate(str.maketrans('WwvgG', 'htsDk')) for c in g[y]]
    if 'engineer' in n:
        stamp(g, 13 if side else 8, 12, 'Okk', 'kOk', 'kkO')
    if n in ('uniformlead', 'uniformstaff', 'uniformofficer', 'uniformsupportofficer'):
        stamp(g, 13 if side else 8, 13, 'BAB', 'gBg')
    if n in ('uniformfield', 'uniformfatigues') and f == 'imp':
        if side:
            stamp(g, 13, 13, 'kAAk', 'kwwk')
        else:
            pair(g, 9, 12, 'AAvww', 'DDkgg')
            if front:
                stamp(g, 14, 11, 'wkW', 'gAg', 'kBk')
        if n == 'uniformfield' and not side:
            pair(g, 11, 23, 'KddK', 'KssK')
    if 'shirt' in n or 'jeans' in n:
        for y in range(19, 29):
            g[y] = [c.translate(str.maketrans('WwvgG', 'htsDk')) for c in g[y]]
        if 'white' in n:
            for y in range(10, 18):
                g[y] = [c.translate(str.maketrans('wvg','PWh')) for c in g[y]]
    return g


def head(n, d):
    g = m.grid({})
    formal = has(n, ('formal','officer','command','manager'))
    if 'beret' in n:
        stamp(g, 9, 1, '.....KKKKKK', '..KKKwwwwvvK', '.KwwwwvvgABK', 'KvvvgggggkkK', 'KggkkKKKKK', '.KK')
        if d == m.N:
            stamp(g, 17, 3, 'vvg')
            g = m.mirror(g)
    elif d == m.E:
        stamp(g, 10, 1, '..KKKKKKK', '.KwwwwvvvKK', 'KvvvvvvvvvgK', 'KgggggggAAK', 'KggkkkkkBddKKK', '.KK.....KKKKKK')
    else:
        stamp(g, 9, 1, '...KKKKKKK', '.KKWwwwwvvKK', 'KwwvvvvvvvvgK', 'KgggggggggggK', '.KkAAAAAAAkK', '..KKkkkkkKK')
        if d == m.S:
            stamp(g, 11, 3, '...BAB', '..gACAgg', 'kBBkBkBBk', 'KddtttddK', '.KkkkkkK')
    if not formal:
        g = [['v' if c in 'AB' else c for c in row] for row in g[1:]] + [['.']*32]
        if d != m.N:
            stamp(g, 18 if d == m.E else 14, 3, 'AAA')
    return g


def category(n):
    for k, keys in [('medical', ('medical','corpsman')), ('magazine', ('mag',)), ('handgun', ('handgun','sidearm')),
                    ('grenade', ('grenade',)), ('tool', ('tool',)), ('sword', ('sword',)), ('assault', ('assault',))]:
        if has(n, keys):
            return k
    return 'general'


def rig(n):
    return has(n, ('assault', 'webbing', 'vest'))


def harness(f, n, d):
    g = m.grid({})
    side = d == m.E
    back = d == m.N
    k = category(n)
    if rig(n):
        if side:
            stamp(g, 11, 10, '..Kvg..Kvg', '.Kvg....Kg', 'Kvg.....Kg', 'Kg......KvK', 'Kg......KwK', 'Kv......KgK')
        else:
            pair(g, 10, 10, '.KvgK', '.KwgK', '.KggK', '.KvgK', '.KBgK', 'KvgKK')
            if back:
                stamp(g, 12, 12, 'Kgv.vgK', '.KvgvK', '..KAK', '.KvgvK', 'Kvg.gvk')
            else:
                stamp(g, 12, 13, 'gdKKKdg', 'KvkAkvg')
        if not back:
            stamp(g, 18 if side else 10, 15, *(['KwwK','KvgK','KAgK','KggK'] if side else
                  ['KwwKwwKwwKwwK', 'KvgKvgKvgKvgK', 'KAgKvgKvgKAgK', 'KggKggKggKggK']))
    if side:
        stamp(g, 11, 18, 'KggK....KgK', 'KvvK....KgK', 'KggK....KKK')
    else:
        stamp(g, 10, 18, 'KgggggggggK', 'KvvvkABkvvK', 'KgggKKKgggK')
        if back:
            stamp(g, 12, 18, 'KwwwwwK', 'KvgAgvK', 'KggBggK', '.KKKKK')
    if 'pouch' in n:
        g = m.grid({})
        if side:
            stamp(g, 12, 19, 'KggggK', 'K..K.K', 'KggggK', 'K....K', 'KggggK')
        else:
            stamp(g, 10, 19, 'KggggK','K.K','KggggK','K..K','KggggK')
    pocket = {
        'grenade': ('ktK','wAg','vgG','KkK'),
        'tool': ('hKO','tKB','wvg','ggG','KkK'),
        'medical': ('wPw','PRP','RRR','gRg','KkK'),
        'magazine': ('dKd','wKw','vKv','gKg','KKK'),
        'handgun': ('ktK','dkK','vgg','gGK','gKK'),
        'sword': ('BAB','KhK','KgK','KgK','KgK','KgK','KgK'),
    }.get(k, ('wwv','vgG','gBg','KKK'))
    x = 13 if side else 10
    y = 21 if 'pouch' in n else 18
    stamp(g, x, y, *pocket)
    if not side and 'pouch' not in n:
        stamp(g, 18, y, *(pocket if k not in ('handgun','sword','medical') else ('wwv','vgG','gBg','KKK')))
    if k == 'assault':
        if not side and not back:
            stamp(g, 11, 12, 'KgvKKKvgK', 'KwgAAAggK', 'KggkkkggK')
        stamp(g, x, 21, 'KvgK', 'KBgK', 'KggK', '.KK')
        if not side:
            stamp(g, 17, 21, 'KvgK', 'KBgK', 'KggK', '.KK')
    if f == 'imp':
        g = [['d' if c == 'v' else 'D' if c == 'g' else c for c in r] for r in g]
    if rig(n) and not side and not back:
        stamp(g, 10, 15, 'KwwKwwKwwKwwK', 'KggKggKggKggK', 'KvgKAgKvgKvgK', 'KkkKkkKkkKkkK')
        if f == 'rep':
            pair(g, 10, 12, 'KvgK', 'KggK', 'KBgK')
        elif f == 'onk':
            stamp(g, 13, 14, 'KAAAABK')
    return g


BADGES = {
    'medical': ('PPRPP','PPRPP','RRRRR','PPRPP','PPRPP'),
    'magazine': ('hKhKh','tKtKt','dKdKd','dKdKd','AKAKA'),
    'grenade': ('.httt','KAAK.','vwwvK','gvvgK','.ggK.'),
    'handgun': ('hhttt','ddkkk','KdkK.','dk...','kk...'),
    'tool': ('h..h.','hhhh.','.tt..','..OO.','...OO'),
    'sword': ('..h..','..h..','..t..','BAAAB','..k..'),
    'general': ('ggggg','wvvvg','kkAkk','vvBvg','ggggg'),
    'assault': ('..A..','.ABA.','AgvgA','.ABA.','AgvgA'),
}


def equipment_icon(f, n):
    g = m.grid({})
    k = category(n)
    if n.startswith('pouch') or n.endswith('pouch'):
        stamp(g, 9, 8, '..KKK...KKK', '..KvgK.KvgK', '.KKKKKKKKKKK', 'KWWwwwwwwwvvK', 'KwvvvvvvvvvgK',
              'KgvgggggggvgK', 'KggKKKKKKKggK', 'KvkgvvvvvgkvK','KvkgvvvvvgkvK','KvkgvvvvvgkvK',
              'KgkgggggggkgK','KggKgggggKggK','KvgkKKKKKkgvK','KgggggggggggK','.KKKKKKKKKKK')
        stamp(g, 13, 15, *BADGES[k])
    else:
        stamp(g, 4, 12, '...KKKKKKKKKKKKKKKKK', '.KKvvvgggggggggggvvvKK', 'KggKKKKKKKKKKKKKKKKKggK',
              'KgK.................KgK','KvKKKKKKKKKKKKKKKKKKKvK','KwwwwwvvvvgAAgvvvwwwwwK','KgggggggggkBBkggggggggK',
              '.KKKKKKKKKKKKKKKKKKKKK')
        if rig(n):
            pair(g, 5, 5, '...KKKKK', '..KwwvgK', '..KvggK.', '.KwvggK.', '.KvgvgK.', '.KAAgK..', '.KvgvK..', 'KwvvgK..', 'KvgvgK..', 'KggggKKK')
            stamp(g, 10, 11, 'KggkKKKkggK','KvvgABAgvvK','KggkKKKkggK')
        for x in (5, 19):
            stamp(g, x, 15, 'KKKKKKK', 'KwwwwvK','KvvvvvK','KgggggK','KvvBvgK','KgggggK','KgggggK','.KKKKK')
        if k == 'assault':
            pair(g, 3, 18, 'KwvK', 'KvgK','KAgK','KggK','KggK','KKKK')
        if f == 'imp':
            pair(g, 6, 17, 'AAAAA', 'KvgvK', 'KgggK')
        elif f == 'onk':
            pair(g, 6, 16, 'AAvvv', 'AAgvg', 'ggggg')
        else:
            pair(g, 6, 16, 'wwgwg', 'ggBgg', 'gvBvg')
        if k == 'handgun':
            stamp(g, 6, 12, 'KtttttK','KddkkkK','KdkK','KvgK','KvgK','KBgK','KvgK','KggK','KggK','KgK','KKK')
        elif k in ('magazine','tool','grenade'):
            for x in (6,20):
                stamp(g, x, 13, *BADGES[k][:3])
        stamp(g, 12, 16, 'KKKKKKK','KwwwwvK','KvvvvvK','KvvvvvK','KgggggK','KgggggK','KgggggK','.KKKKK')
        stamp(g, 13, 17, *BADGES[k])
    if f == 'imp':
        g = [['D' if c == 'g' else 'd' if c == 'v' else c for c in r] for r in g]
    return g


def generate(f, n):
    p = colours(f, n)
    is_head = n.startswith('head')
    clothes = n.startswith('uniform') or has(n, ('tunic','greatcoat','officercoat'))
    frames = [head(n, d) if is_head else uniform(f, n, d) if clothes else harness(f, n, d) for d in range(3)]
    frames.append(m.mirror(frames[-1]))
    images = [m.render(g, p) for g in frames]
    icon = images[0] if is_head or clothes else m.render(equipment_icon(f, n), p)
    path = OUTPUT / f / (n+'.rsi')
    path.mkdir(parents=True, exist_ok=True)
    m.centered(icon).save(path / 'icon.png')
    states = [dict(name='icon')]
    if not n.startswith('pouch'):
        slot = 'HEAD' if is_head else 'INNERCLOTHING' if n.startswith('uniform') else 'OUTERCLOTHING' if n.startswith('outer') else 'BELT'
        state = 'equipped-'+slot
        m.sheet(images).save(path / (state+'.png'))
        states.append(dict(name=state, directions=4))
    # Compact folded item carried below the palm.
    folded = m.centered(icon).getbbox()
    held = m.centered(icon).crop(folded)
    held.thumbnail((9, 9), Image.Resampling.NEAREST)
    for hand, offsets in [('left', (21, 9, 17, 15)), ('right', (9, 21, 15, 14))]:
        hands = []
        for x in offsets:
            tile = Image.new('RGBA', (32, 32))
            tile.paste(held, (x-held.width//2, 20))
            hands.append(tile)
        state = 'inhand-'+hand
        m.sheet(hands).save(path / (state+'.png'))
        states.append(dict(name=state, directions=4))
    meta = dict(version=1, license='CC-BY-SA-3.0', copyright='Original pixel art for The Darkest Hour.',
                size=dict(x=32, y=32), states=states)
    (path/'meta.json').write_text(json.dumps(meta, indent=2)+'\n', encoding='utf8')
    return images, m.centered(icon)


if __name__ == '__main__':
    files = (ROOT / 'Resources/Prototypes/_DarkestHour').rglob('*.yml')
    names = set(re.findall(r'FieldKit/(\w+)/(\w+)\.rsi', '\n'.join(path.read_text('utf8') for path in files)))
    art = {key: generate(*key) for key in sorted(names)}
    print(len(names), 'RSIs')
    preview = Image.new('RGBA', (32*9, 32*6), '#202832')
    for row, (f, officer, cap) in enumerate([('imp','command','capoperationcommander'),
                                             ('rep','service','capformal'), ('onk','officer','officerberet')]):
        def draw(col, name, direction=0, icon=False):
            frames, item = art[f, name]
            preview.alpha_composite(item if icon else frames[direction], (32*col, 32*(2*row+int(icon))))
        for i in range(4):
            draw(i, 'uniformfatigues', i)
        draw(4, 'uniform'+officer)
        draw(4, 'head'+cap)
        for i, name in enumerate(['webbing','assault','medical','magazine']):
            draw(i+5, 'uniformfatigues')
            draw(i+5, 'belt'+name)
        for i, name in enumerate(['beltwebbing','beltassault','beltmagazine','beltgrenade','belthandgun',
                                  'beltmedical','belttool','pouchgeneral','pouchmedical']):
            draw(i, name, icon=True)
    (ROOT / 'bin').mkdir(exist_ok=True)
    preview.resize((1152,768), Image.Resampling.NEAREST).save(ROOT/'bin/kit-preview.png')

