#!/usr/bin/env python3
"""Offline GLB -> normalized Unity meshes, material atlas and orthographic LODs.
Requires Python 3, numpy, Pillow; uses only original CC0 source files."""
import gzip, hashlib, io, json, math, struct, os, subprocess, tempfile
from pathlib import Path
import numpy as np
from PIL import Image, ImageFilter
ROOT=Path(__file__).resolve().parent
OUT=ROOT.parent.parent/'Assets/Rail/World/Resources/Flora29'
OUT.mkdir(parents=True,exist_ok=True)
TILE=512; TILE_H=256; COLS=8; ROWS=8
atlas=Image.new('RGBA',(COLS*TILE,ROWS*TILE_H))
tiles=[]; textures={}
def tile(im):
    i=len(tiles); assert i<COLS*ROWS
    im=im.resize((TILE,TILE_H),Image.Resampling.LANCZOS)
    atlas.paste(im,((i%COLS)*TILE,(i//COLS)*TILE_H));tiles.append(np.array(im));return i
white=tile(Image.new('RGBA',(TILE,TILE),(255,255,255,255)))
def texture(data,kind):
    h=hashlib.sha256(data).hexdigest()
    if h not in textures:
        im=Image.open(io.BytesIO(data)).convert('RGBA')
        if kind=='BirchTree_Leaves':
            a=np.array(im); luminance=a[:,:,:3].astype(float).mean(2)/255.0
            a[:,:,:3]=np.clip(np.stack((luminance*105+35,luminance*127+42,luminance*63+24),axis=-1),0,255).astype(np.uint8)
            im=Image.fromarray(a)
        elif kind=='Leaves_Pine':
            a=np.array(im); rgb=a[:,:,:3].astype(float)
            a[:,:,:3]=np.clip(rgb*np.array([.85,.85,.85])+np.array([13,15,20]),0,255).astype(np.uint8); im=Image.fromarray(a)
        textures[h]=tile(im)
    return textures[h]
def quat(q):
    x,y,z,w=q
    return np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],
      [2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
def srgb(a):
    a=np.clip(a,0,1);return np.where(a<.0031308,12.92*a,1.055*a**(1/2.4)-.055)
def read(file,nodeIndex=0):
    b=file.read_bytes(); ln=struct.unpack_from('<I',b,12)[0]; j=json.loads(b[20:20+ln]);buf=b[28+ln:]
    def acc(i):
        a=j['accessors'][i];v=j['bufferViews'][a['bufferView']];n={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4}[a['type']]
        dt=np.dtype({5126:'<f4',5125:'<u4',5123:'<u2',5121:'u1'}[a['componentType']])
        offset=v.get('byteOffset',0)+a.get('byteOffset',0)
        return np.ndarray((a['count'],n),dtype=dt,buffer=buf,offset=offset,strides=(v.get('byteStride',n*dt.itemsize),dt.itemsize)).copy()
    def img(i):
        i=j['textures'][i]['source'];v=j['bufferViews'][j['images'][i]['bufferView']];o=v.get('byteOffset',0);return buf[o:o+v['byteLength']]
    node=[n for n in j['nodes'] if 'mesh' in n][nodeIndex]; rotation=quat(node['rotation'])
    result=[]; total=[]
    for primitive in j['meshes'][node['mesh']]['primitives']:
        attrs=primitive['attributes'];p=acc(attrs['POSITION']).astype(float)*np.asarray(node['scale']);p=p@rotation.T;p[:,2]*=-1
        n=acc(attrs['NORMAL']).astype(float)@rotation.T;n[:,2]*=-1
        uv=acc(attrs['TEXCOORD_0']).astype(float) if 'TEXCOORD_0' in attrs else np.zeros((len(p),2))
        mat=j['materials'][primitive['material']]; base=mat['pbrMetallicRoughness']; cut=mat.get('alphaMode')=='BLEND'
        t=texture(img(base['baseColorTexture']['index']),mat.get('name','')) if 'baseColorTexture' in base else white
        col=np.tile(srgb(np.array(base.get('baseColorFactor',[1,1,1,1])[:3])),(len(p),1))
        # Source COLOR_0 in the megakit is a shader control mask, not RGB albedo.
        tri=acc(primitive['indices']).reshape(-1,3)[:,[0,2,1]]
        total.append(p); result.append([p,n,uv,col,tri,t,cut])
    a=np.concatenate(total);lo=a.min(0);hi=a.max(0);h=hi[1]-lo[1]
    for p,*rest in result:
        p[:,1]=(p[:,1]-lo[1])/h;p[:,[0,2]]/=h
    return result,node['name']
def flatten(parts):
    vs=[]; indices=[]; cursor=0
    for p,n,uv,col,tri,t,cut in parts:
        # x y z, normal, textureUV, tile index, foliage mask, rgb
        vs.append(np.column_stack((p,n,uv,np.full((len(p),1),t),np.full((len(p),1),float(cut)),col)))
        indices.append(tri+cursor); cursor+=len(p)
    return np.concatenate(vs),np.concatenate(indices)
def raster(parts,angle):
    # Texture space: top-down image, orthographic camera at +depth, alpha tested z buffer.
    right=np.array([math.cos(angle),0,math.sin(angle)]); depth=np.array([-math.sin(angle),0,math.cos(angle)])
    total=np.concatenate([p@right for p,*_ in parts]); r=max(abs(total.min()),abs(total.max()))*1.04
    y0=-.02;y1=1.02;S=384
    pixels=np.zeros((S,S,4),np.uint8);zbuf=np.full((S,S),-1e9)
    for p,n,uv,col,tris,t,cut in parts:
        xy=np.column_stack(((p@right/r*.5+.5)*(S-1),(1-(p[:,1]-y0)/(y1-y0))*(S-1)));z=p@depth
        tex=tiles[t]
        for tri in tris:
            a,b,c=xy[tri]; xmin,ymin=np.maximum(np.floor(np.min([a,b,c],axis=0)).astype(int),0);xmax,ymax=np.minimum(np.ceil(np.max([a,b,c],axis=0)).astype(int),S-1)
            if xmin>xmax or ymin>ymax:continue
            u=b-a;v=c-a;det=u[0]*v[1]-u[1]*v[0]
            if abs(det)<.001:continue
            Y,X=np.mgrid[ymin:ymax+1,xmin:xmax+1];U=((X-a[0])*v[1]-(Y-a[1])*v[0])/det;V=(u[0]*(Y-a[1])-u[1]*(X-a[0]))/det
            W=1-U-V;mask=(U>=-.0001)&(V>=-.0001)&(W>=-.0001)
            if not mask.any():continue
            q=z[tri];dep=q[0]*W+q[1]*U+q[2]*V; dst=zbuf[ymin:ymax+1,xmin:xmax+1];mask&=dep>dst
            if not mask.any():continue
            Y,X=np.where(mask);w=np.column_stack((W[mask],U[mask],V[mask]))
            tuv=w@uv[tri];coord=np.minimum((tuv%1*np.array([TILE,TILE_H])).astype(int),[TILE-1,TILE_H-1]);rgba=tex[coord[:,1],coord[:,0]].copy()
            keep=rgba[:,3]>96 if cut else np.ones(len(rgba),bool)
            if not keep.any():continue
            X,Y,w,rgba=X[keep],Y[keep],w[keep],rgba[keep]
            nn=w@n[tri]; shade=np.clip(.76+.24*nn[:,1],.58,1)
            rgba[:,:3]=np.clip(rgba[:,:3]*(w@col[tri])*shade[:,None],0,255).astype(np.uint8);rgba[:,3]=255
            pixels[Y+ymin,X+xmin]=rgba;dst[Y,X]=dep[Y,X]
    # Extend opaque colour into clear texels to prevent dark edges/mips.
    for _ in range(3):
        missing=pixels[:,:,3]==0
        for axis in (0,1):
            for d in (-1,1):
                q=np.roll(pixels,d,axis=axis);m=missing&(q[:,:,3]>0);pixels[m,:3]=q[m,:3]
    image=Image.fromarray(pixels)
    i=tile(image)
    return i,r,right,depth,image
def card(view):
    i,r,right,depth,_=view
    p=np.array([-r*right+np.array([0,-.02,0]),r*right+np.array([0,-.02,0]),r*right+np.array([0,1.02,0]),-r*right+np.array([0,1.02,0])])
    n=np.tile(depth,(4,1));uv=np.array([[.002,.998],[.998,.998],[.998,.002],[.002,.002]],float)
    return [p,n,uv,np.ones((4,3)),np.array([[0,1,2],[0,2,3]]),i,True]
def read_tevy(file):
    b=file.read_bytes(); ln=struct.unpack_from('<I',b,12)[0]; j=json.loads(b[20:20+ln]);buf=b[28+ln:]; decoded=subprocess.check_output(['node',str(ROOT/'decode.mjs'),str(file)])
    def acc(i):
        a=j['accessors'][i];v=j['bufferViews'][a['bufferView']];n={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4}[a['type']]
        dt=np.dtype({5126:'<f4',5125:'<u4',5123:'<u2',5122:'<i2',5121:'u1',5120:'i1'}[a['componentType']])
        offset=v.get('byteOffset',0)+a.get('byteOffset',0)
        x=np.ndarray((a['count'],n),dtype=dt,buffer=decoded if v['buffer']==1 else buf,offset=offset,strides=(v.get('byteStride',n*dt.itemsize),dt.itemsize)).copy()
        if a.get('normalized'):
            x=np.maximum(-1,x.astype(float)/np.iinfo(dt).max)
        return x
    def image_data(i):
        i=j['textures'][i]['extensions']['KHR_texture_basisu']['source'];v=j['bufferViews'][j['images'][i]['bufferView']];o=v.get('byteOffset',0)
        data=buf[o:o+v['byteLength']]
        with tempfile.TemporaryDirectory() as td:
            a=Path(td)/'texture.ktx2';z=Path(td)/'texture.png';a.write_bytes(data)
            subprocess.run([os.environ.get('KTX','ktx'),'extract','--transcode','rgba8',str(a),str(z)],check=True)
            return z.read_bytes()
    result=[];total=[]
    for node in j['nodes']:
        for primitive in j['meshes'][node['mesh']]['primitives']:
            attrs=primitive['attributes'];p=acc(attrs['POSITION']).astype(float)*np.asarray(node.get('scale',[1,1,1]))
            p=p@quat(node.get('rotation',[0,0,0,1])).T+np.asarray(node.get('translation',[0,0,0]));p[:,2]*=-1
            n=acc(attrs['NORMAL']).astype(float)@quat(node.get('rotation',[0,0,0,1])).T;n[:,2]*=-1
            n/=np.maximum(1e-8,np.linalg.norm(n,axis=1,keepdims=True))
            uv=acc(attrs['TEXCOORD_0']).astype(float);mat=j['materials'][primitive['material']];base=mat['pbrMetallicRoughness'];cut=mat.get('alphaMode')=='MASK'
            t=texture(image_data(base['baseColorTexture']['index']),mat.get('name',''))
            col=srgb(acc(attrs['COLOR_0']).astype(float)*np.asarray(base.get('baseColorFactor',[1,1,1,1])[:3]))
            tri=acc(primitive['indices']).reshape(-1,3)[:,[0,2,1]]
            total.append(p);result.append([p,n,uv,col,tri,t,cut])
    a=np.concatenate(total);lo=a.min(0);hi=a.max(0);h=hi[1]-lo[1]
    for p,*rest in result:
        p[:,1]=(p[:,1]-lo[1])/h;p[:,[0,2]]/=h
        if file.stem=='meadow-grass-patch': p[:,[0,2]]*=.80
    return result,file.stem
spec=[('norway-spruce',0),('pineC',0),('scots-pine',0),('birch',2),('birch',3),('bush',0),('meadow-grass-patch',0),('bracken-fern',0)]
proof=[]; previews=[]; binary=io.BytesIO()
binary.write(struct.pack('<IHH',0x3932464e,2,len(spec)))
for source,node in spec:
    parts,name=(read_tevy(ROOT/(source+'.glb')) if (ROOT/(source+'.glb')).exists() else read(Path(os.environ.get('QUATERNIUS_SOURCE_ROOT',ROOT.parent/'FloraSources'))/(source+'.glb'),node));views=[raster(parts,a) for a in [0,math.pi/3,2*math.pi/3,math.pi/2]]
    previews.append(views[0][-1]);mid=[card(v) for v in views[:3]];far=[card(views[0]),card(views[3])]
    stats=[]
    for model in [parts,mid,far]:
        v,ind=flatten(model);assert len(v)<65535
        binary.write(struct.pack('<II',len(v),len(ind)*3));binary.write(v.astype('<f4').tobytes());binary.write(ind.astype('<u2').tobytes())
        stats.append({'vertices':len(v),'triangles':len(ind),'extent':np.ptp(v[:,:3],axis=0).round(4).tolist()})
    proof.append({'source':source,'node':name,'lod':stats});print(name,stats,flush=True)
(OUT/'Meshset.bytes').write_bytes(gzip.compress(binary.getvalue(),mtime=0));atlas.save(OUT/'Atlas.png')
(ROOT/'converted.json').write_text(json.dumps(proof,indent=2))
sheet=Image.new('RGBA',(384*4,384*2),(211,218,210,255))
for i,im in enumerate(previews):sheet.alpha_composite(im,(384*(i%4),384*(i//4)))
sheet.convert('RGB').resize((1152,576)).save(ROOT/'silhouette-proof.jpg',quality=92)

