"""0.3.3/code15 additions: offline asset integrity and key-pose checks (not Unity)."""
import gzip,hashlib,io,struct,sys
from pathlib import Path
import numpy as np
from PIL import Image
project=Path(sys.argv[1]) if len(sys.argv)>1 else Path(__file__).resolve().parents[1]
people=project/'Assets/Rail/World/Resources/People'; workers=project/'Assets/Rail/World/Resources/TrackWorkers34'
hashes={
 people/'Walker.png':'5d5c35f783b7a9634be6402cf1b3d1911197735297def1b484cdef694d5e14d6',
 people/'WalkerPoses.bytes':'b4dd0422f66b7f5876543843529b5a657191073cb66cc1ccc08058ea9bcb93d8',
 people/'Senior.png':'52b1fc854de36e64ed1b7e22e96aee08c124bda00bab1ac50231aa81d0313a35',
 people/'SeniorPoses.bytes':'ce726ca10e7debb90b2710d039fd761c26dc27acfd477713cdd73cb26f760a41',
 workers/'VergeBrush.png':'37716429b61bf0e0624e1ceaedf0f61544f190e6cf38590618c2de7768bb6f62',
 workers/'VergeBrushPoses.bytes':'7382b3f6081372cfd730ad84ed8bb2ff667300aa76405be746a8ff685626ffed',
 workers/'Inspection.png':'adb393bc7bfc2c8539c9d50582e0274a1c9c42adbb598359913037ea6bc16973',
 workers/'InspectionPoses.bytes':'7c2c8010288c94efced469a4b9768579ba85c860c42d20559b3cec80979cb76e'}
for f,digest in hashes.items():assert hashlib.sha256(f.read_bytes()).hexdigest()==digest,f
def source_counts(name):
 f=io.BytesIO(gzip.decompress((people/(name+'Poses.bytes')).read_bytes()));assert f.read(8)==b'NLP5\x01\x00\x02\x00';ns=[]
 for lod in range(2):
  nv,ni,a,b=struct.unpack('<HHBB',f.read(6));ns.append(nv);f.read(nv*4+ni*2+(a+b)*nv*9)
 assert not f.read(1);return ns
for name,source in [('VergeBrush','Walker'),('Inspection','Senior')]:
 tex=np.asarray(Image.open(workers/(name+'.png')).convert('RGB'));assert tex.shape==(512,1024,3)
 rgb=tex[:,:512].astype('i');orange=(rgb[:,:,0]>150)&(rgb[:,:,0]-rgb[:,:,1]>56)&(rgb[:,:,1]>50)&(rgb[:,:,2]<.45*rgb[:,:,0]);assert orange.sum()>4000
 base=source_counts(source);f=io.BytesIO(gzip.decompress((workers/(name+'Poses.bytes')).read_bytes()));assert f.read(8)==b'NW34\x01\x00\x02\x00'
 for l in range(2):
  nv,ni,nf=struct.unpack('<HHB',f.read(5));assert nv>base[l] and nv<=(3200,1100)[l] and ni%3==0 and ni//3<=(2100,580)[l] and nf==(12,6)[l]
  uv=np.frombuffer(f.read(nv*4),'<u2').reshape(nv,2);ix=np.frombuffer(f.read(ni*2),'<u2');assert ix.max()<nv and ix.min()>=0 and uv[:base[l],0].max()<=32768 and uv[base[l]:,0].min()>32768
  ps=[];ns=[]
  for k in range(nf):
   ps.append(np.frombuffer(f.read(nv*6),'<i2').reshape(nv,3)/10000)
   ns.append(np.frombuffer(f.read(nv*3),'i1').reshape(nv,3)/127)
  p=np.asarray(ps);n=np.asarray(ns);bounds=p.reshape(-1,3)
  assert (bounds.min(0)>=[-1.25,-.08,-.80]).all() and (bounds.max(0)<=[1.25,1.92,1.00]).all()
  assert np.linalg.norm(n,axis=2).min()>.92 and np.linalg.norm(n,axis=2).max()<1.03
  assert abs(p[:,:base[l],1].min())<.001 and np.linalg.norm(p[0]-p[-1],axis=1).max()<.22
  gear=p[:,base[l]:];assert gear[:,:,1].max()>1.70 and np.max(np.ptp(p,axis=0))>(.12 if name=='VergeBrush' else .05)
  if name=='VergeBrush':assert (gear[:,:,1].min(1)>.001).all() and (gear[:,:,1].min(1)<.025).all(),'brush head contact'
  print(f'PASS {name} LOD{l}: {nv} verts, {ni//3} tris, {nf} phases, max frame displacement {np.linalg.norm(np.roll(p,-1,axis=0)-p,axis=2).max():.3f}m')
 assert not f.read(1)
print('PASS exact licensed source/derived checksums, UV palette separation, pose cycles, brush ground contact and all LOD budgets.')

