"""Original procedural Foley. No samples, recordings or music. Rebuilds 32kHz mono WAVs.
Deterministic seed per effect. Frequency-domain noise and integer-bin oscillators for C1-periodic loops.
python3 Tools/Audio39/make_bank.py
"""
from pathlib import Path
import math, wave, hashlib, json
import numpy as np
from scipy import signal
ROOT=Path(__file__).resolve().parents[2]
OUT=ROOT/'Assets/Rail/Resources/RailFoley39'
OUT.mkdir(exist_ok=True,parents=True)
SR=32000
manifest={}
def bandnoise(n,lo,hi,rng):
    # Circular, strictly band-limited noise. Raised cosine edges: no edge transients.
    f=np.fft.rfftfreq(n,1/SR); span=hi-lo
    e=np.clip((f-lo)/(.23*span),0,1)*np.clip((hi-f)/(.30*span),0,1)
    env=.5-.5*np.cos(np.pi*e)
    h=(rng.normal(size=f.size)+1j*rng.normal(size=f.size))*env;h[0]=0;h[-1]=0
    x=np.fft.irfft(h,n=n);return x/(np.std(x)+1e-12)
def build(name,dur,seed,gen,loop=True,rms=.19):
    N=round(SR*dur);t=np.arange(N)/SR; rng=np.random.default_rng(seed)
    def sin(hz,phase=0): return np.sin(2*np.pi*round(dur*hz)*t/dur+phase)
    def noise(lo,hi):return bandnoise(N,lo,hi,rng)
    y=gen(t,sin,noise);y=y-np.mean(y)
    if loop:
        # Rotate a periodic sequence to a quiet, low-slope seam (no fade or pumping at a loop point).
        pos=int(np.argmin(np.abs(y-np.roll(y,1))+.15*np.abs(y)+.07*np.abs(np.roll(y,-1)-y)))
        y=np.roll(y,-pos)
    if not loop:
        edge=max(2,int(SR*.007));r=.5-.5*np.cos(np.linspace(0,np.pi,edge))
        y[:edge]*=r;y[-edge:]*=r[::-1]
    y*=min(.85/(np.max(np.abs(y))+1e-12),rms/(np.sqrt(np.mean(y*y))+1e-12))
    b=np.round(np.clip(y,-1,1)*32767).astype('<i2').tobytes()
    p=OUT/(name+'.wav')
    with wave.open(str(p),'wb') as o:o.setparams((1,2,SR,N,'NONE','not compressed'));o.writeframes(b)
    manifest[name]={'seed':seed,'samples':N,'rate':SR,'loop':loop,'sha256':hashlib.sha256(p.read_bytes()).hexdigest()}
def bell(fund,coeff,s,n):
    # Harmonic roll-off/spatial resonances of an air reed plus unstable turbulent edge.
    drift=.011*s(3)+.007*s(7)
    return sum(a*s(fund*(k+1),drift*(k+1)) for k,a in enumerate(coeff))*(.96+.025*s(5)+.015*s(11))+.045*n(1400,6000)
