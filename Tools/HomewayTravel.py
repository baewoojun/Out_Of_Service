"""Cut the four soft luggage families to the original rails and fittings.
Run from the Unity project root. Requires Pillow and numpy."""
from HomewayQuilt import generated, art, save, serialize
import re
import numpy as np
from PIL import Image,ImageDraw,ImageFont
from pathlib import Path

types=['Daypack','Brief','Tote','Shoulder']
sheet=Image.new('RGB',(2048,1024),(115,115,115))
rng=np.random.default_rng(238)
def paint(i):
    y,x=np.indices((1024,512))
    # A nylon ripstop, tight pebble grain, woven duck and diagonally quilted flap.
    a=214.+4*np.cos(x*.045)+4*np.sin(y*.093)+rng.normal(0,[4,7,3,4][i],x.shape)
    if i==0:
        a-=12*((x%13==0)|(y%16==0))
    if i==1:
        a+=7*np.cos(.8*y+np.sin(2.13*x))
    if i==2:
        a+=9*np.sin(x*2.6)+8*np.cos(y*1.65)
    if i==3:
        dist=np.abs((x+.56*y)%68-34)
        a-=52*np.exp(-dist/3)
        a-=26*np.exp(-np.abs((x-.56*y)%68-34)/4)
    a[:670]*=np.where((y[:670]>555)|(y[:670]<40),.60,1.)
    a[:670]*=np.where((x[:670]%248<24)|(x[:670]%248>238),.73,1.)
    a[680:,:]*=[.87,.79,.93,.72][i]
    panel=Image.fromarray(np.clip(a,0,255).astype('uint8')).convert('RGB')
    d=ImageDraw.Draw(panel)
    def line(v,value,width):
        d.line(v,(value,)*3,width)
    # Hand-bound corner welts, two threads along each tape.
    def welts(bounds):
        for k,col,weight in [(0,92,7),(3,174,3),(7,159,2)]:
            d.rounded_rectangle((bounds[0]+k,bounds[1]+k,bounds[2]-k,bounds[3]-k),18,outline=(col,)*3,width=weight)
    welts((9,693,501,1008))
    for j in [38,555]:
        line([(0,j),(512,j)],88,4)
        for x0 in range(0,509,6):
            line([(x0,j+4),(x0+3,j+4)],215,2)
    for j in [31,230,279,478]:
        line([(j,0),(j,660)],116,4)
        for y0 in range(0,653,9):
            line([(j+2,y0),(j+2,y0+4)],195,2)
    # The shoulder design has a snap closure, the tote an open slip pocket.
    if i<2:
        yp=762 if i==0 else 727
        for off,col,w in [(0,90,46),(0,161,40),(0,48,16),(0,112,3)]:
            line([(39,yp+off),(472,yp+off)],col,w)
        for x0 in range(45,467,7):
            line([(x0,yp-5),(x0+3,yp+5)],210,3)
        xpos=[117,385][i]
        d.rounded_rectangle((xpos,yp-11,xpos+17,yp+42),6,(91,91,91),(233,230,218),3)
        d.rounded_rectangle((xpos-6,yp+25,xpos+23,yp+91),5,(51,51,48),(163,159,145),3)
    elif i==3:
        d.ellipse((220,870,292,945),(101,98,94),(235,230,205),6)
        d.ellipse((235,884,277,929),(187,181,154),(89,88,84),4)
    else:
        line([(12,721),(495,721)],90,5)
        for j in range(18,482,9):line([(j,729),(j+4,729)],255,3)
    # Small custom woven marks, with a stepped pinstripe on the commuter backpack.
    if i==0:
        for col,dy in [((200,174,110),0),((78,82,82),11),((229,222,205),22)]:
            d.line([(56,911+dy),(210,911+dy),(263,874+dy),(458,874+dy)],col,9)
    if i!=3:
        x0,y0=[(403,956),(143,897),(254,844),(0,0)][i]
        d.rounded_rectangle((x0-61,y0-28,x0+61,y0+28),4,(42,45,45),(155,153,139),2)
        d.text((x0,y0),['ORT','FIELD','ARC',''][i],fill=(255,248,218),font=ImageFont.truetype('arialbd.ttf',27),anchor='mm')
    sheet.paste(panel,(512*i,0))

