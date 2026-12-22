"""Original Homeway in-store print textures. Run from OutOfService."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
import numpy as np
import math
base=Path('Assets/OutOfService/Art')
font=base/'Fonts/Pretendard-SemiBold.ttf'
page=Image.new('RGB',(2048,2048))
ink='#1d2e32'
rice='#f1e9d7'
honey='#e9ba76'
green='#245749'
red='#af4131'
def start(col):
    global p,d
    p=Image.new('RGB',(1024,512),col)
    d=ImageDraw.Draw(p)
def txt(x,y,t,s,col,align='lm'):
    f=ImageFont.truetype(str(font),s)
    assert d.textbbox((x,y),t,font=f,anchor=align)[2]<1004,t
    d.text((x,y),t,fill=col,font=f,anchor=align)
def finish(n):
    page.paste(p,(1024*(n%2),512*(n//2)))
def line(x,y,w,col,width=2):
    d.line((x,y,x+w,y),col,width=width)
def bowl(x,y):
    # Enamel bowl, sliced vegetables and an egg. The edges wrap around the rim.
    d.ellipse((x-176,y+104,x+176,y+141),fill='#8f3226')
    d.rounded_rectangle((x-82,y+72,x+82,y+126),26,fill=ink)
    d.pieslice((x-203,y-163,x+203,y+111),0,180,fill='#e0d0ba')
    d.pieslice((x-202,y-180,x+202,y+84),0,180,fill=rice)
    d.ellipse((x-203,y-106,x+203,y+26),fill=rice)
    d.ellipse((x-189,y-97,x+189,y+10),fill=ink)
    for i,col in enumerate(['#62825d','#e1a749','#b45836','#502b1f','#779344','#b98052']):
        x0=x+int(107*math.sin(i*math.pi/3))
        y0=y-45+int(22*math.cos(i*math.pi/3))
        d.ellipse((x0-56,y0-33,x0+56,y0+25),fill=col)
    d.ellipse((x-56,y-95,x+64,y-30),fill='#fff6e5')
    d.ellipse((x-25,y-86,x+36,y-46),fill='#f4a339')
    for j in range(8):
        d.ellipse((x+54+9*j,y-44+int(math.sin(j*5)*13),x+59+9*j,y-41+int(math.sin(j*5)*13)),fill=rice)
    for a in (-44,0,44):
        d.arc((x+a-18,y-173,x+a+7,y-131),82,260,fill=rice,width=5)
start(red)
bowl(745,288)
txt(74,91,'한 끼 식 당     /     이달의 한 그릇',31,rice)
line(74,138,395,'#dc8973')
txt(71,233,'돌솥비빔밥',85,rice)
txt(79,315,'제철 나물과 고소한 참기름',34,rice)
txt(77,422,'8,500원',57,rice)
finish(0)
start('#efe7d5')
txt(70,89,'따뜻한 한 상',64,ink)
txt(948,94,'한끼 식당    |    식사류',31,green,'rm')
line(72,152,878,green,5)
for i,(n,v) in enumerate([('뚝배기 불고기','9,500'),('고등어구이 정식','9,000'),('들깨 칼국수','7,500')]):
    y=208+i*84
    txt(75,y,n,48,ink)
    txt(938,y,v,48,red,'rm')
    if i<2:line(74,y+43,864,'#b3ab9d')
txt(75,456,'주문하신 음식은 번호가 뜨면 받아 가세요.',27,green)
finish(1)
for i,(heading,category,drinks) in enumerate([
    ('커피','COFFEE',[('아메리카노','3,000'),('카페라테','3,800'),('바닐라라테','4,200'),('모카','4,500')]),
    ('차와 주스','TEA   /   JUICE',[('유자차','3,800'),('캐모마일','3,500'),('자몽에이드','4,500'),('생과일주스','4,800')]),
    ('오늘 구운 빵','BAKERY',[('소금빵','2,800'),('버터 크루아상','3,200'),('통밀 식빵','4,200'),('시나몬 롤','3,500')])]):
    start(['#203e37','#293d39','#42362d'][i])
    txt(73,82,heading,59,rice)
    txt(947,84,category,38,honey,'rm')
    line(75,137,872,'#9e9071',3)
    for j,(n,v) in enumerate(drinks):
        y=197+j*78
        txt(80,y,n,42,rice)
        txt(937,y,v,42,rice,'rm')
        if j<3:line(80,y+41,855,'#56635a',1)
    finish(i+2)
start('#e6bc61')
txt(68,93,'홈웨이     /     후방 물류',37,ink)
txt(65,248,'입고 대기',113,ink)
txt(943,229,'B1',185,ink,'rm')
line(69,346,879,ink,6)
txt(74,418,'검수 전 상품은 구역별로 구분하여 적재해 주세요.',37,ink)
finish(5)
start('#194456')
txt(70,90,'홈웨이 수산     /     손질 서비스',38,rice)
line(74,150,866,'#739595')
txt(67,244,'생선 손질해 드려요',77,rice)
txt(77,344,'구이용     ·     조림용     ·     매운탕용',41,'#a6d7cc')
txt(77,429,'원하시는 용도를 직원에게 말씀해 주세요.',32,rice)
d.ellipse((777,49,903,118),fill='#a6d7cc')
d.polygon([(887,83),(947,47),(947,120)],fill='#a6d7cc')
d.ellipse((799,70,812,83),fill=ink)
finish(6)
start('#e1deca')
txt(73,91,'아이 옷 고르기',61,ink)
txt(937,97,'DAILY   /   KIDS',32,green,'rm')
line(76,152,865,green,4)
for i,n in enumerate(['110','120','130','140','150']):
    x=158+i*175
    d.ellipse((x-67,194,x+67,328),fill=[green,'#4b6774',red,'#916634',ink][i])
    txt(x,259,n,50,rice,'mm')
txt(73,403,'키에 맞춰 골라 보세요.',40,ink)
txt(940,405,'단위  cm',31,green,'rm')
finish(7)
grain=np.random.default_rng(37).normal(0,1.3,(2048,2048,1))
Image.fromarray(np.clip(np.asarray(page)+grain,0,255).astype('uint8')).save(base/'Closing/TradePrint.png')