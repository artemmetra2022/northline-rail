from pathlib import Path
import numpy as np,struct,json
from scipy.spatial.transform import Rotation
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
def decode(path):
 b=Path(path).read_bytes();assert b[:4]==b'glTF';n,c=struct.unpack_from('<I4s',b,12);j=json.loads(b[20:20+n]);bin=b[28+n:]
 def access(i):
  a=j['accessors'][i];v=j['bufferViews'][a['bufferView']];c={'VEC2':2,'VEC3':3,'VEC4':4,'SCALAR':1}[a['type']];dtype=np.dtype({5126:'<f4',5123:'<u2',5125:'<u4',5121:'u1',5122:'<i2',5120:'<i1'}[a['componentType']]);return np.ndarray((a['count'],c),dtype,buffer=bin,offset=v.get('byteOffset',0)+a.get('byteOffset',0),strides=(v.get('byteStride',c*dtype.itemsize),dtype.itemsize))
 def local(n):
  if 'matrix'in n:return np.array(n['matrix']).reshape(4,4).T
  a=np.eye(4);a[:3,:3]=Rotation.from_quat(n.get('rotation',[0,0,0,1])).as_matrix()@np.diag(n.get('scale',[1]*3));a[:3,3]=n.get('translation',[0]*3);return a
 pieces=[]
 def visit(i,w,path):
  node=j['nodes'][i];w=w@local(node);path=path+'/'+node.get('name','Node'+str(i))
  if 'mesh'in node:
   mesh=j['meshes'][node['mesh']]
   for pn,p in enumerate(mesh['primitives']):
    assert p.get('mode',4)==4;vv=access(p['attributes']['POSITION']);ix=access(p['indices']).reshape(-1,3) if 'indices'in p else np.arange(len(vv)).reshape(-1,3);q=vv@w[:3,:3].T+w[:3,3];norm=access(p['attributes']['NORMAL'])@np.linalg.inv(w[:3,:3]);norm/=np.linalg.norm(norm,axis=1)[:,None].clip(1e-10);uv=access(p['attributes']['TEXCOORD_0']).astype('f');mn=j['materials'][p['material']].get('name')
    pieces.append((path,mn,p['material'],q,norm,uv,ix))
  for k in node.get('children',[]):visit(k,w,path)
 for k in j['scenes'][j.get('scene',0)]['nodes']:visit(k,np.eye(4),'')
 return j,bin,pieces
def groups(v,t):
 w,i=np.unique(v.round(4),axis=0,return_inverse=True);ti=i[t];a=coo_matrix((np.ones(ti.size),(ti.ravel(),ti[:,[1,2,0]].ravel())),shape=(len(w),)*2);n,l=connected_components(a,directed=False)
 lab=l[ti[:,0]];return [np.flatnonzero(lab==k) for k in range(n)]