def mesh(path,i):
    p=path.read_text()
    vertices=np.frombuffer(bytes.fromhex(re.search('_typelessdata: ([0-9A-Fa-f]+)',p)[1]),dtype='<f4').reshape(-1,12).copy()
    faces=np.frombuffer(bytes.fromhex(re.search('m_IndexBuffer: ([0-9A-Fa-f]+)',p)[1]),dtype='<u2').reshape(-1,3)
    assert vertices.shape==(431,12) and faces.shape==(832,3)
    rings=vertices[:429].reshape(13,33,12)
    # Arc length, not angle, compensates for the almost rectangular cross section.
    arc=np.linalg.norm(np.diff(rings[:,:,:3],axis=1),axis=2).mean(axis=0).cumsum()
    rings[:,:,10]=(512*i+9+494*np.r_[0,arc/arc[-1]])/2048
    rings[:,:,11]=1-(12+(1-rings[:,:,11])*634)/1024
    vertices[-2:,10]=(512*i+256)/2048
    vertices[-2:,11]=1-np.array([646,12])/1024
    # Sew the pocket edge slightly into the actual shell, following each curved row.
    # The extra panel uses the same submesh and does not add a draw call.
    pocket=[]
    tris=[]
    low,high,width,depth=[(1.30,6.9,.78,.031),(1.5,8.2,.86,.012),
                          (1.2,7.4,.56,.008),(3.9,10.8,.85,.016)][i]
    u=np.array([-1,-.94,-.81,-.60,-.33,0,.33,.60,.81,.94,1])
    steps=[0,.055,.21,.51,.82,.95,1,.95,.82] if i==2 else [0,.055,.16,.34,.51,.68,.84,.94,1]
    for j,t in enumerate(steps):
        q=low+(high-low)*t
        k=int(q)
        pts=(1-(q-k))*rings[k,16:33,:3]+(q-k)*rings[k+1,16:33,:3]
        a=pts[:,0].argsort();pts=pts[a]
        for h,s in enumerate(u):
            w=width*(1-.105*abs(2*t-1)**6)
            xx=w*s*min(pts[-1,0],-pts[0,0])
            yy=np.interp(xx,pts[:,0],pts[:,1])
            zz=np.interp(xx,pts[:,0],pts[:,2])
            fade=min(1.,(1-abs(s))*12,t*16,1. if i==2 else (1-t)*16)
            zz+=.0035*(1-fade)-depth*fade*(1.13-.23*s*s-.09*np.cos(8*t+i))
            if i==2 and j>6: zz+=.0025 if j==7 else .007
            if i==3:yy+=.018*s*s*(1-t)
            pocket.append([xx,yy,zz,0,0,-1,1,0,0,-1,(512*i+256+s*245)/2048,1-(1005-308*t)/1024])
            if j and h:
                b=len(vertices)+len(pocket)-1
                tris.extend([(b-12,b-1,b-11),(b-11,b-1,b)])
    v=np.vstack((vertices,np.array(pocket,dtype='<f4')))
    f=np.vstack((faces,np.array(tris,dtype='<u2')))
    assert len(v)==530 and f.max()==529

    name=path.stem.replace('MallDetailV3_constructed_stock_','Ort_')
    p=re.sub('m_Name: .*','m_Name: '+name,p,count=1)
    p=re.sub('m_IndexBuffer: [a-fA-F0-9]+','m_IndexBuffer: '+f.tobytes().hex(),p)
    p=p.replace('indexCount: 2496','indexCount: '+str(f.size))
    p=p.replace('vertexCount: 431','vertexCount: '+str(len(v))).replace('m_VertexCount: 431','m_VertexCount: '+str(len(v)))
    p=p.replace('m_DataSize: 20688','m_DataSize: '+str(v.nbytes))
    save(name+'.asset',serialize(p,v,f),Path(str(path)+'.meta').read_text())
    print(name,len(f),'triangles')
for i,kind in enumerate(types):
    paint(i)
    for p in generated.glob('MallDetailV3_constructed_stock_'+kind+'_?.asset'):
        mesh(p,i)
save('OrtTravel.png',None,(art/'Greengrocer.png.meta').read_text())
sheet.save(art/'OrtTravel.png',optimize=True)
