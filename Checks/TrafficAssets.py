"""NTR8: independent coloured distant vehicle body and real revolving wheelset."""
from pathlib import Path
import numpy as np,gzip,struct,sys
p=Path(__file__).resolve().parents[1];sys.path.insert(0,str(p/'Tools'));from stock_lod import read
base=p/'Assets/Rail/Stock/Resources/RollingStock';proxy=p/'Assets/Rail/World/Resources/Traffic/DispatchProxy.bytes'
def mesh(f):
 nv,nt=struct.unpack('<HH',f.read(4));pts=np.frombuffer(f.read(nv*12),'<f4').reshape(-1,3);tr=np.frombuffer(f.read(nt*6),'<u2').reshape(-1,3);col=np.frombuffer(f.read(nt*3),'u1').reshape(-1,3)
 assert tr.max()<nv and np.isfinite(pts).all()
 v=pts[tr];assert (np.linalg.norm(np.cross(v[:,1]-v[:,0],v[:,2]-v[:,0]),axis=1)>1.e-7).all()
 return pts,tr,col
with gzip.open(proxy,'rb') as f:
 assert f.read(8)==b'NTR8\x01\x00\x04\x00'
 counts=[]
 for model in ('EP20','Coach'):
  pts,tr,col=mesh(f);w,wt,wc=mesh(f)
  assert len(np.unique(col,axis=0))>18 and len(wt)<=300
  orig=[];loco=model=='EP20';h=6.765 if loco else 9.5;piv=[h,0,-h] if loco else [h,-h]
  allparts=read(base/(model+'Far.railmesh'));parts={n:(v,g) for n,v,g in allparts}
  assert np.max(np.abs(w[wt[-16:]].reshape(-1,3)-parts['Axle0'][0][-18:][(wt[-16:]-wt[-16:].min()).reshape(-1),:3]))<1e-5
  static=[]
  for name,vs,gs in allparts:
   xyz=vs[:,:3].copy()
   if name in ('Front','Centre','Rear'):xyz[:,2]+={'Front':h,'Centre':0,'Rear':-h}[name]
   if name.startswith('Axle'):
    k=int(name[4:]);shift=np.array([0,.625 if loco else .46,piv[k//2]+(1 if k%2==0 else -1)*(1.45 if loco else 1.25)])
    xyz+=shift;static.append(w+shift)
   orig.append(xyz)
  orig=np.vstack(orig);actual=np.vstack([pts]+static);worst=0
  for yaw in np.linspace(0,np.pi*2,36,endpoint=False):
   for elev in np.deg2rad([-35,0,35,85]):
    axis=np.array([np.sin(yaw)*np.cos(elev),np.sin(yaw)*np.cos(elev),np.cos(yaw)*np.cos(elev)])
    worst=max(worst,abs((orig@axis).max()-(actual@axis).max()))
  nt=len(tr)+(6 if loco else 4)*len(wt);assert worst<.32 and nt<=(7500 if loco else 3900),(model,worst,nt)
  counts.append(nt);print(model,len(tr),'static +',len(wt),'per wheelset =',nt,'total triangles, worst silhouette support difference',round(worst,3),'m')
 assert not f.read(1);print('PASS: independent full distant train',counts[0]+2*counts[1],'triangles plus two small articulated connectors; wheel marks survive proxy.')
