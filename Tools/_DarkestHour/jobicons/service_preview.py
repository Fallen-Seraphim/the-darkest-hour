"""Build the eight-pixel TDH service insignia and preview sheets.
Run from the repository root with Pillow installed."""
from PIL import Image, ImageDraw, ImageFont
from pathlib import Path
import re, json
root=Path('Resources/Prototypes/_DarkestHour')
def read(p):return p.read_text('utf-8-sig')
def write(p,s):p.write_text(s,'utf8')
rx=re.compile(r'(?ms)^- type: (\w+)\n.*?(?=^- type: |\Z)')
def field(b,k):
 m=re.search(r'^  '+k+r': (\S+)',b,re.M)
 return m[1] if m else ''
data={}
for p in root.rglob('*.yml'):
 for match in rx.finditer(read(p)):
  b=match[0];data[match[1],field(b,'id')]=(p,b)

groups=[[],[],[],[]]
names={}
for p in Path("Resources/Locale/ru-RU/_DarkestHour").rglob("*.ftl"):
    names.update(re.findall(r"^([\w-]+) = (.+)$",read(p),re.M))
# Six rows of six pixels, framed at native resolution.
glyphs = {
'MPDeputyChief':[12,30,51,30,18,12],
'ClinicHead':[12,63,12,0,30,12],
'DistrictHead':[12,30,63,0,45,63],
'Warden':[63,45,45,45,45,63],
'Entrepreneur':[12,30,32,30,1,30],
'OfficeWorker':[30,18,26,18,26,30],
'Employee':[30,45,33,33,45,30],
'Rifleman Rebel': [0,12,30,51,33,0],
'Machinegunner': [21,63,42,63,21,0],
'WeaponsSpecialist Sniper Specialist Weapons':[12,18,45,45,18,12],
'Medic Doctor':[12,12,63,63,12,12],
'Nurse':[12,30,12,0,33,30],
'Engineer Sapper UtilityWorker':[27,27,14,12,24,48],
'EngineeringOfficer':[12,30,0,27,30,12],
'SquadLeader Sergeant GarrisonOfficer Deputy':[12,30,51,12,30,51],
'InfantryOfficer MarineCommander':[12,30,51,0,30,30],
'Captain':[12,30,12,45,63,12],
'Flamer':[4,14,31,55,45,30],
'Quartermaster Entrepreneur':[63,45,33,45,45,63],
'SupportOfficer Assistant':[12,63,0,45,45,63],
'RadioTechnician':[2,10,26,58,26,10],
'EWOfficer':[6,12,30,6,12,24],
'ScoutOfficer Investigator':[12,30,51,45,18,12],
'AttackPilot':[12,12,63,45,12,30],
'Pilot':[0,33,51,63,12,0],
'Technician FactoryWorker':[18,45,51,51,45,18],
'ArtilleryOfficer':[12,30,12,33,30,12],
'AAGunner':[33,18,12,12,30,63],
'FieldArtillerist':[1,3,6,30,63,18],
'Artillerist':[12,45,30,12,30,63],
'MortarOperator':[3,6,12,24,16,62],
'MortarCommander':[49,51,6,12,24,63],
'TankCrew':[0,14,15,63,45,30],
'TankCommander':[12,30,7,63,45,30],
'APCCrew MetroWorker':[0,60,54,63,18,18],
'APCCommander':[12,30,0,63,18,18],
'Commander Leader Chief Head':[12,45,63,30,30,18],
'Warden Security':[63,51,45,33,18,12],
'Officer':[12,63,18,30,51,0],
'Cadet':[0,33,18,12,0,0],
'Pharmacist':[7,11,21,42,52,56],
'OfficeWorker Staff Employee':[30,0,63,45,33,63],
'Mind':[45,18,45,45,18,45],
'Stricken':[33,45,30,18,45,33],
'Saboteur':[6,12,4,30,51,30],
'Representative':[12,0,45,30,12,12],
'Survivor':[12,12,0,63,12,51],
'Resident':[12,30,63,33,45,45],
}
out=Path('Resources/Textures/_DarkestHour/Interface/Misc/service_icons.rsi')
out.mkdir(exist_ok=True,parents=True)
Path('bin').mkdir(exist_ok=True)
states=[]
for (t,j),(p,b) in data.items():
    if t!='job' or not j.startswith('DH'):
        continue
    idx=next((i for i,prefix in enumerate([('DHMarine','DHCarrier','DHImperial'),'DHGarrison','DHEK']) if j.startswith(prefix)),3)
    key=field(b,'name')
    name=names.get(key,key)
    symbol=next((k for k in glyphs if j.endswith(tuple(k.split()))),None)
    if not symbol:
        raise ValueError(f"No service icon for {j} ({key})")
    groups[idx].append((list(glyphs).index(symbol),name,j))
    image=Image.new('RGBA',(8,8))
    draw=ImageDraw.Draw(image)
    accent=['#ffbf3b','#66e4ab','#c7d2df','#90b6ff'][idx]
    if 'Front' in j:accent='#ff766a'
    if 'Pmc' in j:accent='#d2a2ff'
    draw.rectangle((0,0,7,7),fill=['#231b15','#0a2522','#171d29','#101829'][idx],outline=accent)
    for x in [0,7]:
        for y in [0,7]:
            if idx==0 and y==0 or idx==1 and y==7 or idx==2 and x==0:continue
            image.putpixel((x,y),(0,0,0,0))
    for y,row in enumerate(glyphs[symbol]):
        for x in range(6):
            if row & (32>>x):
                draw.point((x+1,y+1),fill='#ffffff' if y<4 else accent)
    image.save(out/(j+'.png'))
    states.append({'name':j})
