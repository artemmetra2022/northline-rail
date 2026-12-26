"""Private freight art bake from supplied GLB bytes: python bake.py tank.glb gondola.glb /path/to/0.3.4."""
import sys,math,io,os,json,hashlib
from pathlib import Path
import numpy as np
from PIL import Image
from analyze import decode,groups
here=Path(__file__).resolve().parents[2];dest=here/'Assets/Rail/Stock/Resources/RollingStock';dest.mkdir(parents=True,exist_ok=True)
sys.path.insert(0,str(Path(sys.argv[3]).resolve()/'Tools'));from stock_lod import write,reduce
N=2048;P=12
def sha(f): return hashlib.sha256(Path(f).read_bytes()).hexdigest()
def norm(v):return v/np.maximum(np.linalg.norm(v,axis=-1,keepdims=True),1e-10)
def srgb(a):return np.where(a<=.0031308,12.92*a,1.055*a**(1/2.4)-.055)
def linear(a):return np.where(a<=.04045,a/12.92,((a+.055)/1.055)**2.4)
def maps(j,raw,kind):
 def img(ti):
  d=j['images'][j['textures'][ti]['source']];v=j['bufferViews'][d['bufferView']];o=v.get('byteOffset',0);return Image.open(io.BytesIO(raw[o:o+v['byteLength']])).convert('RGB')
 if kind=='Tank':
  slots=[(4,0,0,1280),(0,1280,0,768),(1,1280,768,384),(2,1664,768,384),(3,0,1280,768)]
  keymap={i:m['pbrMetallicRoughness']['baseColorTexture']['index'] for i,m in enumerate(j['materials'])};reps={a:next(i for i,k in keymap.items() if k==a) for a in range(5)}
 else:
  slots=[(6,0,0,1280),(3,1280,0,768),(4,1280,768,384),(5,1664,768,384),(7,0,1280,768)];keymap={a:a for a in [3,4,5,6,7]};reps=keymap
 albedo=np.full((N,N,3),112,np.uint8);normal=np.tile(np.array([128,128,255],np.uint8),(N,N,1));ms=np.zeros((N,N,4),np.uint8);ms[:,:,3]=42;charts={}
 for a,x,y,d in slots:
  m=j['materials'][reps[a]];p=m['pbrMetallicRoughness'];size=d-2*P
  def resized(ti): return np.array(img(ti).resize((size,size),Image.Resampling.LANCZOS))
  co=resized(p['baseColorTexture']['index']);body=(kind=='Tank' and a==4) or (kind=='Gondola' and a==6)
  factor=np.array(p.get('baseColorFactor',[1,1,1,1])[:3],float)
  col=(srgb(np.clip(linear(co.astype(float)/255)*factor,0,1))*255)
  floor=6 if body else (16 if kind=='Tank' else 8);col=np.round(np.clip(col*(1-floor/255)+floor,0,255)).astype('u1')
  met=np.zeros((size,size,4),np.uint8);met[:,:,3]=32 if body else 42
  if 'metallicRoughnessTexture' in p:
   pm=resized(p['metallicRoughnessTexture']['index']);mf=float(p.get('metallicFactor',1));rf=float(p.get('roughnessFactor',1));met[:,:,0]=np.minimum(pm[:,:,2]*mf,10 if body else 48).astype('u1');met[:,:,3]=np.clip(255-pm[:,:,1]*rf,14,72).astype('u1')
  if 'normalTexture' in m:
   nm=resized(m['normalTexture']['index']);nm[:,:,1]=255-nm[:,:,1]
  else:nm=np.tile(np.array([128,128,255],np.uint8),(size,size,1))
  sl=np.s_[y:y+d,x:x+d]
  for src,target in [(col,albedo),(nm,normal),(met,ms)]:target[sl]=np.pad(src,((P,P),(P,P),(0,0)),mode='wrap')
  charts[a]=(x+P,y+P,size)
 albedo[1300:1428,900:1028]=[157,141,108];ms[1300:1428,900:1028,3]=34
 for name,a in [('Color',albedo),('Metal',ms),('Normal',normal)]:
  if kind=='Tank' and name=='Normal':continue
  Image.fromarray(a).save(dest/(kind+'35'+name+'.png'),optimize=True)
 return charts,keymap
