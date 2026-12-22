"""Author the three Homeway puffer cuts. Run from project root, using the
original display meshes as patterns. Colliders and hanger fittings stay intact."""
from pathlib import Path
import re
import numpy as np
from PIL import Image, ImageDraw, ImageFont
import hashlib

art = Path('Assets/OutOfService/Art/Closing')
generated = Path('Assets/OutOfService/Generated')
def guid(name):
    return hashlib.md5(('Homeway / After closing / ' + name).encode()).hexdigest()
def save(name, data, meta):
    dst = art / name
    tag = art / (name + '.meta')
    if tag.exists():
        assert guid(name) in tag.read_text(encoding='utf8')
    else:
        tag.write_text(re.sub('guid: [a-f0-9]+','guid: '+guid(name),meta,count=1),encoding='utf8')
    if data is not None:
        dst.write_text(data,encoding='utf8',newline='\n')

def unit(v):
    return v/np.maximum(np.linalg.norm(v,axis=1,keepdims=True),1e-12)

def serialize(p,v,faces):
    # Rebuild the tangent frame, preserving orientation at the turned edges.
    a,b,c = faces.T
    ab,ac=v[b,:3]-v[a,:3],v[c,:3]-v[a,:3]
    n=np.zeros_like(v[:,:3])
    for k in [a,b,c]:
        np.add.at(n,k,np.cross(ab,ac))
    n=unit(n)
    invalid=np.linalg.norm(n,axis=1)<.5
    n[invalid]=v[invalid,3:6]
    u=v[:,10:12]
    du,dv=u[b]-u[a],u[c]-u[a]
    det=du[:,0]*dv[:,1]-du[:,1]*dv[:,0]
    tan=(ab*dv[:,1:]-ac*du[:,1:])*np.sign(det[:,None])
    t=np.zeros_like(n)
    for k in [a,b,c]:
        np.add.at(t,k,tan)
    t=unit(t-n*(n*t).sum(axis=1,keepdims=True))
    fallback=unit(np.cross(n,[0,1.,0]))
    fallback[np.linalg.norm(fallback,axis=1)<.5]=[1,0,0]
    invalid=np.linalg.norm(t,axis=1)<.5
    t[invalid]=fallback[invalid]
    v[:,3:6]=n
    v[:,6:9]=t
    assert np.all(np.isfinite(v)) and np.min(np.linalg.norm(n,axis=1))>.9
    lo,hi=v[:,:3].min(axis=0),v[:,:3].max(axis=0)
    for key,d in [('m_Center',(lo+hi)/2),('m_Extent',(hi-lo)/2)]:
        p=re.sub(key+': .*',key+': {x: %.9g, y: %.9g, z: %.9g}'%tuple(d),p)
    return re.sub('_typelessdata: [a-fA-F0-9]+','_typelessdata: '+v.tobytes().hex(),p)

