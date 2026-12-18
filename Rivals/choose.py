"""Choose a Practice opponent without changing the player's account or deck."""
import csv
import json
from pathlib import Path

base = Path(__file__).resolve().parent
settings = base.parent / 'GWENT-0.9.24.3.432/UserData/Rivals/select.txt'


def main():
    with (base/'Opponents.csv').open(encoding='utf-8-sig') as stream:
        rows = list(csv.DictReader(stream))
    season=settings.with_name('season.json')
    if season.exists():
        scores=json.loads(season.read_text(encoding='utf-8-sig'))['score']
        divisions={r['rank']:r['division'] for r in rows}
        for r in rows:
            rating=scores[int(r['id'])-1]
            rank=1+(rating-1000)//100
            r.update(rating=str(rating),rank=str(rank),division=divisions[str(rank)],
                     difficulty='Easy' if rank<=6 else 'Normal' if rank<=14 else 'Hard')
    choices = {'random': 'random', 'off': 'off'}
    for row in rows:
        for field in ('id','name','plan','theme','difficulty','faction','division','pace','trait'):
            choices[row[field].casefold()] = row[field]
        choices['rank '+row['rank']] = 'rank '+row['rank']
    print('GWENT Beta    Practice Rivals\n')
    print('Current selection   ', settings.read_text().strip())
    print('Choose an ID (1-10000), full name, rank 1-21, Easy, Normal or Hard.')
    print('Use random for all opponents or off for the previous Practice AI.')
    print('Type a faction, deck theme or playstyle to draw from a smaller pool.\n')
    print("Divisions    Recruit / Apprentice / Adept / Veteran / Expert / Elite / Champion / Master / Grandmaster")
    print("Try   find Skellige Grandmaster   or   themes Monsters   or   find Frequent")
    while True:
        value = input('Next Practice match (Enter to cancel) > ').strip().casefold()
        if not value:
            return
        if value.startswith('themes'):
            keyword=value[6:].strip()
            for theme in dict.fromkeys(r['theme'] for r in rows if keyword in r['faction'].casefold()):
                print(theme)
            continue
        if value.startswith('find '):
            terms=value[5:].split()
            matches=[r for r in rows if all(t in ' '.join(r.values()).casefold() for t in terms)]
            for r in matches[:25]:
                print(f"{r['id']:5}  {r['name']:16} {r['division']:12} {r['theme']:23} {r['trait']} {r['taunts']}")
            print(f"Showing {min(25,len(matches))} of {len(matches)}. Type an ID to select.")
            continue
        if value not in choices:
            print('No match. Use one of the options above.')
            continue
        match = next((r for r in rows if value in (r['id'],r['name'].casefold())),None)
        if match:
            print(f"#{match['id']} {match['name']}   Rank {match['rank']}   Level {match['level']}   {match['difficulty']}")
            print(match['faction'], '/', match['theme'], '/', match['plan'])
            print(match['division'],match['trait'],match['pace'], match['seconds'],'seconds base')
            print('Taunts',match['taunts'],'   Rating',match['rating'])
            print('Leader   ',match['leader'])
            print(match['deck'])
        temp=settings.with_suffix('.tmp')
        temp.write_text(choices[value]+'\n',encoding='utf-8')
        temp.replace(settings)
        print('Saved. The selection stays active until changed.')
        return


if __name__=='__main__':
    main()

