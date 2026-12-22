from texlib import *
# ── 잔디(위에서 본 모습, 2 m) ── 짧은 풀잎을 수만 개 그려 쌓는다
import math, colorsys
def lawn(name,seed,dry,n=52000):
    r=rng(seed); S=2048; im=Image.new('RGB',(S,S),(58,62,34)); d=ImageDraw.Draw(im); hm=Image.new('L',(S,S),30); hd=ImageDraw.Draw(hm); pa=noise(1.5,seed+1); 
    for i in range(n):
        x,y=r.random()*S,r.random()*S; z=i/n; a=r.uniform(0,2*math.pi); L=r.uniform(16,46); p=pa[int(y)%S,int(x)%S]; isdry=r.random()<dry+.10*p
        c=colorsys.hsv_to_rgb(r.uniform(.115,.15) if isdry else r.uniform(.19,.255),r.uniform(.30,.48) if isdry else r.uniform(.46,.66),(r.uniform(.52,.74) if isdry else r.uniform(.28,.48))*(.5+.62*z)); c=tuple(int(255*q) for q in c); x2=x+math.cos(a)*L; y2=y+math.sin(a)*L
        for ox in ((0,) if 50<x<S-50 else (-S,0,S)):
            for oy in ((0,) if 50<y<S-50 else (-S,0,S)): d.line([(x+ox,y+oy),(x2+ox,y2+oy)],fill=c,width=int(r.integers(2,5))); hd.line([(x+ox,y+oy),(x2+ox,y2+oy)],fill=int(60+190*z),width=3)
    h=np.asarray(hm.filter(ImageFilter.GaussianBlur(1.2))).astype(np.float32)/255; save(name,np.asarray(im).astype(np.float32),h*9,1.0,.12+.12*h,ao=sm(h,.0,.55)*.5+.5)
lawn('lawn',51,.30); lawn('woodfl',52,.62,30000)
# ── 아스팔트(1.5 m) ──
d1,d2,i1=vor(30000,61); r=rng(62); g=sm(d2-d1,.4,3.0); v=r.uniform(.55,1.35,30000).astype(np.float32)[i1]; big=noise(1.5,63); f=noise(.5,64); col=np.array([74,75,77],np.float32)*(.62+.40*g*v)[...,None]*(1+.05*big+.04*f)[...,None]; h=blur(g*v,1.0); save('asphalt',col,h*4,1.0,.16+.14*g,ao=.6+.4*g)
# ── 지붕 금속판(세로 이음 .55 m, 4.4 m) ──
y,x=np.mgrid[0:N,0:N].astype(np.float32)/N; s=(x*8)%1; seam=np.exp(-((s-.5)/.016)**2); st=noise(1.2,71,ax=1.0,ay=.12); bl=noise(1.6,72); r=rng(73); pv=r.normal(0,.022,8).astype(np.float32)[(x*8).astype(int)%8]
col=np.array([184,192,200],np.float32)*(1+pv+.035*st+.045*bl)[...,None]; col*=(1-.28*np.exp(-((s-.535)/.02)**2))[...,None]; save('roofm',col,seam*26,1.0,(.52-.06*np.abs(st)-.05*bl).clip(.2,.8),metal=.35)
# ── 먼 들판(한 장 = 2 km) ──
r=rng(81); k=520; p=r.random((k,2))*N; from scipy.spatial import cKDTree as T; q=np.stack([x.ravel()*N,y.ravel()*N],-1); w1=noise(1.6,82)*26; w2=noise(1.6,83)*26; q=q+np.stack([w1.ravel(),w2.ravel()],-1); rot=np.array([[.94,.34],[-.34*1.9,.94*1.9]]); dd,ii=T((p@rot.T)).query(q@rot.T,k=2,workers=4); pal=np.array([[112,128,78],[134,138,92],[92,114,66],[150,142,108],[104,122,84],[82,104,62],[126,132,100],[160,150,118]],np.float32); c=pal[r.integers(0,8,k)][ii[:,0]].reshape(N,N,3)*(1+.05*noise(1.2,84))[...,None]; e=np.exp(-((dd[:,1]-dd[:,0]).reshape(N,N)/5)**2); c=c*(1-e[...,None])+np.array([168,164,150],np.float32)*e[...,None]; fo=sm(noise(1.7,85),.35,.75); c=c*(1-fo[...,None])+np.array([58,82,44],np.float32)*(1+.12*noise(.6,86))[...,None]*fo[...,None]; save('fields',c)
# ── 벽돌(옆 건물, 1.2 m) ──
bw,bh=N//6,N//16; row=(y*16).astype(int); xx=(x*6+(row%2)*.5)%6; cx=xx.astype(int); fx=xx-cx; fy=y*16-row; mo=np.minimum(np.minimum(fx,1-fx)*bw,np.minimum(fy,1-fy)*bh); m=sm(mo,3,8); r=rng(91); t=r.normal(0,.10,(16,6)).astype(np.float32)[row%16,cx%6]; hu=r.random((16,6)).astype(np.float32)[row%16,cx%6]; base=np.array([150,92,72],np.float32)*(1-hu[...,None]*.25)+np.array([176,120,92],np.float32)*hu[...,None]*.25; c=base*(1+t+.06*noise(.7,92))[...,None]; c=c*m[...,None]+np.array([158,150,140],np.float32)*(1-m[...,None]); save('brick',c,m*7+noise(.8,93)*.25,1.0,.14+.08*m,ao=.7+.3*m,size=1024)
