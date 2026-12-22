import numpy as np, os, sys
from PIL import Image, ImageDraw, ImageFilter, ImageFont
from scipy.spatial import cKDTree
from scipy import ndimage as nd
W=sys.argv[1]; O=W+'/u/Assets/T2/'; N=2048
P='C:/My project/Assets/'
def rng(s): return np.random.default_rng(s)
def noise(beta,seed,n=N,lo=1,hi=None,ax=1,ay=1):
    f=np.fft.rfft2(rng(seed).standard_normal((n,n)).astype(np.float32))
    fy=(np.fft.fftfreq(n)*n)[:,None]*ay; fx=(np.fft.rfftfreq(n)*n)[None]*ax; k=np.hypot(fx,fy); k[0,0]=1
    a=k**(-beta); a[k<lo]=0
    if hi: a*=np.exp(-(k/hi)**4)
    a[0,0]=0; x=np.fft.irfft2(f*a,(n,n)).astype(np.float32); return (x-x.mean())/x.std()
def sm(x,a,b): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
def vor(cells,seed,n=N,grid=False,jit=1.0):
    r=rng(seed)
    if grid: g=int(np.sqrt(cells)); s=n/g; yy,xx=np.mgrid[0:g,0:g]; p=np.stack([xx,yy],-1).reshape(-1,2)*s+s/2+(r.random((g*g,2))-.5)*s*jit; p%=n
    else: p=r.random((cells,2))*n
    t=cKDTree(p,boxsize=n); q=np.stack(np.meshgrid(np.arange(n)+.5,np.arange(n)+.5),-1).reshape(-1,2)
    d,i=t.query(q,k=2,workers=4); return d[:,0].reshape(n,n).astype(np.float32),d[:,1].reshape(n,n).astype(np.float32),i[:,0].reshape(n,n)
def blur(x,s): return nd.gaussian_filter(x,s,mode='wrap')
def save(name,rgb=None,h=None,hs=1.0,smooth=None,metal=0,ao=None,size=None,alpha=None):
    def fit(im): return im if not size else im.resize((size,size),Image.LANCZOS)
    if rgb is not None:
        a=np.clip(rgb,0,255).astype(np.uint8); im=Image.fromarray(a)
        if alpha is not None: im=im.convert('RGBA'); im.putalpha(Image.fromarray((np.clip(alpha,0,1)*255).astype(np.uint8)))
        fit(im).save(O+name+'_c.png')
    if h is not None:
        dx=(np.roll(h,-1,1)-np.roll(h,1,1))*.5*hs; dy=(np.roll(h,-1,0)-np.roll(h,1,0))*.5*hs   # 이미지 y 는 아래로
        nx,ny=-dx,dy; l=np.sqrt(nx*nx+ny*ny+1); n=np.stack([nx/l,ny/l,1/l],-1); fit(Image.fromarray(((n*.5+.5)*255).round().astype(np.uint8))).save(O+name+'_n.png')
    if smooth is not None:
        s=np.broadcast_to(np.asarray(smooth,np.float32),(N,N) if np.ndim(smooth)==0 else np.shape(smooth)); z=np.zeros(s.shape,np.uint8); me=z+int(metal*255) if np.ndim(metal)==0 else (np.clip(metal,0,1)*255).astype(np.uint8); o=z+255 if ao is None else (np.clip(ao,0,1)*255).astype(np.uint8)
        fit(Image.merge('RGBA',[Image.fromarray(c) for c in (me,o,z+128,(np.clip(s,0,1)*255).astype(np.uint8))])).save(O+name+'_m.png')
    print(name,flush=True)
def pick(c,idx): return np.asarray(c,np.float32)[idx]
