"""Bake the two specific Northline source GLBs. See Docs/Junction45.md."""
import numpy as np,struct,json,sys
def glb(i):
 f=open(sys.argv[i+1],'rb');f.read(12);j=json.loads(f.read(struct.unpack('ii',f.read(8))[0]));f.read(8);raw=f.read()
 def read(k):
  a=j['accessors'][k];v=j['bufferViews'][a['bufferView']];z=np.dtype({5121:'u1',5123:'u2',5125:'u4',5126:'f4'}[a['componentType']]);d={'VEC3':3,'VEC4':4,'VEC2':2,'SCALAR':1}[a['type']]
  x=np.ndarray((a['count'],d),z,raw,v.get('byteOffset',0)+a.get('byteOffset',0),strides=(v.get('byteStride',d*z.itemsize),z.itemsize))
  return x/np.iinfo(z).max if a.get('normalized') else x
 def walk(k,T):
  n=j['nodes'][k];M=np.reshape(n.get('matrix',np.eye(4)),(4,4)).T.copy()
  if 'rotation' in n:
   x,y,z,w=n['rotation'];M[:3,:3]=np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
  if 'translation' in n:M[:3,3]=n['translation']
  if 'scale' in n:M[:3,:3]*=n['scale']
  M=T@M
  if 'mesh' in n:
   for p in j['meshes'][n['mesh']]['primitives']:
    a=p['attributes'];q=read(a['POSITION'])@M[:3,:3].T+M[:3,3];idx=read(p['indices']).reshape(-1,3)
    mat=j['materials'][p['material']];col=read(a['COLOR_0'])[:,:3] if 'COLOR_0'in a else np.array(mat['pbrMetallicRoughness'].get('baseColorFactor',[1]*4)[:3])
    yield n['name'],q,idx,col,mat['name']
  for c in n.get('children',[]):yield from walk(c,M)
 for k in j['scenes'][0]['nodes']:yield from walk(k,np.eye(4))

import gzip
def write(name,q,c,i):
 # The inner edge of the original curved station reaches 38 m left
 # of the central tangent. Use a 2 mm lateral grid for this resource.
 q=np.rint(q*[500 if name=="Grove45" else 1000,1000,100])
 assert abs(q).max()<32768
 pairs=np.column_stack([np.ascontiguousarray(q.astype('<i2')).view('u1'),c.astype('u1')])
 ids,t=np.unique(i,return_inverse=True)
 print(name,len(ids),len(i))
 assert len(ids)<65536
 with gzip.GzipFile('Assets/Rail/World/Resources/'+name+'.bytes','wb',mtime=0) as f:
  f.write(struct.pack('<ii',len(ids),len(i)*3));f.write(pairs[ids].tobytes());f.write(t.astype('<u2').tobytes())
a=[];b=[];e=[];l=0
for n,q,i,col,m in glb(1):
 if n.startswith(('Track','Tree','Ground','Catenary','Signal','Ballast')):continue
 # Rigid axis conversion only. Retain the supplied platform curvature.
 x,y,z=q.T;v=np.array([z-2.14,y-.77,x]).T
 rgb={'paving':[181,175,164],'concrete':[158,155,148],'brick':[157,81,56],'asphalt':[92,95,96]}.get(m,(col**.4545*255).round().astype(int).tolist())
 tag={'lamp_light':230,'glass':210,'galvanized':150,'dark_metal':150,'concrete':50,'paving':50}.get(m,0)
 a.append(v);b.append(np.tile(rgb+[tag],(len(x),1)));e.append(i.astype(int)+l);l+=len(x)
q=np.vstack(a);c=np.vstack(b);i=np.vstack(e)
print(q.min(0),q.max(0))
_,ids,inv=np.unique(np.column_stack([np.rint(q*[500,1000,100]),c]),axis=0,return_index=True,return_inverse=True)
write('Grove45',q[ids],c[ids],inv.flatten()[i])
a=[];b=[];e=[];l=0
for n,q,i,col,m in glb(0):
 a.append(q);b.append(col);e.append(i.astype(int)+l);l+=len(q)
q=np.vstack(a);c=np.vstack(b);i=np.vstack(e);x,y,z=q.T
# original station faces -X. Trim scanned street, kerb, and rail; retain apron.
i=i[((x[i].min(1)>.0)&(x[i].max(1)<9.7)&(y[i].max(1)>.045))]
for size in [.072,.09,.11,.14]:
 _,inv=np.unique(np.floor(q/size).astype(int),axis=0,return_inverse=True);inv=inv.ravel();t=inv[i]
 t=t[(t[:,0]!=t[:,1])&(t[:,0]!=t[:,2])&(t[:,1]!=t[:,2])]
 t=t[np.unique(np.sort(t,axis=1),axis=0,return_index=True)[1]]
 if len(np.unique(t))<52000:break
def avg(vals):return np.array([np.bincount(inv,k)/np.bincount(inv) for k in vals.T]).T
p=avg(q);rgb=avg(c)**.4545*255
p[:,0]=p[:,0]*1.86+6;p[:,1]=p[:,1]*1.86+.973;p[:,2]=-(p[:,2]+1.1)*1.86
write('Kamenka45',p,np.column_stack([rgb.clip(0,255),np.zeros(len(p))]),t)
