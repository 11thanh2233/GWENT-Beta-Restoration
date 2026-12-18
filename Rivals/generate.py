"""Build deterministic offline Practice opponents from the installed beta catalogue."""
import re
import csv
import io
import json
import random
from handles import rename, regional
import zipfile
from collections import Counter
from pathlib import Path
from xml.etree import ElementTree as ET

here = Path(__file__).resolve().parent
base = here.parent
game = base / 'GWENT-0.9.24.3.432'
rng = random.Random(432)
factions = {2:'Monsters',4:'Nilfgaard',8:'Northern Realms',16:"Scoia'tael",32:'Skellige'}
personalities = {2:'Monster',4:'Nilfgaard',8:'NorthernRealms',16:"Scoia'tael",32:'Skellige'}
with zipfile.ZipFile(game / 'Gwent_Data/StreamingAssets/data_definitions') as z:
    assert z.read('Info').startswith(b'432')
    rows = csv.reader(io.StringIO(z.read('Localization/en_us.csv').decode()), delimiter=';')
    loc = {r[1]:r[2] for r in rows if len(r)>2}
    cards = {int(x.get('Id')):x for x in ET.fromstring(z.read('Templates.xml'))
             if x.get('Availability')=='1' and x.findtext('Kind')=='1'}
    ai = {x.get('Name') for x in ET.fromstring(z.read('Personalities.xml'))}
names = {i:loc[str(i)+'_name'] for i in cards}
lookup = {v:k for k,v in names.items()}
tier = {i:int(x.findtext('Tier')) for i,x in cards.items()}
side = {i:int(x.findtext('FactionId')) for i,x in cards.items()}
manifest = (game/'Gwent_Data/StreamingAssets/AssetBundles/vanityitems.manifest').read_text()
cosmetics = {}
for key in ('Avatar','Border','Title'):
    choices = sorted({int(i) for i in re.findall(r'/'+key+r'_(\d+)\.asset',manifest) if int(i)})
    cosmetics[key] = choices
    rng.shuffle(choices)

first = 'Adel Alda Alrik Ansel Arlen Astrid Berit Bjarne Branwen Bryn Caden Ceryn Corin Dagna Darian Elva Eryk Esme Falk Fenna Garrick Greta Haldor Hedda Ingrid Irma Ivar Jarek Jora Kellan Leif Liese Lothar Lyra Marek Mira Nessa Olin Orla Petra Rikke Rowan Soren Talia Thane Torin Ulrik Vera Viggo Yrsa'.split()
last = 'Alder Ashford Blackfen Bracken Coldwater Crowhill Dunford Eastmere Frostvale Greywood Harth Highmoor Ironwood Kestrel Lowen Nightjar Oakley Redbrook Reed Rook Stonehill Thorne Vale Westfall Wintermere'.split()
handles = [f'{a} {b}' for a in first for b in last if len(a+b)<=15]
rng.shuffle(handles)
plans = ['Pressure','Carryover','Patience','Tempo','Counterplay']
tools = {
 2:"Alzur's Thunder,First Light,Dimeritium Shackles,Swallow,Lacerate,Reconnaissance,Thunderbolt,Rock Barrage",
 4:"Roach,Cleaver,Dorregaray of Vole,Myrgtabrakke,Marching Orders,Decoy,Dimeritium Bomb,Manticore Venom,Cyprian Wiley,Artefact Compression,Dudu,Merigold's Hailstorm",
 8:"Geralt: Igni,Triss Merigold,Geralt of Rivia,Royal Decree,Muzzle,Geralt: Aard,Geralt: Professional,Aguara,Ciri,Dandelion: Poet"}
support = {2:'Drowner,Fiend,Wyvern,Archgriffin',4:'Vicovaro Medic,Alba Armored Cavalry,Slave Hunter,Rot Tosser',
           8:'Aedirnian Mauler,Temerian Drummer,Kaedweni Sergeant,Tridam Infantry',
           16:'Vrihedd Brigade,Dol Blathanna Archer,Dwarven Skirmisher,Hawker Healer',
           32:'Savage Bear,An Craite Warrior,Heymaey Flaminica,An Craite Whaler'}

