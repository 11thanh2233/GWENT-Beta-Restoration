"""Run with python -B Rivals/test_history.py."""
from pathlib import Path
from tempfile import TemporaryDirectory
import json
import sys

sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'LocalServer/deploy'))
from solo_history import profile,FACTIONS,elite_items


def action(text):
    return '10:01:01.100 [Debug][1] [ActionManager] Applying action ['+text+']\n'


def match(faction, winner='P1', reason='Normal', player='Solo'):
    return (action(f'SetupPlayerAction [Player: P1, Vanity: Name: {player}, Title: A]')+
            action('SetupPlayerAction [Player: P2, Vanity: Name: Rival, Title: B]')+
            action(f'SetupPlayerDeckAction [Player: 0, [({faction}) Deck - Leader: test]]')+
            action(f'EndGameAction [Winner: {winner}, Reason: {reason}]'))


with TemporaryDirectory() as directory:
    root=Path(directory)
    assert elite_items(root)==[]
    for mask in range(32):
        (root/'season.json').write_text(json.dumps(dict(eliteMask=mask)))
        items=elite_items(root)
        assert len(set(x['id'] for x in items))==3*mask.bit_count()
    for n in (0,1,6,7,33,34,99,100,217,218):
        (root/'journal.json').write_text(json.dumps(dict(tales=list(range(n))*2)))
        assert len(elite_items(root))==15+sum(n>=i for i in (1,7,34,100,218))
    def read():
        return profile(root,root)
    for i,faction in enumerate(FACTIONS):
        (root/f'GwentClient-2026121{i}.1.log').write_text(match(faction))
    (root/'GwentClient-20261210.2.log').write_text(match('Monsters'))
    (root/'GwentClient-20261216.1.log').write_text(match('Skellige',player='Other'))
    (root/'GwentClient-20261217.1.log').write_text(match('Skellige','P2','PlayerForfeit'))
    last=root/'GwentClient-20261218.1.log'
    last.write_text(match('Nilfgaard').split('EndGameAction')[0])
    expected=dict.fromkeys(FACTIONS.values(),1)
    assert read()==read()==(expected,4,4)
    with last.open('a') as stream:
        stream.write('EndGameAction [Winner: P1, Reason: PlayerForfeit]]\n')
    expected['Nilfgaard']+=1
    assert read()==(expected,4,4)
    last.unlink()
    (root/'ladder.json').write_text(json.dumps(dict(rating=1222)))
    (root/'history.tsv').write_text('time\t1\tname\tdeck\tLoss\t-41\t1259\n')
    assert read()==(expected,3,4)
    (root/'ladder.json').write_text(json.dumps(dict(rating=1430)))
    assert read()==(expected,5,5)
    assert len(json.loads((root/'solo-matches.json').read_text()))==7
    (root/'display-name.txt').write_text('Test-17')
    (root/'GwentClient-20261219.1.log').write_text(match('Skellige',player='Test-17'))
    expected['Skellige']+=1
    assert read()==(expected,5,5)
print('Faction results, duplicates, incomplete matches, log rotation, isolation and ranks passed.')
