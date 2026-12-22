"""SOOIM folded apparel. Original yarn, twill and shop print, no imported photography."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import numpy as np

root=Path("Assets/OutOfService/Art/Closing")
font="Assets/OutOfService/Art/Fonts/Pretendard-SemiBold.ttf"
n=256
base,normal=[Image.new("RGB",(n*8,n*8)) for _ in range(2)]
rng=np.random.default_rng(2471)
y,x=np.mgrid[:n,:n]/n
def noise(w,h):
    return np.array(Image.fromarray(rng.normal(size=(h,w)).astype("f")).resize((n,n),Image.Resampling.BICUBIC))
def patch(i,color,level=0):
    loc=(i%8*n,i//8*n)
    base.paste(Image.fromarray(np.uint8(np.clip(color,0,255))),loc)
    dy,dx=np.gradient(level+x*0.)
    a=np.stack((-dx,dy,np.ones_like(dx)),axis=-1)
    a/=np.linalg.norm(a,axis=-1,keepdims=True)
    normal.paste(Image.fromarray(np.uint8(127.5*(1+a))),loc)
def rgb(text):
    return np.array([int(text[t:t+2],16) for t in (0,2,4)])
swatches=('bed2d7 8a4541 d2c4a9 596777 3e554c a37b67 898fa0 765854 '
          '334450 c1baa2 a5b495 b36f4e 8ca7b4 574943 586468 b8948c '
          '263e51 43607a 1c2a36 607e8e 896e4f b09772 5b604f 3b3935').split()
for i,s in enumerate(swatches):
    ink=rgb(s)
    lint=noise(256,256)
    yarn=noise(84,87)
    bloom=noise(7,6)
    if i<16:
        # Warp the yarn around crossing cable ribs, recess every needle gap.
        twist=np.sin(y*np.pi*9+.23*bloom)
        column=17*x+.3
        band=np.cos(column*np.pi*2)
        cable=np.clip(np.cos((x*3.6+.38)*np.pi*2),0,1)**2
        warp=x*36+twist*.73*cable+.072*yarn
        half=(warp%1-.5)
        course=np.cos((y*45+abs(half)*.83)*np.pi*2)
        knit=np.cos(2*np.pi*warp)
        ridge=1-np.abs(np.sin((x*4.2+.35*twist)*np.pi))**.38
        braid=(i in [0,2,4,6,13])
        rel=.33*course-.215*knit+.11*lint
        shaded=course*15-knit*11+5*bloom+lint*7+yarn*5
        if braid:
            rel+=band*.59+ridge*3.1
            shaded+=band*13+ridge*48-5
        if i in [8,9,11,12,14,15]:
            field=rgb('d8d4c4' if i in [8,11,14] else '3d4b53')
            lines=y*5.2+.016*bloom
            mix=(lines%1<(.18 if i%2 else .27))|((lines+.19)%1<.047)
            if i in (11,15):mix&=(y>.44)&(y<.76)
            ink=ink*(1-mix[:,:,None]*.92)+field*mix[:,:,None]*.92
        patch(i,ink+shaded[:,:,None],rel)
    else:
        twill=np.sin((x*74-y*105+noise(69,48)*.053)*np.pi*2)
        warp=noise(171,9)
        brushed=np.clip(abs(x-.5)*1.5,0,1)**9+np.exp(-abs(y-.14)*48)
        shaded=twill*15+lint*8+yarn*5+warp*4+bloom*3+brushed*11
        patch(i,ink+shaded[:,:,None],.16*twill+.12*lint)
for i in range(8):
    rib=np.cos(np.pi*2*(x*38+.038*noise(20,30)))
    lint=noise(218,168)
    patch(24+i,rgb(swatches[i])*.89+(rib*19+lint*8)[:,:,None],.51*rib+.12*lint)
def panel(w,h,color):
    global pic,d
    pic=Image.new("RGB",(w,h),color)
    d=ImageDraw.Draw(pic)
def write(s,x0,y0,size,col,anchor="lm"):
    d.text((x0,y0),s,col,ImageFont.truetype(font,size),anchor=anchor)
def finish(idx):
    patch(idx,np.array(pic.resize((n,n),Image.Resampling.LANCZOS))+noise(110,170)[:,:,None]*2.7)
name=["여성 니트","캐주얼 셔츠","데님 · 치노","면 티셔츠","가디건","아동복","아동 외투","베이직 웨어","라운지웨어","아동 니트"]
dept=['KNITWEAR','CASUAL','DENIM','COTTON','CARDIGAN','JUNIOR','OUTERWEAR','BASICS','LOUNGE','JUNIOR KNIT']
paper="#dcd6c7"
navy="#25313d"
for i,title in enumerate(name):
    w=790 if i%5 in (1,3) else 635
    panel(w,165,paper)
    tone=['#643332','#32495d','#26313a','#37514b','#684735'][i%5]
    d.rectangle((0,0,203,165),tone)
    write('SOOIM' if i<5 else 'SOOIM +',110,68,35,paper,'mm')
    write(dept[i],109,112,18,paper,'mm')
    write(title,(w+190)//2,79,66 if len(title)<6 else 57,navy,'mm')
    finish(32+i)
for i in range(4):
    panel(236,340,paper)
    write("SOOIM",118,65,36,navy,"mm")
    write(["S","M","L","XL"][i],118,128,58,navy,"mm")
    for bar in range(35,203,6):d.line((bar,188,bar,243),navy,int(rng.choice([1,2,4])))
    write(["29,900","39,900","49,900","59,900"][i],118,277,35,navy,'mm')
    d.ellipse((110,18,126,34),fill="#453325")
    finish(i+42)
for i,shade in enumerate(['#322c27','#cecab8']):
    panel(380,122,shade)
    write("S O O I M",190,58,51,paper if i==0 else navy,"mm")
    finish(46+i)
for i,c in enumerate(['28292a','a9a9a1','9c643d','c6aa71','2f3435','4f3b31','d1c6a8','191b1c']):
    lint=noise(170,170)
    patch(48+i,rgb(c)+(lint*6+noise(11,9)*3)[:,:,None],lint*.07)
for i in range(8):
    panel(288,268,'#'+swatches[16+i])
    stain="#bd9660" if i!=5 else "#664729"
    for j in [0,9]:
        pts=[(18+j,19),(18+j,201-j),(144,245-j),(270-j,201-j),(270-j,19)]
        d.line(pts,stain,2)
        d.line((18,30+j,270,30+j),stain,2)
    d.line([(18,88),(142,129),(270,91)],stain,3)
    d.rectangle((237,52,273,81),'#8e2320')
    h=noise(177,145)+np.cos(x*371+y*285)
    patch(56+i,np.array(pic.resize((n,n)))+h[:,:,None]*8,h*.09)
base.save(root/'Loom.png')
normal.save(root/'LoomNormal.png')
