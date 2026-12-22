import os, random, math, sys
S=os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
from PIL import Image, ImageDraw, ImageFont, ImageFilter
import numpy as np
NOTO=S+'/g/Assets/OutOfService/UI/Fonts/NotoSansKR.ttf'
def F(sz,w=700):
    f=ImageFont.truetype(NOTO,sz)
    try: f.set_variation_by_axes([w])
    except Exception: pass
    return f
random.seed(8); im=Image.new('RGB',(1024,1024),(230,229,224)); d=ImageDraw.Draw(im)
def T(x,y,s,sz,c,w=700,a='mm'): d.text((x,y),s,font=F(sz,w),fill=c,anchor=a)
def bars(x,y,w,n,c=(90,90,96),gap=7,h=2):
    for i in range(n):
        e=w*(random.uniform(.55,.95) if i%4==3 else random.uniform(.9,1)); q=x
        while q<x+e: L=random.uniform(6,20); d.rectangle((q,y+i*gap,min(q+L,x+e),y+i*gap+h-1),fill=c); q+=L+3
# 1. 배관 계통도 0,0-512,384 : 본관 단면 + 배관
d.rectangle((0,0,511,383),fill=(236,238,236)); d.rectangle((6,6,505,377),outline=(60,70,90),width=2)
T(16,22,'본관 급수·난방 배관 계통도',17,(30,40,60),700,'lm'); T(496,22,'시설관리본부  S=1:200',9,(70,80,96),500,'rm')
x0,x1=40,390; fl=['R']+[str(i)+'F' for i in range(12,0,-1)]+['B1']; y0=42; h=23.5
for i,f in enumerate(fl):
    y=y0+i*h; d.line((x0,y,x1,y),fill=(120,126,138),width=1); T(24,y+12,f,10,(60,70,90),600)
    if f!='R':
        for j in range(1,8): d.line((x0+j*43.75,y,x0+j*43.75,y+h),fill=(196,200,206),width=1)
d.line((x0,y0+14*h,x1,y0+14*h),fill=(120,126,138),width=1)
for x in (x0,x1): d.line((x,y0,x,y0+14*h),fill=(70,76,90),width=2)
for k,(x,c) in enumerate([(62,(30,90,190)),(70,(200,50,40)),(206,(30,90,190)),(214,(200,50,40)),(350,(30,90,190)),(358,(200,50,40)),(282,(40,140,70))]):
    d.line((x,y0+4,x,y0+13.5*h),fill=c,width=2)
    for i in range(1,14):
        y=y0+i*h+6+(k%2)*6; L=[54,46,50,42,-58,-50,30][k]; d.line((x,y,x+L,y),fill=c,width=1); q=x+L; d.rectangle((q-3,y-2,q+3,y+2),outline=c)
        if (i+k)%3==0: d.polygon([(x-4,y-3),(x+4,y+3),(x+4,y-3),(x-4,y+3)],outline=c)
d.rectangle((100,y0+13*h+3,150,y0+14*h-2),fill=(250,236,232),outline=(200,50,40),width=2); T(125,y0+13.5*h,'보일러',9,(200,50,40)); d.rectangle((226,y0+13*h+3,272,y0+14*h-2),fill=(232,238,250),outline=(30,90,190),width=2); T(249,y0+13.5*h,'펌프실',9,(30,90,190))
d.rectangle((300,y0-12,344,y0+10),fill=(232,238,250),outline=(30,90,190),width=2); T(322,y0-1,'물탱크',9,(30,90,190))
for i,(c,s) in enumerate([((30,90,190),'급수'),((200,50,40),'난방'),((40,140,70),'소화')]): d.line((404,56+i*16,430,56+i*16),fill=c,width=3); T(438,56+i*16,s,11,(50,60,76),600,'lm')
for i in range(17): d.line((404,120+i*13,496,120+i*13),fill=(170,176,184)); bars(408,124+i*13,38,1); bars(456,124+i*13,32,1)
d.line((450,120,450,328),fill=(170,176,184)); d.rectangle((404,336,496,370),outline=(60,70,90)); T(450,346,'12F 밸브 교체 요',9,(190,30,30),700); T(450,360,'06. 11. 24',8,(190,30,30),500)
d.ellipse((196,y0+h-2,232,y0+2*h+4),outline=(210,30,30),width=2); d.ellipse((50,y0+9*h-2,84,y0+10*h+4),outline=(210,30,30),width=2)
# 2. 화이트보드 아이디어 512,0-1024,256
bx,by=512,0; d.rectangle((512,0,1023,255),fill=(238,239,236)); B=(28,60,150); R=(200,40,40); G=(30,130,70); K=(40,42,50)
for i in range(26): x,y=random.uniform(520,1010),random.uniform(6,248); d.line((x,y,x+random.uniform(20,60),y+random.uniform(-6,6)),fill=(222,224,224),width=random.randint(3,7))
d.ellipse((bx+196,by+96,bx+316,by+152),outline=B,width=3); T(bx+256,by+124,'야간 순찰 로봇',15,B,600)
nd=[(80,60,'바퀴 4개?',K),(430,50,'센서  3 → 5',G),(90,200,'전선 정리!!',R),(440,200,'발표 12/4',R),(256,34,'배터리 40분',G),(256,222,'이름 : 한울이',B)]
for x,y,s,c in nd:
    d.line((bx+256+(x-256)*.42,by+124+(y-124)*.42,bx+256+(x-256)*.68,by+124+(y-124)*.72),fill=c,width=2); T(bx+x,by+y,s,14,c,500); w=len(s)*6
    d.line((bx+x-w,by+y+12,bx+x+w,by+y+10),fill=c,width=2)
