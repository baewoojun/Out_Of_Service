"""Procedural stock materials for the Homeway V7 display cases. Run from Unity project root."""
from PIL import Image,ImageDraw,ImageFont
import numpy as np
from pathlib import Path
folder=Path("Assets/OutOfService/Art/Closing")
N=256
rng=np.random.default_rng(761931)
Y,X=np.mgrid[:N,:N].astype(float)
def grain(n):
    return np.array(Image.fromarray(rng.random((n,n)).astype('f')).resize((N,N),Image.Resampling.BICUBIC))-.5
def label(s,rect,c):
    f=ImageFont.truetype('Assets/OutOfService/Art/Fonts/Pretendard-SemiBold.ttf',76)
    a=Image.new('L',(int(f.getlength(s))+20,125))
    ImageDraw.Draw(a).text((7,60),s,fill=255,font=f,anchor='lm')
    u,v,w,h=rect
    img.paste(c,(u,v,u+w,v+h),a.crop(a.getbbox()).resize((w,h),Image.Resampling.LANCZOS))
def bars(l,t,w,h):
    i=0
    while i<w:
        d.line((l+i,t,l+i,t+h),ink,int(rng.choice([1,1,2,3])))
        i+=int(rng.integers(2,6))
def mix(a,b,t):
    t=np.clip(t,0,1)[:,:,None]
    return np.array(a)*(1-t)+np.array(b)*t
