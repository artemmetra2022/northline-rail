#!/usr/bin/env python3
"""Offline CPU A/B proof from actual 3 coach LOD meshes and texture maps.
NOT Unity screenshots, does not measure phone FPS. URP-like dielectric direct
BRDF and deliberately approximate diffuse/probe response using Daylight.cs
weather colors. Glass/lights use separate constant material IDs. The only A/B
input changes are source vs matte metallic/smoothness map.
"""
import argparse,json,sys,hashlib
from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw
from bake_matte import bake

p=argparse.ArgumentParser(description=__doc__)
p.add_argument('--base',type=Path,required=True)
p.add_argument('--matte',type=Path,required=True,help='replacement rough0.png')
p.add_argument('--out',type=Path,required=True)
p.add_argument('--size',type=int,default=760)
a=p.parse_args()
a.out.mkdir(parents=True,exist_ok=True)
sys.path.insert(0,str(a.base/'Tools'))
from stock_lod import read
folder=a.base/'Assets/Rail/Stock/Resources/RollingStock'
def tex(name): return np.asarray(Image.open(folder/name).convert('RGBA'),dtype=np.float32)/255
base=tex('body_color.png');norm=tex('nrm0.png');old=tex('rough0.png')
new=np.asarray(Image.open(a.matte).convert('RGBA'),dtype=np.float32)/255
assert np.array_equal(np.rint(new*255).astype(np.uint8),bake(folder))
def unit(x):return x/np.maximum(np.linalg.norm(x,axis=-1,keepdims=True),1e-8)
def pct(x):
 return [round(float(y),5) for y in np.percentile(x,[0,1,10,50,90,95,99,100])]
def sample(tex,uv):
 h,w=tex.shape[:2]
 x=np.clip(uv[...,0]*w-.5,0,w-1);y=np.clip((1-uv[...,1])*h-.5,0,h-1)
 x0=x.astype(int);y0=y.astype(int);x1=np.minimum(x0+1,w-1);y1=np.minimum(y0+1,h-1)
 f=(x-x0)[...,None];g=(y-y0)[...,None]
 return (1-g)*((1-f)*tex[y0,x0]+f*tex[y0,x1])+g*((1-f)*tex[y1,x0]+f*tex[y1,x1])
def srgb(x):return np.where(x<=.04045,x/12.92,((x+.055)/1.055)**2.4)
def screen(x):return np.where(x<=.0031308,12.92*x,1.055*x**(1/2.4)-.055)
keys=['Passenger','Glass','RubyLight','DoorLensR','DoorLensL','Lamp']
W,H=a.size,int(a.size*.47)
# Exact pivot positions in RollingStock.cs, static zero-distance pose.
def offset(name):
 if name=='Front':return (0,0,9.5)
 if name=='Rear':return (0,0,-9.5)
 if name.startswith('Axle'):
  k=int(name[-1]);return (0,.46,(9.5 if k<2 else -9.5)+(1.25 if k%2==0 else -1.25))
 return (0,0,0)
def raster(level,eye,target):
 # perspective-correct interpolation in display pixels, double-sided just like Passenger.
 parts=read(folder/(level+'.railmesh'))
 eye=np.asarray(eye);fw=unit(np.asarray(target)-eye);right=unit(np.cross(fw,[0,1,0]));up=np.cross(right,fw)
 d=np.ones((H,W),np.float32)*1e5;mid=np.zeros((H,W),np.uint8)
 g=np.zeros((H,W,8),np.float32);tangent=np.zeros((H,W,6),np.float32)
 focal=H/(2*np.tan(np.deg2rad(22)))
 for name,v,gs in parts:
  v=v.copy();v[:,:3]+=offset(name);delta=v[:,:3]-eye
  z=delta@fw;px=np.column_stack([W/2+(delta@right)*focal/z,H/2-(delta@up)*focal/z])
  for key,ts in gs:
   for tri in ts:
    if np.min(z[tri])<=.1:continue
    q=px[tri];lo=np.maximum(np.floor(q.min(0)).astype(int),[0,0]);hi=np.minimum(np.ceil(q.max(0)).astype(int),[W-1,H-1])
    if np.any(hi<lo):continue
    x,y=np.meshgrid(np.arange(lo[0],hi[0]+1)+.5,np.arange(lo[1],hi[1]+1)+.5)
    b=q[1]-q[0];c=q[2]-q[0];den=b[0]*c[1]-b[1]*c[0]
    if abs(den)<1e-8:continue
    xx=x-q[0,0];yy=y-q[0,1]
    j=(xx*c[1]-yy*c[0])/den;k=(b[0]*yy-b[1]*xx)/den;i=1-j-k
    good=(i>=-1e-5)&(j>=-1e-5)&(k>=-1e-5)
    if not good.any():continue
    sl=np.s_[lo[1]:hi[1]+1,lo[0]:hi[0]+1]
    weights=np.stack([i,j,k],axis=-1)/z[tri];zz=1/weights.sum(-1)
    good&=zz<d[sl]
    if not good.any():continue
    interp=(weights[good]*zz[good,None])@v[tri]
    d[sl][good]=zz[good];g[sl][good]=interp;mid[sl][good]=keys.index(key)+1
    # per-triangle UV tangent estimate; normal interpolation retains authored normal.
    e1,e2=v[tri[1],:3]-v[tri[0],:3],v[tri[2],:3]-v[tri[0],:3]
    du,dv=v[tri[1],6:]-v[tri[0],6:],v[tri[2],6:]-v[tri[0],6:]
    determinant=du[0]*dv[1]-du[1]*dv[0]
    if abs(determinant)>1e-12:
      t=unit((e1*dv[1]-e2*du[1])/determinant);bt=unit((e2*du[0]-e1*dv[0])/determinant)
    else:t=np.array([1.,0,0]);bt=np.array([0.,0,1])
    tangent[sl][good]=np.r_[t,bt]
 return g,mid,tangent,eye

