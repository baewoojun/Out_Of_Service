"""Draw the Homeway category shelf strips and counter insert set from type and primitives."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import numpy as np, math
root=Path("Assets/OutOfService/Art")
font=root/"Fonts/Pretendard-SemiBold.ttf"
rng=np.random.default_rng(914)
atlas=Image.new("RGB",(2048,2048))
cream='#ede8d9'
ink='#292925'
sets=[
 ('봉지라면','매운맛부터 순한맛까지','한 봉의 든든함','9c3021','bowl'),
 ('컵라면','가볍게 즐기는 한 끼','뜨거운 물 3분','c45022','cup'),
 ('즉석밥','갓 지은 듯 찰진 밥','흰쌀밥 · 잡곡밥','8e4737','bowl'),
 ('국과 찌개','오늘 저녁은 간편하게','한 그릇 식탁','784630','pot'),
 ('통조림','찬장에 한 캔','참치 · 햄 · 골뱅이','385775','can'),
 ('스낵','바삭한 오후','감자칩 · 옥수수칩','ba4515','bag'),
 ('비스킷','커피에 곁들이면','크래커 · 쿠키','764430','cookie'),
 ('초콜릿','달콤한 한 조각','밀크부터 다크까지','533028','choc'),
 ('시리얼','아침 한 그릇','그래놀라와 곡물','997127','bowl'),
 ('견과류','조금씩 매일 한 줌','고소하게 구운','516133','cookie'),
 ('생수','가볍게 챙기는 한 병','마시는 샘물','196181','bottle'),
 ('탄산음료','톡 쏘는 청량함','탄산 · 제로 슈거','953334','can'),
 ('스포츠음료','운동하는 날','수분과 전해질','275981','bottle'),
 ('과일주스','과일을 한 잔에','사과 · 감귤 · 포도','b45120','juice'),
 ('차음료','부드럽게 한 모금','보리차 · 녹차','2d5e47','bottle'),
 ('원두커피','오늘의 커피','홀빈 · 분쇄 원두','523d39','cup'),
 ('믹스커피','익숙한 달콤함','스틱 한 잔','996523','cup'),
 ('커피음료','시원하게 즐기는 커피','라테 · 아메리카노','543a2c','can'),
 ('전통차','잠시 쉬어가는 시간','따뜻하게 한 잔','435740','cup'),
 ('양념과 소스','요리의 마무리','찍고 볶고 비비고','98412b','pot'),
 ('세탁세제','세제와 섬유유연제','깨끗한 일상','265861','jug'),
 ('생활위생','화장지와 위생용품','필요한 만큼','486685','paper'),
 ('반려동물','함께하는 하루','사료 · 간식 · 용품','7b4e42','paw'),
 ('렌즈 상담','얼굴에 맞춘 피팅','다온 안경','1e4242','lens'),
 ('오늘 구운 빵','매일 아침 매장에서','오븐 베이커리','8a4b2e','bread'),
 ('바다 한 상','비늘 제거 · 손질','수산 작업대','1e5265','fish'),
 ('부위별 손질','두께를 말씀해 주세요','정육 작업대','863736','meat'),
 ('사이즈 안내','발에 맞춰 신어 보세요','무브   /   FOOTWEAR','2f414e','shoe'),
 ('비교 전시','에너지 등급 확인','홈웨이 디지털','3b495d','fridge'),
 ('상품 포장','저울 위에 올려 주세요','손질 · 계량','285555','fish'),
 ('구매 상담','교환 · 환불 · 영수증','고객 서비스','256358','paper'),
 ('도움이 필요할 때','가까운 직원에게','안내 데스크','463f34','paper')]
def word(x,y,s,sz,fill,anchor='lm'):
    d.text((x,y),s,fill=fill,anchor=anchor,font=ImageFont.truetype(str(font),sz))
def drawIcon(t,ink,base):
    def line(p,c=ink,w=6):d.line(p,c,w,joint='curve')
    def rr(box,fill=ink,r=6):d.rounded_rectangle(box,r,fill)
    def oval(box,c=ink):d.ellipse(box,c)
    if t in ['bowl','pot','cup']:
        for a in [366,391,416]:
            line([(a,102),(a+6,88),(a-3,73),(a+2,60)],ink,4)
        if t=='bowl':
            d.pieslice((320,48,466,180),0,180,ink)
            rr((368,173,420,185))
            line([(334,125),(448,125)],base,4)
        elif t=='pot':
            rr((343,110,445,178),ink,15)
            rr((323,113,465,124)); rr((336,103,452,109));rr((376,94,412,104))
        else:
            d.arc((415,112,461,160),240,472,ink,10)
            rr((343,106,429,172),ink,14);rr((327,178,450,183))
    elif t in ['bottle','juice','jug','can']:
        if t=='can':
            rr((360,62,431,188),ink,15)
            for y in (66,180):line((357,y,434,y),ink,7)
        else:
            rr((374,55,411,71));rr((379,74,406,105));rr((355,91,431,188),ink,16)
            if t=='jug':d.arc((400,85,456,156),240,445,ink,10)
        rr((361,114,425,157),base,2)
        line([(370,147),(417,123)],ink,7)
        if t=='juice':oval((410,149,459,198));d.arc((414,153,455,194),20,230,base,4)
    elif t=='choc':
        for j in range(3):
            for k in range(3):rr((339+k*39,65+j*39,371+k*39,97+j*39),ink,4)
    elif t=='cookie' or t=='bread':
        oval((328,72,458,183))
        for j in range(3):
            if t=='bread':line((360+30*j,92,349+30*j,115),base,8)
            else:
                for k in range(3):oval((350+j*34+k*4,91+k*28,365+j*34+k*4,105+k*28),base)
    elif t=='lens':
        for x in (316,396):d.rounded_rectangle((x,104,x+70,157),20,outline=ink,width=7)
        line((384,117,398,117));line((312,104,362,81));line((466,104,398,81))
    elif t in ['fish','meat','shoe']:
        if t=='fish':
            oval((321,96,428,154));d.polygon([(406,123),(458,92),(458,160)],ink);oval((339,116,347,124),base)
        elif t=='meat':
            oval((330,83,450,165));oval((413,117,433,137),base);d.arc((339,92,445,165),180,330,base,4)
        else:
            d.polygon([(326,103),(353,117),(379,92),(410,122),(454,140),(458,160),(325,160)],ink)
            line((326,151,457,151),base,4);line((380,105,363,128),base,4)
    elif t=='paw':
        oval((354,109,437,177))
        for a,b in [(332,95),(374,71),(416,71),(454,95)]:oval((a-14,b-18,a+14,b+18))
    else:
        rr((348,61,438,183),ink,9)
        if t=='fridge':line((348,115,438,115),base);line((363,88,363,109),base,4)
        else:
            for k in range(3):line((366,99+18*k,419,99+18*k),base,5)
            if t=='bag':oval((372,107,419,148),base)
for i,(name,sub,tag,tint,glyph) in enumerate(sets):
    tone='#'+tint
    dark=i in [0,5,10,13,16,21,23,25,27,30]
    fore,bg=(cream,tone) if dark else (tone,cream)
    img=Image.new('RGB',(512,256),bg);d=ImageDraw.Draw(img)
    if i%3==0:
        d.rounded_rectangle((309,44,472,207),70,outline=fore,width=2)
    elif i%3==1:
        d.polygon([(283,256),(514,13),(514,256)],tone if not dark else cream)
        d.polygon([(308,256),(514,37),(514,256)],bg)
    word(38,56,tag,22,fore)
    sz=min(54,round(258/len(name)))
    word(36,124,name,sz,fore)
    word(39,195,sub,24,fore)
    d.line((38,169,275,169),fill=fore,width=2)
    drawIcon(glyph,fore,bg)
    arr=np.array(img,dtype='f')+rng.normal(0,2.5,(256,512,1))
    atlas.paste(Image.fromarray(arr.clip(0,255).astype('uint8')),((i%4)*512,(i//4)*256))
atlas.save(root/'Closing/CounterPrint.png',optimize=True)
