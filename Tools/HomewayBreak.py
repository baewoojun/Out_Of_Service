"""Homeway 2F staff break. Original print master for importer decals, not UI."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import numpy as np

rng=np.random.default_rng(10491)
out=Image.new("RGB",(2048,2048))
font="Assets/OutOfService/Art/Fonts/Pretendard-SemiBold.ttf"
pine="#173e3d";brick="#932d24";ink="#263236";cream="#ece5d3";ochre="#d9a94d"
def page(i,size=(400,566),color=cream):
    global canvas,d,number
    canvas=Image.new("RGB",size,color)
    d=ImageDraw.Draw(canvas);number=i
def label(x,y,value,n,col=ink,anchor="lm"):
    d.text((x,y),value,font=ImageFont.truetype(font,n),fill=col,anchor=anchor)
def bar(x,y,w,h,col=pine):
    d.rectangle((x,y,x+w,y+h),fill=col)
def send():
    image=canvas.resize((478,478),Image.Resampling.LANCZOS)
    a=np.pad(np.array(image,dtype='f'),((17,17),(17,17),(0,0)),mode='edge')
    a+=rng.normal(0,2.7,(512,512,1))
    out.paste(Image.fromarray(a.clip(0,255).astype('uint8')),(number%4*512,number//4*512))

for i,(title,sub,color) in enumerate([
        ("마감 근무표","의류 · 잡화   |   야간 근무조",pine),
        ("냉장고 비워 주세요","공용 냉장고 정리 안내",brick),
        ("휴게실 점검표","시설관리팀   |   주간 위생 점검",ink)]):
    page(i)
    bar(23,28,354,3,color)
    label(26,54,"HOMEWAY     /     2F",15,color)
    label(375,54,"직원 게시용",14,color,"rm")
    label(24,106,title,40,color)
    label(26,153,sub,20)
    if i==1:
        bar(25,190,350,136,color)
        label(200,229,"매주 금요일",24,cream,"mm")
        label(200,275,"오후 10시",42,cream,"mm")
        for j,line in enumerate(["이름과 날짜를 적어 주세요.","퇴근 전 음식을 챙겨 주세요.","낡은 용기는 정리합니다."]):
            label(29,364+j*48,str(j+1).zfill(2),19,brick)
            label(70,364+j*48,line,21)
    else:
        cols=[24,158,230,302,376]
        bar(24,185,352,38,color)
        for j,title in enumerate(["구역","금","토","일"] if not i else ["점검 항목","수","목","금"]):
            label((cols[j]+cols[j+1])/2,203,title,18,cream,"mm")
        for col in cols:bar(col,223,1,270,ink)
        for row,name in enumerate((["여성복","남성복","아동복","여행용품","서비스","당직"] if not i else ["전자레인지","커피포트","작업대","쓰레기통","개인 사물함","소등 확인"])):
            y=245+45*row
            if row%2==0:bar(26,y-20,129,41,"#d4d0bf")
            bar(24,y+22,352,1,ink)
            label(92,y,name,18,ink,"mm")
            for j,x in enumerate((194,266,338)):
                if not i:
                    v=["강윤","이진","휴무","이선","김율","박현","정원"][(row*3+j*2)%7]
                    label(x,y,v,17,brick if v=="휴무" else ink,"mm")
                elif j<2 or row<=1:
                    d.line((x-12,y,x-3,y+8,x+int(rng.integers(6,18)),y-12),fill="#274f75",width=3)
    bar(24,513,352,2,color)
    label(26,537,"홈웨이   ·   운영지원팀",16,color)
    send()

page(3,(980,83),pine)
label(22,41,"HOMEWAY",36,cream)
label(490,41,"직원 게시판",47,cream,"mm")
label(952,42,"02   /   휴게실",30,cream,"rm")
send()
page(4,(396,364),"#c38a40")
bar(0,0,396,64,"#47271b")
label(198,30,"BAREUN  •  COFFEE",25,cream,"mm")
label(198,119,"바른커피",61,"#462619","mm")
label(198,173,"마일드  블렌드",27,ink,"mm")
for a,b,c in [(258,88,cream),(258,71,"#d6ba93"),(258,63,"#482a1d"),(258,50,"#563021")]:
    d.ellipse((198-int(b*.78),a-int(b*.68),198+int(b*.78),a+int(b*.68)),fill=c)
label(198,338,"커피믹스   /   50개입",20,ink,"mm")
send()
page(5,(870,186),"#cc8e3d")
bar(0,0,130,186,"#683524");bar(772,0,100,186,"#683524")
label(451,87,"바른커피   마일드",71,"#482b1e","mm")
send()
page(6,(560,290),"#e1c899")
bar(16,19,527,252,pine)
label(280,80,"한줄식당",60,cream,"mm")
label(280,158,"어묵 야채김밥",43,"#eec975","mm")
label(280,226,"매장 조리     ·     구입 후 바로 드세요",21,cream,"mm")
send()
page(7,(798,100),cream)
bar(0,0,62,100,brick)
label(107,49,"한줄식당     |     좋은 하루 보내세요",37,pine)
send()
page(8,(416,416),"#1d2623")
for i in range(1750):
    x,y=rng.normal(208,110,2)
    if (x-208)**2+(y-208)**2>180**2:continue
    d.ellipse((x-11,y-7,x+11,y+9),fill=rng.choice(["#c6b898","#e9deca","#e8d4ac","#dbd5b8"]))
for x,y,r,c in [(216,233,56,"#c76b36"),(155,192,48,"#6e8143"),(220,153,49,"#e7ad30"),(276,180,24,"#743f2b"),(173,262,31,"#ac5b3c"),(264,268,23,"#afb55f")]:
    for j in range(21):
        a,b=rng.normal((x,y),r*.39)
        d.ellipse((a-r*.57,b-r*.35,a+r*.57,b+r*.29),fill=c)
send()
page(9,(390,300),"#e4bd60")
label(195,83,"냉장고 정리",48,ink,"mm")
label(190,172,"오늘 10시!",55,brick,"mm")
d.line((47,227,333,209),width=4,fill=brick)
send()
page(10,(340,220),cream)
bar(0,0,340,45,pine)
label(13,21,"HOMEWAY",21,cream)
label(324,21,"STAFF",17,cream,"rm")
label(17,94,"김   율",47)
label(20,145,"2F    |    의류팀",21,pine)
for x in range(17,322,6):bar(x,174,int(rng.integers(1,5)),30,ink)
send()
page(11,(600,110),cream)
label(300,56,"사용 후 전원을 꺼 주세요",43,brick,"mm")
send()
for i in range(4):
    page(12+i,(360,130),"#e0ddcc")
    bar(0,0,64,130,[pine,brick,"#40596a","#9d6e33"][i])
    label(213,62,["의류팀","운영지원","영업팀","공용"][i],65,ink,"mm")
    send()
out.save(Path("Assets/OutOfService/Art/Closing/Break.png"))