write(out/'meta.json',json.dumps(dict(version=1,license='CC-BY-SA-3.0',copyright='The Darkest Hour, Tools/_DarkestHour/jobicons/service_preview.py',size=dict(x=8,y=8),states=states),indent=2))
def render(cols,labels,filename):
    w=366
    sheet=Image.new('RGB',(w*len(cols),92+max(map(len,cols))*49),'#0a111c')
    pen=ImageDraw.Draw(sheet)
    for col,rows in enumerate(cols):
        x=col*w
        pen.text((x+16,24),labels[col],font=ImageFont.truetype('arialbd.ttf',21),fill=['#ffbf3b','#66e4ab','#c7d2df'][col])
        for i,(_,name,j) in enumerate(rows):
            if not j:continue
            y=72+49*i
            pen.rectangle((x+8,y,x+w-8,y+46),fill='#182332' if i%2 else '#131c29')
            icon=Image.open(out/(j+'.png'))
            sheet.paste(icon.resize((32,32),Image.Resampling.NEAREST),(x+18,y+7),icon.resize((32,32),Image.Resampling.NEAREST))
            sheet.paste(icon,(x+62,y+19),icon)
            for size in range(16,8,-1):
                font=ImageFont.truetype('arial.ttf',size)
                if font.getlength(name)<w-96:break
            pen.text((x+83,y+23),name,font=font,anchor='lm',fill='#e2ebf5')
    sheet.save('bin/'+filename+'.png')
order=sorted({n for group in groups[:3] for n,_,_ in group if not list(glyphs)[n]=='Flamer'})
for group in groups[:3]:
    group.extend((n,'','') for n in order if not any(row[0]==n for row in group))
    group.sort(key=lambda r: 999 if r[2].endswith('Flamer') else r[0])
    for i,(n,title,j) in enumerate(group):
        if j.endswith('Flamer'):
            group[i]=(n,title+'   /   архив',j)
render(groups[:3],['ПЕРВАЯ ИМПЕРИЯ','РЕСПУБЛИКА','ОНК'],'job-icons')
others=sorted(groups[3],key=lambda r:r[2])
render([others[:20],others[20:]],['ДРУГИЕ РОЛИ   /   01','ДРУГИЕ РОЛИ   /   02'],'job-icons-other')
print(len(states))

