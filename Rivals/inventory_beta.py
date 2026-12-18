"""Read local beta metadata. Only write indexes in the mod directory."""
import csv
import io
import zipfile
from pathlib import Path
from xml.etree import ElementTree as ET

here=Path(__file__).resolve().parent
root=here.parent/'GWENT-0.9.24.3.432/Gwent_Data/StreamingAssets'
with zipfile.ZipFile(root/'data_definitions') as z:
    loc={row[1]:row[2] for row in csv.reader(io.StringIO(z.read('Localization/en_us.csv').decode()),delimiter=';') if len(row)>2}
    templates=ET.fromstring(z.read('Templates.xml'))
    ai=ET.fromstring(z.read('Personalities.xml'))

with (here/'BetaTemplates.csv').open('w',newline='',encoding='utf-8-sig') as f:
    writer=csv.writer(f)
    writer.writerow(['Template ID','English name','Availability','Kind','Faction ID','Tier','Power','Same name in normal roster'])
    normal={loc.get(x.get('Id')+'_name') for x in templates if x.get('Availability')=='1' and x.findtext('Kind')=='1'}
    for x in templates:
        if x.get('Availability')!='0':continue
        name=loc.get(x.get('Id')+'_name','')
        writer.writerow([x.get('Id'),name,x.get('Availability'),x.findtext('Kind'),x.findtext('FactionId'),x.findtext('Tier'),x.findtext('Power'),'Yes' if name and name in normal else 'No'])
with (here/'BetaAI.csv').open('w',newline='',encoding='utf-8-sig') as f:
    writer=csv.writer(f)
    writer.writerow(['Personality name','Name classification'])
    for entry in ai:
        name=entry.get('Name')
        key=name.lower()
        category=next((label for pattern,label in [('puzzle','Puzzle'),('holiday','Holiday'),('ch_fac','Faction challenge'),('regular_battle','Regular battle'),('practice','Practice'),('p_nr','Named encounter')] if pattern in key),'Other')
        writer.writerow([name,category])
print('Wrote template and AI indexes.')
