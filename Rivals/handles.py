"""Stable display names for the Solo roster. Independent of deck generation."""
import random
import string


def rename(profiles, second=False):
    rng = random.Random(914432+second)
    pick = rng.choice
    keep = [p for p in profiles if p['id'] <= 1000 or p['id'] in (1505, 2245, 4611)]
    if second: keep = profiles[:5000]
    used = {p['name'].casefold() for p in keep}
    targets = [p for p in profiles if p['name'].casefold() not in used]
    rng.shuffle(targets)

    def assign(name, style):
        if len(name) > 16 or name.casefold() in used:
            return False
        used.add(name.casefold())
        p = targets.pop()
        p['name'] = name
        p['style'] = style
        return True

    for p in keep:
        if not second: p['style'] = 'Classic'
    for name in (
        'MomSaidPass|OneMoreKeg|my cat passed|RowFullOfBees|i ate the spy|'
        'ForkliftMage|defeat screen|GrandmaOnLAN|ctrl alt bleed|MyOtherDeck|'
        'TwoLeftBoots|KegWithLegs|NotMyTurn|let him cook|a single pea|'
        'I_Drew_Roach|my bad bro|PanicMulligan|TheFourthCrone|VATonSpies|'
        'CantReadCards|DontWakeDad|SirRender|WHY_IS_IT_FOG|ToastWithWiFi|'
        'just one point|esc key broken|fridge noises|GooseInCourt|NoGoldNoCry|'
        'WishIHadWeather|TacticalNap|CardboardCEO|FishWithAPlan|LordOfThePings|'
        'unpaid intern|BaitedByBread|SoggySleeves|RNGesusAFK|math was off|'
        'the last onion|wait i had that|DadsOldMouse|PigeonLawyer|404DeckNotFound|'
        'ThreeKegsDeep|SkipTheTutorial|queue for soup|gg wrong deck|DecksAndTaxes'
    ).split('|'):
        if not second and not assign(name, 'Joke'): raise ValueError(name)

    def batch(style, count, make):
        if second and style != 'Random': count = int(count*1.23)
        for _ in range(count * 30):
            if assign(make(), style):
                count -= 1
                if not count:
                    return
        raise ValueError(style)

    def pair(style, count, left, right, format_name=lambda a,b: a+b):
        a, b = left.split(), right.split()
        if second:
            additions = {
                'Gwent':'Bard Runes Axemen Siege Sword Thunder Dagon Shupe Hail Meteor Toad Res Sacrifice Crab',
                'Roleplay':'Prince Dame Mayor Brother Elder Archduke Mother Uncle Admiral Pirate',
                'Chat':'stop lost outta got more give send stealing eat forgot miss love like hate cancel',
                'Gamer':'Arcade Prime Omega Shade Valor Meta Beta Solo Volt Clutch Flash Frag',
                'Everyday':'Long Nam Quang Ngan Thao Ly Trang Anh Van Andy Amelia Chloe Chris Mateo',
                'Poetic':'Tidal Winding Ivory Mossy Fallen River Plum Gold Hazel Lilac Starry',
                'Absurd':'Grumpy Salty Giant Taxable Spinning Secret Raging Unholy Local Medieval Fuzzy',
                'Alias':'vor ner lok ey tal sy vai mor dev chi nam tao'
            }
            a += additions[style].split()
        batch(style, count, lambda: format_name(pick(a), pick(b)))

    pair('Gamer', 650,
         'Void Ash Pixel Nova Venom Flux Titan Rogue Ghost Neon Lunar Night Rift Ember Zero Arctic Sonic Apex Hex Frost Echo Warp Wolf Arc Bolt Acid Viper Pulse Shade Swift Ultra Solar Iron Rush Razor Storm Cyber',
         'Shot Fade Clutch Fang Drift Core Strike Blink Lock Byte Ninja Rift Ace Wolf King Dash Scope Reaper Blade Breaker Shard Rush Wave Spark Vex Hawk Crush Mode Trick Shift Burst GG Plays',
         lambda a,b: pick([a+b, a+'_'+b, 'x'+a+b+'x', (a+b).lower(), a+b+str(rng.randrange(2,100)), (a+b).translate(str.maketrans("aeio","4310"))]))
    pair('Everyday', 420,
         'Sam Hana Minh Tomas Luis Emma Alex Jae Khoa Niko Nia An Linh Mia Liam Luca Lena Sofia Jade Theo Iris Deniz Hugo Duy Max Mila Nora Kai Omar Nick Eva June Jake Ben Zoe Ana Jin Eli Ryan Tara Kai Mai',
         'Tran Park Kim Silva Ruiz Chen Bell Nguyen Santos Ortiz Li Taylor Wang Pham Zhang Garcia Costa Le Singh Reed Rossi King Khan Scott Lin Vu Smith Lee Adams Cruz Vo Klein Lam Patel',
         lambda a,b: pick([a+' '+b, a+' '+b, (a+'_'+b).lower(), a+b[0]+str(rng.randrange(10,100))]))
    pair('Absurd', 520,
         'Angry Turbo Tiny Cosmic Spicy Nervous Bald Evil Legal Atomic Screaming Confused Velvet Feral Crispy Cursed Giant Sneaky Salty Damp Sleepy Unpaid Radioactive Dizzy Flying Haunted Suspicious Frozen Loud Invisible Royal Disco',
         'Turnip Toaster Spoon Fridge Potato Duck Onion Cactus Noodle Sock Llama Goose Biscuit Clam Pigeon Yeti Otter Pickle Pancake Slipper Tofu Waffle Fish Egg Gnome Banana Dentist Goblin Hamster Mop Teapot',
         lambda a,b: pick([a+b, a+b, (a+' '+b).lower(), a+'_'+b]))
    pair('Gwent', 410,
         'Keg Roach Scorch Spy Fog Frost Mill Tempo Round3 LastCard Topdeck Nekker Morkvarg Weather Pass Trio Bronze Gold Silver Reveal Mulligan Biting Longship Swarm Consume Dwarf Elf Ciri Axeman DryPass',
         'Enjoyer Main Dealer Hoarder Hunter Panic Bandit Buff Tax King Queen Addict Fan Club Merchant Thief Wizard Panic Master Only Pls Debt Victim Again Mage Expert Enjoyer Bot Collector')
    pair('Poetic', 450,
         'Glass Pale Sun Hollow Red Dusk Moon Rain Moss North Raven Copper Velvet Wild Paper Ash Winter Stone Salt Cloud Silver Smoke Black Star Pine Opal Bone Indigo Rust Ice Drift Deep Fox',
         'Harbor Orchard Thread Tide Vale Crown Song Bloom Warden Thistle Atlas Moth Arrow Thorn Hush Shiver Wisp Grove Clock Finch Echo Bell Lantern Rain Hound Bloom Lily Vow Ink Sea Raven Lake Fern')
    pair('Roleplay', 300,
         'Sir Lady Baron Duke Count Aunt Captain King Lord Queen Major Saint Coach Mister Dr Uncle Papa Miss Admiral Chef Master Agent Professor Grandpa',
         'Crumbs Pancake Soup Waffles Mug Biscuit Toast Fumble Noodles Bacon Pudding Beans Pickles Button Snail Chaos Bonk Duck Socks Shrimp Cheese Pebble Mustard Bubbles Squid Gravy Pebbles Goose Eggs Muffin Squash',
         lambda a,b: a+' '+b)
    pair('Chat', 330,
         'pls need send more less no free why who stole where is ban buff nerf bring save oops only all stop rip sorry about gg ez',
         'coffee snacks luck cards wifi draws points rain soup spies sleep homework gold kegs tempo bread cats wins coins lag math cake frost turns fog tea rats memes',
         lambda a,b: a+pick([' ','_'])+b)
    pair('Alias', 480,
         'za vi or kai ren mi fro nu ka sol shi ra dar eri lo ash zen noi xi lum tor al os syl ve dri ny ta dra ru sa qu jo me zyn',
         'va rin x ar is to lo zen ka nix en ri mor ion ra rus ian ax eri ko umi na shi yan da or van vi tus el vin oki',
         lambda a,b: pick([a+b, (a+b).capitalize(), a+b+str(rng.randrange(10,1000)), (a+b).upper()]))
    batch('Random', len(targets), lambda: pick(string.ascii_letters)+''.join(
        rng.choices(string.ascii_letters+string.digits+'_', k=rng.randrange(3,10))))
    assert not targets and len(used)==len(profiles)