build('horn_ep',2,901,lambda t,s,n:bell(313,[.71,.69,.34,.22,.11,.08,.04],s,n)+.18*s(318)+.04*n(160,700))
build('horn_vl',2,902,lambda t,s,n:bell(244,[.85,.72,.44,.28,.16,.08,.046],s,n)+.3*s(251)+.09*s(502)+.06*n(280,760))
build('whistle',2,903,lambda t,s,n:bell(829,[.7,.20,.12,.04],s,n)+.11*s(837)+.08*n(1850,6400))
build('drive_ep',2,904,lambda t,s,n:(.55*s(91)+.18*s(182)+.18*s(544,.8*s(91))+.10*s(817,.3*s(91)))*(.94+.05*s(8))+.17*n(70,380)+.12*n(400,1050))
build('drive_vl',2,905,lambda t,s,n:(.52*s(74)+.28*s(148)+.14*s(222)+.13*s(518,1.1*s(74)))*(.90+.10*s(9))+.16*n(50,280)+.15*n(220,980))
build('roll',3,906,lambda t,s,n:(.30*n(52,220)+.20*n(210,650)+.10*n(720,2650))*(.85+.08*s(5)+.05*s(11))+.045*s(143))
build('pipe_vent',2,907,lambda t,s,n:(.32*n(600,1800)+.22*n(1700,8000)+.06*n(100,480))*(.90+.06*s(10)+.04*s(23)))
build('pipe_charge',2,908,lambda t,s,n:(.32*n(190,840)+.13*n(850,2800)+.025*s(823))*(.91+.06*s(13)))
build('compressor',2,909,lambda t,s,n:(.5*s(42)+.27*s(84)+.14*s(126)+.10*s(168))*(.76+.18*s(8))+.22*n(110,430)*(.53+.37*s(16))+.06*n(1000,1900))
build('wind',5,910,lambda t,s,n:(.3*n(60,360)+.14*n(380,1400))*(.73+.18*s(.4)+.09*s(.6)))
def rain(t,s,n):
    # Broad diffuse field plus many individually filtered pin strikes on metal roof.
    rr=np.random.default_rng(14019);x=(.12*n(350,1500)+.16*n(1800,6800))*(.9+.08*s(.4))
    for k in range(165):
        i=int(rr.integers(0,len(x)));a=float(rr.uniform(.07,.22));f=float(rr.uniform(830,3700));d=round(SR*.025)
        tt=np.arange(d)/SR;x[(i+np.arange(d))%len(x)]+=a*np.sin(2*np.pi*f*tt)*np.exp(-tt*rr.uniform(115,255))
    return x
build('rain',5,911,rain)
def pulse(t,offset,f,tau):
    z=t-offset;return np.where(z>=0,np.sin(2*np.pi*f*z)*np.exp(-np.maximum(z,0)/tau),0)
def burst(t,offset,tau):return np.where(t>=offset,np.exp(-np.maximum(t-offset,0)/tau),0)
build('joint',.29,912,lambda t,s,n:.98*pulse(t,.009,124,.032)+.33*pulse(t,.012,363,.047)+.56*n(250,2800)*burst(t,.009,.014)+.27*pulse(t,.049,86,.044),False,.13)
build('joint_b',.32,913,lambda t,s,n:.82*pulse(t,.011,113,.037)+.20*pulse(t,.013,508,.035)+.49*n(360,3000)*burst(t,.01,.015)+.22*pulse(t,.059,84,.05),False,.13)
def door(t,s,n,close):
    end=1.77 if close else 1.57
    d=np.clip((t-.05)/.10,0,1)*np.clip((end-t)/.17,0,1)
    return d*((.15+.04*s(12))*n(220,3200)+.09*s(293,.9*s(14))+.07*s(514)) + .48*pulse(t,end if close else .04,166,.041) + .29*n(480,3800)*burst(t,end if close else .04,.02)+(.33*pulse(t,end+.024,97,.053) if close else .15*pulse(t,end,123,.035))
build('door_open',1.75,914,lambda t,s,n:door(t,s,n,False),False)
build('door_close',1.99,915,lambda t,s,n:door(t,s,n,True),False)
def pant(t,s,n,down):
    e=np.clip((t-.07)/.10,0,1)*np.clip((1.74-t)/.32,0,1)
    return .25*e*n(350,2800)+(.36*pulse(t,.06,238,.055) +.12*pulse(t,1.90,829,.035) if not down else .52*pulse(t,1.90,116,.065)+.14*pulse(t,1.93,397,.04))+.23*n(800,5000)*burst(t,1.91,.013)
build('collector_up',2.12,916,lambda t,s,n:pant(t,s,n,False),False,.15)
build('collector_down',2.14,917,lambda t,s,n:pant(t,s,n,True),False,.15)
# Clamp/air impact in emergency application, distinct from continuous exhaust.
build('emergency',.73,918,lambda t,s,n:(.38*n(600,7600)+.15*n(120,820))*burst(t,.012,.16)+.44*pulse(t,.014,142,.045),False,.15)
(ROOT/'Tools/Audio39/bank.json').write_text(json.dumps(manifest,indent=2)+'\n')
print(f'{len(manifest)} original clips, {sum(x["samples"] for x in manifest.values())/SR:.2f} seconds.')

