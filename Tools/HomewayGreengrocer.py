"""Original Homeway greengrocer carton artwork. Run from the project directory."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
import numpy as np
from math import sin,cos,pi
root=Path("Assets/OutOfService")
font=root/"Art/Fonts/Pretendard-SemiBold.ttf"
page=Image.new('RGB',(2048,2048))
rng=np.random.default_rng(15312)
cream='#e5dcc4'; green='#224831'; ink='#253124'; red='#a53524'; gold='#e2ab42'; kraft='#bb9462'
def start(i,base=cream,size=(848,352)):
    global pic,d,slot
    slot=i
    pic=Image.new('RGB',size,base)
    d=ImageDraw.Draw(pic)
def save():
    canvas=np.array(pic.resize((478,478),Image.Resampling.LANCZOS),dtype='f')
    pulp=rng.normal(0,3.7,(478,478,1))+rng.normal(0,1.1,(478,1,1))
    canvas=np.pad(canvas+pulp,((17,17),(17,17),(0,0)),mode='edge')
    page.paste(Image.fromarray(canvas.clip(0,255).astype('uint8')),(512*(slot%4),512*(slot//4)))
def word(x,y,s,n,c=ink,a='lm'):
    d.text((x,y),s,font=ImageFont.truetype(str(font),n),anchor=a,fill=c)
def stroke(points,col,width):d.line(points,col,width,joint='curve')
def bean(x,y,r,h,a,col):
    d.polygon([(x+r*cos(u)*cos(a)-h*sin(u)*sin(a),y+r*cos(u)*sin(a)+h*sin(u)*cos(a)) for u in np.arange(0,6.29,.115)],fill=col)
def stamp(x,y,i,tint):
    # Small two-colour linocut on corrugated stock.
    if i==5:
        for dx,a in [(-33,.14),(4,.24),(42,.37)]:
            bean(x+dx,y+37,15,72,a,'#cab883')
            for k in [-1,1]:bean(x+dx+19*k+14,y-44,10,77,a+k*.17,tint)
        stroke((x-73,y+27,x+74,y+37),red,16)
        return
    if i==9:
        for k in [-1,0,1]:bean(x+k*45,y+9+10*(k==0),45,78,-.14*k,tint)
        stroke([x-22,y-55,x,y-69,x+22,y-55],green,16)
        stroke([x,y-62,x-4,y-100,x+12,y-110],green,14)
        d.arc((x-73,y-50,x-40,y+55),150,254,cream,5)
        return
    if i in (4,7,8):
        for k in [-1,1]:
            bean(x+25*k,y+16*k,41,90,.72+(k*.08 if i!=7 else 0),tint)
            for j in range(11):
                bean(x+25*k+int(rng.integers(-23,22)),y+16*k+int(rng.integers(-37,38)),2,3,.65,kraft)
        return
    if i==3:
        d.polygon([(x-65,y-23),(x+4,y-98),(x+63,y-23)],fill=tint)
        bean(x,y+17,80,67,0,tint)
        for k in [42,75,106,130]:
            d.arc((x-k/2,y-48,x+k/2,y+77),122,250,cream,4)
        stroke((x-6,y-84,x+5,y-103,x+18,y-112),tint,8)
        return
    for k in [-1,1]: bean(x+20*k,y+9,66,77 if i==0 else 71,-.14*k,tint)
    stroke((x,y-51,x+6,y-95),green,11)
    bean(x-24,y-91,35,12,.34,green)
    if i==6:
        for a,b in [(-60,-30),(-17,-14),(42,-32),(37,-66)]:
            d.polygon([(x+a,y+b),(x-11,y-63),(x+14,y-55)],fill=green)
    d.arc((x-70,y-38,x-23,y+45),153,254,cream,6)
    for _ in range(35):
        bean(x+int(rng.integers(-22,56)),y+int(rng.integers(-17,49)),1,2,0,cream)
produce=[
 ('사과','아삭한 한입','APPLE',red,'과수원길','1개'),('배','햇살 머금은','PEAR','#986428','가을뜰','4입 상자'),
 ('감귤','새콤달콤한','MANDARIN','#d8631b','귤밭소리','100g'),
 ('양파','단단하게 여문','ONION','#99531f','들녘농원','100g'),('감자','포슬포슬','POTATO','#906538','밭마루','100g'),
 ('대파','향이 깊은','GREEN ONION','#307047','초록골','1단'),('토마토','탱글하게 익은','TOMATO','#b03021','해든팜','6입 팩'),
 ('오이','싱그러운','CUCUMBER','#366533','물오름','3입 묶음'),('고구마','달콤한','SWEET POTATO','#702c3a','고운땅','100g')]
for i,(name,sub,en,tint,farm,unit) in enumerate(produce):
    base=cream if i in [0,2,5,6,7] else '#cda974'
    start(i,base)
    east=i in [1,4,6,8]
    x=45 if east else 314
    if i in [0,1,2,6]:
        d.rectangle((0,0,848,15),fill=tint)
        if not east:d.ellipse((27,28,274,272),fill='#f2e6cc')
        stroke([x,207,x+461,207],tint,3)
    else:
        d.rounded_rectangle((14,15,833,333),radius=35,outline=green,width=6)
        stroke([30,271,813,271],green,3)
    stamp(704 if east else 151,157,i,tint)
    word(x,66,sub,40,green)
    word(x,151,name,98,tint if base==cream else ink)
    word(x+3,236,en,29,green)
    if i in [0,1,2,6]: d.rectangle((0,275,847,351),fill=tint)
    c=cream if i in [0,1,2,6] else ink
    word(47,307,farm+'   /   선별 출하',31,c)
    word(802,307,'판매 단위   '+unit,30,c,'rm')
    save()
start(9,'#f3d497',(1280,425))
for j in range(25):
    x=j*64-160
    d.polygon([(x,425),(x+104,237),(x+151,237),(x+47,425)],fill='#e9c57f')
d.rectangle((0,0,1279,18),fill=red)
stamp(981,196,9,red); stamp(1117,247,9,'#e69217')
word(69,100,'홈웨이    /    오늘의 채소',43,green)
word(56,226,'파프리카',155,red)
word(69,365,'빨강과 노랑, 한 개씩 골라 담으세요',40,ink)
save()
start(10,cream,(486,426))
d.rectangle((0,0,485,97),fill=red)
word(28,49,'산지 직송',51,cream)
word(456,51,'홈웨이',32,cream,'rm')
word(29,156,'파프리카',54);word(455,155,'1개',41,ink,'rm')
stroke([28,205,457,205],ink,4)
word(24,299,'1,690',127,red); word(462,315,'원',54,red,'rm')
word(29,386,'국내산    /    낱개 판매',27)
save()
start(11,'#c39c68')
stamp(151,166,9,green)
word(302,71,'고운들 영농조합',38,green)
word(293,168,'파프리카',99,green)
word(301,268,'PAPRIKA    /    국내산',36,green)
stroke([28,326,821,326],green,6)
save()
start(12,'#e4e0cd',(515,261))
d.rectangle((0,0,514,64),fill=green)
word(18,32,'청과 입고표',34,cream);word(490,34,'홈웨이',23,cream,'rm')
word(20,105,'검수 완료',34)
d.rounded_rectangle((316,80,488,133),radius=4,outline=red,width=4)
word(402,106,'농산  02',28,red,'mm')
for x in range(23,486,7):stroke((x,148,x,213),ink,int(rng.integers(1,6)))
word(257,234,'3    3 0 4 0 2    0 8 5 1 2 6    4',19,ink,'mm')
save()
start(13,green,(686,290))
word(343,98,'채소용 봉투',73,cream,'mm')
stroke((41,164,645,164),gold,3)
word(343,217,'절취선을 따라 한 장씩 뜯어 주세요',35,cream,'mm')
save()
start(14,cream,(681,216))
word(25,58,'과일 선물 포장',56,red)
word(23,153,'가까운 직원에게 문의해 주세요',42,green)
save()
start(15,'#d9c298',(606,236))
word(24,56,'보관할 때는',39)
word(24,151,'서늘하고 그늘진 곳에',53,green)
save()
page.save(root/'Art/Closing/Greengrocer.png')
