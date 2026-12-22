"""Homeway freezer stock, refrigerated shelf strips and in-store service ephemera."""
from PIL import Image,ImageDraw,ImageFont
from pathlib import Path
import numpy as np,math
root=Path('Assets/OutOfService/Art')
out=Image.new('RGB',(2048,2048))
rng=np.random.default_rng(7734)
def letter(pos,txt,size=31,color='#342f29',a='mm'):
    face=ImageFont.truetype(str(root/'Fonts/Pretendard-SemiBold.ttf'),size)
    d.text(pos,txt,font=face,anchor=a,fill=color)
cream='#f2e8ce'
black='#2f3431'
products=[
('복주머니','속찬 김치만두','KIMCHI  /  480 g','#952f22','#e2a53b'),
('저녁찬','갈비만두','GRILLED  /  420 g','#285042','#e4ca84'),
('설원목장','밀크 바','MILK  /  6 sticks','#304966','#9ecada'),
('설원목장','딸기 아이스','BERRY  /  4 cups','#a34c59','#ffc2ac'),
('산들밭','블루베리','BLUEBERRY  /  450 g','#49426d','#b6afd2'),
('싱싱농원','한입 망고','MANGO  /  500 g','#bd5218','#fac536'),
('오늘식탁','통살 치킨','CRISPY  /  600 g','#784029','#ffa733'),
('야식당','미니 피자','PIZZA  /  2 pcs','#1e544c','#d99c57')]
for t in range(16):
    im=Image.new('RGB',(512,512),cream)
    d=ImageDraw.Draw(im)
    if t<8:
        brand,name,desc,bg,trim=products[t]
        d.rectangle((0,0,512,512),bg)
        d.ellipse((-190,260,630,757),trim)
        d.arc((-183,243,623,740),180,360,cream,4)
        d.rounded_rectangle((32,34,208,82),22,cream)
        letter((120,58),brand,30,bg)
        letter((475,57),'냉동 보관',24,cream,'rm')
        letter((36,151),name,74,cream,'lm')
        letter((39,223),desc,24,cream,'lm')
        d.ellipse((69,288,459,506),'#50381c')
        d.ellipse((58,274,447,491),'#f9f1df')
        d.ellipse((78,290,427,475),'#ded0b8')
        if t in (0,1):
            for a,b in [(169,347),(311,350),(237,407)]:
                d.ellipse((a-76,b-42,a+76,b+41),'#925028')
                for j in range(9):
                    x=a-59+15*j;y=b-int(39*math.sin(j*.39))
                    d.ellipse((x-18,y-12,x+18,b+23),'#dca464' if t else '#e3b47c')
                    d.arc((x-15,y-11,x+16,b+12),175,303,'#fff1ca',6)
                d.arc((a-65,b-29,a+65,b+30),10,173,'#e4bb81',6)
        elif t==2:
            for x in (170,290):
                d.rounded_rectangle((x-9,397,x+9,480),7,'#be8953')
                d.rounded_rectangle((x-43,273,x+43,427),32,'#fff8df')
                d.rounded_rectangle((x-24,295,x-10,407),6,'#e0d4af')
        elif t==7:
            d.ellipse((98,296,401,461),'#c0792d');d.ellipse((110,305,388,449),'#ffc654')
            for a,b in [(185,358),(264,333),(303,402),(199,417),(353,371)]:
                d.ellipse((a-29,b-17,a+29,b+17),'#aa3722')
                d.ellipse((a-16,b-10,a-9,b-4),'#ffe0a6')
        else:
            for _ in range(42 if t==4 else 15):
                r=rng.uniform(.07,1)**.5;a=rng.uniform(0,6.283)
                x=254+130*r*math.cos(a);y=381+62*r*math.sin(a)
                if t in (3,4):
                    k=26 if t==4 else 38
                    d.ellipse((x-k,y-k,x+k,y+k),'#292448' if t==4 else '#c45450')
                    d.arc((x-k+3,y-k+3,x+k-3,y+k-3),195,272,'#9595be' if t==4 else '#ffbd89',5)
                    d.ellipse((x-7,y-9,x+4,y+2),'#583334' if t==3 else '#1c142d')
                else:
                    d.rounded_rectangle((x-28,y-21,x+27,y+32),11,'#b25314' if t==6 else '#f48616')
                    d.rounded_rectangle((x-28,y-22,x+27,y+17),11,'#e5a33a' if t==6 else '#ffc53b')
                    if t==6:
                        for i in range(14):
                            xx=x+rng.uniform(-25,25);yy=y+rng.uniform(-15,15)
                            d.ellipse((xx,yy,xx+6,yy+6),'#a86e25')
    elif t<12:
        header=['만두 · 딤섬','아이스크림','냉동과일','간편조리'][t-8]
        d.rectangle((0,0,512,512),products[2*(t-8)][3])
        letter((255,168),header,74,cream)
        letter((255,327),'−18 °C   /   냉동',53,cream)
    elif t==12:
        d.rectangle((0,0,511,511),'#8c3526')
        letter((256,103),'식사 후에는',52,cream)
        letter((256,228),'식기 반납',83,cream)
        letter((256,363),'감사합니다',44,cream)
    elif t==13:
        letter((256,83),'홈웨이 식당가',46)
        for i,(item,v) in enumerate([('칼국수','6,900'),('새우튀김','3,500'),('합계','10,400')]):
            y=184+i*80;letter((61,y),item,40,black,'lm');letter((441,y),v,44,black,'rm')
        for j in range(72):
            x=49+j*5;d.line((x,412,x,463),black,int(rng.choice([1,2,4])))
    elif t==14:
        d.rectangle((0,0,511,511),'#263234')
        letter((255,77),'카드 결제',45,cream)
        d.rectangle((45,144,465,296),'#718978')
        letter((255,224),'점검 중',72,'#202a27')
        letter((255,402),'IC     /     NFC',42,cream)
    else:
        d.rectangle((0,0,511,511),'#792f29')
        letter((256,89),'고객센터',46,cream)
        letter((256,242),'후불 정산',76,cream)
        letter((256,396),'번호표를 뽑아 주세요',36,cream)
    out.paste(im,(t%4*512,t//4*512))
a=np.asarray(out).astype(np.int16)
a+=rng.normal(0,2.5,(2048,2048,1)).astype(np.int16)
Image.fromarray(a.clip(0,255).astype('uint8')).save(root/'Closing/DeepFreeze.png')
