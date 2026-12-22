from texlib import *
# ── 프로젝트에 이미 있는 CC0 사진 재질을 무채색으로 만들어 쓴다 ──
def neutral(src,name,nor,arm=None,rough=None,mean=200,keep=.35,gl=False,size=2048,smul=1.,sadd=0.):
    a=np.asarray(Image.open(P+src).convert('RGB').resize((size,size),Image.LANCZOS),np.float32); m=a.reshape(-1,3).mean(0); g=a/m; lum=g.mean(-1,keepdims=True); o=(lum*(1-keep)+g*keep)*mean
    Image.fromarray(np.clip(o,0,255).astype(np.uint8)).save(O+name+'_c.png'); n=np.asarray(Image.open(P+nor).convert('RGB').resize((size,size),Image.LANCZOS)).copy()
    if not gl: n[...,1]=255-n[...,1]
    Image.fromarray(n).save(O+name+'_n.png')
    if arm: q=np.asarray(Image.open(P+arm).convert('RGB').resize((size,size),Image.LANCZOS),np.float32)/255; ao,ro=q[...,0],q[...,1]
    else: ro=np.asarray(Image.open(P+rough).convert('L').resize((size,size),Image.LANCZOS),np.float32)/255; ao=np.ones_like(ro)
    s=np.clip((1-ro)*smul+sadd,0,1); z=np.zeros((size,size),np.uint8); Image.merge('RGBA',[Image.fromarray(x) for x in (z,(ao*255).astype(np.uint8),z+128,(s*255).astype(np.uint8))]).save(O+name+'_m.png'); print(name,m.round(),'rough',ro.mean().round(2),flush=True)
T='OutOfService/Art/Textures/'; S=T+'SurveyedPBR/'; Q='QA_TestScene/Textures_PolyHaven/'
import glob
def f(p): g=sorted(glob.glob(P+p)); assert g,p; return g[0].replace('\\','/')[len(P):]
print([os.path.basename(x) for x in glob.glob(P+S+'*') if not x.endswith('.meta')])
neutral(T+'painted_plaster_wall_Diffuse.jpg','plaster',T+'painted_plaster_wall_nor_dx.jpg',f(S+'painted_plaster_wall*arm*.jpg'),mean=214,keep=.25)
neutral(S+'white_oak_veneer_Diffuse_2k.jpg','oak',f(S+'white_oak*nor*'),f(S+'white_oak*arm*'),mean=196,keep=.8,gl='gl' in f(S+'white_oak*nor*'))
neutral(S+'cotton_jersey_Diffuse_2k.jpg','jersey',f(S+'cotton_jersey*nor*'),f(S+'cotton_jersey*arm*'),mean=200,keep=.3,gl='gl' in f(S+'cotton_jersey*nor*'),size=1024)
neutral(Q+'polar_fleece/polar_fleece_diff_1k.jpg','fleece',Q+'polar_fleece/polar_fleece_nor_gl_1k.jpg',None,Q+'polar_fleece/polar_fleece_rough_1k.jpg',200,.3,True,1024)
neutral(Q+'large_floor_tiles_02/large_floor_tiles_02_diff_1k.jpg','oldtile',Q+'large_floor_tiles_02/large_floor_tiles_02_nor_gl_1k.jpg',None,Q+'large_floor_tiles_02/large_floor_tiles_02_rough_1k.jpg',180,.8,True,1024)
neutral(Q+'painted_metal_shutter/painted_metal_shutter_diff_1k.jpg','shutter',Q+'painted_metal_shutter/painted_metal_shutter_nor_gl_1k.jpg',None,Q+'painted_metal_shutter/painted_metal_shutter_rough_1k.jpg',180,.8,True,1024)