ink='#252832'; white='#f4efdf'; teal='#075855'; rust='#942f20'; honey='#dbad69'
palette='878e90 24272a dbd9cd b17d53 a44032 244e43 dfd7bc b89150 303f50 6b7969 a55b38 c9b89b 56372e d09651 b2652e eeca86 f3ede1 184844 eddac0 f2f1e7 342b25 f3eee1 e4ded3 263947 b65c50 c87361 d6875e 766458 441c19 15343e f4eddc fbe49c'.split()
maps=[Image.new(format,(2048,1024)) for format in ['RGB','RGBA','RGB']]
for k,col in enumerate(palette):
    img=Image.new('RGB',(N,N),'#'+col);d=ImageDraw.Draw(img)
    micro=grain(215);fibre=grain(63);broad=grain(9)
    metal=0;gloss=91; variation=micro*9+fibre*4+broad*8; relief=micro*.19
    if k in (0,7):
        metal,gloss=202,167
        streak=rng.normal(0,.85,(256,1))
        variation+=streak*6;relief+=streak*.06
    if k==3:
        wave=Y+4*np.sin(.03*X)+fibre*1.7
        variation+=np.cos(wave*1.6)*7+np.sin(wave*.32)*8
        gloss=88;relief+=variation*.008
    if k in (8,9,11):
        warp=np.cos((X+Y*np.sign(np.sin(X*.19))*.6)*2.2)*np.sin(Y*1.75+fibre)
        variation+=warp*21+fibre*24;relief+=warp*.53+fibre*.19;gloss=36
    if k in (10,12):
        pores=grain(97);pattern=np.exp(-abs(pores)*17)
        variation+=broad*19-pattern*22;relief+=-.48*pattern;gloss=115+30*pores
    if k in (13,14,15):
        # Baked gradient at the edges, blisters and flour, scored crust cross-sections.
        ridges=np.cos(Y*.44+1.8*np.sin(X*.069)+broad*5)
        toasted=broad*.31+fibre*.18+(.1 if k==15 else .47)+(.16*ridges if k==14 else .03*ridges)
        vals=mix((255,220,142),(120,44,12),toasted)
        fleck=np.maximum(0,micro-.37)*160
        img=Image.fromarray(np.clip(vals+fleck[:,:,None],0,255).astype('uint8'))
        variation+=fibre*24;gloss=125 if k==14 else 42;relief+=fibre*.8+ridges*.21
    if k==15:
        # Nine pocket-sized packets share a single cell, with separate print gutters.
        img=Image.new('RGB',(256,256),ink)
        d=ImageDraw.Draw(img)
        for j,(name,sub,col,mark) in enumerate([
            ('돌김','광천  |  4g','#175849','#e1bc5a'),
            ('하루넛','구운 아몬드','#8d3a27','#efb969'),
            ('레몬톡','한 잔 분말','#f5c55c','#ece0a1'),
            ('밤볶음','드립백','#302528','#cb9668'),
            ('잎새','녹차 티백','#d6e1ba','#588749'),
            ('조림장','한 끼 양념','#8f2724','#eaaa58'),
            ('세탁망','촘촘한 그물','#316071','#a3ccca'),
            ('포켓티슈','10 매','#e7ded5','#a791b9'),
            ('몽이','오리 간식','#42547a','#efc266')]):
            x=9+(j%3)*79;y=9+(j//3)*79
            d.rectangle((x,y,x+78,y+78),fill=col)
            c=ink if j in (2,4,7) else white
            d.line((x+6,y+7,x+71,y+7),mark,2)
            d.ellipse((x+37,y+43,x+75,y+77),fill=mark)
            d.ellipse((x+49,y+51,x+70,y+66),outline=col,width=2)
            label(name,(x+7,y+16,59,20),c);label(sub,(x+8,y+42,34,8),c)
            d.line((x+6,y+69,x+71,y+69),col,4)
        gloss=102;variation=micro*7;relief=micro*.15
    if 16<=k<=18:
        c=[teal,white,rust][k-16]
        d.rounded_rectangle((20,18,89,43),12,fill=c)
        label('온유',(33,23,43,16),white if k!=17 else teal)
        label(['온유케어','라임수','포근밴드'][k-16],(23,66,193,45),c)
        label(['데일리  마스크','LIME  WATER','생활 방수  |  혼합형'][k-16],(25,124,151,17),c)
        for i in range(4):
            d.arc((100+i*11,155+i*5,283,305),179,329,c,4)
        label(['5 매','100 mL','20 매'][k-16],(25,211,58,20),c)
        gloss=120
    if k in (19,30,31):
        label(['홈웨이  정육','HOMEWAY','수선 접수표'][[19,30,31].index(k)],(20,22,156,29),ink)
        d.line((19,63,235,63),rust,3)
        label(['냉장  |  국내산','판매가','소매 · 기장'][[19,30,31].index(k)],(22,76,117,19),ink)
        label(['12,800','39,900','No.  047'][[19,30,31].index(k)],(23,113,174,52),ink)
        bars(21,187,164,39)
    if k==30:
        img=Image.new('RGB',(256,256),white);d=ImageDraw.Draw(img)
        for j,(name,sub,col) in enumerate([
            ('39,900','HOMEWAY','#413530'),('빛결 LED','주백색  12 W','#095c55'),('3구 멀티탭','절전형  2m','#325276'),
            ('부품함','분리형  12칸','#344358'),('줄자','LOCK  5m','#966340'),('작업 장갑','미끄럼 방지','#934328'),
            ('극세사','유리용  3매','#276e72'),('고정 테이프','50 mm','#735238'),('전선 정리','6 개입','#384653')]):
            x=9+j%3*79;y=9+j//3*79
            d.rectangle((x,y,x+78,y+78),fill=white)
            d.rectangle((x,y,x+78,y+13),fill=col)
            label('HOMEWAY',(x+6,y+4,42,6),white)
            label(name,(x+7,y+20,61,18),col)
            label(sub,(x+7,y+47,47,8),ink)
            bars(x+8,y+61,47,10)
            d.rectangle((x+65,y+46,x+72,y+71),fill=col)
    if k in (20,21,22,23,28,29):
        j=[20,21,22,23,28,29].index(k)
        c=white if j not in (1,2) else ink
        label(['소금버터빵','오늘의 빵','S O O I M','PORT','한우  구이용','오늘의 수산'][j],(23,36,196,48),c)
        d.line((21,111,233,111),honey if j!=2 else rust,4)
        label(['2,400','갓 구웠어요','COTTON','TRAVEL','100 g   8,900','산지 직송'][j],(26,138,166,46),c)
        label(['BAKERY','HOMEWAY','COLLECTION','CARRY ON','HOMEWAY','FRESH'][j],(27,209,101,13),c)
    if k in (24,25,26):
        wave=Y+np.sin(X*.026+broad)*9+fibre*3+np.sin(X*.032+Y*.033)*7
        muscle=(1+np.sin(wave*2.6))*.5
        if k==24:
            veins=abs(np.sin(wave*.109+np.cos(.071*X)*.42+fibre*.12))
            fat=np.maximum(1-veins*6,0)+np.maximum(0,broad-.24)*2.7
            vals=mix((155,46,43),(249,211,172),fat)
        elif k==25:
            fat=np.clip(.22+np.sin(wave*.083)*.56+broad*.29,0,1)
            vals=mix((189,83,73),(252,224,196),fat)
        else:
            fat=np.clip(1.55-np.abs(np.sin((wave+abs(X-127)*.6)*.098))*6,0,1)
            vals=mix((227,119,69),(250,221,178),fat)
        img=Image.fromarray(np.clip(vals,0,255).astype('uint8'))
        variation+=muscle*10+broad*18;relief+=muscle*.11+fat*.4;gloss=151+fibre*52
    if k==27:
        bands=np.sin(24*np.arctan2(X-128,Y+26)+.7*broad)
        variation+=bands*27+broad*22;relief+=bands*.76;gloss=176
    rgb=np.array(img)+variation[:,:,None]
    v,u=np.gradient(relief)
    n=np.stack((-u,v,np.ones_like(v)),axis=-1)
    n/=np.linalg.norm(n,axis=-1,keepdims=True)
    packed=np.stack((X*0+metal,240+fibre*16,X*0,gloss+micro*18),axis=-1)
    for m,t in zip(maps,[rgb,packed,127.5*(1+n)]):
        m.paste(Image.fromarray(np.clip(t,0,255).astype('uint8')),((k%8)*N,(k//8)*N))
for m,n in zip(maps,['Stock','StockMask','StockNormal']):
    m.save(folder/(n+'.png'))
