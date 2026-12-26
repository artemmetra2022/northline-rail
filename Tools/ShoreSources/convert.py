"""Pack reduced CC0 scans into indexed, smooth normal, diffuse vertex-coloured prototypes.
Dependencies: Python 3, numpy, Pillow; no network needed. All source binary/JPEG untouched.
"""
from pathlib import Path
import numpy as np
from PIL import Image
import struct,json,hashlib
root=Path(__file__).parent
out=root.parent.parent/'Assets/Rail/World/Resources/Shore29'
out.mkdir(parents=True,exist_ok=True)
def source(asset):
    p=root/'source'/asset
    data=json.loads((p/(asset+'_1k.gltf')).read_text())
    raw=(p/(asset+'.bin')).read_bytes()
    def read(i):
        a=data['accessors'][i]; b=data['bufferViews'][a['bufferView']]
        n={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4}[a['type']]
        typ={5123:'<u2',5125:'<u4',5126:'<f4'}[a['componentType']]
        return np.frombuffer(raw,typ,count=a['count']*n,offset=b.get('byteOffset',0)+a.get('byteOffset',0)).reshape(-1,n)
    primitive=data['meshes'][0]['primitives'][0]; attr=primitive['attributes']
    v=read(attr['POSITION']).copy(); n=read(attr['NORMAL']).copy(); uv=read(attr['TEXCOORD_0'])
    f=read(primitive['indices']).reshape(-1,3).astype(np.int32)
    # glTF uses right handed coordinates, +Y up, Unity left handed.
    v[:,2]*=-1;n[:,2]*=-1;f=f[:,[0,2,1]]
    tex=np.asarray(Image.open(p/'textures'/(asset+'_diff_1k.jpg')).convert('RGB')).astype(np.float32)
    # glTF UV origin at image top-left; bilinear native 1k diffuse.
    y=np.clip(uv[:,1],0,1)*(tex.shape[0]-1);x=np.clip(uv[:,0],0,1)*(tex.shape[1]-1)
    i=x.astype(int);j=y.astype(int);i1=np.minimum(i+1,tex.shape[1]-1);j1=np.minimum(j+1,tex.shape[0]-1)
    u=(x-i)[:,None];w=(y-j)[:,None]
    c=tex[j,i]*(1-u)*(1-w)+tex[j,i1]*u*(1-w)+tex[j1,i]*(1-u)*w+tex[j1,i1]*u*w
    lum=c@np.array([.2126,.7152,.0722]); c=.68*c+.32*lum[:,None]
    c=c*.91+np.array([12,16,19])
    v -= np.array([(v[:,0].max()+v[:,0].min())*.5,v[:,1].min(),(v[:,2].max()+v[:,2].min())*.5])
    v/=max(np.ptp(v[:,0]),np.ptp(v[:,2]))
    return v,n,c,f
def simplify(v,n,c,f,res):
    key=np.floor((v-v.min(axis=0))*res+.00001).astype(int)
    _,inv,counts=np.unique(key,axis=0,return_inverse=True,return_counts=True)
    inv=inv.reshape(-1)
    def mean(a):return np.stack([np.bincount(inv,weights=a[:,k])/counts for k in range(a.shape[1])],1)
    pos=mean(v);norm=mean(n);col=np.clip(np.rint(mean(c)),0,255).astype(np.uint8)
    norm/=np.maximum(np.linalg.norm(norm,axis=1,keepdims=True),1e-8)
    f=inv[f]; f=f[(f[:,0]!=f[:,1])&(f[:,1]!=f[:,2])&(f[:,0]!=f[:,2])]
    _,i=np.unique(np.sort(f,axis=1),axis=0,return_index=True);f=f[np.sort(i)]
    a,b,d=pos[f[:,0]],pos[f[:,1]],pos[f[:,2]]
    f=f[np.linalg.norm(np.cross(b-a,d-a),axis=1)>1.e-9]
    used, remap=np.unique(f,return_inverse=True)
    return pos[used],norm[used],col[used],remap.reshape(-1,3)
for asset,lods in [('boulder_01',(21,12,6)),('rock_07',(18,10,5)),('coast_rocks_05',(30,18,8))]:
    v,n,c,f=source(asset)
    print(asset,'source',len(v),len(f),'span',np.ptp(v,axis=0))
    target=out/(asset+'.bytes')
    with target.open('wb') as h:
        h.write(b'SHR1')
        for res in lods:
            p,q,col,f2=simplify(v,n,c,f,res)
            print(' grid',res,'vertices',len(p),'triangles',len(f2),'colour average',col.mean(axis=0))
            h.write(struct.pack('<II',len(p),len(f2)*3))
            rec=np.empty(len(p),dtype=[('p','<f4',3),('n','<f4',3),('c','u1',3),('alpha','u1')])
            rec['p']=p;rec['n']=q;rec['c']=col;rec['alpha']=50
            h.write(rec.tobytes());h.write(f2.astype('<u4').tobytes())
    print(target.name,target.stat().st_size,hashlib.sha256(target.read_bytes()).hexdigest())
