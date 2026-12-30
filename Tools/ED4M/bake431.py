"""Bake the two ED4M-0431 GLBs into shared Unity meshes. Python 3, numpy, scipy.
Run from project root with the exterior and cab paths in that order.
"""
from pathlib import Path
import gzip
import json
import struct
import sys
import uuid
from collections import defaultdict

import numpy as np
from scipy.spatial.transform import Rotation

resources = Path('Assets/Rail/Resources')
folder = resources / 'Ed431'
groups = defaultdict(lambda: defaultdict(list))
GLASS, SOLID, LIT, DISPLAY = 16, 17, 18, 19


def meta(path, importer):
    guid = uuid.uuid5(uuid.NAMESPACE_URL, 'northline/' + path.as_posix()).hex
    Path(str(path)+'.meta').write_text('fileFormatVersion: 2\nguid: '+guid+'\n'+importer+'\n')


def load(path, cab):
    global j, b, nodes
    with open(path,'rb') as f:
        f.seek(12)
        j=json.loads(f.read(struct.unpack('<II',f.read(8))[0]))
        f.read(8)
        b=f.read()
    nodes=j['nodes']
    assert len(nodes)==(93 if cab else 191)
    folder.mkdir(exist_ok=True)
    meta(folder,'folderAsset: yes\nDefaultImporter:\n  externalObjects: {}')
    for i,img in enumerate(j['images']):
        index=i+12 if cab else i
        if index==6:  # replaced by live glass
            continue
        view=j['bufferViews'][img['bufferView']]
        start=view['byteOffset']
        out=folder/f't{index}.png'
        assert img['mimeType']=='image/png'
        out.write_bytes(b[start:start+view['byteLength']])
        size=4096 if index==12 else 2048
        meta(out,f'''TextureImporter:
  serializedVersion: 13
  externalObjects: {{}}
  mipmaps:
    mipMapMode: 0
    enableMipMap: 1
    sRGBTexture: 1
  isReadable: 0
  textureType: 0
  textureShape: 1
  maxTextureSize: {size}
  alphaUsage: 1
  alphaIsTransparency: {int(index==12)}
  textureSettings:
    serializedVersion: 2
    filterMode: 2
    aniso: 4
    mipBias: 0
    wrapU: 0
    wrapV: 0
    wrapW: 0
  platformSettings:
  - serializedVersion: 4
    buildTarget: DefaultTexturePlatform
    maxTextureSize: {size}
    textureFormat: -1
    textureCompression: 1
    compressionQuality: 75
    overridden: 0''')

def data(i):
 a=j['accessors'][i];v=j['bufferViews'][a['bufferView']];return np.frombuffer(b,dtype={5123:'<u2',5125:'<u4',5126:'<f4',5121:'u1'}[a['componentType']],offset=v['byteOffset']+a.get('byteOffset',0),count=a['count']*{'SCALAR':1,'VEC3':3,'VEC2':2,'VEC4':4}[a['type']]).reshape(a['count'],-1)
def trans(i):
 n=nodes[i];m=np.eye(4);m[:3,:3]=Rotation.from_quat(n.get('rotation',[0,0,0,1])).as_matrix()*n.get('scale',1);m[:3,3]=n.get('translation',0);return m
def parts(i):
 return j['meshes'][nodes[i]['mesh']]['primitives']


def emit(group, mat, pos, normal, uv, color, faces, grid=0):
    # Cluster only distant geometry or tiny untextured fittings. Keep UV seams.
    if grid:
        key=np.round(pos/grid)
        if mat < 15:
            key=np.c_[key,np.round(uv*16)]
        _,keep,remap=np.unique(key,axis=0,return_index=True,return_inverse=True)
        pos,normal,uv=pos[keep],normal[keep],uv[keep]
        f=remap.ravel()[faces]
        faces=f[(f[:,0]!=f[:,1])&(f[:,1]!=f[:,2])&(f[:,2]!=f[:,0])]
    if not len(faces):
        return
    used,indices=np.unique(faces.ravel(),return_inverse=True)
    stream=np.empty(len(used),dtype=[('p','<3f'),('n','<3f'),('c','4u1'),('uv','<2f')])
    stream['p'],stream['n'],stream['uv']=pos[used],normal[used],uv[used]
    stream['c']=list(np.rint(255*np.clip(color,0,1)**(1/2.2)))+[255]
    groups[group][mat].append((stream,indices.ravel()))


