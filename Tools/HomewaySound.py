"""Mono location beds and Foley for Homeway. Synthesized at 24 kHz.
The PA take is local Korean system TTS, recorded to Logs/Closing/pa-ko.wav.
Pass the original dry take at that path to rebuild the band-limited PA.
"""
import numpy as np
from pathlib import Path
import wave

out=Path("Assets/OutOfService/Resources/ClosingAudio")
out.mkdir(exist_ok=True)
r=np.random.default_rng(812)
sr=24000
pi=np.pi
def t(sec):return np.arange(round(sec*sr))/sr
def s(x,hz):return np.sin(2*pi*hz*x)
def band(x,lo,hi):
    f=np.fft.rfftfreq(len(x),1/sr)
    return np.fft.irfft(np.fft.rfft(x)*np.minimum(1,(f/lo)**3)/(1+(f/hi)**6),n=len(x))
def wind(x,lo,hi):
    a=band(r.normal(size=len(x)),lo,hi)
    return a/np.std(a)
def save(name,a,peak,loop=False):
    if not loop:
        a=a*np.clip(np.arange(len(a))/55,0,1)*np.clip(np.arange(len(a))[::-1]/104,0,1)
    with wave.open(str(out/(name+'.wav')),'wb') as w:
        w.setparams((1,2,sr,0,'NONE','NONE'))
        w.writeframes((np.clip(a*peak/(abs(a).max()+1e-5),-1,1)*32767).astype('<i2').tobytes())
def tap(x,f,d):return np.where(x>0,np.exp(-np.maximum(x,0)*d)*(1-np.exp(-np.maximum(x,0)*800))*s(x,f),0)
def hit(x,a,d):
    u=x-a
    return np.where(u>0,np.exp(-np.maximum(u,0)*d),0)
x=t(6)
save('compressor',(.23*s(x,58.5)+.14*s(x,117)+.05*s(x,175.5)+.06*wind(x,80,290))*(1+.09*s(x,2.5)),.32,True)
save('duct',(.14*wind(x,93,329)+.09*s(x,92)+.05*s(x,46)+.033*wind(x,200,660))*(1+.09*s(x,.5)),.30,True)
save('ballast',s(x,120)+.43*s(x,240)+.14*s(x,600)+.13*wind(x,140,455),.21,True)
x=t(.44)
save('till',.5*tap(x,2016,16)+.16*tap(x,4032,24)+.08*tap(x-.045,2016,12),.36)
x=t(2.6)
save('ticket',tap(x,784,2)+.22*tap(x,1579,4)+tap(x-.45,622,2.3)+.22*tap(x-.45,1248,3),.47)
save('wake',tap(x,440,9)+tap(x-.12,660,10)+tap(x-.3,880,7)+wind(x,250,840)*hit(x,.7,2)*.12,.41)
save('pipe',tap(x,418,4)+.59*tap(x,925,6)+.4*tap(x,2115,7)+.5*tap(x-.42,624,6),.54)
save('box',sum(hit(x,b,d)*wind(x,110,530)*a+tap(x-b,119,23)*a for b,d,a in [(0,24,1),(.17,28,.55),(.29,34,.21)])+.13*wind(x,540,1900)*hit(x,0,16),.63)
save('latch',tap(x,143,17)+.24*tap(x,418,21)+.33*wind(x,120,650)*hit(x,0,28),.48)
save('relay',tap(x,126,30)+.4*tap(x-.11,162,31)+wind(x,120,1300)*(hit(x,0,48)+hit(x,.11,37))*.5,.55)
x=t(4)
save('wheels',(.55*wind(x,130,310)+.15*s(x,74)+.092*wind(x,520,1900))*(.3+.22*s(x,5.5))*(1-x/4)**.7+.24*s(x+.0005*s(x,5),852)*np.exp(-((x-1.65)*4)**2),.5)
save('steps',sum((wind(x,65,370)*.43+tap(x-b,101,14))*hit(x,b,12) for b in [.01,.62,1.17,1.95,2.6]),.57)
x=t(.32)
for i,f in enumerate([118,146,270]):
    save('sole'+str(i),tap(x,f,26)+wind(x,120,570+i*439)*.22*hit(x,0,30),.32)
pa=Path("Logs/Closing/pa-ko.wav")
if pa.is_file():
    with wave.open(str(pa),'rb') as w:
        raw=np.frombuffer(w.readframes(w.getnframes()),'<i2').astype(float)
        a=np.interp(np.arange(0,len(raw),w.getframerate()/sr),np.arange(len(raw)),raw)
    a=a[:np.where(abs(a)>abs(a).max()*.06)[0][-1]-round(.36*sr)]
    a=band(np.tanh(a/4600),470,2840)
    x=t(1.7)
    melody=.37*(tap(x,659,3.3)+tap(x-.34,523,3.7)+tap(x-.68,587,3)+tap(x-1.04,392,3.5))
    y=np.r_[melody,a]+r.normal(size=len(a)+len(x))*.0024
    for ms,vol in [(46,.25),(91,.13),(157,.082)]:
        j=round(sr*ms/1000);y[j:]+=y[:-j]*vol
    save("closing",y,.68)
