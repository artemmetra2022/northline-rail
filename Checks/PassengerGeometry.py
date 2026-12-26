"""Verify actual railmesh triangles, baked character envelopes, source licenses' pinned hashes
and stock doorway clearance. Requires NumPy and Pillow. No Unity or internet required."""
from pathlib import Path
import numpy as np,sys,gzip,struct,hashlib
from PIL import Image
root=Path(__file__).resolve().parents[1];sys.path.insert(0,str(root/'Tools'));from stock_lod import read
asset=root/'Assets/Rail/World/Resources/People';models=[('Walker','casual-walker','9ae23cac191eb57ca75750b9af94afb0c909ab257b6868843a4de6cf16004734'),('Hiker','hiker','faafc8e6a6bb577cf2f945334ce9b8e863d31eac44841fbf046f5ae7e3f33406'),('Senior','dog-walker','c150adc9c8d1add29795c8f27d5df67e188cf36e90f7c2631e40d850bf0fd82b')]
vertex_count=triangle_count=display_bytes=0;shoulder=height=0;stats=[]
for name,source,digest in models:
 assert hashlib.sha256((root/('Tools/PassengerSources/source/'+source+'.glb')).read_bytes()).hexdigest()==digest
 assert Image.open(asset/(name+'.png')).size==(512,512)
 with gzip.open(asset/(name+'Poses.bytes'),'rb') as f:
  assert f.read(8)==b'NLP5\x01\x00\x02\x00'
  for lod in range(2):
   nv,ni,idle,walk=struct.unpack('<HHBB',f.read(6));uv=np.frombuffer(f.read(nv*4),'<u2').reshape(nv,2)
   tri=np.frombuffer(f.read(ni*2),'<u2').reshape(-1,3); assert tri.max()<nv and idle in (2,6) and walk in (4,16)
   base=None;variance=0
   for k in range(idle+walk):
    v=np.frombuffer(f.read(nv*6),'<i2').reshape(nv,3).astype('f')*.0001;n=np.frombuffer(f.read(nv*3),'i1').reshape(nv,3).astype('f')/127
    assert np.abs(np.linalg.norm(n,axis=1)-1).max()<.013 and v[:,1].min()>=-.0001
    shoulder=max(shoulder,abs(v[:,0]).max()*1.012);height=max(height,v[:,1].max()*1.012)
    if base is None:base=v
    if k>=idle:variance=max(variance,np.linalg.norm(base-v,axis=1).max())
    vertex_count+=nv;triangle_count+=int(ni/3);display_bytes+=nv*56+ni*2
   assert variance>.20 and ni//3<(1801 if lod==0 else 371)
   stats.append((name,lod,ni//3))
  assert not f.read(1)
stock=root/'Assets/Rail/Stock/Resources/RollingStock';rays=0
for suff in ('','Mid','Far'):
 mo=read(stock/('Coach'+suff+'.railmesh'));_,v,groups=next(p for p in mo if p[0]=='Body');P=v[:,:3]
 for rear in (False,True):
  zc=-11.95 if rear else 11.95
  _,dv,dg=next(p for p in mo if p[0]==('DoorRR' if rear else 'DoorRF'))
  for label,X,T in [('shell',P,np.vstack([t for _,t in groups])),('open leaf',dv[:,:3]+[.24,0,1.075 if rear else -1.075],np.vstack([t for _,t in dg]))]:
   xyz=X[T];m=(xyz[:,:,2].max(1)>zc-.34)&(xyz[:,:,2].min(1)<zc+.34)&(xyz[:,:,0].max(1)>.91)&(xyz[:,:,0].min(1)<1.9)
   tr=xyz[m];a,b,c=tr[:,0],tr[:,1],tr[:,2]
   by,bz=(b-a)[:,1:3].T;cy,cz=(c-a)[:,1:3].T;det=by*cz-bz*cy;ok=np.abs(det)>1e-8;det=np.where(ok,det,1)
   for y in np.linspace(1.269,1.264+height,29):
    for dz in np.linspace(-shoulder-.015,shoulder+.015,27):
     py=y-a[:,1];pz=zc+dz-a[:,2];u=(py*cz-pz*cy)/det;w=(by*pz-bz*py)/det;x=a[:,0]+u*(b-a)[:,0]+w*(c-a)[:,0]
     assert not (ok&(u>=0)&(w>=0)&(u+w<=1)&(x>.95)&(x<1.90)).any(),(suff,rear,label,y,dz)
     rays+=1
print(f'PASS: 3 pinned CC0 source files and albedos, {vertex_count} cached pose vertices; fixed GPU vertex/index estimate {display_bytes/2**20:.2f} MiB (not profiler RSS).')
print(f'PASS: {rays} actual shell/open-slide doorway rays, both right doors x3 coach LODs, up to {height:.3f} m passenger height, half-width {shoulder:.3f} m + 15 mm shoulder allowance; no obstructions in crossing strip.')
print('Per-person triangle counts:',stats)
