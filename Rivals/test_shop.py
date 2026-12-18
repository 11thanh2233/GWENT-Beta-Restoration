"""Run with python -B Rivals/test_shop.py from BetaOffline."""
import json
import sqlite3
import sys
import tempfile
from pathlib import Path
from rewards import claim

sys.path.insert(0, str(Path(__file__).resolve().parents[1]/'LocalServer/deploy'))
from solo_shop import catalogue, credit, purchase


def account():
    return dict(inventory={}, currencies=[dict(currency={'id':i}, amount=10000) for i in (1,2,3)])


def totals(data):
    return [data['inventory'].get('1',0)] + [c['amount'] for c in data['currencies']]


offers = catalogue()
assert len({p['id'] for p in offers}) == 15
for p in offers:
    data = account()
    cost = p['prices'][0]['price']
    order = dict(products=[dict(product_id=int(p['id']),count=2)], total_price=2*cost)
    purchase(data,order)
    expected = [0,10000-2*cost,10000,10000]
    for item in p['items']:
        expected[item['item_id'] if item['type']=='inventory_currency' else 0] += item['count']*2
    assert totals(data)==expected
    if p['category']['id']=='Gems':
        assert totals(data)[:3]==[0,10000,10000] and totals(data)[3]>10000
    order['total_price'] += 1
    try:
        purchase(data,order)
        raise AssertionError('Accepted a mismatched price')
    except ValueError:
        assert totals(data)==expected

with tempfile.TemporaryDirectory() as temp:
    root = Path(temp)
    journal = root/'journal.json'
    data = account()
    for amount in (55,55,75):
        journal.write_text(json.dumps(dict(earned=[0,amount,15,0])))
        credit(data,journal)
        assert totals(data)==[0,10000+amount,10015,10000]
    database = root/'save.db'
    db = sqlite3.connect(database)
    db.execute('CREATE TABLE users(id INTEGER,username TEXT,data TEXT)')
    db.execute('INSERT INTO users VALUES (1,"Solo",?)',(json.dumps(account()),))
    db.commit()
    (root/'42.json').write_text(json.dumps(dict(seed=42,wins=9,losses=0,picks=list(range(27)),bonus=360)))
    assert claim(database,root)==1 and claim(database,root)==0
    assert totals(json.loads(db.execute('SELECT data FROM users').fetchone()[0]))==[1,10540,10000,10000]
    db.close()
print('Shop quantities, invalid prices, journal and Arena credit passed.')
