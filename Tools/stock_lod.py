"""Offline stock LOD baker. Requires numpy and VTK. No Unity runtime dependency.
Run from project root: python Tools/stock_lod.py. LOD0 is read only.
Decimation runs independently per material and per part, with original-source UV chart
boundaries kept split. Edge collapse uses original vertex positions/pivot space, never atlas
repacking. Residual triangles with zero area are removed from derived levels only.
"""
import gzip, io, pathlib, struct
import numpy as np
BASE=pathlib.Path('Assets/Rail/Stock/Resources/RollingStock')
def read(path):
 with gzip.open(path,'rb') as f:
  def num(): return struct.unpack('<i',f.read(4))[0]
  def string():
   n,shift=0,0
   while True:
    c=f.read(1)[0]; n|=(c&127)<<shift;shift+=7
    if c<128:break
   return f.read(n).decode()
  out=[]
  for _ in range(num()):
   name=string(); nv=num(); v=np.frombuffer(f.read(nv*32),dtype='<f4').reshape(-1,8)
   groups=[]
   for _ in range(num()):
    mat=string();ni=num();t=np.frombuffer(f.read(ni*4),dtype='<i4').reshape(-1,3)
    groups.append((mat,t))
   out.append((name,v,groups))
  assert not f.read(1)
 return out
def write(path,parts):
 with path.open('wb') as raw,gzip.GzipFile(filename='',fileobj=raw,mode='wb',mtime=0,compresslevel=7) as f:
  def num(v): f.write(struct.pack('<i',v))
  def string(s):
   b=s.encode();n=len(b)
   while n>=128: f.write(bytes([(n&127)|128]));n>>=7
   f.write(bytes([n]));f.write(b)
  num(len(parts))
  for name,v,groups in parts:
   string(name);num(len(v));f.write(v.astype('<f4').tobytes());num(len(groups))
   for mat,t in groups:string(mat);num(t.size);f.write(t.astype('<i4').tobytes())
def cover(v,tr):
 xyz=v[tr,:3];return np.linalg.norm(np.cross(xyz[:,1]-xyz[:,0],xyz[:,2]-xyz[:,0]),axis=1)>1.e-10
def reduce(v,tri,keep,protect=False):
 from vtkmodules.vtkCommonCore import vtkPoints
 from vtkmodules.vtkCommonDataModel import vtkCellArray,vtkPolyData
 from vtkmodules.vtkFiltersCore import vtkDecimatePro
 from vtkmodules.util.numpy_support import numpy_to_vtk,numpy_to_vtkIdTypeArray,vtk_to_numpy
 tri=tri[cover(v,tri)]
 ids,rev=np.unique(tri,return_inverse=True)
 vv=v[ids]
 # Weld duplicates only when vertices, normals and UV agree within float noise.
 # Include normals to keep hard visual edges independent.
 key=np.concatenate([np.round(vv[:,:3]*1e5),np.round(vv[:,3:6]*1e3),np.round(vv[:,6:]*1e5)],axis=1).astype(np.int32)
 _,pick,inv=np.unique(key,axis=0,return_index=True,return_inverse=True)
 vv=vv[pick];tr=inv[rev.reshape(-1,3)]
 if len(tr)<85:return vv,tr
 pts=vtkPoints();pts.SetData(numpy_to_vtk(np.ascontiguousarray(vv[:,:3]),deep=1))
 cells=vtkCellArray();cells.SetData(numpy_to_vtkIdTypeArray(np.arange(0,3*len(tr)+1,3,dtype=np.int64),deep=1),numpy_to_vtkIdTypeArray(np.ascontiguousarray(tr.flatten(),dtype=np.int64),deep=1))
 mesh=vtkPolyData();mesh.SetPoints(pts);mesh.SetPolys(cells)
 ids=numpy_to_vtk(np.arange(len(vv),dtype=np.int32),deep=1);ids.SetName('sourceId');mesh.GetPointData().AddArray(ids)
 dec=vtkDecimatePro();dec.SetInputData(mesh);dec.SetTargetReduction(1-keep);dec.SplittingOff();dec.SetFeatureAngle(48);dec.PreserveTopologyOn();dec.BoundaryVertexDeletionOn()
 if protect:
  # Bound absolute accumulated error to preserve nose/roof sheets and broad livery panels.
  dec.SetErrorIsAbsolute(1);dec.SetAbsoluteError(protect);dec.AccumulateErrorOn()
 dec.Update()
 out=dec.GetOutput();indices=vtk_to_numpy(out.GetPointData().GetArray('sourceId'))
 faces=vtk_to_numpy(out.GetPolys().GetConnectivityArray()).reshape(-1,3)
 vv=vv[indices];faces=faces[cover(vv,faces)]
 return vv,faces
def run():
 for model in ['EP20','Coach']:
  orig=read(BASE/(model+'.railmesh'))
  for suffix,ratio in [('Mid',.34),('Far',.105)]:
   result=[];before=after=0
   for name,v,gs in orig:
    verts=[];groups=[];of=0
    for mat,t in gs:
     # Lenses and glass maintain a clean silhouette at a distance.
     q,tt=reduce(v,t,max(ratio,.35) if mat in ['Lamp','RubyLight','Glass'] else ratio,protect=((.002 if model=='EP20' else .0016) if suffix=='Far' else 0))
     assert len(tt)>0
     verts.append(q);groups.append((mat,tt+of));of+=len(q);before+=len(t);after+=len(tt)
    result.append((name,np.concatenate(verts),groups))
   dest=BASE/(model+suffix+'.railmesh');write(dest,result)
   print(model,suffix,before,'->',after,round(100*after/before,1),'%',dest.stat().st_size,flush=True)
if __name__=='__main__':run()
