from pathlib import Path
import re
scene=Path('Assets/Scenes/MarketPrototype_v7.unity')
docs={d.split(b'\n',1)[0].split(b'&')[1]:d for d in scene.read_bytes().split(b'--- !u!') if d.startswith((b'1 &',b'4 &',b'33 &'))}
models={m.read_text().splitlines()[1].split()[1]:m.stem[:-6] for m in Path('Assets/OutOfService/Generated').glob('MallDetailV3_hanging_merchandise_v2_body_*.asset.meta')}
def field(d,key):return re.search(rb'  '+key+rb': (.*)',d)[1].decode().strip()
def component(d,key):return re.search(key+rb': {fileID: (\d+)',d)[1]
def vector(d,key):return [float(v) for v in re.findall(r'[xyzw]: ([-0-9.eE+]+)',field(d,key))]
def collect():
 for d in docs.values():
    if b'  m_Name: suspended retail garment ' not in d:continue
    elems=[docs.get(i,b'') for i in re.findall(rb'component: {fileID: (\d+)}',d)]
    t=next(x for x in elems if x.startswith(b'4 &'))
    parent=docs[component(t,b'm_Father')]
    name=field(docs[component(parent,b'm_GameObject')],b'm_Name')
    if not name.startswith('2F fitted wall clothing bay'):continue
    mf=next(x for x in elems if x.startswith(b'33 &'))
    guid=re.search(rb'm_Mesh: {fileID: 4300000, guid: (\w+)',mf)[1].decode()
    yield name[-1],models[guid],*[vector(o,k) for o in [parent,t] for k in [b'm_LocalPosition',b'm_LocalRotation',b'm_LocalScale']]

data=[]
for kind,model,pt,r,s,pos,rot,scale in sorted(collect(),key=lambda it:(it[2],it[5][0])):
    assert s==[1.0]*3 and all(v==scale[0] for v in scale)
    yaw=-90 if pt[0]<-45 else 180
    data.append(' '.join(map(str,[kind,model,*pt,yaw,*pos,*rot,scale[0]])))
assert len(data)==52
Path('Assets/OutOfService/Art/Closing/FacingCuts.txt').write_text('\n'.join(data)+'\n',encoding='utf-8')