def clip(poly,axis,k,greater):
 out=[]
 for a,b in zip(poly,np.roll(poly,-1,axis=0)):
  da=(a[axis]-k)*(1 if greater else -1);db=(b[axis]-k)*(1 if greater else -1)
  if da>=-1e-9:out.append(a)
  if (da>1e-9 and db<-1e-9) or (da<-1e-9 and db>1e-9):
   c=a+(b-a)*((k-a[axis])/(b[axis]-a[axis]));c[axis]=k;out.append(c)
 return np.array(out)
def unwrap(v,t,chart):
 lo=np.floor(v[t,6:].min(1)+1e-7).astype(int);hi=np.floor(v[t,6:].max(1)-1e-7).astype(int);hi=np.maximum(lo,hi);single=np.all(lo==hi,axis=1)
 blocks=[];faces=[];off=0;wrapped=0;split=0
 def pack(batch,x,y):
  nonlocal off
  if not len(batch):return
  g=batch.copy();u=(g[:,6]-x).clip(0,1);vv=(g[:,7]-y).clip(0,1);xx,yy,s=chart
  g[:,6]=(xx+u*s)/N;g[:,7]=1-(yy+vv*s)/N;g[:,3:6]=norm(g[:,3:6]);blocks.append(g);off+=len(g)
 for tile in np.unique(lo[single],axis=0):
  mask=single&np.all(lo==tile,axis=1);idx,inv=np.unique(t[mask],return_inverse=True);faces.append(inv.reshape(-1,3)+off);pack(v[idx],*tile)
 for tri,a,b in zip(t[~single],lo[~single],hi[~single]):
  p=v[tri].copy();wrapped+=1
  for x in range(a[0],b[0]+1):
   for y in range(a[1],b[1]+1):
    q=p
    for axis,k,g in [(6,x,1),(6,x+1,0),(7,y,1),(7,y+1,0)]:
     if len(q)<3:break
     q=clip(q,axis,k,g)
    if len(q)<3:continue
    ix=np.array([[0,i,i+1] for i in range(1,len(q)-1)])
    ar=np.linalg.norm(np.cross(q[ix[:,1],:3]-q[ix[:,0],:3],q[ix[:,2],:3]-q[ix[:,0],:3]),axis=1);ix=ix[ar>1e-10]
    if not len(ix):continue
    faces.append(ix+off);pack(q,x,y);split+=len(ix)
 u=np.vstack(blocks);tt=np.vstack(faces).astype('i4');return u,tt,(wrapped,split)
def sidewarp(x,shift):return x+np.sign(x)*shift*np.minimum(1,np.abs(x)/.60)
def transform(v,n,shift=0):
 p=v[:,[2,1,0]].astype(float);nn=n[:,[2,1,0]].copy()
 if shift:
  nn[:,0]/=1+np.where(np.abs(p[:,0])<.6,shift/.6,0);p[:,0]=sidewarp(p[:,0],shift)
 return p,norm(nn)
def fmt(v,n,uv):return np.column_stack((v,n,uv)).astype('<f4')
def clean(v,t):
 ar=np.linalg.norm(np.cross(v[t[:,1],:3]-v[t[:,0],:3],v[t[:,2],:3]-v[t[:,0],:3]),axis=1);t=t[ar>1e-10]
 u,i=np.unique(t,return_inverse=True);return v[u],i.reshape(-1,3).astype('i4')
def concat(items):
 out=[];tt=[];off=0
 for v,t in items:out.append(v);tt.append(t+off);off+=len(v)
 return clean(np.vstack(out),np.vstack(tt))