for i in range(3): d.rectangle((bx+24+i*34,by+92+i*5,bx+50+i*34,by+112+i*5),outline=K,width=2)
d.line([(bx+350,by+150),(bx+378,by+120),(bx+392,by+134),(bx+420,by+96),(bx+446,by+110),(bx+480,by+82)],fill=G,width=3); d.line((bx+348,by+80,bx+348,by+158,bx+486,by+158),fill=K,width=2)
# 3. 안내판 4개 256x64
def sign(x,y,bg,fg,a,b): d.rectangle((x,y,x+255,y+63),fill=bg); d.rectangle((x+4,y+4,x+251,y+59),outline=fg,width=2); T(x+128,y+(25 if b else 32),a,24 if len(a)<12 else 19,fg); b and T(x+128,y+47,b,11,fg,500)
sign(512,256,(30,66,110),(240,242,240),'정  숙','휴대전화는 무음으로'); sign(768,256,(226,180,30),(24,24,24),'레이저 사용 중 주의','보안경 착용 · 자리 비우지 않기')
sign(512,320,(238,238,232),(40,60,100),'우편물 접수 09:00 ~ 17:00','등기 · 택배는 대장에 서명 후 수령'); sign(768,320,(26,110,66),(240,244,240),'안전화 · 안전모 착용','작업 전 공구 점검')
# 4. 칠판: 시험 안내 0,384-512,576
a=np.zeros((192,512,3),float); n=np.random.default_rng(3).normal(0,1,(192,512)); from scipy.ndimage import gaussian_filter as gf
g=gf(n,(3,26)); g/=g.std(); g2=gf(n,14); g2/=g2.std(); a[:]=(36,66,54); a+=(g*3+g2*4)[...,None]; im.paste(Image.fromarray(np.clip(a,0,255).astype('uint8')),(0,384)); W=(226,230,222); Y=(226,206,120)
T(256,414,'기 말 고 사',30,W,600); d.line((150,436,362,435),fill=W,width=2); T(96,470,'과목 : 경영학원론',18,W,400,'lm'); T(96,502,'시간 : 10:00 ~ 11:15',18,W,400,'lm'); T(96,534,'휴대전화 끄고 가방 안에',16,Y,400,'lm'); T(430,500,'남은 시간',13,W,400); T(430,528,'7분',30,Y,600)
# 5. CCTV 4장 512,384-768,576 (128x96)
for i,(nm) in enumerate(['1F 로비','4F 복도','B1 주차','신호 없음']):
    x,y=512+(i%2)*128,384+(i//2)*96; c=np.zeros((96,128)); yy,xx=np.mgrid[0:96,0:128]
    if i<3:
        cx,cy=[(64,36),(40,30),(84,40)][i]; r=np.maximum(abs(xx-cx)/64,abs(yy-cy)/[34,40,26][i]); c=40+70*np.clip(r,0,1.4); c=np.where(r<.28,16,c); c=np.where((abs((xx-cx)*.9-(yy-cy))<1.2)|(abs((xx-cx)*.9+(yy-cy))<1.2),c*.5,c); c=np.where((yy>cy)&(r>.28),c*.72,c)
        for q in (.45,.65,.9): c=np.where((abs(r-q)<.02)&(yy<cy),c*1.6,c)
    else: c[:]=24
    c=c+np.random.default_rng(i).normal(0,9,(96,128)); c*=np.where(yy%3==0,.8,1); im.paste(Image.fromarray(np.clip(np.dstack([c*.80,c*1.02,c*.92]),0,255).astype('uint8')),(x,y))
    if i<3: T(x+6,y+9,nm,10,(220,236,226),600,'lm'); T(x+122,y+88,'02:17:4%d'%i,8,(220,236,226),500,'rm')
    else: T(x+64,y+48,nm,16,(200,216,206),600)
# 6. 번호 1..160  (32x16) 0,576-512,736
for i in range(160):
    x,y=(i%16)*32,576+(i//16)*16; d.rectangle((x,y,x+31,y+15),fill=(238,236,226)); T(x+16,y+7.5,'%03d'%(i+1),12,(26,30,40),700)
# 7. 종이 6장 128x180 0,736 : 시험지 A, 시험지 B(푼 것), 채용 4장
for i in range(2):
    x,y=i*128,736; d.rectangle((x,y,x+127,y+179),fill=(240,240,236)); T(x+64,y+12,'경영학원론 기말고사',9,(20,20,24),700); d.rectangle((x+8,y+22,x+120,y+36),outline=(60,60,60)); T(x+12,y+29,'학번',7,(40,40,40),500,'lm'); T(x+66,y+29,'이름',7,(40,40,40),500,'lm'); d.line((x+62,y+22,x+62,y+36),fill=(60,60,60))
    for j in range(8):
        qx,qy=x+8+(j//4)*58,y+46+(j%4)*33; T(qx,qy,str(j+1)+'.',7,(20,20,24),700,'lm'); bars(qx+9,qy-2,42,2,gap=5)
        for m in range(4): T(qx+6,qy+11+m*5.4,'①②③④'[m],5,(40,40,40),500,'mm'); bars(qx+11,qy+10+m*5.4,30,1)
        if i==1 and j<5: m=random.randrange(4); d.line((qx+2,qy+11+m*5.4,qx+6,qy+15+m*5.4,qx+13,qy+5+m*5.4),fill=(30,50,170),width=2)
    if i==1: T(x+86,y+29,'20학번',7,(30,50,170),500,'lm')
jobs=[('신입사원 공개채용','서류 ~ 11. 27','관리 · 영업 · 생산',(24,60,120)),('인턴 모집','3개월 · 학점 인정','마케팅 / 디자인',(190,80,30)),('교내 근로장학생','주 15시간','이전 물품 정리 보조',(34,110,80)),('모의 면접 신청','매주 수 14:00','상담 창구 2번',(120,40,90))]
for i,(a,b,c,k) in enumerate(jobs):
    x,y=256+i*128,736; d.rectangle((x,y,x+127,y+179),fill=(240,239,233)); d.rectangle((x,y,x+127,y+40),fill=k); T(x+64,y+20,a,14,(244,244,240)); T(x+64,y+58,b,12,k,700); T(x+64,y+76,c,10,(50,50,56),600); bars(x+14,y+92,100,8); d.rectangle((x+30,y+156,x+98,y+172),outline=k); T(x+64,y+164,'문의 106호',8,k,600)
# 8. OMR 768,736 96x180
d.rectangle((768,736,863,915),fill=(244,232,226)); T(816,746,'답안지',9,(180,60,60))
for i in range(20):
    for j in range(5): x,y=790+j*14,762+i*7.4; d.ellipse((x-3,y-2.2,x+3,y+2.2),outline=(200,110,110),fill=(20,20,24) if (i*7%5==j and i<13) else None)
# 9. 택배 송장 864,736 160x90 / 반송 딱지 / 프린터 화면
d.rectangle((864,736,1023,825),fill=(240,240,236)); d.rectangle((864,736,1023,752),fill=(30,70,130)); T(872,744,'택배 운송장',10,(240,240,240),700,'lm'); T(872,764,'받는 곳  한울대학교 본관 111호',8,(30,30,34),600,'lm'); bars(872,774,96,4)
x=872
while x<1010: w=random.choice([1,1,2,3]); d.rectangle((x,804,x+w-1,820),fill=(20,20,20)); x+=w+random.choice([1,2,2])
d.rectangle((864,828,1023,870),fill=(190,36,30)); T(944,849,'반  송',24,(244,240,236)); d.rectangle((864,872,1023,914),fill=(238,236,226)); T(944,886,'수취인 이사',15,(190,36,30)); T(944,904,'신관으로 재발송',9,(60,60,66),500)
# 10. 배너 두 개 128x344
for i,(x,k,a,b,c) in enumerate([(768,(22,84,120),'학생성공','센터','진로 · 취업 · 학습 상담'),(896,(206,96,36),'이력서','사진 촬영','11월 매주 금요일')]):
    d.rectangle((x,392,x+127,735),fill=k); d.rectangle((x,392,x+127,398),fill=(240,236,226)); T(x+64,440,a,25,(244,244,240)); T(x+64,472,b,25,(244,244,240)); d.line((x+30,496,x+98,496),fill=(244,244,240),width=2); T(x+64,514,c,10,(236,236,228),500)
    if i==0:
        for j in range(5): d.rectangle((x+24+j*17,640-j*16,x+36+j*17,660),fill=(240,200,90)); 
        d.line((x+22,618,x+104,546),fill=(244,244,240),width=3)
    else: d.rectangle((x+34,550,x+94,628),fill=(238,236,228)); d.ellipse((x+50,562,x+78,592),fill=(170,130,100)); d.pieslice((x+38,594,x+90,660),180,360,fill=(40,50,80))
    T(x+64,690,'1층 106호',13,(244,244,240)); T(x+64,712,'한울대학교',10,(236,236,228),500)
# 11. 안내 책자 4권 64x134 512,576
for i,(a,b,k) in enumerate([('장학금','안내',(40,120,80)),('마음','상담실',(150,90,140)),('복학','휴학',(40,80,150)),('취업','성공기',(200,120,30))]):
    x=512+i*64; d.rectangle((x,576,x+63,709),fill=(236,234,226)); d.rectangle((x,576,x+63,640),fill=k); T(x+32,600,a,15,(244,244,240)); T(x+32,620,b,15,(244,244,240)); bars(x+8,652,48,5); d.ellipse((x+20,688,x+44,704),outline=k,width=2)
d.rectangle((512,710,767,735),fill=(40,56,84)); T(640,722,'열쇠 반출 시 대장 기록',13,(240,240,236))
# 12. 아래 줄 916-1024
d.rectangle((0,916,127,1011),fill=(16,30,52)); T(64,934,'출력 중지',14,(255,190,70)); d.rectangle((12,950,116,958),outline=(150,190,230)); d.rectangle((12,950,72,958),fill=(70,160,230)); T(64,972,'58%',17,(220,236,250)); T(64,994,'노즐 23°C  베드 22°C',8,(160,190,220),500)
for i,(s,k) in enumerate([('오늘 할 일\n12장 복습\n단어 50개',(246,226,120)),('화이팅!',(250,170,190)),('D-13',(170,220,240)),('우산\n챙기기',(190,230,160))]):
    x=128+i*96; d.rectangle((x,916,x+95,1011),fill=k); L=s.split('\n')
    for j,q in enumerate(L): T(x+48,964+(j-(len(L)-1)/2)*24,q,17 if len(L)>2 else 22,(40,44,70),500)
d.rectangle((512,916,767,1011),fill=(238,238,232)); T(640,938,'좌석 이용 안내',17,(30,60,110)); bars(540,956,200,6,gap=8)
# 대장(표) 768-1024
d.rectangle((768,916,1023,1011),fill=(240,238,230)); T(896,926,'열쇠 반출 대장',11,(30,30,40))
for i in range(9): d.line((774,936+i*8.6,1018,936+i*8.6),fill=(150,150,150)); i<6 and [bars(q,940+i*8.6,w,1,(50,60,130)) for q,w in ((780,30),(824,60),(900,40),(960,44))]
d.rectangle((0,1012,1023,1023),fill=(230,229,224))
a=np.asarray(im).astype(float); a*= (1+gf(np.random.default_rng(5).normal(0,1,(1024,1024)),18)[...,None]*.7); im=Image.fromarray(np.clip(a,0,255).astype('uint8'))
q=86
while True:
    im.save(S+'/w_H/_atlas.jpg',quality=q,subsampling=1,optimize=True)
    if os.path.getsize(S+'/w_H/_atlas.jpg')<250000: break
    q-=4
print(q,os.path.getsize(S+'/w_H/_atlas.jpg'))
for p in 'rg': im.save(S+f'/{p}/Assets/Maps/University/Textures/atlas_H_c.jpg',quality=q,subsampling=1,optimize=True)
