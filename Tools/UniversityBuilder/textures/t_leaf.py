from texlib import *
import math, colorsys
G=O
# ── 잎 묶음 그림(2x2) ── 잔가지에 잎을 하나씩 그린다
def leaf(d,x,y,a,L,w,c,side=.16):
    ca,sa=math.cos(a),math.sin(a); n=7; up=[];dn=[]
    for i in range(n+1):
        t=i/n; hw=w*math.sin(math.pi*min(1,t**.80))*(1-.12*t); bend=.10*L*t*t
        px=x+ca*L*t-sa*bend; py=y+sa*L*t+ca*bend; up.append((px-sa*hw,py+ca*hw)); dn.append((px+sa*hw,py-ca*hw))
    mid=[(x+ca*L*i/n-sa*.10*L*(i/n)**2, y+sa*L*i/n+ca*.10*L*(i/n)**2) for i in range(n+1)]
    f=lambda k:tuple(int(max(0,min(255,v*k))) for v in c)+(255,)
    d.polygon(up+mid[::-1],fill=f(1+side)); d.polygon(dn+mid[::-1],fill=f(1-side)); d.line(mid,fill=f(1.32),width=max(1,int(w*.16)))
def cluster(q,seed,n,Lr,hue,sat,val,twigs=9,asp=.40,fill=1.0):
    r=rng(seed); S=2048; im=Image.new('RGBA',(S,S),(0,0,0,0)); d=ImageDraw.Draw(im)
    # 가지 뼈대: 아래 가운데에서 부채꼴로
    tw=[]
    for k in range(twigs):
        a=-math.pi/2+(k/(twigs-1)-.5)*2.55+r.normal(0,.08); L=S*(.62+.28*r.random())*(1-.18*abs(k/(twigs-1)-.5)*2); x,y=S*.5,S*.93; p=[(x,y)]
        for i in range(16): a+=r.normal(0,.07); x+=math.cos(a)*L/16; y+=math.sin(a)*L/16; p.append((x,y))
        tw.append(p)
        for j in range(3):
            i=int(r.integers(4,14)); b=math.atan2(p[i+1][1]-p[i][1],p[i+1][0]-p[i][0])+r.choice([-1,1])*r.uniform(.4,.9); x2,y2=p[i]; s=[(x2,y2)]; M=L*.33
            for _ in range(8): b+=r.normal(0,.08); x2+=math.cos(b)*M/8; y2+=math.sin(b)*M/8; s.append((x2,y2))
            tw.append(s)
    items=[]
    for p in tw:
        for i in range(len(p)-1): items.append((r.random()*.5,'t',p[i],p[i+1],max(2,int(13*(1-i/len(p))))))
    for _ in range(n):
        p=tw[r.integers(len(tw))]; i=min(len(p)-2,int(len(p)*r.random()**.65)); t=r.random(); x=p[i][0]*(1-t)+p[i+1][0]*t; y=p[i][1]*(1-t)+p[i+1][1]*t; a=math.atan2(p[i+1][1]-p[i][1],p[i+1][0]-p[i][0])+r.choice([-1,1])*r.uniform(.35,1.25); L=S*r.uniform(*Lr); z=r.random()
        h=hue+r.normal(0,.014); s=min(1,sat*r.uniform(.8,1.12)); v=val*(.52+.62*z)*r.uniform(.86,1.1); c=[255*q_ for q_ in colorsys.hsv_to_rgb(h%1,s,min(1,v))]; items.append((z,'l',x,y,a,L,L*asp*r.uniform(.42,.58),c))
    items.sort(key=lambda e:e[0])
    for e in items:
        if e[1]=='t': d.line([e[2],e[3]],fill=(74,60,42,255),width=e[4])
        else: leaf(d,*e[2:])
    return im.resize((1024,1024),Image.LANCZOS)
