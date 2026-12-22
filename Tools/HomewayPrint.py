"""Build the Homeway closing-shift print and trim sheets. Run from the project root.
Original graphics. Uses the project's Pretendard and NumPy/Pillow. Each tile has
an 8px safe margin. URP channels R=metal, G=occlusion, A=smoothness."""
from PIL import Image, ImageDraw, ImageFont
import numpy as np
from pathlib import Path
root = Path("Assets/OutOfService")
out=root/"Art/Closing"
out.mkdir(exist_ok=True)
F=root/"Art/Fonts/Pretendard-SemiBold.ttf"
rng=np.random.default_rng(2147)
N=256
y,x=np.mgrid[:N,:N].astype(float)
def noise(scale):
    return np.asarray(Image.fromarray(rng.random((scale,scale)).astype('f')).resize((N,N),Image.Resampling.BICUBIC))-.5
def font(s):return ImageFont.truetype(str(F),s)
def put(z,s,u,v,w,h,ink):
    f=font(70)
    a=Image.new('L',(int(f.getlength(s))+24,112))
    ImageDraw.Draw(a).text((9,53),s,font=f,fill=255,anchor='lm')
    a=a.crop(a.getbbox()).resize((w,h),Image.Resampling.LANCZOS)
    z.paste(ink,(u,v,u+w,v+h),a)
ink='#202c31'; milk='#f4f2e5'; green='#1c5550';gold='#f0c883';red='#a23928'
# cold stainless, grained rubber, face paint, paper, terracotta, wet seal, fabric ...
pal=['858d8c','292e30','cdcac0','f2ebdb','914137','4c655b','bca57b','62534b',
     '383e45','586878','987061','e2dcc9','b6976c','c4cfd0','e7d398','e0eddd',
     '292f31','e9e2c9','7f382a','e3dbbf','28302e','ede9d5','154641','ebd899',
     '195c56','22383c','8a3e2c','202a2e','e2dfc8','293839','eeeeea','18453d',
     '5f3330','c8b08d','394954','e6ded2','ad5940','292b2c','f9db93','4a726b',
     '353e42','769189','81745e','6e7472','b5ced6','cacdc4','afb9b4','dccdb4',
     'c5d1c6','c8c4ad','ecd884','d9d3c2','e2e1d3','293044','4a605d','c7ced0',
     'eeeae1','194e4c','433a32','714735','756056','c69770','5d4835','d3955e']
