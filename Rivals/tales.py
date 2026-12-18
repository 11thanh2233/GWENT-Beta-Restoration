"""Build optional friend-duel objectives from the installed beta metadata."""
import csv, json, random, re
from pathlib import Path

import zipfile
from xml.etree import ElementTree as ET
here=Path(__file__).resolve().parent
data=here.parent/'GWENT-0.9.24.3.432/UserData/Rivals'
def read(file):
    with (here/file).open(encoding='utf-8-sig') as f:
        return list(csv.reader(f))[1:]

roster=json.loads((data/'roster.json').read_text(encoding='utf-8-sig'))
with zipfile.ZipFile(data.parents[1]/'Gwent_Data/StreamingAssets/data_definitions') as z:
    profiles={x.get('Name'):x for x in ET.fromstring(z.read('Personalities.xml'))}
templates=read('BetaTemplates.csv')
chapters=['Holiday','Puzzle','Faction challenge','Named encounter','Regular battle']
entries=[(name,group) for group in chapters for name,g in read('BetaAI.csv') if g==group]
bosses=['Siege of the Orchard','The Last Ballista','The Gate at Dusk','Banquet of Blood','The Ghoul Pit','The Two Horns','A Harvest of Crows','The Broken Flank','A Debt in Ale','Two Faces of Duda','The Queen Beneath','The Whale Road','Fire in the Hay','The Empty Throne','The Last Frost','Shadows of Shupe','The Midnight Levy']
entries.extend((x,'Finale') for x in bosses)
assert len(entries)==len(templates)==218
rng=random.Random(432)
used=set()
out=[]
def bias(text):
    for words,kind in [('siege|machine|ballista|gate|ram|palisade','siege'),('holiday|winter|frost|ice|wind','weather'),('regis|blood|vampire|queen|ghoul','consume'),('eldain|bandit|trap|ambush','ambush'),('grave|haunt|burial|dead','grave'),('spy|emissary|robber|gascon','spies'),('swarm|egg|levy|harpy|infantry|militia','swarm'),('ale|harvest|feast','boons'),('flame|burn|fire','scorch'),('witcher|vesemir','witchers')]:
        if re.search(words,text.lower()):return kind

for i,(name,group) in enumerate(entries):
    # Pair thematic cards first. Each template appears exactly once.
    kind=bias(name)
    card=next((t for t in templates if kind and bias(t[1])==kind),templates[0])
    templates.remove(card)
    relic=card[1] or 'Fragment '+card[0]
    kind=kind or bias(relic)
    faction=name.split('_')[2] if group=='Faction challenge' else ''
    choices=[x for x in roster if x['id'] not in used and x['faction'].lower().startswith(faction)]
    stage=(i%6 if faction else (i*6//len(entries)))
    level= min(21, 4+3*stage+(3 if 'hard' in name else 0))
    if group=='Finale':level=21
    pool=sorted(choices,key=lambda x:abs(x['rank']-level)+(8 if kind and x['bias']!=kind else 0))
    bot=rng.choice(pool[:12])
    used.add(bot['id'])
    label=re.sub('^[pd]_nr[0-9A-Z]+_[0-9a-z]+_','',name).replace('_',' ').title()
    if group=='Holiday':label=['First Snow','A Trail of Hooves','Lanterns in the Fog','The Longest Night','A Feast for Wolves','The Frozen Ford','Solstice Hunt'][i]
    if faction:label=bot['faction']+' '+name.split('_')[-1]
    if group in ('Puzzle','Regular battle'):label=relic+' / '+group
    power=abs(int(card[6] or 0))
    rule=(i+power)%8 if group!='Faction challenge' else i%6
    if i==0:rule=0
    ai=profiles.get(name)
    lead=int(ai.findtext('FirstRoundWinPointDiffBeforePassingThreshold')) if ai is not None else 16
    out.append(dict(lead=min(25,lead),name=label,group=group,source=name,bot=bot['id'],relic=relic,template=int(card[0]),rule=rule,target=3+power%6))
(data/'tales.json').write_text(json.dumps(out,ensure_ascii=False,indent=1),encoding='utf-8')
print(len(out),'duels,',len(used),'distinct opponents')
