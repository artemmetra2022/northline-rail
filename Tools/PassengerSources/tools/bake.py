"""Bake the licensed glTF skeleton clips into shareable static key poses, not runtime skinning.
Input is unpack.cjs output. Requires Python, NumPy, SciPy, Pillow and VTK. No network.
Usage: python bake.py path/to/unpacked/name path/to/unity/Assets/Rail/World/Resources/People Name
"""
from pathlib import Path
import numpy as np,sys,json,struct,gzip
from scipy.spatial.transform import Rotation
from PIL import Image
sys.path.insert(0,str(Path(__file__).resolve().parents[2]));from stock_lod import reduce
base,out,name=Path(sys.argv[1]),Path(sys.argv[2]),sys.argv[3];out.mkdir(parents=True,exist_ok=True)
j=json.loads((base/'data.json').read_text());data=(base/'data.bin').read_bytes()
def acc(i):
 a=j['accessors'][i];v=j['bufferViews'][a['bufferView']]
 dt={5120:'i1',5121:'u1',5122:'<i2',5123:'<u2',5125:'<u4',5126:'<f4'}[a['componentType']]
 d=np.dtype(dt);n={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4,'MAT4':16}[a['type']]
 x=np.ndarray((a['count'],n),d,data,a.get('byteOffset',0)+v.get('byteOffset',0),strides=(v.get('byteStride',n*d.itemsize),d.itemsize)).copy()
 if a.get('normalized'):x=np.maximum(-1,x.astype(np.float64)/np.iinfo(d).max)
 return x
m=j['meshes'][0]['primitives'][0];attrs=m['attributes'];pos=acc(attrs['POSITION']);nor=acc(attrs['NORMAL']);uv=acc(attrs['TEXCOORD_0'])
joints=acc(attrs['JOINTS_0']);weights=acc(attrs['WEIGHTS_0']);weights/=weights.sum(axis=1,keepdims=True)
tri=acc(m['indices']).reshape(-1,3).astype('i');skin=j['skins'][0];ib=acc(skin['inverseBindMatrices']).reshape(-1,4,4).transpose(0,2,1)
nodes=j['nodes'];parents={c:i for i,n in enumerate(nodes) for c in n.get('children',[])}
def pose(clip,t):
 a=next(a for a in j['animations'] if a['name']==clip);key={}
 for channel in a['channels']:
  s=a['samplers'][channel['sampler']];ix=acc(s['input'])[:,0];vv=acc(s['output']);path=channel['target']['path']
  k=max(0,min(len(ix)-2,int(np.searchsorted(ix,t,side='right')-1)));h=min(k+1,len(ix)-1)
  u=np.clip((t-ix[k])/max(1e-8,ix[h]-ix[k]),0,1);a0,b0=vv[k],vv[h]
  if path=='rotation':
   if np.dot(a0,b0)<0:b0=-b0
   ang=np.arccos(np.clip(np.dot(a0,b0),-1,1))
   v=(np.sin((1-u)*ang)*a0+np.sin(u*ang)*b0)/np.sin(ang) if ang>.003 else a0*(1-u)+b0*u;v/=np.linalg.norm(v)
  else:v=a0*(1-u)+b0*u
  key[(channel['target']['node'],path)]=v
 state={}
 def world(i):
  if i not in state:
   n=nodes[i];loc=lambda k,d:key.get((i,k),n.get(k,d))
   if 'matrix' in n:M=np.array(n['matrix']).reshape(4,4).T
   else:
    M=np.eye(4);M[:3,:3]=Rotation.from_quat(loc('rotation',[0,0,0,1])).as_matrix()@np.diag(loc('scale',[1,1,1]));M[:3,3]=loc('translation',[0,0,0])
   state[i]=(world(parents[i])@M) if i in parents else M
  return state[i]
 matrices=np.asarray([world(i) for i in skin['joints']])@ib
 pts=np.c_[pos,np.ones(len(pos))];v=np.zeros((len(pts),3));n=np.zeros_like(v)
 inv=np.linalg.inv(matrices[:,:3,:3]).transpose(0,2,1)
 for z in range(4):
  v+=weights[:,z,None]*np.einsum('nij,nj->ni',matrices[joints[:,z],:3],pts)
  n+=weights[:,z,None]*np.einsum('nij,nj->ni',inv[joints[:,z]],nor)
 v[:,0]*=-1;n[:,0]*=-1;n/=np.maximum(np.linalg.norm(n,axis=1,keepdims=True),1e-8);return v,n
frames=[pose('idle',i*5/6) for i in range(6)]+[pose('walk',i/16) for i in range(16)]
# Endpoint translation is provided by passenger paths. Keep the two source cycles in place.
for v,n in frames:
 foot=v[:,1].min();v[:,1]-=foot
p0,n0=frames[0];target={'Walker':1.72,'Hiker':1.65,'Senior':1.71}[name];scale=target/(p0[:,1].max()-p0[:,1].min())
for v,n in frames:v*=scale
# Convert glTF's UV origin for Unity mesh use.
uv[:,1]=1-uv[:,1]
xyz=p0[tri];area=np.cross(xyz[:,1]-xyz[:,0],xyz[:,2]-xyz[:,0]);tri=tri[np.linalg.norm(area,axis=1)>1.e-9]
xyz=p0[tri];orientation=np.einsum('ij,ij->i',np.cross(xyz[:,1]-xyz[:,0],xyz[:,2]-xyz[:,0]),n0[tri].mean(axis=1));tri=tri[:,[0,2,1]] if np.sum(orientation)<0 else tri
src=np.column_stack([p0,n0,uv]).astype('f');lookup={v.tobytes():k for k,v in enumerate(src)}
far,far_tri=reduce(src,tri,.205);far_ids=np.array([lookup[v.tobytes()] for v in far]);near_ids=np.unique(tri);lut=np.zeros(len(src),dtype='i');lut[near_ids]=np.arange(len(near_ids))
with (out/(name+'Poses.bytes')).open('wb') as raw,gzip.GzipFile(filename='',fileobj=raw,mode='wb',mtime=0,compresslevel=9) as f:
 f.write(b'NLP5');f.write(struct.pack('<HH',1,2))
 for ids,ix,fi in [(near_ids,lut[tri],list(range(22))),(far_ids,far_tri,[0,3,6,10,14,18])]:
  f.write(struct.pack('<HHBB',len(ids),ix.size,6 if len(fi)==22 else 2,16 if len(fi)==22 else 4))
  f.write(np.round(uv[ids]*65535).clip(0,65535).astype('<u2').tobytes());f.write(ix.astype('<u2').tobytes())
  for i in fi:
   v,n=frames[i];assert np.abs(v[ids]).max()<3
   f.write(np.round(v[ids]*10000).astype('<i2').tobytes());f.write(np.round(n[ids]*127).clip(-127,127).astype('i1').tobytes())
im=Image.frombytes('RGBA',(j['extras']['textureWidth'],j['extras']['textureHeight']),(base/'albedo.rgba').read_bytes()).convert('RGB');im.save(out/(name+'.png'),optimize=True)
print(name,'near/far tris',len(tri),len(far_tri),'verts',len(near_ids),len(far_ids),'bounds',np.round(np.stack([v.min(0) for v,_ in frames]).min(0),3),np.round(np.stack([v.max(0) for v,_ in frames]).max(0),3),'bytes',(out/(name+'Poses.bytes')).stat().st_size)