def state(cloud,night):
 sun=unit(np.array([-.74,.57,.46])*(1-night)+np.array([.44,.66,.71])*night)
 # Weather.cs/Daylight.cs Tone() source constants, RGB approximation converted as sRGB.
 def tone(day,n,cl):return srgb((np.array(day)*(1-night)+np.array(n)*night)*(1-cloud*.76)+np.array(cl)*(1-.88*night)*cloud*.76)
 return sun,tone([1,.895,.745],[.50,.65,.91],[.83,.89,1])*max(.085,1.55*(1-.59*cloud)*(1-.935*night)),tone([.68,.77,.91],[.12,.17,.27],[.54,.59,.67]),tone([.39,.36,.33],[.044,.054,.071],[.30,.32,.33]),tone([.56,.59,.61],[.069,.091,.147],[.43,.48,.53])
def shade(g,mid,tan,eye,mask,weather):
 sun,light,ambient,ground,equator=state(*weather)
 uv=g[...,6:];n=unit(g[...,3:6]);world=g[...,:3];view=unit(eye-world);body=mid==1
 color=srgb(sample(base,uv)[...,:3]);s=sample(mask,uv)[...,3]
 normal=sample(norm,uv)[...,:3]*2-1
 # Typical tangent-space normal map unpack. Reconstruct z from RG.
 normal[...,2]=np.sqrt(np.maximum(0,1-(normal[...,:2]**2).sum(-1)))
 t=unit(tan[...,:3]-n*(n*tan[...,:3]).sum(-1,keepdims=True))
 sign=np.sign((np.cross(n,t)*tan[...,3:]).sum(-1,keepdims=True));b=np.cross(n,t)*sign
 n=np.where(body[...,None],unit(n*normal[...,2,None]+t*normal[...,0,None]+b*normal[...,1,None]),n)
 # Unchanged, separate finish constants from RollingStock.cs.
 for k,col,sm in [(2,[.13,.23,.29],.96),(3,[.92,.04,.01],.08),(4,[.27,.045,.035],.52),(5,[.27,.045,.035],.52),(6,[1,.91,.7],.08)]:
  color[mid==k]=srgb(np.array(col));s[mid==k]=sm
 F0=.04
 diff=color*(1-F0)
 pr=np.maximum(1-s,.0078125);r=np.maximum(pr*pr,.0078125);r2=np.maximum(r*r,.000061)
 hv=unit(sun+view)
 nl=np.clip(n@sun,0,1);nh=np.clip((n*hv).sum(-1),0,1);lh=np.clip(hv@sun,0,1)
 # URP DirectBRDFSpecular mobile denominator, same metallic=0 and F0.
 specTerm=r2/(((nh*nh)*(r2-1)+1.00001)**2*np.maximum(.1,lh*lh)*(4*r+2))
 specTerm=np.minimum(specTerm,1000)
 direct_spec=(F0*nl*specTerm)[...,None]*light
 hemi=np.where(n[...,1,None]>0,equator+(ambient-equator)*np.maximum(n[...,1,None],0),equator+(ground-equator)*np.maximum(-n[...,1,None],0))
 diffuse=diff*(hemi*.80+nl[...,None]*light)
 # Probe surrogate: broad sky vs ground directional contrast progressively
 # blurred by perceptual roughness. No probe image or material added.
 refl=2*(n*view).sum(-1,keepdims=True)*n-view
 ny=refl[...,1,None];probe=(ambient+ground)/2+(ambient-ground)*np.tanh(ny*4*(1-pr[...,None])+.3)/2
 grazing=np.clip((n*view).sum(-1),0,1)
 fresnel=F0+(1-F0)*(1-grazing)**4*s
 # Standard rough-surface reduction: broader, lower reflected white.
 env=probe*fresnel[...,None]/(1+r2[...,None])
 spec=direct_spec+env
 # Keep windows/lenses identical in A and B; isolated IDs are not the atlas.
 lit=diffuse+spec
 lit[mid==2]=lit[mid==2]*.74+probe[mid==2]*.16
 lit[mid==3]+=srgb(np.array([.92,.04,.01]))*.75
 lit[mid==6]+=srgb(np.array([1,.91,.7]))*.35
 bg=np.broadcast_to((ambient+ground)*.45,lit.shape)
 lit=np.where((mid!=0)[...,None],lit,bg)
 im=np.rint(np.clip(screen(np.maximum(lit,0)),0,1)*255).astype('uint8')
 return im, diffuse,spec,s

