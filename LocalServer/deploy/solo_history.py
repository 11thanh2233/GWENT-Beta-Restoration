"""Build the Solo profile from finished matches and the local ranked ladder."""
import json
from pathlib import Path
import re
from threading import Lock

RIVALS = Path(__file__).resolve().parents[2]/'GWENT-0.9.24.3.432/UserData/Rivals'
LOGS = Path.home()/'AppData/LocalLow/CDProjektRED/Gwent'
FACTIONS = {'Monsters':'Monster', 'Nilfgaard':'Nilfgaard',
            'NorthernRealms':'NorthernKingdom', 'Scoiatael':'Scoiatael', 'Skellige':'Skellige'}
_lock = Lock()
_scanned = {}


def matches(path, display_name="Solo"):
    start = faction = opponent = None
    with path.open(encoding='utf-8-sig', errors='replace') as stream:
        for line in stream:
            if 'Applying action [' not in line:
                continue
            if 'SetupPlayerAction [Player: P1,' in line:
                start = line[:12] if any(f'Vanity: Name: {name}, Title:' in line for name in ('Solo',display_name)) else None
                faction = opponent = None
            elif start and 'SetupPlayerAction [Player: P2,' in line:
                opponent = line.partition('Vanity: Name: ')[2].partition(', Title:')[0]
            elif start and 'SetupPlayerDeckAction [Player: 0,' in line:
                faction = FACTIONS.get(line.partition('[(')[2].partition(')')[0])
            elif start and 'EndGameAction [' in line:
                end = re.search(r'Winner: (\w+), Reason: (Normal|PlayerForfeit)\]', line)
                if end and faction and opponent:
                    key = path.name[12:20]+'T'+start
                    yield key, dict(opponent=opponent, faction=faction, finished=line[:12],
                                    result={'P1':'Win','P2':'Loss'}.get(end[1],'Draw'), reason=end[2])
                start = None


def elite_items(folder=RIVALS):
    try:
        mask = json.loads((folder/'season.json').read_text(encoding='utf-8-sig')).get('eliteMask',0)
    except (OSError,ValueError):
        return []
    try:
        count = len(set(json.loads((folder/'journal.json').read_text(encoding='utf-8-sig')).get('tales',[])))
    except (OSError,ValueError,TypeError):
        count = 0
    return [dict(id=29811+i,category='Title') for i,n in enumerate((1,7,34,100,218)) if count>=n] + [dict(id=base+i,category=kind)
            for i in range(5) if mask & (1 << i)
            for base,kind in ((49801,'Avatar'),(39801,'Border'),(29801,'Title'))]


def ranks(folder):
    ladder = folder/'ladder.json'
    current = json.loads(ladder.read_text(encoding='utf-8-sig'))['rating'] if ladder.exists() else 1300
    peak = current
    history = folder/'history.tsv'
    if history.exists():
        for row in history.read_text(encoding='utf-8-sig').splitlines():
            fields = row.split('\t')
            if len(fields)==7 and fields[6].isdigit() and fields[5].lstrip('+-').isdigit():
                after = int(fields[6])
                peak = max(peak, after, after-int(fields[5]))
    return tuple(max(1,min(21,1+(rating-1000)//100)) for rating in (current,peak))


def profile(folder=RIVALS, logs=LOGS):
    with _lock:
        archive = folder/'solo-matches.json'
        records = json.loads(archive.read_text(encoding='utf-8')) if archive.exists() else {}
        name_file = folder/'display-name.txt'
        display_name = name_file.read_text(encoding='utf-8-sig').strip() if name_file.is_file() else 'Solo'
        scanned = {}
        old_count = len(records)
        for path in sorted(logs.glob('GwentClient-*.log')):
            try:
                stamp = path.stat().st_mtime_ns
                if archive.exists() and _scanned.get((archive,path)) == stamp:
                    continue
                for key, match in matches(path,display_name):
                    records.setdefault(key,match)
                scanned[archive,path] = stamp
            except OSError:
                continue
        if len(records)!=old_count:
            tmp = archive.with_suffix('.tmp')
            tmp.write_text(json.dumps(records,indent=2,sort_keys=True),encoding='utf-8')
            tmp.replace(archive)
        _scanned.update(scanned)
        wins = dict.fromkeys(FACTIONS.values(),0)
        for record in records.values():
            if record['result']=='Win':
                wins[record['faction']] += 1
        current,peak = ranks(folder)
        return wins, current, peak


if __name__ == '__main__':
    print(profile())