def atlas(name,cl):
    im=Image.new('RGBA',(2048,2048)); 
    for i,c in enumerate(cl): im.paste(c,((i%2)*1024,(i//2)*1024))
    a=np.asarray(im).astype(np.float32); al=a[...,3]/255; m=(a[...,:3]*al[...,None]).sum((0,1))/al.sum(); rgb=a[...,:3]*1
    # 빈 곳은 가까운 잎 색으로 채워 테두리가 검게 뜨지 않게
    idx=nd.distance_transform_edt(al<.5,return_distances=False,return_indices=True); rgb=rgb[idx[0],idx[1]]
    Image.fromarray(np.dstack([rgb,al*255]).clip(0,255).astype(np.uint8)).save(G+name+'_c.png'); print(name,m.round(),round(float((al>.5).mean()),3),flush=True)
def needles(seed,n,hue,val):
    r=rng(seed); S=2048; im=Image.new('RGBA',(S,S),(0,0,0,0)); d=ImageDraw.Draw(im); tips=[]
    for k in range(26):
        t=r.uniform(0,2*math.pi); R=S*.36*math.sqrt(r.random()); tips.append((S*.5+math.cos(t)*R,S*.5+math.sin(t)*R*.9,r.random()))
    for (x,y,_) in tips: d.line([(S*.5,S*.86),((S*.5+x)/2+r.normal(0,60),(S*.86+y)/2),(x,y)],fill=(70,52,36,255),width=9)
    tips.sort(key=lambda e:e[2])
    for (x,y,z) in tips:
        for _ in range(n):
            a=r.uniform(0,2*math.pi); L=S*r.uniform(.055,.125); c=[int(255*q) for q in colorsys.hsv_to_rgb(hue+r.normal(0,.012),r.uniform(.42,.62),min(1,val*(.45+.75*z)*r.uniform(.75,1.2)))]; x0=x+r.normal(0,9); y0=y+r.normal(0,9); d.line([(x0,y0),(x0+math.cos(a)*L,y0+math.sin(a)*L-L*.18)],fill=tuple(c)+(255,),width=int(r.integers(4,8)))
    return im.resize((1024,1024),Image.LANCZOS)
atlas('leafz',[cluster(0,1,620,(.055,.085),.245,.66,.60),cluster(0,2,700,(.050,.078),.255,.68,.56,11),cluster(0,3,520,(.058,.09),.232,.66,.64,8),cluster(0,4,640,(.050,.080),.262,.64,.54,10)])
atlas('leafs',[cluster(0,11,1250,(.034,.052),.250,.62,.50,13,.52),cluster(0,12,1150,(.034,.052),.262,.60,.46,13,.52),cluster(0,13,1150,(.034,.054),.990,.66,.52,13,.50),cluster(0,14,620,(.055,.08),.190,.72,.80,9,.62)])
atlas('needle',[needles(21,64,.285,.40),needles(22,70,.300,.36),needles(23,60,.275,.42),needles(24,66,.295,.38)])
# ── 풀 카드 ──
def grass(seed):
    r=rng(seed); S=2048; im=Image.new('RGBA',(S,S),(0,0,0,0)); d=ImageDraw.Draw(im)
    for i in range(330):
        z=i/330; x=S*r.uniform(.04,.96); h=S*r.uniform(.30,.92)*(1-.35*abs(x/S-.5)); b=r.normal(0,.20)*h; w=S*r.uniform(.006,.012); dry=r.random()<.30; c=colorsys.hsv_to_rgb(r.uniform(.125,.155) if dry else r.uniform(.20,.27),r.uniform(.40,.58) if dry else r.uniform(.5,.7),(r.uniform(.5,.7) if dry else r.uniform(.30,.50))*(.6+.5*z)); c=tuple(int(255*q) for q in c)+(255,); L=[];R_=[]
        for k in range(9): t=k/8; px=x+b*t*t; py=S-h*t; ww=w*(1-t)**.6; L.append((px-ww,py)); R_.append((px+ww,py))
        d.polygon(L+R_[::-1],fill=c)
    return im.resize((1024,1024),Image.LANCZOS)
atlas('grassc',[grass(31),grass(32),grass(33),grass(34)])
# ── 나무껍질 ──
N_=1024
n1=noise(1.0,41,ax=.34,ay=1.0,n=N_); n2=noise(1.5,42,n=N_); cr=np.abs(noise(1.15,43,ax=.22,n=N_)); h=blur(sm(cr,.0,.55),1.2)*1.0+n1*.12
col=np.array([112,98,84],np.float32)*(.62+.42*h[...,None].clip(0,1.3))*(1+.07*n2[...,None]); save('bark',col,h*5,1.1,np.full((N_,N_),.18,np.float32))
