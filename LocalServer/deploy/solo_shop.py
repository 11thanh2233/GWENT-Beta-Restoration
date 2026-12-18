"""Local beta products. All prices are in in-game ore."""
from datetime import datetime, timezone
import json
from pathlib import Path

JOURNAL = Path(__file__).resolve().parents[2]/'GWENT-0.9.24.3.432/UserData/Rivals/journal.json'


def credit(data, path=JOURNAL):
    if not path.exists():
        return
    journal = json.loads(path.read_text(encoding='utf-8-sig'))
    paid = data.setdefault('solo_earned', [0]*4)
    for currency in data['currencies']:
        key = currency['currency']['id']
        if key in (1, 2, 3):
            delta = max(0, journal['earned'][key] - paid[key])
            currency['amount'] += delta
            paid[key] += delta


def catalogue():
    products = []
    def offer(pid, title, kegs, powder, scraps, cost):
        items = [{'item_id': key, 'count': amount, 'type': kind}
                 for key, amount, kind in [(1,kegs,'inventory_item'),(3,powder,'inventory_currency'),(2,scraps,'inventory_currency')] if amount]
        products.append(dict(id=str(pid), platform='GOG', consumable=True, image_url='',
            prices=[dict(currency='VIRTUAL', price=cost, display_price=str(cost) if cost else 'FREE',
                         available_from='2010-01-01T01:00:00+0000', available_to='2077-01-01T01:00:00+0000', type='normal')],
            translated_product_info=dict(language='en-US',name=title,description=title,category_name='Card Packs' if kegs else 'Powder'),
            items=items,category=dict(id='CardPacks' if kegs else 'Gems')))
    for i,(count,cost) in enumerate([(1,100),(3,275),(5,425),(10,800),(20,1500),(40,2800)]):
        offer(49085943257433578+i, f'{count} Card Keg'+('s' if i else ''),count,0,0,cost)
    for i,count in enumerate([400,800,1200,1600,3200,4800]):
        offer(317845682944953259+i, f'{count} Meteorite Powder',0,count,0,0)
    for i,(size,dust,scraps,price) in enumerate([(2,100,0,150),(4,0,200,325),(6,200,150,500)]):
        title=f'{size} kegs' + (f' + {dust} powder' if dust else '') + (f' + {scraps} scraps' if scraps else '')
        offer(49085943257433600+i,title,size,dust,scraps,price)
    return products


def purchase(data, body):
    offers = {p['id']:p for p in catalogue()}
    total = 0
    awards = {}
    if not body.get('products'):
        raise ValueError('Empty order')
    for line in body['products']:
        product = offers[str(line['product_id'])]
        count = int(line.get('count',1))
        if not 1 <= count <= 1000:
            raise ValueError('Invalid quantity')
        total += product['prices'][0]['price']*count
        for item in product['items']:
            key = item['item_id']
            awards[key] = awards.get(key,0)+count*item['count']
    balances = {c['currency']['id']:c for c in data['currencies']}
    if int(body['total_price']) != total or balances[1]['amount'] < total:
        raise ValueError('Invalid ore amount')
    balances[1]['amount'] -= total
    for key in (2,3):
        balances[key]['amount'] += awards.get(key,0)
    if 1 in awards:
        stock = data.setdefault('inventory',{})
        stock['1'] = stock.get('1',0)+awards[1]
    return total


def reward_season():
    start = datetime.now(timezone.utc).replace(day=1,hour=0,minute=0,second=0,microsecond=0)
    end = start.replace(year=start.year + (start.month == 12), month=start.month % 12 + 1)
    # The preview uses the displayed rank directly as a zero-based list index.
    ranks = [dict(id=i, name=f"Rank {i}", score_from=900+i*100 if i else 0,
                  score_to=999+i*100) for i in range(22)]
    return dict(id=1, name="Solo", ranking_type="standard",
        date_starts=start.isoformat(),date_ends=end.isoformat(),ranks=ranks)