sheets=[Image.new(m,(N*8,N*8)) for m in ['RGBA','RGBA','RGB']]
for k,color in enumerate(pal):
    z=Image.new('RGB',(N,N),'#'+color); d=ImageDraw.Draw(z)
    metal,gloss=0,96
    rough=noise(32)*.2+noise(160)*.35+noise(8)*.35
    h=rough*1.4; alpha=np.ones_like(x)*255
    if k in [0,13,41,43]:
        grain=rng.normal(size=(N,1))
        metal,gloss=(211,181) if k in [0,13] else (101,130)
        h+=grain*.4;rough+=grain*.44
    elif k in [1,5,4,2,7,40,42]:
        rough+=noise(210)*.54; h+=noise(196)*1.1
        for i in range(18):
            u,v=rng.integers(0,245,2)
            d.line((u,v,u+int(rng.uniform(1,16)),v+1),fill=tuple(a+12 for a in z.getpixel((0,0))))
    elif k in [8,9,10,11,53,54]:
        w=np.sin(2.6*x+.5*np.sin(y))*.5+np.cos(y*1.65+x*1.65)*.25
        h+=w*2;rough+=w*.98;gloss=38
    elif k in [6,12,33,47,60]:
        veins=np.sin(y*.93+2*np.sin(x*.04)+noise(10)*3)*.3
        h+=veins;rough+=veins+noise(38)*.3;gloss=67
    elif k in [14,15,38]:gloss=194
    if k==16:
        put(z,'06',49,41,158,145,milk);put(z,'계산대',77,201,102,23,gold)
    if k in [17,19,21]:
        put(z,'HOMEWAY',51,18,151,16,ink);put(z,['장바구니 영수증','교환 · 환불 접수','입고 확인서'][(k-17)//2],51,40,149,11,ink)
        for row in range(8):
            v=66+row*15
            put(z,['우유','국산차','종량제봉투','고객번호','오후 배송','할인','부가세','합계'][row] if k==17 else ['접수','담당자','수량','번호','품목','서명','확인','합계'][row],23,v,52,9,ink)
            put(z,str(rng.integers(1010,9190)),181,v,42,9,ink)
            d.line((25,v+12,228,v+12),fill='#a9a594')
        for a in range(36,222,3):d.line((a,202,a,226),fill=ink,width=int(rng.integers(1,3)))
    if k==18:
        put(z,'영업이 종료되었습니다',21,80,214,51,milk);put(z,'이용해 주셔서 감사합니다',42,151,172,24,gold)
    if k==20:
        put(z,'교환 · 환불',24,30,111,30,milk);put(z,'호출번호',24,95,62,26,milk)
        put(z,'047',103,80,129,76,'#ffa964'); d.line((22,179,232,179),fill=green,width=3);put(z,'대기 고객    1명',105,194,124,29,milk)
    if k in [22,23,24]:
        put(z,['하루','볶은 곡물','숲길'] [k-22],47,69,160,63,ink if k==23 else milk)
        put(z,['저지방 우유','바삭한 한 끼','깊은 보리차'][k-22],52,151,154,23,ink if k==23 else milk)
        d.arc((42,29,214,220),9,168,fill=gold,width=4)
        put(z,['900 mL','350 g','500 mL'][k-22],91,217,74,11,ink if k==23 else milk);gloss=135
    if k in [25,26,27,28,29,30,31]:
        s,b=[('B1','식당가   ·   카페'),('1F','식품   ·   생활'),('2F','패션   ·   잡화'),('시식 행사','오늘 구운 왕만두'),('직원 전용','시설관리팀'),('정리 중','잠시만 기다려 주세요'),('홈웨이','셀프 계산을 시작합니다')][k-25]
        c=ink if k in [28,30] else milk
        put(z,s,24,41,92 if k<28 else 164,85,c);d.line((24,151,231,151),fill=gold,width=5);put(z,b,24,179,195,42,c)
    if k in [32,34,35,36]:
        j=[32,34,35,36].index(k);c=ink if k==35 else milk
        put(z,str(10+j),23,27,100,85,c);put(z,['라면 · 간편식','과자 · 간식','음료 · 생수','커피 · 양념'][j],24,141,205,37,c)
        put(z,['INSTANT FOOD','SNACKS','DRINKS','COFFEE'][j],24,199,136,18,c)
    if k==37:
        d.rounded_rectangle((19,22,236,230),8,outline='#596569',width=3)
        for r in range(4):
            for j in range(3):
                d.rounded_rectangle((40+62*j,34+51*r,87+62*j,74+51*r),5,fill='#44474b')
                put(z,'123456789*0#'[3*r+j],56+62*j,44+51*r,15,20,milk)
    if k in [44,45,46,48,49,55]:
        edge=np.maximum(0,1-np.minimum.reduce([x,y,255-x,255-y])/78)
        a=noise(17)*.28+noise(97)*.32
        if k in [44,45]:
            drops=np.zeros_like(x)
            for i in range(410):
                u,v=rng.integers(6,250,2);r=rng.uniform(.22,2.1)
                drops[v-4:v+5,u-4:u+5]=np.maximum(0,1-((y[:9,:9]-4)**2*.52+(x[:9,:9]-4)**2)/(r*r))
            alpha=(edge**2*(.85+a)+drops*.7)*164+4;h+=drops*25;gloss=215
        elif k==46:
            alpha=np.maximum(0,1-((x-128)/119)**2-((y-128)/115)**2)**2*161
            z.paste('#161616',(0,0,256,256));gloss=1
        elif k in [48,49]:
            r=np.hypot((x-128)/108,(y-128)/105)+a*.42
            alpha=np.clip((.96-r)*24,0,1)*(58+noise(31)*33);h+=np.exp(-((r-.91)*60)**2)*4;gloss=241
        else:
            q=(x-123-.002*(y-110)**2)
            alpha=np.exp(-(q/11)**2)*np.sin(y/255*np.pi)**2*(61+a*65)
            z.paste('#211b13',(0,0,256,256))
    if k in [53,54,60]:
        j=[53,54,60].index(k)
        # Carton sleeves with separate product illustration, brand, quantity and flavour.
        paper=['#293a58','#456042','#8b4c3b'][j]
        z=Image.new('RGB',(256,256),paper)
        d=ImageDraw.Draw(z)
        d.ellipse((-60,161,318,324),fill=['#bfc5e0','#bacc9b','#d88864'][j])
        for a,b,r in [(183,152,39),(150,181,31),(202,188,28)]:
            d.ellipse((a-r,b-r,a+r,b+r),fill=['#f7e6ce','#bdcc92','#68433c'][j],outline='#eac997',width=3)
            for n in range(50):
                u=n*2.39
                d.ellipse((a+.86*r*np.sqrt(n/50)*np.cos(u)-2,b+.86*r*np.sqrt(n/50)*np.sin(u)-1,a+.86*r*np.sqrt(n/50)*np.cos(u)+1,b+.86*r*np.sqrt(n/50)*np.sin(u)+1),fill=['#be9c6a','#8a9963','#402924'][j])
        put(z,'밀오후',22,24,73,24,milk)
        put(z,['바닐라빈','제주 녹차','더블초코'][j],21,63,185,44,milk)
        put(z,'ICE CREAM',23,116,80,12,gold)
        put(z,'4개입',23,199,54,23,ink)
        for i in range(6):d.line((219+i*3,20,219+i*3,46),fill=milk,width=1+i%2)
        gloss=129; h=rough*.69
    if k in [39,47]:
        u=x/256;v=y/256
        du=(x+5*((y//8)%2))%10-5
        dv=(y%8)-4
        scales=np.exp(-((dv+du**2*.12-1)**2)*.88)
        glint=noise(41)+scales*.65
        back=np.clip((.42-v+.012*np.sin(63*u))*4,0,1)
        if k==39:
            blue=np.stack([115+27*v,108+17*v,79+13*v],axis=-1)
            ventral=np.stack([182+52*v,165+54*v,106+71*v],axis=-1)
        stripes=np.maximum(0,np.cos(130*u+2*np.sin(32*v)+noise(16)*.4))**4
        blue=np.stack([48+22*v,85+36*v,94+27*v],axis=-1)
        ventral=np.stack([151+60*v,173+38*v,176+23*v],axis=-1)
        p=blue*back[:,:,None]+ventral*(1-back[:,:,None])
        z=Image.fromarray(np.clip(p+(glint*23-stripes*back*(5 if k==39 else 40))[:,:,None],0,255).astype('uint8'))
        h=glint*1.7;gloss=180+glint*57;metal=66
    if k==50:
        put(z,'행사 상품',19,27,146,44,red);put(z,'2,980',35,109,183,92,ink);put(z,'원',215,179,19,20,ink)
    if k in [51,52,56,57,58,59]:
        j=[51,52,56,57,58,59].index(k);c=ink if j<3 else milk
        put(z,['COFFEE','한끼 식당','재고 확인','저온 보관','아메리카노','교환 접수'][j],25,37,203,47,c)
        put(z,['마지막 주문 21:30','식기 반납구','12 / 16','-18°C','TAKE OUT','047'][j],31,134,185,48,c)
        d.line((25,104,225,104),fill=gold,width=4)
    if k in [61,62,63]:rough+=noise(15)*2;h+=noise(22)*5
    base=np.array(z).astype(float)+rough[:,:,None]*13
    gy,gx=np.gradient(h*.25)
    normal=np.stack((-gx,gy,np.ones_like(h)),axis=-1)
    normal/=np.linalg.norm(normal,axis=2,keepdims=True)
    packed=np.stack([metal+rough*5,242+rough*23,0*x,gloss+rough*42],axis=-1)
    for target,pixels in zip(sheets,[np.dstack((base,alpha)),packed,127.5*(1+normal)]):
        target.paste(Image.fromarray(np.clip(pixels,0,255).astype('uint8')),((k%8)*N,(k//8)*N))
for name,sheet in zip(['Print','Mask','Grain'],sheets):sheet.save(out/(name+'.png'))
