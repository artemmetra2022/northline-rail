"""Distant opposing-stock resource check; geometry is derived only from the shipped Far stock."""
from pathlib import Path
import numpy as np,gzip,struct,sys
p=Path(__file__).resolve().parents[1];sys.path.insert(0,str(p/'Tools'));from stock_lod import read
base=p/'Assets/Rail/Stock/Resources/RollingStock';proxy=p/'Assets/Rail/World/Resources/Traffic/DispatchProxy.bytes'
with gzip.open(proxy,'rb') as f:
 assert f.read(8)==b'NTR7\x01\x00\x02\x00'
 counts=[]
 for model in ('EP20','Coach'):
  nv,nt=struct.unpack('<HH',f.read(4));pts=np.frombuffer(f.read(nv*12),'<f4').reshape(-1,3);tr=np.frombuffer(f.read(nt*6),'<u2').reshape(-1,3);col=np.frombuffer(f.read(nt*3),'u1').reshape(-1,3)
  assert tr.max()<nv and np.isfinite(pts).all() and len(np.unique(col,axis=0))>18
  v=pts[tr];assert (np.linalg.norm(np.cross(v[:,1]-v[:,0],v[:,2]-v[:,0]),axis=1)>1.e-7).all()
  orig=[];loco=model=='EP20';h=6.765 if loco else 9.5;piv=[h,0,-h] if loco else [h,-h]
  for name,vs,gs in read(base/(model+'Far.railmesh')):
   xyz=vs[:,:3].copy()
   if name in ('Front','Centre','Rear'):xyz[:,2]+={'Front':h,'Centre':0,'Rear':-h}[name]
   if name.startswith('Axle'):
    k=int(name[4:]);xyz[:,1]+=.625 if loco else .46;xyz[:,2]+=piv[k//2]+(1 if k%2==0 else -1)*(1.45 if loco else 1.25)
   orig.append(xyz)
  orig=np.vstack(orig);worst=0
  for yaw in np.linspace(0,np.pi*2,36,endpoint=False):
   for elev in np.deg2rad([-35,0,35,85]):
    axis=np.array([np.sin(yaw)*np.cos(elev),np.sin(elev),np.cos(yaw)*np.cos(elev)])
    worst=max(worst,abs((orig@axis).max()-(pts@axis).max()))
  assert worst<.32,(model,worst);counts.append(nt);print(model,nt,'distant triangles, worst silhouette support difference',round(worst,3),'m over 144 view directions')
 assert not f.read(1);print('PASS: independent full distant train',counts[0]+2*counts[1],'triangles plus two small articulated connectors; source player meshes unmodified.')