def witness(v,t):
 pts=v[t,:3];a,b,c=pts[:,0],pts[:,1]-pts[:,0],pts[:,2]-pts[:,0];D=b[:,1]*c[:,2]-b[:,2]*c[:,1];valid=abs(D)>1e-10;d=np.where(valid,D,1);rows=[];inds=[]
 for sign in (-1,1):
  ring=[]
  for angle,rad in [(.5,.31),(.68,.31),(.68,.365),(.5,.365)]:
   y=rad*np.sin(angle);z=rad*np.cos(angle);u=((y-a[:,1])*c[:,2]-(z-a[:,2])*c[:,1])/d;w=((z-a[:,2])*b[:,1]-(y-a[:,1])*b[:,2])/d
   x=a[:,0]+u*b[:,0]+w*c[:,0];hit=valid&(u>=-.00001)&(w>=-.00001)&(u+w<1.00001)&(x*sign>.6);assert hit.any(),(sign,y,z);ring.append([sign*(max(x[hit]*sign)+.002),y,z])
  n=np.array([sign,0,0]);r=np.asarray(ring);ix=np.array([[0,1,2],[0,2,3]])
  if np.dot(np.cross(r[1]-r[0],r[2]-r[0]),n)>0:ix=ix[:,::-1]
  uv=np.tile([964/N,1-1364/N],(4,1));inds.append(ix+len(v)+4*len(rows));rows.append(fmt(r,np.tile(n,(4,1)),uv))
 return np.vstack([v,*rows]),np.vstack([t,*inds])
