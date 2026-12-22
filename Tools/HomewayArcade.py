"""Printed vitreous-enamel column bands, hand-lettered counter tabs and shell colours."""
from pathlib import Path
import math
from PIL import Image, ImageDraw, ImageFont
import numpy as np
base=Path("Assets/OutOfService/Art")
font=str(base/"Fonts/Pretendard-SemiBold.ttf")
atlas=Image.new("RGB",(2048,2048))
rng=np.random.default_rng(147)
ink="#f8f3de"
sections=[
    ("B1","몰 · 편의시설","MALL","#33514b"),
    ("1F","식품 · 생활","MARKET","#883d30"),
    ("2F","패션 · 서비스","FASHION","#2c394e"),
    ("HW","홈웨이","HOMEWAY","#342e29")]
for tile in range(16):
    im=Image.new("RGB",(512,512),"#ddd3bc")
    d=ImageDraw.Draw(im)
    def txt(x,y,content,h,color=ink,a="mm"):
        d.text((x,y),content,fill=color,font=ImageFont.truetype(font,h),anchor=a)
    if tile<8:
        level,section,sub,col=sections[tile%4]
        d.rectangle((0,0,511,511),col)
        d.rectangle((15,40,496,43),ink)
        d.rectangle((15,469,496,472),ink)
        if tile<4:
            txt(252,180,level,252)
            txt(256,353,section,63)
            txt(256,425,"  ".join(sub),28,"#d0c5a9")
        else:
            d.rounded_rectangle((176,99,336,270),44,outline=ink,width=12)
            d.line((212,139,212,229,258,229,258,159,301,159,301,229),ink,18)
            txt(256,340,"홈웨이",66)
            txt(256,422,"H O M E W A Y",28,"#d0c5a9")
        for _ in range(30):
            x,y=rng.integers(0,512,2);d.line((x,y,x+rng.integers(1,7),y+1),fill="#7f7463")
    elif tile<12:
        name,price=[('활 가리비','100 g   1,980'),('생물 홍합','100 g     890'),('국내산','냉장 · 당일 판매'),('제철 수산','현장 손질 가능')][tile-8]
        d.rectangle((0,0,512,236),"#215566");txt(256,137,name,77)
        txt(256,348,price,55,"#222a2e")
    else:
        palette=[((73,41,46),(212,135,106)),((105,73,52),(225,199,147)),((14,17,28),(82,100,122)),((38,23,26),(118,99,89))]
        b,h=palette[tile-12]
        u,v=np.meshgrid(np.linspace(0,1,512),np.linspace(0,1,512))
        if tile<14:
            q=.45+.20*np.sin(u*math.pi*34)+.19*np.sin(v*math.pi*39+u*4)**4+.19*v+.05*np.sin(v*278+u*5)
        else:
            q=.14+.64*v+.16*np.sin(v*math.pi*34+u*1.2)**9+.13*np.sin(u*math.pi*10)
        im=Image.fromarray(np.clip(np.array(b)+q[...,None]*(np.array(h)-b),0,255).astype('uint8'))
    atlas.paste(im,(tile%4*512,tile//4*512))
a=np.array(atlas,dtype=np.int16)
a+=rng.normal(0,2,(2048,2048,1)).astype(np.int16)
Image.fromarray(np.clip(a,0,255).astype('uint8')).save(base/'Closing/Arcade.png')