def ids(text):
    return [lookup[n] for n in text.split(',')]

def deal(f, packages, rank):
    # First two bronzes are the payoff and enabler. Keep both even for beginners.
    b,s,g = packages
    bronze = b[:2]*2 + b[2:]
    extra = [b[0],b[1],b[2],b[3],b[4],b[2],b[3],b[4]]
    bronze += extra[:(rank-1)*8//20]
    silver = s[:1+(rank-1)*4//20]
    if 'Botchling' in [names[i] for i in silver] and lookup['Lubberkin'] not in silver:
        silver[-1] = lookup['Margarita of Aretuza']
    gold = g[:1+(rank-1)*2//20]
    deck = []
    for t,core,limit,package in [(2,bronze,15,b),(4,silver,6,s),(8,gold,4,g)]:
        pool = ids(tools[t])
        if t==2:
            pool += ids(support[f])
        pool = [i for i in pool if i not in package and i not in core]
        deck.extend(core + rng.sample(pool,limit-len(core)))
    return deck

# Seven cross-faction finishers. The first silver and gold are always present.
motifs = {
    'scorch':("Rock Barrage,Alzur's Thunder","Scorch,Myrgtabrakke","Villentretenmerth,Geralt: Igni","Line up the highest enemies before burning them."),
    'feast':("Golden Froth,Thunderbolt","Germain Piquant,Commander's Horn","Yennefer,Triss: Butterflies","Fill a row before spending the wide boosts."),
    'ward':("Adrenaline Rush,Swallow","Olgierd von Everec,Mandrake","Ciri,Renew","Keep value through a pass or a lost round."),
    'storm':("Torrential Rain,Lacerate","Skellige Storm,Dragon's Dream","Ragh Nar Roog,Geralt: Aard","Stack weather damage before punishing a crowded row."),
    'twins':("Reconnaissance,Swallow","Operator,Summoning Circle","Renew,Dandelion: Poet","Copy an engine or replay a key unit across rounds."),
    'mimic':("Doppler,Dimeritium Shackles","Garrison,Dudu","Avallac'h: Sage,Hanmarvyn's Dream","Use opposing units as a second source of finishers."),
    'sacrifice':("Alzur's Thunder,Bloodcurdling Roar","Iris von Everec,Prize-Winning Cow","Yennefer,Geralt: Aard","Destroy the spy for a wide boost or turn the cow into a Chort.")
}

def unique(seq):
    return list(dict.fromkeys(seq))

def assemble(f, packages, rank, bias):
    b,s,g=packages
    special = bias in ('singleton','nova')
    if special:
        pool = unique(ids(support[f])+ids(tools[2])+ids("First Light,Mardroeme,Mahakam Ale,Petri's Philter,Golden Froth,Mastercrafted Spear"))
        units = [i for i in cards if side[i]==f and tier[i]==2 and cards[i].findtext('Type')=='4'
                 and i not in ids('Siren,Wild Hunt Hound,Viper Witcher,Dwarven Agitator,Aretuza Adept')]
        if bias=='singleton':
            fillers = [i for i in unique(pool+units) if i not in b]
            bronze = b+rng.sample(fillers,15-len(b))
        else:
            bronze = 2*(b+rng.sample([i for i in pool if i not in b],8-len(b)))
    else:
        bronze = b+b[:2]
        bronze += (b[2:]+b)[:(15-len(bronze))*(rank-1)//20]
        fillers = [i for i in unique(ids(support[f])+ids(tools[2])) if i not in b]
        bronze += rng.sample(fillers,15-len(bronze))
    silver=s[:3+(rank-1)*2//20]
    gold=g[:2+(rank-1)//20]
    for t,group,limit,package in [(4,silver,6,s),(8,gold,3 if bias=='nova' else 4,g)]:
        group += rng.sample([i for i in ids(tools[t]) if i not in package],limit-len(group))
    return bronze+silver+gold

def themes():
    by_side = {f:[] for f in factions}
    for line in (here/'packages.txt').read_text(encoding='utf-8-sig').splitlines()[1:]:
        f,key,leader,b,s,g,bias=line.split('|')
        record=(int(f),key,int(leader),list(map(ids,(b,s,g))),bias)
        by_side[int(f)].append(record)
        yield (*record,key)
    for line in (here/'hybrids.txt').read_text(encoding='utf-8-sig').splitlines()[1:]:
        side_id,a,second,key=line.split(' ',3)
        group=by_side[int(side_id)]
        f,primary,leader,(b,s,g),bias=group[int(a)]
        if second.isdigit():
            _,other,_,(b2,s2,g2),_=group[int(second)]
            opening,finish=timing[other]
            plan=primary+' + '+other
        else:
            bronzes,silvers,golds,idea=motifs[second]
            b2,s2,g2=map(ids,(bronzes,silvers,golds))
            opening,finish=[],[s2[0],g2[0]]
            plan=primary+'. '+idea
        # Both packages contribute a complete opening and a payoff.
        blend=unique(b[:3]+b2[:3]+b[3:])[:6]
        if lookup['Dwarven Agitator'] in blend: assert lookup['Mahakam Marauder'] in blend
        silver=unique([s2[0],s[0],s2[1],s[1],s[2]]+s2+s)[:5]
        gold=unique([g2[0],g[0],g2[1]]+g+g2)[:3]
        # Avoid incomplete pairs in low-rank variants.
        silver=[i for i in silver if names[i] not in ('Botchling','Lubberkin')]
        silver=unique(silver+ids('Margarita of Aretuza' if f==8 else 'Roach')+ids('Dudu'))[:5]
        if lookup['John Natalis'] in gold and lookup['Reinforcements'] not in silver[:3]:
            silver=unique([silver[0],lookup['Reinforcements']]+silver[1:])[:5]
        if lookup['Isengrim Faoiltiarna'] in gold and lookup['Toruviel'] not in silver[:3]:
            silver=unique([silver[0],lookup['Toruviel']]+silver[1:])[:5]
        timing[key]=(unique(timing[primary][0]+opening),unique(timing[primary][1]+finish))
        yield f,key,leader,[blend,silver,gold],bias,plan

def validate(f,leader,deck):
    assert side[leader]==f and tier[leader]==1
    nova=lookup['Ciri: Nova'] in deck
    assert Counter(tier[i] for i in deck)=={2:15+int(nova),4:6,8:4-int(nova)}
    if nova: assert all(n==2 for i,n in Counter(deck).items() if tier[i]==2)
    if lookup["Shupe's Day Off"] in deck: assert len(set(deck))==25
    for group in [('Whispess','Weavess','Brewess'),('Eskel','Lambert','Vesemir')]:
        assert sum(lookup[k] in deck for k in group) in (0,3)
    assert all(side[i] in (1,f) and n<=(3 if tier[i]==2 else 1) for i,n in Counter(deck).items())
    assert (lookup["Botchling"] in deck)==(lookup["Lubberkin"] in deck)
    for payoff,required in [('Wild Hunt Hound','Biting Frost'),('Siren','Moonlight'),
                            ('John Natalis','Reinforcements'),('Isengrim Faoiltiarna','Toruviel'),
                            ('Viper Witcher','Ointment'),('Dwarven Agitator','Mahakam Marauder')]:
        assert lookup[payoff] not in deck or lookup[required] in deck
    assert sum(cards[i].findtext('Type')=='4' for i in deck)>=6

timing = {}
for line in (here/'timing.txt').read_text(encoding='utf-8-sig').splitlines():
    key, early, late = line.split('|')
    timing[key] = ids(early), ids(late)
extra = 'Aster Astridra Beck Beren Brisa Caius Cassia Cedric Corvin Dahlia Dain Davin Edric Eira Elin Emer Emrik Finn Freya Garran Gwen Hagen Hilda Iona Isen Janek Kaia Lark Lenora Lev Livia Lys Maren Merek Nadja Nils Nira Orin Osric Petrae Quinn Ragna Remi Renna Rhys Rune Selma Silas Siv Sten Tove Tyra Ulla Valen Veraine Vigdis Willa Ylva Zora'.split()
surnames=last+' Bay Bell Birch Blain Brine Brook Crow Dusk Elm Falk Finch Ford Gale Green Grey Hall Holt Horn Hunt Keld Lake Lark Marsh Moor Moss Ness Oak Pike Pond Rain Ridge River Rowan Shaw Snow Steel Thorn Tide Valeen Valeck Ward Wolf Wood Wren Yew'.split()
new_names = [f'{a} {b}' for a in extra for b in surnames if len(a+b)<=15]
random.Random(433).shuffle(new_names)
kinds = ['Opportunist','Planner','Bluffer','Conserver','Brawler','Gambler','Closer','Tactician','Builder','Raider']
paces = ['Brisk','Steady','Deliberate','Variable']
divisions = ['Recruit','Apprentice','Adept','Veteran','Expert','Elite','Champion','Master','Grandmaster']
profiles = []
seen = set()
designs=[]
catalog=list(themes())
for ix,(f,theme,leader,packages,bias,concept) in enumerate(catalog*2):
    index=ix%200
    if ix==200:
        rename(profiles)
        handles=[str(i) for i in range(5000)]
    size=50 if index<20 else 25 if index<60 else 21+int((index-60)%28<12)
    if ix<200: designs.append((theme,factions[f],names[leader],concept,2*size,*[', '.join(names[i] for i in pack) for pack in packages]))
    for j in range(size):
        if ix==20 and j==0: handles = new_names
        rank = 1+(j*21+index%5*4)//size
        for attempt in range(500):
            deck = deal(f,packages,rank) if index<20 else assemble(f,packages,rank,bias)
            if sum(cards[i].findtext('Type')=='4' for i in deck)<6: continue
            signature = tuple(sorted(deck))
            if signature not in seen:
                break
        else:
            raise ValueError(theme)
        seen.add(signature)
        try: validate(f,leader,deck)
        except AssertionError: print(theme,[names[i] for i in deck]);raise
        k = len(profiles)
        plan = plans[(j+index+ix//200)%len(plans)]
        persona = 'p_'+personalities[f]+'_Practice'
        if theme=='Moon pack': persona='p_Monsters_Practice_Moonlight'
        if theme=='Elf muster': persona="p_Scoia'tael_Practice_Elf"
        assert persona in ai
        early, late = timing[theme]
        active = lambda group: [i for i in group if i in deck]
        early,late = active(early), active(late)
        if not early: early = active(packages[0])[:1]
        if not late: late = active(packages[2])[:1]
        # A card may be an opener in one package and a payoff in the other.
        overlap=set(early)&set(late)
        for card in sorted(overlap):
            if len(late)>1: late.remove(card)
            elif len(early)>1: early.remove(card)
        assert early and late and not set(early)&set(late),theme
        profile = dict(id=k+1,name=handles.pop(),rank=rank,level=min(100,rank*4+rng.randint(1,16)),
            faction=factions[f],side=f,leader=leader,cards=deck,theme=theme,plan=plan,bias=bias,persona=persona,
            difficulty='Easy' if rank<=6 else 'Normal' if rank<=14 else 'Hard',
            early=early,late=late,depth=1 if rank<=6 else 2 if rank<=14 else 3,
            seconds=round(1+rank*.1,1),
            lead=8+plans.index(plan)%2+rng.randrange(5)+(3 if plan=='Pressure' else 0),
            deficit=7+rng.randrange(6)+(4 if plan=='Pressure' else 0),
            hand=round(rng.uniform(1.1,1.7)+(0.65 if plan=='Patience' else 0),3),
            core=sum(i in bset for bset in packages for i in deck))
        # Per-ID streams keep the existing 1,000 decks and names stable.
        traits = random.Random(78431+k)
        division = sum(rank>=cut for cut in [3,6,9,12,15,18,20,21])
        pace = traits.randrange(len(paces))
        base_time = 0.95 + 0.084*rank + [-0.32,0,0.58,0.12][pace]
        profile.update(division=divisions[division], trait=traits.choice(kinds), pace=paces[pace],
                       risk=round(traits.uniform(0.15,0.96),3), seconds=round(base_time+traits.uniform(-0.14,0.14),2),
                       depth=1 if rank<=5 else 2 if rank<=13 else 3 if rank<=19 else 4,
                       rating=1000+(rank-1)*100+traits.randrange(100))
        for key,opts in cosmetics.items():
            profile[key.lower()]=opts[k%len(opts)]
        profiles.append(profile)
rename(profiles,True)
regional(profiles)
# A vanity definition ships for 40160, but this client renders it as a white square.
used = {(p['avatar'],p['border'],p['title']) for p in profiles}
for p in profiles:
    if p['avatar']==40160:
        p['avatar']=next(a for a in [46002,*cosmetics['Avatar']] if (a,p['border'],p['title']) not in used)
        used.add((p['avatar'],p['border'],p['title']))
styles = [p.pop('style') for p in profiles]
assert len(profiles)==len(seen)==len({p['name'] for p in profiles})==10000
assert len({(p['avatar'],p['border'],p['title']) for p in profiles})==10000
assert set(Counter(p['faction'] for p in profiles).values())=={2000}
assert len({(p['trait'],p['plan'],p['risk'],p['pace'],p['seconds'],p['lead'],p['deficit']) for p in profiles})==10000
assert len({d[0] for d in designs})==len(set(d[5:] for d in designs))==200
assert all(len({p['rank'] for p in profiles if p['theme']==d[0]})==21 for d in designs)
with (here/'Archetypes.csv').open('w',encoding='utf-8-sig',newline='') as stream:
    writer=csv.writer(stream)
    writer.writerow(['Theme','Faction','Leader','Concept','Opponents','Bronzes','Silvers','Golds'])
    writer.writerows(designs)
assert len({p['rank'] for p in profiles})==21
for rank in range(1,22):
    group = [p for p in profiles if p['rank']==rank]
    assert group and len({p['seconds'] for p in group})>20
out = game/'UserData'/'Rivals'
out.mkdir(parents=True,exist_ok=True)
(out/'roster.json').write_text(json.dumps(profiles,ensure_ascii=False),encoding='utf-8')
(out/'draft.json').write_text(json.dumps([dict(id=i,name=names[i],side=side[i],tier=tier[i],power=int(cards[i].findtext('Power') or 0)) for i in sorted(cards)]),encoding='utf-8')
if not (out/'select.txt').exists():
    (out/'select.txt').write_text('random\n')
with (here/'Opponents.csv').open('w',encoding='utf-8-sig',newline='') as stream:
    writer = csv.writer(stream)
    keys = 'id name rank division level difficulty faction theme plan trait pace risk rating avatar border title depth seconds core'.split()
    writer.writerow(keys+['name style','taunts','leader','deck','opening priorities','late priorities'])
    for x,style in zip(profiles,styles):
        n=(x['id']*37+13)%100
        loud=x['trait'] in ('Bluffer','Brawler','Raider')
        voice='Silent' if n<22 else 'Occasional' if n<(43 if loud else 65) else 'Regular' if n<(75 if loud else 95) else 'Frequent'
        writer.writerow([x[k] for k in keys]+[style,voice,names[x['leader']],', '.join(f'{n}x {names[i]}' for i,n in Counter(x['cards']).items()),
            ', '.join(names[i] for i in x['early']),', '.join(names[i] for i in x['late'])])

