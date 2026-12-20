"""Draw the installer panel and card emblem at build time."""
import math
import random
import sys
from pathlib import Path
from PIL import Image, ImageDraw

out = Path(sys.argv[1])
rng = random.Random(428)
r = rng.uniform
scale = 4
W, H = 286, 520
im = Image.new("RGB", (W*scale, H*scale))
draw = ImageDraw.Draw(im)


def pts(points):
    return [(round(x*scale), round(y*scale)) for x,y in points]


def poly(color, *points):
    draw.polygon(pts(points), color)


def line(color, *points, width=1):
    draw.line(pts(points), color, width=max(1,round(width*scale)))


def blend(a,b,t):
    return tuple(round(x*(1-t)+y*t) for x,y in zip(a,b))


def sky(y):
    stops = [(0,(7,23,35)),(112,(29,63,74)),(215,(112,149,146)),(303,(242,196,124)),(520,(20,36,50))]
    for (i,a),(j,b) in zip(stops,stops[1:]):
        if y<=j:
            return blend(a,b,(y-i)/(j-i))


for y in range(H*scale):
    draw.line((0,y,W*scale,y),sky(y/scale))
for _ in range(160):
    x,y=r(0,W),r(0,180)
    line("#ebdbab",(x,y),(x+r(.1,.9),y),width=r(.2,.8))
draw.ellipse(pts([(82,128),(204,250)]),fill="#f9df9e")
for _ in range(550):
    x,y=r(-20,300),r(158,292)
    w=r(2,85)
    if abs(x-150)>r(30,175) or y>218:
        poly(blend(sky(y),(255,220,152),r(.06,.52)),(x-w,y),(x,y-r(.2,2)),(x+w,y))
for x,y,s in [(60,157,4),(77,169,6),(50,180,3),(222,128,5),(232,120,3)]:
    line("#183540",(x-s,y-2),(x,y),(x+s*.75,y-3),(x,y+1),(x-s,y-2),width=.8)


def ridge(color, points, rough):
    path=[]
    for (x,y),(u,v) in zip(points,points[1:]):
        for j in range(x,u):
            path.append((j,y+(v-y)*(j-x)/(u-x)+r(-rough,rough)))
    poly(color,*path,(W,H),(0,H))
    return path


ridge("#83938b",[(0,189),(37,223),(49,212),(76,238),(124,253),(200,232),(245,189),(255,204),(287,164)],3)
ridge("#516f74",[(0,216),(35,239),(45,234),(96,278),(200,264),(236,245),(287,202)],3)
for _ in range(95):
    x,y=r(-50,300),r(256,323)
    poly("#9caaa0",(x,y),(x+r(12,80),y-2),(x+r(5,50),y+1))
ink="#172f39"
light="#36525a"


def tower(x,y,w,tip):
    bottom=290
    poly(ink,(x-w,y),(x+w,y),(x+w,bottom),(x-w,bottom))
    poly(light,(x-w,y),(x-w*.25,y+2),(x-w*.25,bottom),(x-w,bottom))
    poly(ink,(x-w-2,y+1),(x,tip),(x+w+2,y+1))
    poly("#435961",(x-w-2,y),(x,tip),(x-w*.3,y))
    line(ink,(x,tip-8),(x,tip+5),width=.8)
    line("#0f222c",(x-w-1,y+3),(x+w+1,y+3),width=2)
    for i in range(3):
        for j in range(-1,2):
            if r(0,1)>.35:
                a,b=x+j*w*.6,y+8+i*10
                line("#e9b768" if r(0,1)>.45 else "#0a1e28",(a,b),(a,b+3),width=1.2)


tower(126,203,8,170)
tower(152,196,8,168)
tower(140,182,9,143)
line(ink,(140,145),(140,126))
poly("#932e23",(140,126),(123,130),(130,131),(121,136),(140,133))
tower(167,218,8,190)
tower(111,231,6,211)
poly(ink,(94,246),(135,217),(194,246),(194,298),(92,298))
tower(181,236,7,210)
tower(99,244,5,225)
for x in range(92,198,5):
    line(ink,(x,245),(x,252),width=3)
ridge(ink,[(0,364),(64,310),(89,258),(117,255),(133,245),(172,253),(192,245),(211,288),(287,338)],4)
for _ in range(250):
    x=r(87,202)
    y=262+abs(x-145)*.35+r(0,40)
    poly("#28434c",(x,y),(x+r(1,4),y-5),(x-8,y+r(6,35)))


def pine(x,y,h,c):
    line(c,(x,y-h),(x,y),width=h*.018)
    for i in range(1,20):
        b=y-h+h*i/22
        w=h*(.01+i*.008)
        poly(c,(x,b-h*.13),(x-w*r(.6,1.2),b+h*.03),(x,b),(x+w*r(.6,1.2),b+h*.04))


for color,left,mid,right,size in [("#345563",260,350,268,26),("#1c3a47",311,389,289,48),("#102735",355,433,352,78),("#091923",404,454,402,115)]:
    path=ridge(color,[(0,left),(128,mid),(187,mid-18),(287,right)],2)
    for x,y in path[::3]:
        pine(x,y+3,r(.18,1)*size*(.4+abs(x-143)/185),color)
for x,h in [(24,185),(48,130),(256,150),(279,205)]:
    pine(x,427,h,"#091923")
for inset in (11,14):
    draw.rectangle(pts([(inset,inset),(W-inset,H-inset)]),outline="#bc995e",width=2)
for x in (14,272):
    for y in (14,506):
        poly("#dfbb77",(x-4,y),(x,y-4),(x+4,y),(x,y+4))
for x,y in [(143,34),(143,486)]:
    for i in (-1,1):
        line("#d3ad6b",(x+i*9,y),(x+i*45,y),width=.65)
    poly("#d3ad6b",(x,y-6),(x+4,y),(x,y+6),(x-4,y))
im.resize((572,1040),Image.Resampling.LANCZOS).save(out/"panel.png")

im=Image.new("RGBA",(256,256))
draw=ImageDraw.Draw(im)
for angle in (-24,24,0):
    layer=Image.new("RGBA",im.size)
    d=ImageDraw.Draw(layer)
    d.rounded_rectangle((66,35,190,218),11,fill="#0c222e",outline="#efc57c",width=9)
    d.rectangle((81,50,175,203),outline="#ae8543",width=3)
    d.polygon([(128,65),(165,128),(128,190),(91,128)],fill="#e9ba6e")
    d.polygon([(128,91),(150,128),(128,164),(106,128)],fill="#1a4851")
    im.alpha_composite(layer.rotate(angle,resample=Image.Resampling.BICUBIC))
im.save(out/"setup.ico",sizes=[(16,16),(24,24),(32,32),(48,48),(64,64),(128,128),(256,256)])
