"""Offline derivative of the existing CC0 tevy Walker/Senior baked pose streams.
Usage: python Tools/WorkerSources34/bake_workers.py <project root> <output dir>
No fetches, external models, runtime rig or third-party assets. Requires Python, numpy, scipy, Pillow.
"""
from pathlib import Path
import numpy as np, gzip, struct, io, sys
from scipy.spatial.transform import Rotation
from scipy.ndimage import distance_transform_edt
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import dijkstra, connected_components
from scipy.spatial import cKDTree
from PIL import Image
ROOT=Path(sys.argv[1]); OUT=Path(sys.argv[2]); OUT.mkdir(parents=True,exist_ok=True)
SRC=ROOT/'Assets/Rail/World/Resources/People'

def read(name):
 f=io.BytesIO(gzip.decompress((SRC/(name+'Poses.bytes')).read_bytes())); assert f.read(8)==b'NLP5\x01\x00\x02\x00';arr=[]
 for l in range(2):
  nv,ni,idle,walk=struct.unpack('<HHBB',f.read(6));uv=np.frombuffer(f.read(nv*4),'<u2').reshape(nv,2)/65535;ix=np.frombuffer(f.read(ni*2),'<u2').reshape(-1,3)
  ps=[];ns=[]
  for i in range(idle+walk):
   ps.append(np.frombuffer(f.read(nv*6),'<i2').reshape(nv,3)/10000);ns.append(np.frombuffer(f.read(nv*3),'i1').reshape(nv,3)/127)
  arr.append((uv,ix,np.array(ps),np.array(ns)))
 assert not f.read(1);return arr

def smooth(x):
 x=np.clip(x,0,1);return x*x*(3-2*x)