def save_kind(path,kind):
 print('converting',kind,flush=True);digest=sha(path);j,bin,pieces=decode(path);charts,keymap=maps(j,bin,kind)
 if kind=='Tank':
  centres=np.array([4.762,2.912,-2.908,-4.759]);h0=np.array([.4438,.4537,.4537,.4537]);rad=.468;shift=-.013;pitch=12.50
 else:
  centres=np.array([5.0655,3.413,-3.413,-5.0655]);h0=np.full(4,1.185);rad=.466;shift=.043;pitch=13.42
 if kind=='Tank':
  group_map={0:[13,7],1:[11,12],2:[9,10],3:[6,8]}
  for i,ls in group_map.items():
   po=np.vstack([q[3][q[-1].ravel()] for q in pieces if any(q[0].endswith('/Object_'+str(k)) for k in ls)])
   mn=po.min(0);mx=po.max(0);centres[i]=(mn[0]+mx[0])/2;h0[i]=(mn[1]+mx[1])/2
 else:
  f=next(q for q in pieces if q[0].endswith('/Frame_Material.002_0'));wheelis=[w for w in groups(f[3],f[-1]) if len(w)==3740];assert len(wheelis)==4
  wc=[]
  for ix in wheelis:
   pos=f[3][f[-1][ix].ravel()];a=pos.min(0);b=pos.max(0);wc.append(((a[0]+b[0])/2,(a[1]+b[1])/2))
  wc.sort(reverse=True);centres=np.array([x for x,y in wc]);h0=np.array([y for x,y in wc])
 b0=np.asarray([(centres[0]+centres[1])*.5,(centres[2]+centres[3])*.5]);zc=float(b0.mean());centres-=zc;b0-=zc;yoff=rad-float(h0.mean())
 rows={k:[] for k in ['Body','Front','Rear','Axle0','Axle1','Axle2','Axle3']+(['Coal'] if kind=='Gondola' else [])};wrapstat=[0,0];srcfaces=0
 def add(name,v,n,uv,t,mi):
  nonlocal srcfaces
  srcfaces+=len(t);iswheel=name.startswith('Axle');mechanical=iswheel or name in ('Front','Rear');q,nn=transform(v,n,shift if mechanical else 0);q[:,2]-=zc;q[:,1]+=yoff
  if name in ('Front','Rear'):q[:,2]-=b0[0 if name=='Front' else 1]
  if iswheel:
   idx=int(name[-1]);q[:,2]-=centres[idx];q[:,1]-=rad+(h0[idx]-float(h0.mean()))
  vec=fmt(q,nn,uv);v2,t2,stat=unwrap(vec,t,charts[keymap[mi]]);wrapstat[0]+=stat[0];wrapstat[1]+=stat[1];rows[name].append((v2,t2))
 for path,mat,mi,v,n,uv,t in pieces:
  if kind=='Tank':
   no=int(path.rsplit('_',1)[1])
   if no in (2,3,4,5,15,16):add('Front' if v[t.ravel(),0].mean()>0 else 'Rear',v,n,uv,t,mi)
   elif no in (6,7,8,9,10,11,12,13):
    x=(v[t.ravel(),0].min()+v[t.ravel(),0].max())*.5-zc;idx=int(np.argmin(abs(centres-x)));add('Axle'+str(idx),v,n,uv,t,mi)
   else:add('Body',v,n,uv,t,mi)
  else:
   if not any('/'+a+'/' in path for a in ('Frame','Body','Coal')):continue
   if '/Coal/' in path:add('Coal',v,n,uv,t,mi);continue
   if '/Body/' in path:add('Body',v,n,uv,t,mi);continue
   for ix in groups(v,t):
    tt=t[ix];p=v[tt.ravel()];minp,maxp=p.min(0),p.max(0);c=.5*(minp+maxp);x=c[0]-zc
    if len(ix)==3740 and np.abs(maxp[2]-minp[2])>2.0:idx=int(np.argmin(abs(centres-x)));name='Axle'+str(idx)
    elif abs(x)>2.70 and max(abs(minp[0]-zc-b0[0 if x>0 else 1]),abs(maxp[0]-zc-b0[0 if x>0 else 1]))<1.53 and maxp[1]<2.05:name='Front' if x>0 else 'Rear'
    else:name='Body'
    add(name,v,n,uv,tt,mi)
 assert srcfaces==(38693 if kind=='Tank' else 60180),srcfaces
 report={'source_sha256':digest,'src_triangles':srcfaces,'wrap_original':wrapstat[0],'wrap_result':wrapstat[1],'halfbase':float(max(abs(b0))),'axle_local_offsets':(centres-np.repeat(b0,2)).tolist(),'radii':rad,'pitch':pitch,'axle_centres':centres.tolist(),'vertical_adjust':yoff,'axle_baked_x_delta':shift,'models':{}}
 for suffix,r in [('',1),('Mid',.34),('Far',.135)]:
  parts=[]
  for pn,its in rows.items():
   p,ix=concat(its)
   if suffix:
    ratio=r if not pn.startswith('Axle') else max(r,.18 if kind=='Gondola' else .32)
    p,ix=reduce(p,ix,ratio,protect=.015 if suffix=='Far' else .004);p,ix=clean(p,ix)
   if pn.startswith('Axle'):p,ix=witness(p,ix)
   assert p.shape[0]<=65535 and len(ix)>0
   parts.append((pn,p,[('Passenger',ix)]))
  report['models'][suffix or 'Near']={p[0]:[len(p[1]),len(p[2][0][1]),p[1][:,:3].min(0).round(5).tolist(),p[1][:,:3].max(0).round(5).tolist()] for p in parts}
  out=dest/(kind+'35'+suffix+'.railmesh');write(out,parts);print(kind,suffix or 'Near',sum(len(p[2][0][1]) for p in parts),'tri',sum(len(p[1]) for p in parts),'verts',flush=True)
 return report
r={'Tank':save_kind(sys.argv[1],'Tank'),'Gondola':save_kind(sys.argv[2],'Gondola')}
(here/'Tools/Freight35/geometry-report.json').write_text(json.dumps(r,indent=2));print(json.dumps({k:{a:v for a,v in m.items() if a!='models'} for k,m in r.items()},indent=2))