def passage(v,n,uv,f,head):
    # Subtract a doorway from the end walls and vestibule partitions.
    # Split crossing faces, interpolating their UVs instead of deleting the walls.
    data=np.c_[v,n,uv]
    for sign in ([-1] if head else [-1,1]):
        t=v[f]
        cut=((t[:,:,2]*sign).max(1)>7.98)&(t[:,:,0].min(1)<.38)&(t[:,:,0].max(1)>-.38)&(t[:,:,1].min(1)<3.14)&(t[:,:,1].max(1)>1.115)
        if not cut.any():
            continue
        extra=[]
        faces=[]
        for tri in f[cut]:
            poly=list(data[tri])
            for axis,factor,bound in [(2,sign,7.98),(0,1,-.38),(0,-1,-.38),(1,1,1.115),(1,-1,-3.14)]:
                if not poly: break
                inside,outside=[],[]
                for j,q in enumerate(poly):
                    prev=poly[j-1]
                    x=prev[axis]*factor-bound
                    y=q[axis]*factor-bound
                    if (x<0)!=(y<0):
                        edge=prev+(q-prev)*(x/(x-y))
                        inside.append(edge)
                        outside.append(edge)
                    (outside if y<0 else inside).append(q)
                if len(outside)>2:
                    k=len(data)+len(extra)
                    extra.extend(outside)
                    faces.extend((k,k+l,k+l+1) for l in range(1,len(outside)-1))
                poly=inside
        f=f[~cut]
        if extra:
            data=np.vstack((data,extra))
            f=np.vstack((f,faces))
        v=data[:,:3]
    normal=data[:,3:6]
    normal/=np.maximum(np.linalg.norm(normal,axis=1)[:,None],1e-8)
    return v,normal,data[:,6:],f


def panel(group,mat,points,color):
    v=np.array(points,dtype=float)
    normal=np.cross(v[1]-v[0],v[2]-v[0])
    normal/=np.linalg.norm(normal)
    emit(group,mat,v,np.tile(normal,(4,1)),np.zeros((4,2)),np.array(color),np.array([[0,1,2],[0,2,3]]))


def gangway(group,sign):
    # Overlapping half sleeves cover the joint even as neighbouring cars yaw.
    for y,c in [(1.116,[.08,.09,.10]),(3.135,[.41,.42,.4])]:
        panel(group,SOLID,[(x,y,z*sign) for x,z in [(-.39,10.17),(.39,10.17),(.39,11.19),(-.39,11.19)]],c)
    for x in [-.379,.379]:
        for j in range(18):
            a=10.17+j*.057
            panel(group,SOLID,[(x,y,z*sign) for y,z in [(1.11,a),(3.14,a),(3.14,a+.057),(1.11,a+.057)]],[.058,.064,.073] if j%2 else [.026,.028,.03])


def panes(group,i,v):
    # Each opening gets one vertical rectangle centred inside the reveal.
    for side in (-1,1):
        edges=np.unique(v[v[:,0]*side>0,2].round(3))
        # The source contains a split pane. Merge its two halves before drawing.
        ranges=[]
        for z in edges:
            if not ranges or .42<z-ranges[-1][-1]<.55:
                ranges.append([])
            ranges[-1].append(z)
        for span in ranges:
            a,b=min(span),max(span)
            if b-a<.15:continue
            panel(group,GLASS,[(side*1.564,y,z) for y,z in [(1.967,a),(2.802,a),(2.802,b),(1.967,b)]],[.14,.29,.34])


def add(group,i,cab=False,offset=None,local=False,only=None,grid=0,axle=False):
    for p in parts(i):
        m=p['material']
        if only is not None and m not in only:
            continue
        props=j['materials'][m]['pbrMetallicRoughness']
        color=np.array(props.get('baseColorFactor',[1,1,1,1])[:3])
        mat=SOLID
        if 'baseColorTexture' in props:
            mat=j['textures'][props['baseColorTexture']['index']]['source']+(12 if cab else 0)
        a=p['attributes']
        v=data(a['POSITION']).astype(float)
        n=data(a['NORMAL']).astype(float)
        uv=data(a['TEXCOORD_0']).copy() if 'TEXCOORD_0' in a else np.zeros((len(v),2))
        uv[:,1]=1-uv[:,1]
        f=data(p['indices']).reshape(-1,3).astype(int)
        tr=np.eye(4) if local else trans(i)
        if offset is not None:
            tr[:3,3]-=offset
        # The cab faces -Z, the leading car +Z. Unity is left-handed.
        tr[2 if cab else 0,:]*=-1
        if np.linalg.det(tr[:3,:3])<0:
            f=f[:,::-1]
        v=v@tr[:3,:3].T+tr[:3,3]
        n=n@np.linalg.inv(tr[:3,:3])
        n/=np.maximum(np.linalg.norm(n,axis=1)[:,None],1e-8)
        if cab:
            if m in (12,27,28):
                mat=GLASS
            if m==27:
                mat=15  # Weather film only on the cab windows, never on instruments.
            if i in (73,78) and m!=8:
                # Fold the arm and blade about separate hinges in the tilted pane.
                side=1 if i==78 else -1
                axis=np.array([0,.242,.970])
                arm=Rotation.from_rotvec(axis*np.deg2rad(28*side)).as_matrix()
                blade=Rotation.from_rotvec(axis*np.deg2rad(86*side)).as_matrix()
                pivot=np.array([-.57*side,.39,-.075])
                if m==6:
                    v=v@arm.T
                    n=n@arm.T
                else:
                    v=(v-pivot)@blade.T+pivot@arm.T
                    n=n@blade.T
            if m==14:
                mat=LIT
            if m==13 and i==11:
                mat=DISPLAY
                color=np.array([.006,.032,.049])
            if mat==SOLID and len(f)>400 and i not in (12,13,14,15,73,78):
                grid=.002 if i in (11,16,24,27) or 34<=i<=65 else .004
        else:
            if m in (2,3,11,21,24) or (i in (14,41,42) and m==14):
                mat=GLASS
                color=np.array([.14,.29,.34])
            if group in ('Htrim','Ttrim','Hshell','Tshell'):
                v,n,uv,f=passage(v,n,uv,f,group.startswith('H'))
            if i in (14,41,42) and m==14:
                panes(group,i,v)
                continue
            if i in (14,41,42) and m==13:
                # The large inner panes have opaque baked scenery. Keep their trim.
                tris=v[f]
                area=np.linalg.norm(np.cross(tris[:,1]-tris[:,0],tris[:,2]-tris[:,0]),axis=1)/2
                # No remnants of opaque triangles spanning the opening diagonally.
                f=f[(area<.075)&~((np.abs(tris[:,:,0]).min(1)>1.54)&(np.ptp(tris[:,:,2],axis=1)>.14))]
            if m in (9,20,33):
                mat=LIT
            # Each sliding window has two coplanar-looking panes. Draw one.
            if m==3:
                continue
            if i in range(8) or 26<=i<=33:
                # Narrow the casing where it runs inside the side wall.
                v[:,0]=np.sign(v[:,0])*(1.561+(np.abs(v[:,0])-1.555)*.42)
            if axle:
                # Wheelsets are separate material islands inside each truck.
                f=f[v[f,2].mean(1)>0]
                v[:,1]-=.250875
                v[:,2]-=1.29942 if i==50 else 1.19947
                # Compensate the source truck's longitudinal stretch so the
                # rolling radius stays constant throughout a full revolution.
                scale=(.525 if i==50 else .4785)/np.array([.464946,.513853 if i==50 else .474326])
                v[:,1:]*=scale
                n[:,1:]/=scale
                n/=np.maximum(np.linalg.norm(n,axis=1)[:,None],1e-8)
        assert mat!=6
        emit(group,mat,v,n,uv,color,f,grid)


