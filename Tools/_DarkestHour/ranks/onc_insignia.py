"""Original TDH Onc dress insignia and equipped sprites. Run with Pillow."""
from pathlib import Path
import json
from PIL import Image, ImageDraw, ImageFont
from build_ranks import ONC

ROOT = Path(__file__).resolve().parents[3]
OUT = ROOT/'Resources/Textures/_DarkestHour/Clothing/Insignia/onc.rsi'
OUT.mkdir(exist_ok=True,parents=True)
sheet=Image.new('RGB',(960,440),'#0c131d')
pen=ImageDraw.Draw(sheet)
font=ImageFont.truetype('arial.ttf',15)
bold=ImageFont.truetype('arialbd.ttf',21)
pen.text((23,17),'ОНК   /   ЭКСПЕДИЦИОННЫЙ КОРПУС',font=bold,fill='#edf1f4')
states=[]
for i,(_,code,name,*_) in enumerate(ONC):
    base=Image.new('RGBA',(32,32))
    d=ImageDraw.Draw(base)
    accent='#e7edf2' if i<6 else '#ffe1a0'
    d.polygon([(6,4),(25,4),(25,21),(16,28),(15,28),(6,21)],'#202934','#090e14')
    d.line([(7,5),(24,5),(24,20),(16,26),(15,26),(7,20),(7,5)],'#8595a3')
    if i<6:
        for j in range(1+i%3):
            y=17-j*4
            d.line([(9,y),(15,y+3),(16,y+3),(22,y)],accent,2)
        if i>=3:d.rectangle((11,7,20,8),'#b2c5d4')
    else:
        d.rectangle((10,20,21,21),accent)
        for j in range(i-5):
            x,y=[(15,9),(11,14),(19,14),(11,9),(19,9)][j]
            d.polygon([(x,y-2),(x+1,y-1),(x+2,y),(x,y+2),(x-2,y)],accent)
    symbol='equipped-ranks_'+code.lower()
    # Four directions in the RSI sheet: south, north, east, west.
    spr=Image.new('RGBA',(64,64))
    e=ImageDraw.Draw(spr)
    for ox,oy in ((13,11),(45,11),(13,43),(45,43)):
        e.rectangle((ox,oy,ox+4,oy+2),'#141c27')
        if i<6:
            for j in range(i%3+1):
                e.point((ox+j*2,oy+1),accent)
            if i>=3:e.line((ox,oy,ox+4,oy),'#99acba')
        else:
            e.line((ox,oy+2,ox+4,oy+2),'#ac925e')
            for j in range(i-5):e.point((ox+j,oy),accent)
    spr.save(OUT/(symbol+'.png'))
    base.save(OUT/(code.lower()+'.png'))
    states.extend([dict(name=symbol,directions=4),dict(name=code.lower())])
    x=20+(i%6)*155
    y=59+(i//6)*182
    pen.rounded_rectangle((x,y,x+146,y+164),7,fill='#192330')
    icon=base.resize((112,112),Image.Resampling.NEAREST)
    sheet.paste(icon,(x+17,y),icon)
    pen.text((x+73,y+116),code,font=bold,anchor='mm',fill=accent)
    words=name.replace('Старший экспедиционер','Старший\nэкспедиционер')
    pen.multiline_text((x+73,y+144),words,font=font,anchor='mm',align='center',fill='#d5dee4',spacing=1)
(OUT/'meta.json').write_text(json.dumps(dict(version=1,license='CC-BY-SA-3.0',copyright='Original TDH Expeditionary Corps insignia.',size=dict(x=32,y=32),states=states),indent=2)+'\n','utf8')
(ROOT/'bin').mkdir(exist_ok=True)
sheet.save(ROOT/'bin/onc-ranks.png')
