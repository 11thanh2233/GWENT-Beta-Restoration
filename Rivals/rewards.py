"""Credit completed Solo Arena contracts once when the game is closed."""
import json
import sqlite3
from contextlib import closing
from pathlib import Path


def claim(database, contracts):
    if not contracts.is_dir():
        return 0
    results = {}
    for path in contracts.glob('*.json'):
        if not path.stem.isdecimal():
            continue
        run = json.loads(path.read_text(encoding='utf-8-sig'))
        if (str(run['seed']) == path.stem and len(run['picks']) == 27
                and 0 <= run['wins'] <= 9 and 0 <= run['losses'] <= 3
                and (run['wins'] == 9 or run['losses'] == 3)):
            results[path.stem] = 20 * run['wins'] + max(0, min(360, run.get('bonus', 0)))
    if not results:
        return 0
    with closing(sqlite3.connect(database.as_uri()+'?mode=rw',uri=True)) as db, db:
        db.execute('BEGIN IMMEDIATE')
        uid, raw = db.execute("SELECT id,data FROM users WHERE username='Solo'").fetchone()
        save = json.loads(raw)
        claimed = save.setdefault('solo_arena_claims', [])
        fresh = results.keys() - set(claimed)
        if fresh:
            ore = next(c for c in save['currencies'] if c['currency']['id'] == 1)
            ore['amount'] += sum(results[key] for key in fresh)
            inventory = save['inventory']
            inventory['1'] = inventory.get('1', 0) + len(fresh)
            claimed.extend(sorted(fresh))
            db.execute('UPDATE users SET data=? WHERE id=?', (json.dumps(save),uid))
    return len(fresh)


if __name__ == '__main__':
    root = Path(__file__).resolve().parents[1]
    count = claim(root/'LocalServer/deploy/data/gwent.db',
                  root/'GWENT-0.9.24.3.432/UserData/Rivals/contracts')
    if count:
        print(f'Credited {count} completed Solo Arena contracts.')
