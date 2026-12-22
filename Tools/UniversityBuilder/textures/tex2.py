import numpy as np, sys
from PIL import Image, ImageFilter
out=sys.argv[1]; rng=np.random.default_rng(7); N=1024
def noise(sc,n=N):
    k=max(2,n//sc); a=rng.random((k,k)); a=np.pad(a,((0,1),(0,1)),mode='wrap')
    im=Image.fromarray((a*255).astype('uint8')).resize((n+n//k,n+n//k),Image.BICUBIC).crop((0,0,n,n)); return np.asarray(im)/255.
def fbm(s0,o=5): return sum(noise(max(1,s0>>i))*.5**i for i in range(o))/sum(.5**i for i in range(o))
def save(n,rgb): Image.fromarray((np.clip(rgb,0,1)*255).astype('uint8')).save(f'{out}/{n}.png')
def nrm(n,h,s):
    dx=(np.roll(h,-1,1)-np.roll(h,1,1))*s; dy=(np.roll(h,-1,0)-np.roll(h,1,0))*s
    v=np.dstack([-dx,dy,np.ones_like(h)]); v/=np.linalg.norm(v,axis=2,keepdims=True); save(n+'_n',v*.5+.5)
def joints(nx,ny,w,stagger=False):
    y,x=np.mgrid[0:N,0:N]; py=N/ny; px=N/nx; row=(y//py).astype(int)
    xs=x+(row%2)*(px/2 if stagger else 0); g=np.minimum(np.minimum(xs%px,px-xs%px),np.minimum(y%py,py-y%py))
    cell=((xs//px).astype(int)%nx)*31+row*17; r=rng.random(4096)[cell%4096]; return np.clip(g/w,0,1),r
def speck(a): return (rng.random((N,N))-.5)*a
def col(c,v): return np.array(c)[None,None,:]*v[...,None]
# 외벽 화강석: 4m x 4m, 1.0x0.5m 판
g,r=joints(4,8,3,True); v=.93+.07*r+speck(.10)+(fbm(256)-.5)*.16; v*=.55+.45*g; save('granite',col((.81,.79,.775),v)); nrm('granite',g,1.2)
# 밝은 석재(로비 벽): 3m, 1.0 x .75
g,r=joints(3,4,2.2); v=.95+.05*r+speck(.07)+(fbm(128)-.5)*.10; v*=.72+.28*g; save('wallstone',col((.86,.85,.82),v)); nrm('wallstone',g,.7)
# 화강석 기둥
v=.86+speck(.22)+(fbm(64)-.5)*.14; save('column',col((.74,.75,.75),v))
# 로비 바닥 (테라조) 2.4m, 3x3 판
g,r=joints(3,3,1.6); v=.93+.06*r+speck(.16)+(fbm(64)-.5)*.1; v*=.7+.3*g; save('terrazzo',col((.80,.765,.71),v)); nrm('terrazzo',g,.4)
v=.9+speck(.2)+.08*r; v*=.75+.25*g; save('redstone',col((.66,.43,.33),v))
# 광장 포장
g,r=joints(5,10,3,True); v=.86+.12*r+speck(.12)+(fbm(128)-.5)*.10; v*=.66+.34*g; save('paving',col((.74,.72,.69),v)); nrm('paving',g,1.2)
# 지붕 금속 골
y,x=np.mgrid[0:N,0:N]; s=np.clip(np.minimum(x%128,128-x%128)/5,0,1); v=.92+(fbm(256)-.5)*.25; v*=.72+.28*s; save('roof',col((.72,.73,.71),v)); nrm('roof',s,1.5)
# 나무
n=noise(512); gr=np.sin((x/N*34+3.2*fbm(512)+ .6*np.sin(y/N*6.28))*2.6); fine=np.asarray(Image.fromarray((rng.random((8,N))*255).astype('uint8')).resize((N,N),Image.BICUBIC))/255.
v=.80+.07*gr+.16*(fine-.5)+(fbm(256)-.5)*.2; save('wood',col((.72,.50,.30),v)); save('redwood',col((.56,.25,.13),v)); save('lightwood',col((.83,.68,.48),v))
# 카펫, 비닐, 천, 석고
v=.75+speck(.5)*.8+(fbm(32)-.5)*.3; save('carpet',col((.20,.28,.42),v)); save('greycarpet',col((.36,.34,.34),v)); save('greenfloor',col((.40,.50,.20),.92+(fbm(128)-.5)*.2+speck(.05)))
h=.5+.5*np.sin(x/N*6.28*12)*np.sin(y/N*6.28*12); v=.8+.18*h+speck(.15); save('seat',col((.07,.17,.42),v)); nrm('seat',h,6)
v=.95+speck(.03)+(fbm(256)-.5)*.10; save('plaster',col((.86,.85,.82),v))
g,r=joints(2,2,3); v=.93+speck(.07)+.03*r; v*=.75+.25*g; save('ceil',col((.86,.86,.84),v))
g,r=joints(4,4,2); st=np.clip((fbm(256)-.52)*5,0,1); v=.92+.05*r+speck(.05)-.07*st; v*=.8+.2*g; save('vinyl',col((.66,.65,.58),v)); nrm('vinyl',g,.35)
v=.8+(fbm(128)-.5)*.5+speck(.2); save('asphalt',col((.20,.20,.205),v))