def bake():
    load(sys.argv[1],False)
    assert nodes[25]['name'].startswith('ЭД4М-043101')
    for role,base in [('H',0),('T',26)]:
        for k in range(8):
            add(role+'door'+str(k),base+k)
            add(role+'low',base+k,grid=.06)
        for i in ([10,12,13,14,15,18,19] if role=='H' else [37,38,39,40,41,42,44,47]):
            add(role+'shell',i)
            add(role+'low',i,grid=.095)
        gangway(role+'trim',-1)
        if role=='T':gangway('Ttrim',1)
        for i in ([16,20] if role=='H' else [45,46,48,49]):
            add(role+'trim',i)
    for num,i in zip(['01','02','03','04','06','09'],[8,34,71,99,136,173]):
        add(num,i)
        add(num,i+1)
    add('Hshell',11)
    add('Hshell',17,only=[4,19])
    add('beams',17,only=[20])
    add('tail',182,only=[33])
    for i in [36,43,61]:
        add('plant',i)
    add('trailer',79)
    for role,i in [('P',21),('M',50)]:
        add(role+'frame',i,only=[25])
        add(role+'wheel',i,only=[26,27,28],axle=True)
        add(role+'far',i,grid=.16)
    add('Mframe',51)
    for i,name in enumerate(['upperA','lowerA','upperB','lowerB','shoe'],56):
        add(name,i,local=True)
    load(sys.argv[2],True)
    assert nodes[11]['name']=='Панель индикации'
    moving={12:'g0',13:'g1',14:'g2',15:'g3',35:'power',37:'rev',64:'brake',73:'wipeL',78:'wipeR'}
    for i in range(len(nodes)):
        if i in (17,18,19,20,21,22,28,29,30,65,66) or 39<=i<=62:
            moving[i]='key'+str(i)
        if i in moving:
            add(moving[i],i,True,nodes[i]['translation'])
        else:
            add('desk' if i<67 else 'room',i,True)
    with gzip.GzipFile(str(resources/'Ed301.bytes'),'wb',mtime=0,compresslevel=6) as out:
        out.write(b'E431')
        for name,materials in groups.items():
            vertices,triangles,slots=[],[],[]
            count=0
            for mat,items in sorted(materials.items()):
                slots.append((mat,sum(len(f) for v,f in items)))
                for v,f in items:
                    vertices.append(v)
                    triangles.append(f+count)
                    count+=len(v)
            idx=np.concatenate(triangles).astype('<u4')
            assert idx.max()<count and len(idx)%3==0 and len(name)<128
            print(name,count,len(idx)//3,len(slots))
            out.write(bytes([len(name)])+name.encode('ascii')+struct.pack('<iiB',count,len(idx),len(slots)))
            for slot in slots:
                out.write(struct.pack('<Bi',*slot))
            out.write(np.concatenate(vertices).tobytes())
            out.write(idx.tobytes())
        out.write(b'\0')


if __name__=='__main__':
    bake()
