from texlib import *
# ── 화강석 알갱이: 큰 장석·석영 + 잔 흑운모 ──
d1,d2,i=vor(46000,11); e=sm(d2-d1,0,2.2); r=rng(5); cl=noise(1.1,21,lo=3)
d1b,d2b,ib=vor(90000,12); eb=sm(d2b-d1b,0,1.5); fine=noise(.15,31); big=noise(1.6,41,lo=1)
cell=r.random(46000); cellv=r.standard_normal(46000).astype(np.float32); c2=r.random(90000)
def granite(name,cols,th,dark,darkp,size_var=9,base_s=.9):
    q=cell[i]+cl*.05; k=np.digitize(q,th); rgb=pick(cols,k)+cellv[i][...,None]*size_var*.55
    m=(c2[ib]+cl*.035<darkp)*eb; m=blur(m.astype(np.float32),.6)[...,None]; rgb=rgb*(1-m*.88)+np.asarray(dark,np.float32)*m*.88
    rgb=rgb*(1-(1-e)[...,None]*.10)+fine[...,None]*4+big[...,None]*2.2; rgb=np.stack([blur(rgb[...,c],.55) for c in range(3)],-1)
    s=base_s-.05*sm(big,.3,2.2)-m[...,0]*.04+fine*.004; h=big*.10; save(name,rgb,h,.5,s)
granite('gr_floor',[(150,145,139),(190,176,158),(206,197,184),(172,160,147)],[.27,.60,.86],(72,68,66),.085)
granite('gr_grey',[(158,161,160),(188,191,190),(205,207,205),(140,143,143)],[.30,.66,.90],(88,90,92),.10,7,.93)
granite('gr_orange',[(176,118,88),(196,132,98),(206,160,130),(158,126,110)],[.35,.70,.86],(74,56,50),.075)
granite('gr_wall',[(206,202,195),(216,212,205),(224,221,214),(196,191,183)],[.28,.62,.88],(150,145,138),.06,5,.55)
granite('gr_pink',[(196,168,152),(206,180,164),(214,194,180),(184,158,144)],[.30,.66,.88],(120,100,92),.06,5,.6)
granite('gr_dark',[(38,38,42),(52,52,56),(70,70,74),(30,30,33)],[.36,.72,.93],(14,14,16),.12,4,.94)
