"""Optional offline reimport of the exact user GLB. Usage: python convert_crossing.py Pereezd-1520.glb geometry.json (NumPy, SciPy, Pillow, VTK)."""
import os,struct,json,re,collections,io,sys
from pathlib import Path
import numpy as np
from scipy.spatial.transform import Rotation
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
import hashlib
project=Path(__file__).resolve().parents[3];src=Path(sys.argv[1]);report=Path(sys.argv[2]);raw=src.read_bytes();assert hashlib.sha256(raw).hexdigest()=='a3a47fdfaff35ec6832f6c2d35fc7d2fec8aac698a78687d23032d11cb36cf04';jlen=struct.unpack_from('<I',raw,12)[0];g=json.loads(raw[20:20+jlen]);buf=raw[28+jlen:]
def acc(i):
 a=g['accessors'][i];v=g['bufferViews'][a['bufferView']];return np.frombuffer(buf,dtype={5126:'<f4',5123:'<u2',5125:'<u4',5121:'u1'}[a['componentType']],count=a['count']*{'VEC3':3,'VEC4':4,'VEC2':2,'SCALAR':1}[a['type']],offset=v.get('byteOffset',0)+a.get('byteOffset',0)).reshape(a['count'],-1)
def components(p,f):
 _,ix=np.unique(np.round(p,5),axis=0,return_inverse=True); ff=ix[f]; i=ff[:,[0,1,2]].ravel();j=ff[:,[1,2,0]].ravel();nn,ids=connected_components(coo_matrix((np.ones(len(i)),(i,j)),shape=(max(ix)+1,)*2).tocsr(),directed=False);return ids[ff[:,0]]

from PIL import Image
import gzip,hashlib
dest=project/'Assets/Rail/World/Resources/Pereezd38';dest.mkdir(exist_ok=True)
def meta(p,template,mod=lambda s:s):
 Path(str(p)+'.meta').write_text(mod(re.sub(r'^guid: .*','guid: '+hashlib.sha256(('Crossing38/'+str(p.relative_to(project))).encode()).hexdigest()[:32],Path(str(template)+'.meta').read_text(),flags=re.M)))
ref=project/'Assets/Rail/Stock/Resources/Vl85Private35';meta(dest,ref)
def st(w,s):
 d=s.encode();n=len(d)
 while n>=128:w.write(bytes([(n&127)|128]));n>>=7
 w.write(bytes([n])+d)
# exact handedness-changing permutation glTF X runs along the rail, Z along the road.
def axes(a):return a[:,[2,1,0]]
def vcs(a):return 'new Vector3('+','.join(f'{v:.7f}f' for v in a)+')'
def pick(i,m,p,f):
 if i!=0:return f
 if m in (1,2,5,6):return f[:0]
 ids=components(p,f);keep=[]
 for id in np.unique(ids):
  F=f[ids==id];pp=p[F].reshape(-1,3)
  if m in (3,4) and pp.max(0)[1]<-.015:continue # rejects ties, underside and small gravel; keeps donor modular deck
  if m==7 and pp.max(0)[1]<-.055:continue
  keep.append(F)
 return np.vstack(keep) if keep else f[:0]
def compact(p,n,v,f):
 ix,inv=np.unique(f,return_inverse=True);return p[ix],n[ix],v[ix],inv.reshape(-1,3)
import vtk
from vtk.util.numpy_support import numpy_to_vtk,numpy_to_vtkIdTypeArray,vtk_to_numpy
def dec(p,n,v,f,frac):
 p,n,v,f=compact(p,n,v,f)
 if len(f)<330:return p,n,v,f
 m=vtk.vtkPolyData();pts=vtk.vtkPoints();pts.SetData(numpy_to_vtk(p.astype('f4'),deep=1));m.SetPoints(pts);c=vtk.vtkCellArray();c.SetData(numpy_to_vtkIdTypeArray(np.arange(0,f.size+1,3,dtype=np.int64),deep=1),numpy_to_vtkIdTypeArray(f.astype('i8').ravel(),deep=1));m.SetPolys(c);nn=numpy_to_vtk(n.astype('f4'),deep=1);nn.SetName('N');m.GetPointData().SetNormals(nn);uv=numpy_to_vtk(v.astype('f4'),deep=1);uv.SetName('UV');m.GetPointData().SetTCoords(uv)
 d=vtk.vtkQuadricDecimation();d.SetInputData(m);d.SetTargetReduction(1-frac);d.SetAttributeErrorMetric(True);d.SetNormalsWeight(.05);d.SetTCoordsWeight(.02);d.MapPointDataOn();d.Update();o=d.GetOutput();pp=vtk_to_numpy(o.GetPoints().GetData());ff=vtk_to_numpy(o.GetPolys().GetConnectivityArray()).reshape(-1,3);nn=vtk_to_numpy(o.GetPointData().GetNormals());uv=vtk_to_numpy(o.GetPointData().GetTCoords())
 if np.max(np.maximum(p.min(0)-pp.min(0),pp.max(0)-p.max(0)))>max(.04,.04*np.ptp(p,axis=0).max()) or not np.isfinite(pp).all():return p,n,v,f
 return pp,nn,uv,ff
