"""Draw original heraldry for the five private league prizes."""
from PIL import Image, ImageDraw, ImageColor
from pathlib import Path
from math import sin,cos,pi
import random
out=Path(__file__).resolve().parents[1]/'GWENT-0.9.24.3.432/UserData/Rivals/Elite'
out.mkdir(exist_ok=True)
sets=[('ffc454','a41a2d'),('ff8550','642134'),('b5e3ff','254782'),('79e5be','10483e'),('e7b77a','523521')]
preview=Image.new('RGB',(1000,200),'#161820')
for i,(metal,field) in enumerate(sets):
    rng=random.Random(i)
    gold=ImageColor.getrgb('#'+metal)
    base=ImageColor.getrgb('#'+field)
    def shade(rgb,k):return tuple(min(255,max(0,int(x*k))) for x in rgb)
    dark=(17,14,21)
    hi=shade(gold,1.5)
    mid=shade(gold,.57)
    def poly(points,fill,edge=dark,w=2):
        pts=[(x*4,y*4) for x,y in points]
        d.polygon(pts,fill)
        if edge:d.line(pts+[pts[0]],edge,4*w,joint='curve')
    def line(points,c,w=1):d.line([(x*4,y*4) for x,y in points],c,4*w,joint='curve')
    def jewel(x,y,r):
        poly([(x,y-r),(x+r*.73,y),(x,y+r),(x-r*.73,y)],shade(base,1.8),gold,1)
        poly([(x,y-r+2),(x,y+r-2),(x-r*.73+2,y)],base,None)
        line([(x-r*.43,y),(x,y-r*.65)],hi,1)
    def mirror(pts):return [(128-x,y) for x,y in pts]
    a=Image.new('RGBA',(512,512),dark)
    d=ImageDraw.Draw(a)
    for r in range(363,0,-1):
        d.ellipse((256-r,256-r,256+r,256+r),shade(base,1.6-r/245+rng.uniform(-.08,.08)))
    for j in range(32):
        t=j*pi/16
        poly([(64,64)]+[(64+100*cos(t+u),64+100*sin(t+u)) for u in (0,.085)],shade(base,.82),None)
    for r in [44,47]:
        d.ellipse(((64-r)*4,(64-r)*4,(64+r)*4,(64+r)*4),outline=mid,width=4)
    # Half silhouettes, mirrored on the central axis.
    shapes=[
      [(64,22),(77,55),(85,42),(83,30),(94,35),(88,62),(109,44),(95,84),(64,90)],
      [(64,33),(74,51),(111,19),(104,42),(85,55),(106,49),(95,65),(78,70),(92,75),(76,83),(64,106)],
      [(64,40),(82,45),(101,23),(96,57),(105,83),(91,75),(93,92),(76,83),(64,108)],
      [(64,24),(94,37),(100,59),(90,80),(75,77),(84,56),(76,47),(71,68),(64,76)],
      [(64,52),(80,57),(99,53),(91,66),(78,70),(74,91),(64,102)]]
    if i==4:
        for side in [mirror,lambda p:p]:
            for p in [[(75,61),(92,48),(102,25)],[(88,51),(82,28),(85,18)],[(99,33),(110,23)],[(84,38),(73,28)]]:
                line(side(p),dark,8);line(side(p),gold,4);line(side(p),hi)
    sh=shapes[i]
    poly(sh+mirror(sh)[::-1],gold)
    poly(sh,mid,None)
    for s in [sh,mirror(sh)]:line(s,hi,1)
    if i==0:
        poly([(33,76),(95,76),(91,91),(37,91)],mid,gold)
        for x in [44,84]:jewel(x,83,5)
        jewel(64,63,16)
    else:
        for side in [mirror,lambda p:p]:
            poly(side([(67,60),(83,54),(76,64),(69,65)]),dark,None)
            line(side([(70,61),(77,59)]),hi,2)
        poly([(64,91 if i!=3 else 82),(56,77),(72,77)],dark)
        jewel(64,47 if i!=4 else 69,7)
    if i==3:
        line([(41,87),(71,98),(92,85),(55,72),(36,83),(46,99),(70,107)],dark,10)
        line([(41,87),(71,98),(92,85),(55,72),(36,83),(46,99),(70,107)],gold,5)
    b=Image.new('RGBA',a.size)
    d=ImageDraw.Draw(b)
    for inset,color,w in [(4,dark,7),(4,mid,4),(3,hi,1),(8,dark,4),(9,gold,1)]:
        d.rectangle((4*inset,4*inset,4*(128-inset),4*(128-inset)),outline=color,width=4*w)
    for turn in range(4):
        poly([(0,0),(37-i*4,0),(17,10),(11,17),(0,37-i*4)],mid)
        line([(1,30-i*4),(2,2),(30-i*4,1)],hi,2)
        jewel(10,10,8)
        for x in range(34,96,10):jewel(x,5,3)
        b=b.transpose(Image.Transpose.ROTATE_90)
        d=ImageDraw.Draw(b)
    for j in range(5-i):
        x=64+(j-(4-i)/2)*12
        poly([(x-8,1),(x+8,1),(x,17)],gold)
        jewel(x,7,5)
    for kind,img in [('avatar',a),('border',b)]:
        img.resize((256,256),Image.Resampling.LANCZOS).save(out/f'{kind}{i}.png')
    preview.paste(Image.alpha_composite(a,b).resize((186,186),Image.Resampling.LANCZOS),(200*i+7,7))
preview.save(Path(__file__).with_name('Elite.png'))
