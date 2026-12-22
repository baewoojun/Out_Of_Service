"""Original Baneul shop stationery, care pictograms, and steel drum finish for the B1 laundry."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import numpy as np

root=Path("Assets/OutOfService")
font=root/"Art/Fonts/Pretendard-SemiBold.ttf"
atlas=Image.new("RGB",(2048,2048))
cream="#e2ddc9";blue="#1b4050";mint="#60a79d";yellow="#efbe58";red="#a94225";green="#19514f";ink="#202e31"
rng=np.random.default_rng(21345)
def page(tile,size,fill=cream):
    global pic,d,number
    pic=Image.new('RGB',size,fill)
    d=ImageDraw.Draw(pic)
    number=tile

def label(x,y,s,n,col=ink,a="lm"):
    d.text((x,y),s,fill=col,font=ImageFont.truetype(str(font),n),anchor=a)

def line(points,col,w=2):
    d.line(points,fill=col,width=w,joint='curve')

def save():
    source=np.array(pic.resize((478,478),Image.Resampling.LANCZOS),dtype='f')
    noise=rng.normal(0,2.6,(478,478,1))
    v=np.pad(source+noise,((17,17),(17,17),(0,0)),mode="edge")
    atlas.paste(Image.fromarray(v.clip(0,255).astype('uint8')),(512*(number%4),512*(number//4)))

page(0,(720,148),blue)
line([(23,81),(58,42),(94,89),(125,56)],yellow,13)
label(145,73,"SEWO",103,cream)
label(690,77,"8700 S",46,cream,"rm")
save()

page(1,(1000,120),"#e4bb61")
for i in range(100):
    x=i*10
    line((x,0,x,48 if i%10==0 else 34 if i%5==0 else 22),ink,3 if i%5==0 else 2)
    line((x,119,x,87 if i%10==0 else 108),ink,2)
    if i%10==0:label(x+9,67,str(40+i//10),36,red if i==0 else ink)
save()

page(2,(516,136),"#b9bfb6")
for i in range(4):
    for j in range(5):
        x=15+i*127+18*j
        y=30+((j*i)%5)*7
        line((x,y,x+14,30+(((j+1)*i)%5)*7),blue,5)
    label(62+127*i,100,["A","B","C","D"][i],27,ink,"mm")
save()

page(3,(350,510))
d.rectangle((0,0,350,96),fill=green)
label(22,49,"바늘   /   수선 접수증",32,cream)
label(24,146,"수령 번호",22)
label(321,147,"217",63,red,"rm")
for j,(a,b) in enumerate([("종류","청바지"),("요청","기장 수선"),("수량","1 벌"),("담당","야간조")]):
    y=221+j*47
    line((22,y-24,328,y-24),ink)
    label(24,y,a,20)
    label(324,y,b,25,ink,"rm")
for x in range(27,320,6):line((x,417,x,457),ink,int(rng.integers(1,5)))
label(175,483,"수령 시 접수증을 제시해 주세요",18,ink,'mm')
save()

page(4,(620,166),cream)
d.rectangle((0,0,168,166),fill=green)
label(84,86,"바늘",48,cream,"mm")
label(203,53,"세탁 완료",39,green)
label(204,113,"의류 수령용",28,ink)
for x in range(444,585,6):line((x,49,x,125),ink,int(rng.integers(2,5)))
save()

page(5,(460,622),"#dbdaca")
d.rectangle((0,0,460,128),fill=blue)
label(26,48,"바늘   세탁·수선",43,cream)
label(30,99,"BANEUL    /    CLEANERS",18,yellow)
label(26,177,"기본 요금 안내",32,ink)
for j,(a,b) in enumerate([("와이셔츠","2,500"),("바지 · 스커트","4,500"),("니트","5,500"),("재킷","7,000"),("코트","12,000")]):
    y=246+57*j
    line((26,y-29,434,y-29),green)
    label(26,y,a,25)
    label(434,y,b+" 원",26,ink,"rm")
line((26,507,434,507),ink,3)
label(26,547,"소재와 오염에 따라 달라집니다.",21)
label(26,583,"수선은 접수대에 문의해 주세요.",21)
save()

page(6,(380,310),cream)
line((18,24,362,24),mint,4)
label(24,61,"바늘  |  보관용",31,green)
label(21,146,"수령",36,ink)
label(348,142,"216",93,red,"rm")
for x in range(30,351,7):
    line((x,217,x,272),ink,int(rng.integers(1,6)))
save()

page(7,(788,176),green)
d.rectangle((0,0,217,176),fill=cream)
label(107,85,"바늘",67,green,"mm")
label(500,84,"세탁물 수령",73,cream,"mm")
save()

def care(x,y,i,r,col):
    if i==0:
        line([(x-r,y-r*.6),(x-r*.71,y+r*.7),(x+r*.71,y+r*.7),(x+r,y-r*.6)],col,6)
        line([(x-r*.92+k*.31*r,y-r*.26+(k%2)*9) for k in range(7)],col,5)
        label(x,y+int(r*.27),"40",int(r*.62),col,"mm")
    if i==1:
        d.rectangle((x-r,y-r,x+r,y+r),outline=col,width=6)
        d.ellipse((x-r*.87,y-r*.87,x+r*.87,y+r*.87),outline=col,width=5)
        d.ellipse((x-5,y-5,x+5,y+5),fill=col)
    if i==2:
        line([(x-r,y+r*.6),(x+r,y+r*.6),(x+r*.6,y-r*.6),(x-r*.2,y-r*.6)],col,6)
        line([(x-r,y+r*.6),(x-r*.4,y-r*.09),(x+r*.6,y-r*.09)],col,6)
        for i in (-1,1):d.ellipse((x+i*12-5,y+4,x+i*12+5,y+14),fill=col)
    if i==3:
        d.ellipse((x-r,y-r,x+r,y+r),outline=col,width=6)
        label(x,y,"P",int(r*1.42),col,"mm")
for i in range(2):
    page(8+i,(658,147),blue if i==0 else "#7c3e29")
    care(83,73,i,44,cream)
    label(177,74,["세탁","건조"][i],66,cream)
    label(619,75,["WASH","DRY"][i],43,yellow,"rm")
    save()

page(10,(694,258),"#17232a")
label(34,62,"ECO   /   표준",57,cream)
label(658,59,"19 kg",48,mint,"rm")
line((32,111,656,111),mint)
for i,t in enumerate(["세탁","헹굼","탈수"]):
    label(50+i*206,178,t,43,cream)
    d.ellipse((166+i*206,163,192+i*206,189),fill=yellow if i==0 else "#71817c")
save()

page(11,(410,625),cream)
label(22,55,"의류 관리 기호",47,green)
label(23,106,"CARE GUIDE",23,ink)
for i,t in enumerate(["물세탁","저온 건조","다림질","드라이클리닝"]):
    y=193+119*i
    line((21,y-60,388,y-60),green)
    care(77,y,i,37,ink)
    label(153,y,t,36,blue)
save()
page(12,(700,200),blue)
label(34,95,"수선 대기",69,cream)
label(664,99,"B  /  02",49,yellow,"rm")
save()
for i in range(2):
    page(13+i,(360,443),["#83b6b0","#bf9663"][i])
    for radius,tint in [(198,cream),(171,["#17685d","#873d27"][i])]:
        d.ellipse((180-radius,180-radius,180+radius,180+radius),fill=tint)
    label(180,106,"하루숲",41,cream,"mm")
    label(180,185,["세탁세제","섬유유연제"][i],52,cream,"mm")
    label(180,260,["코튼","시트러스"][i],30,cream,"mm")
    label(180,397,"농축  ·  2.5 L",28,ink,"mm")
    save()

# A radially brushed perforated steel drum, mapped on a physically recessed cap.
page(15,(512,512))
y,x=np.mgrid[:512,:512]/255.5-1
r=np.hypot(x,y)
theta=np.arctan2(y,x)
tone=(48+9*np.sin(6*theta)*r+13*np.cos(2*theta+1)*r+5*np.sin(140*r)+rng.normal(0,3,x.shape))
tone+=12*np.exp(-((r-.28)*70)**2)+25*np.exp(-((r-.90)*80)**2)
for i in range(8):
    count=18+6*i
    rr=.32+i*.075
    da=2*np.pi/count
    arc=rr*((theta+i*.41*da+da/2)%da-da/2)
    radius=np.hypot(arc,r-rr)
    tone[radius<.024]+=24
    tone[radius<.018]*=.25
pic=Image.fromarray(np.uint8(np.clip(tone[...,None]*np.array([.86,1.,1.06]),0,255)))
save()
atlas.save(root/'Art/Closing/Baneul.png')
