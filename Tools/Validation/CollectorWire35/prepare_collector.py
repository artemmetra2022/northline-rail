import gzip,struct,numpy as np,sys,pathlib,hashlib
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
root=pathlib.Path(__file__).resolve().parents[3]
src=pathlib.Path(sys.argv[1]) if len(sys.argv)>1 else root/'Assets/Rail/Stock/Resources/RollingStock'
dst=root/'Assets/Rail/Stock/Editor'
def readmesh(path):
 f=gzip.open(path)
 def integer():return struct.unpack('<i',f.read(4))[0]
 def string():
  b=f.read(1)[0]; n=b&127; shift=7
  while b&128:b=f.read(1)[0];n|=(b&127)<<shift;shift+=7
  return f.read(n).decode()
 parts=[]
 for i in range(integer()):
  part=string();n=integer();v=np.frombuffer(f.read(n*32),'<f4').reshape(n,8).copy();slots=[]
  for j in range(integer()):
   k=string();n=integer();t=np.frombuffer(f.read(n*4),'<i4').reshape(-1,3).copy();slots.append((k,t))
  parts.append((part,v,slots))
 return parts
def ranges(mask):
 a=np.flatnonzero(mask); starts=a[np.r_[True,np.diff(a)!=1]] if len(a) else []; ends=a[np.r_[np.diff(a)!=1,True]] if len(a) else []
 return ','.join(str(i) for a,b in zip(starts,ends) for i in [a,b-a+1])
if __name__=='__main__':
 code=['// Generated from original EP20 source; Tools/Validation/CollectorWire35/prepare_collector.py. Do not edit.', 'namespace RailSim.Editor { internal static class CollectorMask35 {']
 for lod in ('','Mid','Far'):
  _,v,slots=next(p for p in readmesh(src/f'EP20{lod}.railmesh') if p[0]=='Body')
  vv,inv=np.unique(np.round(v[:,:3],4),axis=0,return_inverse=True)
  t=inv[np.concatenate([t for k,t in slots])]
  n,l=connected_components(coo_matrix((np.ones(t.size),(t.flatten(),np.roll(t,1,1).flatten())),shape=(len(vv),len(vv))),directed=False)
  lo=np.full((n,3),np.inf);hi=np.full((n,3),-np.inf)
  np.minimum.at(lo,l,vv);np.maximum.at(hi,l,vv)
  moving=(lo[:,2]>5.7)&(hi[:,1]>5.02)&(lo[:,0]>-1.10)&(hi[:,0]<1.10)
  head=moving&(lo[:,1]>5.87)
  remove=moving[l[inv]];shoe=head[l[inv]]
  print(lod or 'Near',moving.sum(),'components',remove.sum(),'verts',head.sum(),'head components')
  print('source sha256',hashlib.sha256((src/f'EP20{lod}.railmesh').read_bytes()).hexdigest())
  for label,mask in [('Remove',remove),('Head',shoe)]:
   entries=[]
   for k,t in slots:
    sel=mask[t];assert np.all(sel.any(1)==sel.all(1))
    entries.append('new int[]{'+ranges(sel.any(1))+'}')
    print(label,k,'selected triangles',sel.any(1).sum(),'of',len(t))
   code.append('internal static readonly int[][] '+label+(lod or 'Near')+'={'+','.join(entries)+'};')
  code.append('internal static readonly int[] Counts'+(lod or 'Near')+'={'+','.join(str(len(t)) for k,t in slots)+'};')
 code.append('}}')
 (dst/'CollectorMask35.cs').write_text('\n'.join(code)+'\n')