piv={};baked=[];stats={};world={}
names=['Deck','ArmA','LeftA','RightA','MastA','','ArmB','LeftB','RightB','MastB','']
for i,node in enumerate(g['nodes']):
 if 'mesh' not in node:continue
 key=names[i];tr=np.asarray(node.get('translation',[0,0,0]));r=Rotation.from_quat(node.get('rotation',[0,0,0,1])).as_matrix();parent=np.diag([-1,1,-1]) if i>=6 else np.eye(3);pivot=axes(np.array([tr@parent.T]))[0] if 'Arm' in key else np.zeros(3);piv[key]=pivot;parts=[]
 for prim in g['meshes'][node['mesh']]['primitives']:
  a=prim['attributes'];p=acc(a['POSITION'])@r.T+tr;n=acc(a['NORMAL'])@r.T;v=acc(a['TEXCOORD_0']).copy() if 'TEXCOORD_0'in a else np.zeros((len(p),2));v[:,1]=1-v[:,1]
  mat=prim['material'];f=pick(i,mat,p,acc(prim['indices']).reshape(-1,3))
  if not len(f):continue
  p=axes(p@parent.T)-pivot;n=axes(n@parent.T)
  if key=='Deck' and mat in [3,4]:
   # Keep a flange channel beside the unchanged 74 mm game rail (faces +/-0.760).
   bb=abs(p[:,0]);sign=np.sign(p[:,0]); interior=bb<.80; p[:,0]=np.where(interior,sign*np.minimum(bb,.697),sign*np.maximum(bb,.866))
  parts.append((mat,p,n,v,f[:,[0,2,1]]))
 baked.append((key,parts))
for m in [3,7,8]:
 img=g['images'][g['textures'][g['materials'][m]['pbrMetallicRoughness']['baseColorTexture']['index']]['source']];bv=g['bufferViews'][img['bufferView']];off=bv.get('byteOffset',0);im=Image.open(io.BytesIO(buf[off:off+bv['byteLength']]));im.thumbnail((512,512));pp=dest/('Map'+str(m)+'.jpg');im.convert('RGB').save(pp,quality=88);meta(pp,ref/'VL85Atlas.png',lambda s:s.replace('4096','512').replace('wrapU: 1','wrapU: 0').replace('wrapV: 1','wrapV: 0'))
for lod,frac in [('Near',.32),('Far',.07)]:
 w=io.BytesIO();w.write(struct.pack('<i',len(baked)));q={}
 for key,parts in baked:
  vtx=[];subs=[];nv=0
  for mat,p,n,v,f in parts:
   pp,nn,uv,ff=dec(p,n,v,f,frac);vtx.append(np.c_[pp,nn,uv].astype('<f4'));subs.append((mat,(ff+nv).astype('<i4')));nv+=len(pp)
  st(w,key);w.write(struct.pack('<i',nv));w.write(np.vstack(vtx).tobytes());w.write(struct.pack('<i',len(subs)));q[key]={}
  for mat,ff in subs:st(w,'X'+str(mat));w.write(struct.pack('<i',ff.size));w.write(ff.tobytes());q[key][mat]=len(ff)
 pp=dest/(lod+'.railmesh');pp.write_bytes(gzip.compress(w.getvalue(),5,mtime=0));meta(pp,ref/'VL85.railmesh');stats[lod]=q
matcs=''
for m in g['materials']:
 a=m['pbrMetallicRoughness'];rgb=np.array(a.get('baseColorFactor',[1,1,1,1]))[:3];gamma=np.where(rgb<.0031308,12.92*rgb,1.055*rgb**(1/2.4)-.055);matcs+='new Vector4('+','.join(f'{x:.6f}f' for x in [*gamma,1-a.get('roughnessFactor',1)])+'),'
times=acc(119).ravel(); rot=acc(120);degrees=np.degrees(-2*np.arctan2(rot[:,2],rot[:,3]));maximum=degrees.max();i0=np.where(degrees>.001)[0][0]-1;i1=np.argmax(degrees);curve=np.interp(np.linspace(times[i0],times[i1],41),times,degrees)
cs=project/'Assets/Rail/World/CrossData38.cs';cs.write_text('using UnityEngine;\nnamespace RailSim{internal static class CrossData38{internal static readonly Vector4[] Swatches={'+matcs+'};internal static readonly float[] Metal={'+','.join(f"{m['pbrMetallicRoughness'].get('metallicFactor',1):.5f}f" for m in g['materials'])+'};internal static readonly float[] Curve={'+','.join(f'{x:.6f}f' for x in curve)+'};internal static readonly Vector3 PivotA='+vcs(piv['ArmA'])+',PivotB='+vcs(piv['ArmB'])+';}}\n');meta(cs,project/'Assets/Rail/World/VegPlan.cs')
report.write_text(json.dumps({'source_sha256':hashlib.sha256(raw).hexdigest(),'file':g['asset'],'triangles':stats,'pivots':{k:v.tolist()for k,v in piv.items()},'sourceGates':[x['name'] for x in g['animations']],'maxAngle':float(maximum),'profileSamples':len(curve)},indent=1));print({k:sum(sum(u.values())for u in q.values())for k,q in stats.items()})