report={'method':__doc__,'percentiles':[0,1,10,50,90,95,99,100],'atlas':{},'frames':{},'LOD_slots':{}}
for k,v in [('legacy',old),('matte',new)]:
 report['atlas'][k]={'R':pct(v[:,:,0]),'G':pct(v[:,:,1]),'B':pct(v[:,:,2]),'A_smoothness':pct(v[:,:,3]),'A_histogram_256':np.bincount(np.rint(v[:,:,3]*255).astype('uint8').ravel(),minlength=256).tolist(),'png_bytes':(folder/'rough0.png').stat().st_size if k=='legacy' else a.matte.stat().st_size}
for level,eye,target in [('Coach',(-20,5,-11),(0,2.2,0)),('CoachMid',(-28,3.8,7),(0,2,0)),('CoachFar',(35,10,-16),(0,2,0))]:
 report['LOD_slots'][level]={x:0 for x in keys}
 for name,v,gs in read(folder/(level+'.railmesh')):
  for x,i in gs:report['LOD_slots'][level][x]+=len(i)
 g,mid,t,eye=raster(level,eye,target);body=mid==1;other=(mid!=0)&~body
 assert body.sum()>1000 and (mid==2).sum()>10
 report['frames'][level]={'body_px':int(body.sum()),'glass_px':int((mid==2).sum()),'UV_alpha_old':pct(sample(old,g[...,6:])[body,3]),'UV_alpha_new':pct(sample(new,g[...,6:])[body,3]),'weather':{}}
 tiles=[]
 for weather,statev in [('day',(0,0)),('rain',(1,0)),('night',(0,1))]:
  before,db,sb,smb=shade(g,mid,t,eye,old,statev)
  after,da,sa,sma=shade(g,mid,t,eye,new,statev)
  assert np.array_equal(db,da) and np.array_equal(before[other],after[other])
  metrics={'diffuse_exact':True,'nonpaint_pixels_exact':True,'old_spec_energy':pct(sb[body].max(-1)),'new_spec_energy':pct(sa[body].max(-1)),'changed_paint_pixels':int(np.sum(np.any(before[body]!=after[body],axis=-1)))}
  report['frames'][level]['weather'][weather]=metrics
  # Pair identical cameras/exposure. Caption explicitly labels offline diagnostic.
  row=Image.new('RGB',(W*2,H+27),(19,23,29));row.paste(Image.fromarray(before),(0,27));row.paste(Image.fromarray(after),(W,27))
  draw=ImageDraw.Draw(row);draw.text((8,7),f'{level} | {weather} | BEFORE',fill='white');draw.text((W+8,7),f'{level} | {weather} | MATTE',fill='white')
  tiles.append(row)
 sheet=Image.new('RGB',(W*2,3*(H+27)))
 for j,row in enumerate(tiles):sheet.paste(row,(0,j*(H+27)))
 sheet.save(a.out/(level+'_ab.png'))
(a.out/'map_and_ab.json').write_text(json.dumps(report,indent=2)+'\n')
print(json.dumps({x:{w:y['weather'][w]['changed_paint_pixels'] for w in y['weather']} for x,y in report['frames'].items()},indent=2))
