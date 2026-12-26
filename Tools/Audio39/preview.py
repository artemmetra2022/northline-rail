"""Render an offline SFX demo, not gameplay video/audio capture. No music, speech or recordings.
Usage: python3 Tools/Audio39/preview.py OUTPUT.wav. Stage timings for the demo only."""
from pathlib import Path
import numpy as np, wave, sys
from scipy import signal
base=Path(__file__).resolve().parents[2]/'Assets/Rail/Resources/RailFoley39';sr=32000
out=np.zeros((sr*19,2));hits=[]
def sound(name,t0,length=None,g=.4,pitch=1,pan=0,cab=False,fade=.045,rel=.09):
 with wave.open(str(base/(name+'.wav'))) as w:x=np.frombuffer(w.readframes(w.getnframes()),dtype='<i2').astype(float)/32768
 n=min(len(out)-round(sr*t0),round(sr*length) if length else round(len(x)/pitch))
 if n<=0:return
 pos=np.arange(n)*pitch;lo=np.floor(pos).astype(int);phase=pos-lo;y=x[lo%len(x)]*(1-phase)+x[(lo+1)%len(x)]*phase
 if cab:y=signal.sosfilt(signal.butter(2,2650,fs=sr,output='sos'),y)
 if fade:y*=np.clip(np.arange(n)/(fade*sr),0,1)*np.clip((n-1-np.arange(n))/(rel*sr),0,1)
 i=round(sr*t0);theta=(pan+1)*np.pi/4
 out[i:i+n,0]+=y*np.cos(theta)*g;out[i:i+n,1]+=y*np.sin(theta)*g;hits.append(name)
# Departure, traction, paired joints, cab vs open air. Then the VL85 and pneumatic apparatus.
sound('wind',0,19,.14);sound('rain',0,6,.17,cab=True);sound('collector_up',.18,g=.55)
sound('compressor',.45,3.8,.29,pan=-.3);sound('door_close',.8,g=.62,pan=.4)
sound('whistle',3,.37,.70);sound('horn_ep',3.65,1.1,.9,cab=True)
sound('drive_ep',4.8,4.0,.41,1.12,-.15);sound('roll',5.04,4.1,.53,1.04,.20)
for t in [5.4,6.42,7.44,8.46]:sound('joint',t,g=.57,pan=.26);sound('joint_b',t+.14,g=.49,pan=.18)
sound('drive_vl',9.18,5.1,.43,1.24,.15);sound('horn_vl',9.57,1.5,.9);sound('roll',10.7,3.45,.42,.9,-.22)
sound('pipe_vent',12.15,1.45,.64,pan=-.24);sound('emergency',13.65,g=.63,pan=-.2)
sound('door_open',14.48,g=.6,pan=.32);sound('pipe_charge',15.74,1.2,.53,cab=True);sound('collector_down',17.2,g=.66,pan=-.22)
assert len(set(hits))==18 and np.max(np.abs(out))<.99
out*=min(1.33,.87/np.max(np.abs(out)))
with wave.open(sys.argv[1],'wb') as w:w.setparams((2,2,sr,len(out),'NONE','not compressed'));w.writeframes(np.rint(out*32767).astype('<i2').tobytes())
print('Offline preview: 19.0 s, 18/18 assets, stereo, peak',round(np.max(np.abs(out)),4),'RMS',round(np.sqrt(np.mean(out*out)),4))

