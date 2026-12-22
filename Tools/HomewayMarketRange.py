"""Print separations for Homeway facing bodies and the 2F capsule collection."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import numpy as np
from math import sin,cos,pi
art=Path('Assets/OutOfService/Art')
dest=art/'Closing'
font=art/'Fonts/Pretendard-SemiBold.ttf'
rng=np.random.default_rng(835)
atlas=Image.new('RGB',(4096,2048))
iv='#f5eaca'
ink='#252f37'
def txt(x,y,s,h,c=iv,align='mm',stroke=0,outline=None):
    d.text((x,y),s,font=ImageFont.truetype(str(font),h),anchor=align,fill=c,
           stroke_width=stroke,stroke_fill=outline or c)
def ellipse(x,y,w,h,color):
    d.ellipse((x-w,y-h,x+w,y+h),color)
def finish(i,cloth=False,grain=2.2):
    y,x=np.mgrid[:512,:512]
    noise=rng.normal(0,grain,(512,512))
    if cloth:
        noise+=4*np.sin((x+y)*1.35)+4*np.cos((y-x)*1.22)+3*np.cos(y*.4)+1.5*np.sin(x*.22)
    a=np.asarray(im).astype(np.float32)+noise[:,:,None]
    atlas.paste(Image.fromarray(np.clip(a,0,255).astype('uint8')),((i%8)*512,(i//8)*512))
for i,(brand,title,sub,bg,trim) in enumerate([
 ('동네분식','포차우동','가쓰오 국물  ·  116 g','#193f56','#cb8228'),
 ('화끈상회','불짬뽕','매콤한 해물맛  ·  105 g','#9a2521','#e59526'),
 ('여울식품','맑은 사발','바지락 칼국수  ·  94 g','#ede7c7','#205c59'),
 ('부엌번지','살코기 참치','통살 그대로  ·  100 g','#df9c24','#234555'),
 ('동쪽바다','고등어','국산 고등어  ·  280 g','#225170','#bf503d'),
 ('달큰밭','스위트콘','옥수수  ·  198 g','#225344','#dcb34f'),
 ('포근요일','햇솜 코튼','SOFT COTTON   /   1.6 L','#d7e5de','#355976'),
 ('기분맑음','산들바람','MEADOW   /   1.4 L','#22625c','#d9bc7a'),
 ('비눗결','순한 세탁','PURE SOAP    /    1.2 L','#deb89f','#744432'),
 ('꼬리우체국','연어 한 접시','SALMON   /   1.2 kg','#993e33','#eac28f'),
 ('오후산책','구운 치킨','CHICKEN   /   900 g','#e5c66c','#684229'),
 ('코잠','한입 참치','TUNA   /   80 g','#294359','#dc946c')]):
    im=Image.new('RGB',(512,512),bg);d=ImageDraw.Draw(im)
    text=ink if i in (2,3,6,8,10) else iv
    if i<3:
        d.polygon([(0,273),(512,170),(512,512),(0,512)],trim)
        d.line((0,268,512,165),iv,5)
        d.rounded_rectangle((42,39,198,86),radius=22,fill=text)
        txt(120,62,brand,27,bg)
        txt(465,58,'큰사발',28,text,'rm')
        ellipse(291,365,209,119,ink);ellipse(282,356,208,120,iv)
        ellipse(282,350,198,105,'#992d15' if i==1 else '#914a1b')
        for j in range(70):
            a=rng.uniform(0,pi*2);r=rng.uniform(0,.8)**.6
            x=278+151*r*cos(a);y=359+71*r*sin(a)
            d.arc((x-45,y-13,x+39,y+15),j*37,j*37+248,('#ffcf7d','#e6a452','#f0c784')[j%3],6)
        for k in range(24):
            x,y=200+116*sin(k*33),340+55*cos(k*7)
            d.ellipse((x,y,x+21,y+12),'#467234','#add387',3)
        ellipse(364,318,54,38,iv);ellipse(365,320,29,24,'#e3851b')
        txt(245,160,title,94,text,stroke=4,outline=bg)
        txt(41,457,sub,23,iv,'lm',1,ink)
    elif i<6:
        d.rectangle((0,20,512,96),trim);d.rectangle((0,394,512,512),trim)
        txt(256,59,brand+'   |   바른 식탁',32,iv if i!=5 else ink)
        txt(256,169,title,78,text,stroke=2)
        if i in (3,4):
            d.polygon([(137,314),(65,248),(75,361)],iv)
            ellipse(290,304,170,61,iv)
            d.arc((90,236,453,369),198,349,'#76a497',25)
            ellipse(393,297,9,10,ink)
            d.arc((254,264,373,338),285,75,trim,7)
            for x in range(163,311,32):d.line((x,278,x+17,315,x,336),bg,6)
        else:
            for x in range(10):
                for y in range(4):
                    a,b=114+x*29,251+y*30+10*sin(x*.9)
                    d.rounded_rectangle((a,b,a+27,b+27),7,('#dea02d','#f7ca54','#ffe696')[(x+y)%3])
            d.polygon([(106,333),(395,363),(344,380),(130,360)],'#87b557')
        txt(256,440,sub,30,ink if i==5 else iv)
    elif i<9:
        for j in range(6):
            d.arc((-267+j*16,245,625+j*10,659),192,330,trim,4)
        for k in range(3):
            x,y=[(252,333),(380,283),(144,372)][k]
            for r in range(6):
                a=2*pi*r/6+k
                ellipse(x+28*cos(a),y+28*sin(a),21,24,iv)
            ellipse(x,y,14,14,'#d59326')
        txt(256,94,brand if i!=7 else 'GREEN  DAY',38,text)
        txt(256,191,title,75,text,stroke=1)
        d.rounded_rectangle((53,417,458,473),25,fill=trim)
        txt(256,445,sub,23,bg)
        d.line((80,132,431,132),trim,3)
    else:
        d.rectangle((0,367,512,512),trim)
        txt(256,69,brand,37,text)
        txt(256,151,title,69,text,stroke=1)
        if i!=10:
            d.polygon([(130,318),(149,211),(230,276),(278,267),(368,207),(388,323)],iv)
        else:
            for x in (141,373):ellipse(x,295,45,75,trim)
        ellipse(257,324,126,96,iv)
        for x in (209,305):ellipse(x,315,10,12,ink)
        ellipse(257,348,16,10,ink)
        for x in (237,278):d.arc((x-20,333,x+20,376),0,180,ink,5)
        for j in range(3):
            d.line((351,341+j*10,423,333+j*18),ink,4)
            d.line((163,341+j*10,91,333+j*18),ink,4)
        txt(256,454,sub,26,ink if i!=10 else iv)
    finish(i)
for i in range(12,16):
    im=Image.new('RGB',(512,512),['#20374a','#94392f','#dfc891','#3b5b4f'][i-12]);d=ImageDraw.Draw(im)
    color=ink if i==14 else iv
    if i==12:
        txt(256,91,'NORTH  /  CLUB',44)
        txt(250,263,'08',290,iv,stroke=6)
        d.line((60,440,452,440),'#b66b41',18)
    elif i==13:
        ellipse(256,249,175,175,'#d99747')
        d.polygon([(58,337),(170,208),(218,251),(300,139),(459,337)],iv)
        txt(256,408,'ON THE TRAIL',42)
    elif i==14:
        for x in (158,354):ellipse(x,170,55,58,'#855638')
        ellipse(256,262,151,141,'#925738')
        for x in (206,306):ellipse(x,240,10,13,ink)
        ellipse(256,303,64,49,iv);ellipse(256,279,25,16,ink)
        d.arc((231,290,279,329),15,165,ink,5)
        txt(256,447,'MOON  BEAR',40,ink)
    else:
        for j in range(4):d.line((0,50+j*110,512,50+j*110),iv,22)
        ellipse(256,253,135,149,'#2f4c3f')
        txt(256,252,'S',211)
    finish(i,True,4.8)
for j,c in enumerate(['#313841','#ddd8c8','#be8a42','#42666a','#965849','#c9915a','#314365','#526e55',
                      '#304464','#a95743','#c8944d','#e1d6b7','#34584a','#403c3f','#617d98','#825856']):
    im=Image.new('RGB',(512,512),c);d=ImageDraw.Draw(im)
    if j>=8:
        for k in range(15,510,14):
            d.line((k,0,k,512),tuple(int(v*.92) for v in im.getpixel((0,0))),2)
    finish(16+j,j>=8,5 if j>=8 else 1.8)
atlas.save(dest/'MarketRange.png',compress_level=6)
