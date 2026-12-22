"""Shelf-ready consumer goods for Onyu. Tile numbers match MarketClosingPharmacy.cs."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import numpy as np, math
out=Path('Assets/OutOfService/Art/Closing')
art=Image.new('RGB',(2048,2048))
font='Assets/OutOfService/Art/Fonts/Pretendard-SemiBold.ttf'
rng=np.random.default_rng(551)
dark='#222e39'
white='#ece9de'
colors=['#247677','#274e7c','#ab5037','#945728','#575884','#267380']
titles=['구강 관리','위생 용품','밴드 · 거즈','비타민','피부 보습','온열 · 쿨링']
shops=['포레민트','다정케어','보듬','하루온','달비','해온']
lineup=[
('민트 가글','FRESH MINT','500 mL',5500),('순한 가글','SOFT RINSE','230 mL',3200),
('솔향 치약','FOREST','130 g',3900),('치실','DENTAL FLOSS','50 m',2500),
('손 세정제','HAND WASH','350 mL',6200),('순면 화장솜','SOFT COTTON','80 매',2800),
('순면 면봉','COTTON','200 개입',3000),('휴대용 티슈','CLEAN WIPES','20 매',1800),
('생활밴드','DAILY','혼합  20 매',2300),('방수밴드','AQUA','중형  10 매',3700),
('순면거즈','COTTON','10 매',3000),('고정 테이프','SOFT TAPE','2 롤',4500),
('비타민 C','VITA C','60 정',12900),('비타민 B','B COMPLEX','30 정',11500),
('비타민 D','VITA D','60 정',16800),('멀티비타민','MULTI','30 포',17500),
('보습 로션','SOFT LOTION','300 mL',13500),('핸드크림','DAILY HAND','60 mL',6000),
('수분 크림','AQUA BALM','100 mL',9000),('립케어','LIP CARE','4 g',3900),
('쿨링 시트','COOL','6 매',5200),('온열 패드','WARM','4 매',5900),
('찜질팩','HOT & COLD','1 개',8100),('손난로','POCKET','5 개',3500)]
def stage(size,fill):
    global pic,d
    pic=Image.new('RGB',size,fill)
    d=ImageDraw.Draw(pic)
def write(txt,x,y,size,tint=dark,anchor='lm'):
    f=ImageFont.truetype(font,size)
    d.text((x,y),txt,tint,f,anchor=anchor)
def tile(k):
    result=pic.resize((256,256),Image.Resampling.LANCZOS)
    noise=rng.normal(0,2.4,(256,256,1))
    a=np.clip(np.asarray(result)+noise,0,255).astype(np.uint8)
    art.paste(Image.fromarray(a),(k%8*256,k//8*256))
def code(x,y,w,h):
    while w>4:
        size=int(rng.choice([1,2,3,5]))
        d.line((x,y,x,y+h),dark,size)
        x+=size+3
        w-=size+3
for i,(name,en,qty,price) in enumerate(lineup):
    bay=i//4
    theme=colors[bay]
    color=theme if i%2==0 else ['#235989','#6c7455','#295672','#8a3e33','#855064','#ad4026'][bay]
    alt=['#87b5ae','#abccb7','#e2a477','#ecaa53','#b3a8c2','#80b9ce'][bay]
    stage((300,360),white)
    if bay==0:
        d.ellipse((-231,184,560,456),alt)
        d.ellipse((-80,210,380,448),color)
        for a,b in [(98,222),(120,242),(141,207)]:
            d.polygon([(130,245),(a,b),(a+19,b-9),(a+14,b+23)],fill=white)
    if bay==1:
        d.rectangle((0,0,300,57),color)
        for x,y,r in [(88,225,32),(128,237,42),(179,224,32),(204,242,14)]:
            d.ellipse((x-r,y-r,x+r,y+r),fill=alt,outline=white,width=5)
        d.line((24,291,276,291),color,3)
    if bay==2:
        d.rectangle((0,0,300,63),color)
        d.rounded_rectangle((53,194,245,259),30,alt)
        d.rectangle((119,201,181,252),fill=white)
        for k in [73,86,99,201,214,227]:
            for y in (215,228,241):d.ellipse((k-2,y-2,k+2,y+2),fill=color)
    if bay==3:
        d.rectangle((0,194,300,360),color)
        d.ellipse((39,171,131,263),alt)
        write(('C','B','D','M')[i%4],85,211,59,white,'mm')
        for a in range(6):d.line((163,202+a*6,285,202+a*6),alt,1)
    if bay==4:
        d.rectangle((0,0,24,360),alt)
        d.rectangle((0,282,300,360),color)
        d.arc((101,167,194,252),0,290,color,3)
        d.arc((120,190,183,247),90,350,alt,7)
    if bay==5:
        d.rectangle((0,185,300,360),color)
        for j in range(3):
            d.line([(x,213+j*13+6*math.sin(x*.069)) for x in range(35,265)],white,3)
    write(shops[bay],150,37,23,white if bay in (1,2) else color,'mm')
    write(name,150,102,42 if len(name)<6 else 35,color,'mm')
    write(en,150,153,24,color,'mm')
    write(qty,150,313,26,color if bay in (1,2) else white,'mm')
    tile(i)
    stage((604,174),'#eae5d2')
    d.rectangle((0,0,26,174),theme)
    write(name,52,52,43)
    write(qty,55,117,34,theme)
    write(f'{price:,}',562,91,89,dark,'rm')
    tile(i+24)
for k,section in enumerate(titles):
    stage((864,106),colors[k])
    write('%02d'%(k+1),48,49,46,'#d3d2bb')
    d.line((158,18,158,86),white,2)
    write(section,466,48,60,white,'mm')
    tile(k+48)
stage((256,344),white)
write("온유 약국",26,37,26)
for j in range(8):
    d.line((24,80+j*17,229 if j%3 else 164,80+j*17),dark,3)
code(27,243,203,72)
tile(54)
stage((300,120),white)
code(74,15,152,86)
tile(55)
for i,tint in enumerate(['#d8d9cd','#205b59','#48231b','#305077','#b6cdc4','#222931','#ad4a34','#c8a561']):
    stage((256,256),tint)
    tile(56+i)
art.save(out/'Onyu.png')