def palette(n):return np.array([(576+(n%4)*112)/1024,1-(64+(n//4)*112)/512])
COLORS=[(243,175,29),(186,128,20),(238,224,171),(64,74,78),(124,94,58),(112,131,126),(53,64,69),(176,182,178),(101,122,123),(29,38,44),(213,211,184),(68,86,88)]

def atlas(name,uv,ix,p):
 src=np.asarray(Image.open(SRC/(name+'.png')).convert('RGB')).astype(float);h,w=src.shape[:2];paint=np.zeros_like(src);mask=np.zeros((h,w),bool)
 for face in ix:
  xy=uv[face]*[w-1,-(h-1)]+[0,h-1];low=np.maximum(0,np.floor(xy.min(0)).astype(int));high=np.minimum([w-1,h-1],np.ceil(xy.max(0)).astype(int));
  xs,ys=np.meshgrid(np.arange(low[0],high[0]+1),np.arange(low[1],high[1]+1));q=np.stack([xs,ys],-1);m=np.column_stack([xy[1]-xy[0],xy[2]-xy[0]])
  if abs(np.linalg.det(m))<1e-8:continue
  bc=(q-xy[0])@np.linalg.inv(m).T;inside=(bc[:,:,0]>=-.001)&(bc[:,:,1]>=-.001)&(bc.sum(-1)<=1.001)
  v=p[face[0]]+(bc[:,:,0,None]*(p[face[1]]-p[face[0]])+bc[:,:,1,None]*(p[face[2]]-p[face[0]]));x,y,z=np.moveaxis(v,-1,0);a=np.abs(x)
  old=src[ys,xs];light=np.clip((old.mean(-1)-95)/270+.97,.65,1.12)
  col=old.copy();jacket=(y>.84)&(y<1.46);glove=(a>.179)&(y<.93)&(y>.69)&(z>.135);boots=y<.14;pants=(y>=.14)&(y<=.84)&~glove
  band=((y>1.006)&(y<1.067))|((y>1.208)&(y<1.267)&(a>.18))|((y>1.067)&(y<1.40)&(a>.106)&(a<.145));band &= jacket
  # High-visibility orange railway work jacket with contrasting lower hem, silver tape and dark gloves/trousers.
  col[jacket]=np.array([243,108 if name=='Walker' else 133,15])*light[jacket,None]
  dark=jacket&((y<.92)|((a<.018)&(z>.05)));col[dark]=np.array([61,67,65])*light[dark,None]
  col[band]=np.array([224,226,210])*light[band,None]
  col[pants]=np.array([46,59,65])*light[pants,None];col[boots]=np.array([41,45,43])*light[boots,None];col[glove]=np.array([68,77,73])*light[glove,None]
  paint[ys[inside],xs[inside]]=col[inside];mask[ys[inside],xs[inside]]=True
 dist,ii=distance_transform_edt(~mask,return_indices=True);filled=paint[ii[0],ii[1]];src[dist<=12]=filled[dist<=12]
 img=np.full((512,1024,3),[48,54,52],dtype=np.uint8);img[:,:512]=np.clip(src,0,255).astype('u1')
 for n,c in enumerate(COLORS):
  cx,cy=576+n%4*112,64+n//4*112;img[cy-48:cy+48,cx-48:cx+48]=c
 return Image.fromarray(img)

def rot(points,pivot,angles):return Rotation.from_euler('xyz',angles,degrees=True).apply(points-pivot)+pivot

def arm_weights(p,ix):
 # Weld source positions for graph distances. Sleeve cloth is connected through its shoulder,
 # hands/trouser meshes are separate. Geodesic weighting stops movement bleeding into the torso.
 w,back=np.unique(np.round(p,3),axis=0,return_inverse=True);tri=back[ix];e=np.concatenate([tri[:,[0,1]],tri[:,[1,2]],tri[:,[2,0]]]);e=np.unique(np.sort(e,axis=1),axis=0);e=np.concatenate([e,e[:,::-1]]);dist=np.linalg.norm(w[e[:,0]]-w[e[:,1]],axis=1)
 graph=coo_matrix((dist,(e[:,0],e[:,1])),shape=(len(w),len(w))).tocsr();_,components=connected_components(graph,directed=False);jacket=np.argmax(np.bincount(components));out=[]
 for side in (-1,1):
  seed=np.where((w[:,0]*side>.185)&(w[:,1]<.94)&(w[:,2]>.07)&(components==jacket))[0];d=np.min(dijkstra(graph,indices=seed),0)
  upper=1-smooth((d-.30)/.26);elbow=1-smooth((d-.115)/.165)
  for comp in np.unique(components):
   q=w[components==comp]
   if np.min(q[:,0]*side)>.16 and q[:,1].min()>.65 and q[:,1].max()<.96 and q[:,2].max()>.15:
    upper[components==comp]=1;elbow[components==comp]=1
  out.append((upper[back],elbow[back]))
 return out

def deform(p,n,phase,task,weights):
 # Continuous, seam-independent vertex weighting in the source idle pose. Keep both feet planted.
 angle=2*np.pi*phase;v=p.copy();nn=n.copy();a=np.abs(p[:,0]);y=p[:,1];z=p[:,2]
 for s in (-1,1):
  # Shoulder rotates and elbow flexes separately; feather at the armpit, preserve palms rigidly.
  upper,elboww=weights[0 if s<0 else 1]
  shoulder=np.array([s*.188,1.37,.012]); elbow=np.array([s*.222,1.10,.035]);
  if task==0:
   # Two-handed shoulder broom/rake: alternating long, low sweep on the closed maintenance verge.
   ax=(-12 if s<0 else -55)+5*np.sin(angle);el=(-4 if s<0 else -32)+4*np.sin(angle+.5);az=s*(-15+2*np.cos(angle));
  else:
   # Inspection card: support in the raised left palm, right hand annotates/checks in front.
   ax=-22+2*np.sin(angle);el=-28+(s>0)*(-8+5*np.sin(angle));az=s*(-10 if s<0 else -8)
  pp=rot(p,elbow,[el,0,0]);pp=p+(pp-p)*elboww[:,None];rr=rot(pp,shoulder,[ax,0,az]);v+=(rr-pp)*upper[:,None]+pp-p
  rn=Rotation.from_euler('x',el,degrees=True).apply(n);rn=n+(rn-n)*elboww[:,None];rn2=Rotation.from_euler('xyz',[ax,0,az],degrees=True).apply(rn);nn+=(rn2-rn)*upper[:,None]+rn-n
 # Small grounded forward torso lean. Heads lean with the torso, no foot drift.
 lean=(7+2.8*np.sin(angle) if task==0 else 3+1.6*np.cos(angle));w=smooth((y-.64)/.48);v2=rot(v,np.array([0,.78,0]),[lean,0,0]);v+=(v2-v)*w[:,None];n2=Rotation.from_euler('x',lean,degrees=True).apply(nn);nn+=(n2-nn)*w[:,None]
 # Positive X rotation moves top forward; nod while reading/working.
 head=smooth((y-1.42)/.14);nod=2+2.5*np.cos(angle);v2=rot(v,np.array([0,1.46,.01]),[nod,0,0]);v+=(v2-v)*head[:,None];n2=Rotation.from_euler('x',nod,degrees=True).apply(nn);nn+=(n2-nn)*head[:,None]
 nn/=np.maximum(np.linalg.norm(nn,axis=1,keepdims=True),1e-8)
 return v,nn,lean,nod

class Geometry:
 def __init__(self):self.p=[];self.n=[];self.uv=[];self.ix=[]
 def tri(self,a,b,c,color):
  a,b,c=np.array(a),np.array(b),np.array(c);nn=np.cross(b-a,c-a);norm=np.linalg.norm(nn)
  if norm<1e-10:raise ValueError('degenerate primitive')
  i=len(self.p);self.p.extend([a,b,c]);self.n.extend([nn/norm]*3);self.uv.extend([palette(color)]*3);self.ix.append([i,i+1,i+2])
 def quad(self,a,b,c,d,col):self.tri(a,b,c,col);self.tri(a,c,d,col)
 def ring(self,c,radius,ay,az,k):
  return [np.asarray(c)+radius[0]*np.cos(2*np.pi*i/k)*ay+radius[1]*np.sin(2*np.pi*i/k)*az for i in range(k)]
 def shaft(self,a,b,r,color,k=6):
  a,b=np.array(a),np.array(b);axis=b-a;axis/=np.linalg.norm(axis);t=np.cross(axis,[1,0,0] if abs(axis[0])<.9 else [0,0,1]);t/=np.linalg.norm(t);q=np.cross(axis,t);ra=self.ring(a,[r,r],t,q,k);rb=self.ring(b,[r,r],t,q,k)
  for i in range(k):j=(i+1)%k;self.quad(ra[i],ra[j],rb[j],rb[i],color);self.tri(a,ra[j],ra[i],color);self.tri(b,rb[i],rb[j],color)
 def box(self,c,u,v,w,color):
  c,u,v,w=map(np.asarray,(c,u,v,w));pts=[c+i*u+j*v+k*w for i in (-1,1) for j in (-1,1) for k in (-1,1)]
  for a,b,d,e in [(0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)]:self.quad(pts[a],pts[b],pts[d],pts[e],color)

def gear(p,posed,lean,nod,phase,task,lod):
 g=Geometry();k=12 if lod==0 else 8;head=p[p[:,1]>1.54];mid=np.array([0,p[:,1].max()-.065,.012]);rx=.116;rz=.126
 # Hardhat dome & projecting brim, sculpted ridged cap with dark underside. Use actual crown height.
 rings=[]
 for y,r in [(-.042,1.05),(-.029,1.10),(-.003,1),(.038,.84),(.083,.54)]:rings.append(g.ring(mid+[0,y,0],[rx*r,rz*r],np.array([1,0,0]),np.array([0,0,1]),k))
 for ai,(r0,r1) in enumerate(zip(rings,rings[1:])):
  for i in range(k):j=(i+1)%k;g.quad(r0[i],r1[i],r1[j],r0[j],0 if ai>0 else 1)
 tip=mid+[0,.102,0]
 for i in range(k):j=(i+1)%k;g.tri(rings[-1][i],tip,rings[-1][j],0);g.tri(mid+[0,-.042,0],rings[0][i],rings[0][j],1)
 # Front bill, tapering into the brim, not a helmet covering eyes.
 g.box(mid+[0,-.034,.112],[.098,0,0],[0,.008,0],[0,0,.052],0)
 hp=np.array(g.p);hn=np.array(g.n);hp=rot(hp,[0,.78,0],[lean,0,0]);hp=rot(hp,[0,1.46,.01],[nod,0,0]);hn=Rotation.from_euler('x',lean+nod,degrees=True).apply(hn);g.p=list(hp);g.n=list(hn)
 # Actual transformed palm centre from source coordinates, weighted tightly around each hand.
 def hand(s):
  target=np.array([s*.233,.825,.212]);ids=np.argsort(np.linalg.norm((p-target)*[1.2,1,1],axis=1))[:max(5,15//(lod+1))];return posed[ids].mean(0)
 a,b=hand(-1),hand(1)
 if task==0:
  # Modest brush/rake with timber handle through lowered right hand, head clears ground.
  # Left hand is the upper support on the same broad handle.
  # Use a thick handle (radius 19 mm), rake head at a fixed height following a slow forward sweep.
  low=b if b[1]<a[1] else a;high=a if b[1]<a[1] else b;axis=high-low;axis/=np.linalg.norm(axis);foot=low-axis*((low[1]-.073)/max(.50,axis[1]));top=high+axis*.12
  # Align the shaft exactly to both palms from high to low, extend the lower piece along axis.
  g.shaft(low,top,.019,4);g.shaft(foot,low,.019,4);g.shaft(high+.075*axis,top,.021,3)
  # Flat broom head with low steel bracket and dark coarse bristles; rotated across the sweep.
  side=np.cross(axis,[0,0,1]);side[1]=0
  if np.linalg.norm(side)<.1:side=np.array([1.,0,0])
  side/=np.linalg.norm(side);other=np.cross(side,[0,1,0]);g.box(foot,side*.17,[0,.035,0],other*.048,5);g.box(foot+[0,-.051,0],side*.169,[0,.018,0],other*.043,3)
 else:
  # Survey/checklist pad, held in both hands; right hand taps/reads marks.
  c=(a+b)/2+np.array([0,.045,.045]);u=b-a;u/=np.linalg.norm(u);v=np.array([0.,.062,.07]);v-=u*np.dot(u,v);v/=np.linalg.norm(v);w=np.cross(u,v);w/=np.linalg.norm(w)
  g.box(c,u*.20,v*.121,w*.009,6);g.box(c+w*.011,u*.182,v*.108,w*.002,10);g.box(c+v*.093+w*.015,u*.058,v*.018,w*.006,7)
  for q in range(3):g.box(c+v*(.048-.039*q)+w*.014,u*.108,v*.003,w*.001,8)
 return g,np.stack([a,b])

def make(name,label,task):
 levels=read(name);uv0,ix0,p0,_=levels[0];base_weights=arm_weights(p0[0],ix0);atlas(name,uv0,ix0,p0[0]).save(OUT/(label+'.png'),optimize=True)
 with (OUT/(label+'Poses.bytes')).open('wb') as raw,gzip.GzipFile(filename='',fileobj=raw,mode='wb',mtime=0,compresslevel=9) as f:
  f.write(b'NW34'+struct.pack('<HH',1,2));
  for lod,(uv,ix,poses,normals) in enumerate(levels):
   p=poses[0];n=normals[0];ids=cKDTree(p0[0]).query(p)[1];weights=[(a[ids],b[ids]) for a,b in base_weights];frames=12 if lod==0 else 6;ps=[];ns=[]
   for frame in range(frames):
    deformed,dn,lean,nod=deform(p,n,frame/frames,task,weights);g,hands=gear(p,deformed,lean,nod,frame/frames,task,lod)
    vp=np.vstack([deformed,g.p]);vn=np.vstack([dn,g.n]);ps.append(vp);ns.append(vn)
    if frame==0:alluv=np.vstack([uv*[.5,1],g.uv]);allix=np.vstack([ix,np.array(g.ix)+len(p)])
   f.write(struct.pack('<HHB',len(alluv),allix.size,frames));f.write(np.round(alluv*65535).clip(0,65535).astype('<u2').tobytes());f.write(allix.astype('<u2').tobytes());
   for vp,vn in zip(ps,ns):f.write(np.round(vp*10000).astype('<i2').tobytes());f.write(np.round(vn*127).clip(-127,127).astype('i1').tobytes())
   print(label,lod,'vertices',len(alluv),'tris',len(allix),'bounds',np.min(ps,axis=(0,1)).round(3),np.max(ps,axis=(0,1)).round(3))
make('Walker','VergeBrush',0);make('Senior','Inspection',1)