def regional(profiles):
    # Keep in sync with Region() in Native.cs.
    palettes = [
        ('Lukas Elin Jan Zofia Bram Ewa Niko Jules Ada Marco Emil Alva Petra Matej', 'Novak Rossi Kowal Nilsson Dubois Klein Nowak Silva Weber Hansen', 'Riga Alpine Vistula Fjord Pierogi Praha Rhine Baltic Lyon Wawel Raven Nord'),
        ('Miles Zoe Eli Jace Nora Avery Cam Jules Andre Devin Wyatt Hailey Jordan Kit', 'Hayes Price Chen Walker Morgan Roy Bell Jones Nguyen Cole', 'Maple Bayou Yukon Bison Poutine Moose Bronx Delta Rockies Austin Tahoe Taco'),
        ('Linh Minh An Bao Yuna Riku Haru Jia Kai Arjun Riya Joon Sana Wei', 'Tran Le Vu Kim Park Tan Sato Nguyen Patel Shah Lin Lim', 'Saigon Mekong Lotus Seoul Hanoi Tokyo Mumbai Udon Chai Rice Pho Panda'),
        ('Luna Joao Diego Vini Bia Sofia Leo Paz Thiago Luana Cami Ana Lucas Juan', 'Rojas Vargas Silva Lima Souza Torres Costa Diaz Reyes Ramos', 'Andes Pampa Condor Rio Mate Tango Selva Sol Lobo Onca Chuva Lima'),
        ('Arlo Ruby Tama Ava Jack Mia Liam Isla Noah Lachie Tui Ollie Hana Kai', 'Brown King Wilson Harris Martin Reed Taylor Young Clark Lee', 'Kiwi Sydney Wombat Koru Reef Tassie Perth Auckland Roo Gumtree Kea Surf'),
        ('Ama Kojo Amara Tunde Nadia Zuri Karim Ayo Nia Yara Omar Kofi Imani Musa', 'Diallo Mensah Hassan Kamau Okoro Bello Dube Njeri Adeyemi Ali', 'Accra Atlas Nile Lagos Cape Dune Dakar Nairobi Cairo Baobab Kora Zambezi')]
    rng=random.Random(43221)
    used={p['name'].casefold() for p in profiles}
    for p in profiles:
        if rng.random()>.63: continue
        first,last,local=[s.split() for s in palettes[p['id']%6]]
        for _ in range(100):
            a,b,c=map(rng.choice,(first,last,local))
            tail=rng.choice('GG Wolf Frost Keg Plays Spy Rush Noob Fog Fox Jam Mage AFK Roll Echo'.split())
            num=str(rng.randrange(10,1000))
            name=rng.choice([a+' '+b,a+b[0]+num,a+'_'+c,c+tail,c+num,tail+'_'+c,a+tail,c+'_'+a,b+num,c+'vs'+tail])
            name=rng.choice([name,name,name.lower(),name.upper()])
            if len(name)<=16 and name.casefold() not in used:
                used.add(name.casefold())
                p.update(name=name,style='Regional')
                break
