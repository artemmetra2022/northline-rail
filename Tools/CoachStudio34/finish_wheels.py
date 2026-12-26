"""Wheel finish in a previously unused (guarded) zone of the same top-level atlas.
Apply after the main bake. Retains the exact 0.3.3 indices, wheel contact and hand-painted web geometries."""
from pathlib import Path
import math,sys,numpy as np
from PIL import Image,ImageDraw
R=Path(__file__).resolve().parents[2];sys.path.insert(0,str(R/'Tools'));from stock_lod import read,write
from details import uv
S=R/'Assets/Rail/Stock/Resources/RollingStock';regions=[(1454,1255,1678,1479),(1720,1255,1944,1479)]
im=Image.open(S/'body_color.png').convert('RGB');normal=Image.open(S/'nrm0.png').convert('RGB');rough=Image.open(S/'rough0.png').convert('RGBA')
for i,(x,y,X,Y) in enumerate(regions):
 # Orthographic wheel-face projection in axle local coordinates: diameter 0.92 m, flange up to 0.49 m.
 xs=np.linspace(-.505,.505,X-x+1);ys=np.linspace(.505,-.505,Y-y+1);z,h=np.meshgrid(xs,ys);r=np.sqrt(h*h+z*z);a=np.arctan2(h,z)
 p=np.zeros((*r.shape,3));base=np.array([80,75,68]);p[:]=base
 band=np.clip((r-.365)/.065,0,1);p+=(band[...,None]*np.array([49,53,49]))
 p+=np.where(r<.155,12,0)[...,None];p-=13*np.exp(-((r-.349)/.012)**2)[...,None]
 lathe=.85*np.sin(r*1780)+1.4*np.sin(r*348);dirt=4.5*np.sin(a*2.7+.8*i)*np.cos(r*9)+2.8*np.cos(a*4.2-r*11)
 rng=np.random.default_rng(900+i);p+=(lathe+dirt+rng.normal(0,1.3,r.shape))[...,None]
 # Small original off-balance staking/inspection paint, separate from the physical asymmetric witness.
 tick=(abs(np.angle(np.exp(1j*(a-1.10))))<.027)&(r>.198)&(r<.31);p[tick]=p[tick]*.45+[55,49,41]
 im.paste(Image.fromarray(np.uint8(np.clip(p,0,255))),(x,y))
 d=ImageDraw.Draw(rough);d.rectangle((x//2-2,y//2-2,X//2+2,Y//2+2),fill=(0,0,0,62))
im.save(S/'body_color.png',optimize=True);rough.save(S/'rough0.png',optimize=True)
for suff in ('','Mid','Far'):
 path=S/('Coach'+suff+'.railmesh');parts=read(path);out=[]
 for n,v,g in parts:
  if n.startswith('Axle'):
   v=v.copy();x,h,z=v[:,:3].T;rad=np.hypot(z,h);idx=np.arange(len(v))
   for i,side in enumerate((-1,1)):
    pick=(x*side>.70)&(rad>.065)&(rad<.502)&(idx<len(v)-18)
    add=(abs(x[pick])-.81)*.075;rr=np.maximum(.05,rad[pick]);px=side*z[pick]*(1+add/rr);py=h[pick]*(1+add/rr)
    v[pick,6:]=uv(regions[i],.5+px/1.01,.5-py/1.01)
  out.append((n,v,g))
 write(path,out)
