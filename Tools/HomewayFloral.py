"""Original botanical print and colour sheet, 4 x 4, generated in the Unity project root."""
from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw,ImageFont

out=Path("Assets/OutOfService/Art/Closing")
font_path="Assets/OutOfService/Art/Fonts/Pretendard-SemiBold.ttf"
n=256
sheet=Image.new("RGB",(4*n,4*n))
rng=np.random.default_rng(47091)
y,x=np.mgrid[:n,:n]/(n-1)
u=2*x-1
v=1-y
def clouds(w,h):
    a=Image.fromarray(rng.normal(size=(h,w)).astype("f"))
    return np.array(a.resize((n,n),Image.Resampling.BICUBIC))
def mix(a,b,s):
    return np.array(a)+(np.array(b)-np.array(a))*np.clip(s[...,None],0,1)
def put(i,a,g):
    t=np.clip(a+g[...,None],0,255)
    sheet.paste(Image.fromarray(t.astype(np.uint8)),(i%4*n,i//4*n))

# The base of each folded petal is shaded by its neighbours.
for i,(heart,edge) in enumerate([((129,28,57),(236,136,152)),((195,130,80),(245,232,207)),
                                ((170,55,22),(238,156,74)),((74,36,69),(179,125,177))]):
    t=v+.08*abs(u)+clouds(5,8)*.028
    stripe=u+.024*np.sin(v*8)+clouds(7,6)*.012
    ribs=np.cos(57*stripe)*4+np.cos(130*stripe)*2
    roll=13*np.exp(-((abs(u)-.84)/.12)**2)-8*u*u
    dots=np.clip(clouds(90,102)-1.7,0,2)*np.clip(1.3-2*v,0,1)
    put(i,mix(heart,edge,t**2*.25+t*.97),ribs+roll+clouds(196,214)*3-dots*32)
for i,(dark,light) in enumerate([((18,44,25),(92,132,62)),((31,62,57),(121,154,138)),
                                ((33,65,24),(139,151,68)),((45,68,31),(105,121,53))]):
    vein=np.exp(-abs(u)*44)*32+np.exp(-abs(u+.036)*87)*12
    ribs=np.maximum(np.cos(v*62-abs(u)*10-u*u*6),0)**15*14
    chips=clouds(15,24)*5+clouds(169,117)*4+(u>0)*6
    put(4+i,mix(dark,light,.16+v*.68-.18*abs(u)),vein+ribs+chips)
for i,base in enumerate([(180,128,81),(209,198,164),(102,119,98),(159,60,61)]):
    fold=clouds(12,9)*3+clouds(52,147)*3+clouds(178,170)*5
    press=(np.maximum(np.cos(x*230),0)**11)*5
    put(i+8,np.array(base),fold+press-27*y*y)
ink='#214b37'
paper='#e4d9c4'
for i,(korean,en,copy) in enumerate([("잎새 화원","IPSAE   /   FLOWER STUDIO","꽃 포장  ·  예약 수령"),
                                     ("오늘의 꽃","CUT FLOWERS","한 다발    15,000"),
                                     ("계절 화분","POTTED PLANTS","한 포트    8,000"),
                                     ("꽃다발 주문서","PICK UP   /   021","리본  ·  메시지 카드")]):
    bg,fg=(ink,paper) if i==0 else (paper,ink)
    pic=Image.new('RGB',(512,256),bg)
    d=ImageDraw.Draw(pic)
    def text(s,left,top,size):
        d.text((left,top),s,font=ImageFont.truetype(font_path,size),anchor='lm',fill=fg)
    d.rounded_rectangle((23,18,488,236),7,outline=fg,width=2)
    d.line((84,173,121,70),fg,4)
    for a,b,c,z in [(105,127,48,68),(94,150,156,105),(117,97,160,46)]:
        d.polygon([(a,b),((a+c)//2-9,(z+b)//2-8),(c,z),((a+c)//2+13,(z+b)//2+8)],fill=fg)
    d.line((70,181,138,181),fg,2)
    text(en,183,63,19)
    text(korean,183,119,54 if i==3 else 56)
    text(copy,183,187,27)
    pic=pic.resize((n,n),Image.Resampling.LANCZOS)
    put(12+i,np.array(pic),clouds(197,208)*3)
sheet.save(out/"Botanical.png")