# Each panel uses a dedicated padded UV rectangle. Seams and pockets are
# registered to the pattern, including where the shoulder changes its slope.
S=2048
X,Y=640,832
cloth=Image.new('RGB',(S,S),(101,99,95))
rng=np.random.default_rng(871)
def paint(i,front,stops):
    y,x=np.indices((Y,X))
    v=1-y/(Y-1)
    u=x/(X-1)
    seam=np.min(np.abs(v[:,:,None]-stops),axis=-1)
    a=201+16*np.sin(y*.036+x*.003)+3*np.cos(.33*x+.023*y)
    a+=5*np.sin((x+y)*2.1)+rng.normal(0,3,(Y,X))
    a-=40*np.exp(-seam*96)
    # Double needle topstitch and the seam allowance compressed by the thread.
    a-=55*(seam<.0018)+18*((seam<.0065)&(seam>.005))
    a+=21*((seam>.0025)&(seam<.004)&(x%6<4))
    a-=23*np.exp(-np.minimum(u,1-u)*18)
    a-=48*((v<.030)|(u<.017)|(u>.983))
    a-=49*((u<.036)|(u>.964))*(v>.54)
    rgb=np.repeat(a[:,:,None],3,axis=2)
    rgb[v>=stops[-2]]*=np.array([[.57,.63,.66],[.57,.63,.53],[.77,.81,.9]][i])
    img=Image.fromarray(np.clip(rgb,0,255).astype('uint8'))
    d=ImageDraw.Draw(img)
    def stitch(points,col,width=1):
        d.line(points,(col,col,col),width=width,joint='curve')
    for edge in [14,X-15]:
        stitch([(edge,0),(edge,Y)],94,2)
        for j in range(0,Y,7):
            stitch([(edge+3,j),(edge+3,j+4)],207)
    for j in [Y-26,Y-21,Y-5]:
        stitch([(0,j),(X,j)],110,2)
    if front:
        for side in [-1,1]:
            m=X//2
            stitch([(m+side*8,0),(m+side*8,Y)],110,12)
            stitch([(m+side*5,0),(m+side*5,Y)],49,5)
            stitch([(m+side*13,0),(m+side*13,Y)],210)
            for j in range(0,Y,6):
                stitch([(m+side*4,j),(m,j+side*2)],161,2)
            x1,x2=m+side*218,m+side*(145+i*14)
            for off,col,width in [(0,102,27),(0,176,22),(2,65,9),(-4,201,2),(9,128,2)]:
                stitch([(x1+off,665),(x2+off,492)],col,width)
            d.rounded_rectangle([x2-4,493,x2+5,518],3,(62,63,58),(212,211,208),1)
    # A small woven mountain emblem. Avoid text baked across a curved seam.
    cx,cy=(433,227) if front else (320,92)
    d.rounded_rectangle((cx-44,cy-17,cx+44,cy+16),4,(43,49,49),(137,139,132),2)
    d.line([(cx-36,cy+5),(cx-26,cy-6),(cx-16,cy+5),(cx-11,cy-2)],(227,211,164),3)
    d.text((cx-7,cy-8),['RILL','MELO','PINE'][i],font=ImageFont.truetype('arialbd.ttf',14),fill=(245,243,224))
    cloth.paste(Image.fromarray(np.pad(np.array(img),((10,10),(10,10),(0,0)),mode='edge')),(i*676+6,front*880+6))

