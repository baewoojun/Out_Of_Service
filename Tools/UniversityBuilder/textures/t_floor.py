from texlib import *
# ── 테라조(물갈기) ──
r=rng(8); base=noise(1.2,3,lo=2); fine=noise(.2,4); rgb=np.zeros((N,N,3),np.float32)+np.array([186,179,164],np.float32)+base[...,None]*3+fine[...,None]*5
pal=np.array([(222,217,205),(206,190,162),(150,147,140),(74,71,68),(128,134,120),(140,112,90),(232,228,220),(176,166,150)],np.float32); pr=[.22,.18,.17,.09,.07,.08,.12,.07]
hm=np.zeros((N,N),np.float32)
for cells,keep,gap,seed in ((26000,.42,1.4,61),(6000,.50,2.4,62),(1500,.34,4,63)):
    d1,d2,i=vor(cells,seed); rr=rng(seed+9); k=rr.choice(8,cells,p=pr); on=rr.random(cells)<keep; v=rr.standard_normal(cells)*7
    m=(sm(d2-d1,gap,gap+1.6)*on[i])[...,None]; rgb=rgb*(1-m)+(pal[k][i]+v[i][...,None]+fine[...,None]*3)*m; hm=np.maximum(hm,m[...,0])
grime=noise(1.5,77,lo=1); rgb*=(1-.05*sm(grime,.2,2))[...,None]
save('terrazzo',rgb,hm*.05+base*.06,.6,.80-.10*sm(grime,-.2,1.8)+hm*.04)
# ── 텍스 천장재 30x60cm 두 장 (0.6m) ──
w=noise(.6,15,lo=30,hi=150,ax=1,ay=.42); w2=noise(.4,16,lo=90,hi=330); pit=sm(w,1.15,1.6)+sm(w2,2.0,2.5)*.8; pit=np.clip(pit,0,1)
y,x=np.mgrid[0:N,0:N].astype(np.float32); ex=np.minimum(x%1024,1024-x%1024); ey=np.minimum(y,N-y); ed=np.minimum(ex,ey); joint=1-sm(ed,1.5,5); bev=1-sm(ed,4,16); pit*=sm(ed,10,26)
c=np.array([226,224,217],np.float32)+noise(.2,17)[...,None]*2.2+noise(1.4,18)[...,None]*1.6; c=c*(1-pit*.42)[...,None]*(1-joint*.72)[...,None]; scr=np.zeros((N,N),np.float32)
for cx in (90,934,1114,1958):
    for cy in (90,1024,1958): scr=np.maximum(scr,1-sm(np.hypot(x-cx,y-cy),9,12))
c=c*(1-scr*.22)[...,None]; save('textile',c,-pit*5-bev*3-joint*4-scr*1.5+noise(.3,19)*.25,.6,.10,0,1-pit*.5-joint*.5,1024)
# ── 카펫 (무채색, 색은 재질에서) ──
d1,d2,i=vor(160000,31,grid=True,jit=.9); rr=rng(3); v=rr.standard_normal(170000).astype(np.float32); t=1-np.clip(d1/3.6,0,1); f=noise(.1,33); cl=noise(1.3,34)
g=176+v[i]*15+f*9+cl*5-(1-t)*46; save('carpet',np.repeat(g[...,None],3,2),t*2.2+f*.35,1.1,.06,0,.55+.45*t,1024)
# ── 가죽 (무채색) ──
d1,d2,i=vor(30000,41); a1,a2,ia=vor(5200,42); g1=sm(d2-d1,0,4.2); g2=sm(a2-a1,0,7); wr=noise(1.5,43,lo=2,hi=40); h=g1*1.0+g2*.9+wr*.8
g=186-(1-g1)*20-(1-g2)*14+noise(1.2,44)*4; save('leather',np.repeat(g[...,None],3,2),h,1.0,.50-.12*(1-g1)+.04*noise(1.3,45),0,None,1024)
# ── 솔질한 금속 ──
s=noise(.25,51,ax=.02,ay=1); s2=noise(1.2,52,ax=.05,ay=1); sp=noise(1.5,53); g=198+s*5+s2*4; save('brushed',np.repeat(g[...,None],3,2),s*.25,.5,.66+.035*s+.03*s2-.07*sm(sp,.6,2.2),1,None,1024)
# ── 매끈한 면의 손때·물때 (무채색 + 거칠기만) ──
a=noise(1.3,71,lo=2); b=noise(1.0,72,ax=.35); g=205+a*2.4+noise(.1,73)*1.2; save('paint',np.repeat(g[...,None],3,2),a*.12+noise(.35,74,lo=40)*.22,.7,.46-.09*sm(a,.2,2.2)+.05*b*.4,0,None,1024)