def pattern(i):
    original=generated/f'MallDetailV3_quilted_retail_shell_v8_True_{i}.asset'
    p=original.read_text(encoding='utf8')
    src=np.frombuffer(bytes.fromhex(re.search('_typelessdata: ([0-9A-Fa-f]+)',p)[1]),dtype='<f4').reshape(-1,12)
    faces=np.frombuffer(bytes.fromhex(re.search('m_IndexBuffer: ([0-9A-Fa-f]+)',p)[1]),dtype='<u2').reshape(-1,3)
    v=src.copy()
    half=(len(v)-125)//2
    rows=[48,38,48][i]
    cut=rows*19
    assert half==cut*2+[200,168,200][i]
    stop=np.array([[0,.115,.235,.355,.475,.595,.715,.815,1],
                   [0,.142,.284,.426,.568,.710,.818,1],
                   [0,.157,.310,.453,.585,.701,.816,1]][i])
    for front in [0,1]:
        paint(i,front,stop)
        base=front*half
        source=src[base:base+cut].reshape(rows,19,12)
        panel=v[base:base+cut].reshape(rows,19,12)
        for j in range(19):
            u=j/18.
            phi=np.sin(u*np.pi)
            raw=source[:,j,:3]
            t0=(raw[:,1]+.625)/.60
            t0[0],t0[-1]=0,1
            # Bring stitching into alignment with the nearest row of each
            # dart. Use the original arm cuts and do not close their openings.
            nodes=np.argmin(np.abs(t0[:,None]-stop[None,:]),axis=0)
            assert min(np.diff(nodes))>=2
            t=np.interp(t0,t0[nodes],stop)
            l=np.interp(t,stop,np.arange(len(stop)))
            fill=np.abs(np.sin(np.pi*l))**.52
            arc=[.012*phi**2,-.009*phi,.037*(1-phi)**1.25][i]
            y=-.625+t*.6+(arc+.0025*phi*np.sin(u*9+t*7+i))*np.sin(t*np.pi)
            # Taper the fill before it reaches the zipper and sleeve binding.
            zipmask=1-.85*np.exp(-((u-.5)/.066)**2)*front
            k=np.clip((.94-t)*11,0,1)
            z=np.abs(raw[:,2])
            smooth=np.convolve(np.pad(z,3,mode='edge'),[.07,.11,.19,.26,.19,.11,.07],'valid')
            smooth=np.where((j==0 or j==18)&(z<.00001),0,smooth)
            z+=(smooth-z)*.91*k*zipmask
            z+=k*zipmask*phi**.44*(.017*fill-.011)
            z+=k*np.sin(u*28+t*8+i)*.002*phi*zipmask
            if j==0 or j==18:
                z=np.abs(raw[:,2])
            x=raw[:,0]*(1+.023*(fill-.72)*k)
            # Keep both halves sewn together down the side seams and hem.
            panel[:,j,:3]=np.stack((x,y,(-1 if front else 1)*z),axis=1)
            panel[:,j,10]=(i*676+16.5+u*(X-1))/S
            panel[:,j,11]=1-(front*880+16.5+(1-t)*(Y-1))/S
        inside=slice(base+cut,base+2*cut)
        if front:
            for j in (0,18):
                q=np.abs(source[:,j,2])<1e-6
                panel[q,j,:3]=v[:cut].reshape(rows,19,12)[q,18-j,:3]
        v[inside,:3]+=v[base:base+cut,:3]-src[base:base+cut,:3]
        v[inside,10:]=[.25,.055]
        # Bind the separate side-wall ribbon to the actual moved vertices.
        ribbon=slice(base+2*cut,base+half)
        pool=slice(base,base+2*cut)
        nearest=((src[ribbon,None,:3]-src[None,pool,:3])**2).sum(axis=2).argmin(axis=1)
        assert np.max(np.abs(src[pool][nearest,:3]-src[ribbon,:3]))<1e-6
        v[ribbon,:3]=v[pool][nearest,:3]
        v[ribbon,10:]=[.25,.055]
    a,b=[v[idx:idx+cut].reshape(rows,19,12) for idx in (0,half)]
    for j in (0,18):
        q=np.abs(a[:,j,2])<1e-6
        assert np.allclose(a[q,j,:3],b[q,18-j,:3],atol=1e-6)
    collar=v[-125:].reshape(5,25,12)
    collar[:,:,10]=.50+.46*collar[:,:,10]
    collar[:,:,11]=np.array([.112,.094,.082,.073,.038])[:,None]
    p=serialize(p,v,faces)
    name='RidgeQuilt'+str(i)
    save(name+'.asset',re.sub('m_Name: .*','m_Name: '+name,p,count=1),Path(str(original)+'.meta').read_text())
    print(name,len(v),len(faces),guid(name+'.asset'))

if __name__=='__main__':
    for i in range(3):
        pattern(i)
    # Stand collar, inner binding and dark lining share one padded strip.
    y,x=np.indices((288,S))
    loom=138+4*np.sin(.09*x)+rng.normal(0,4,(288,S))
    loom-=35*((y>115)&(y<135))+47*(y>137)+32*(x<840)
    loom-=38*((np.abs(y-105)<2)|(np.abs(y-78)<2)|(np.abs(y-138)<2))
    loom+=48*((np.abs(y-109)<2)&(x%7<4))
    cloth.paste(Image.fromarray(np.clip(loom,0,255).astype('uint8')).convert('RGB'),(0,1760))
    save('RidgeQuilt.png',None,(art/'Greengrocer.png.meta').read_text())
    cloth.save(art/'RidgeQuilt.png',optimize=True)