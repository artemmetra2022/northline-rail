"""Bake the supplied simulator modules to indexed, vertex-coloured scenery. Requires Pillow."""
from pathlib import Path
from PIL import Image
import io, sys, math
import zipfile,json,struct
z=zipfile.ZipFile(sys.argv[1])
def model(name):
 b=z.read('simulyator_moduli/'+name+'.glb')
 n=struct.unpack_from('<I',b,12)[0]
 return json.loads(b[20:20+n]),b[28+n:]
def attr(j,b,m,key='POSITION'):
 p=m['primitives'][0];a=j['accessors'][p['attributes'][key] if key else p['indices']];v=j['bufferViews'][a['bufferView']]
 return list(struct.iter_unpack({'VEC3':'<3f','VEC2':'<2f','SCALAR':'<I'}[a['type']],b[v.get('byteOffset',0):][:v['byteLength']]))

def bake(name, parts, transform, inner=False):
    j,b=model(name)
    assert all(set(node)=={'name','mesh'} for node in j['nodes'])
    vertices=[]
    indices=[]
    for mesh in j['meshes']:
        role=mesh['name']
        if role not in parts:
            continue
        primitive,=mesh['primitives']
        mat=j['materials'][primitive['material']]
        texture=mat['pbrMetallicRoughness']['baseColorTexture']['index']
        view=j['bufferViews'][j['images'][j['textures'][texture]['source']]['bufferView']]
        image=Image.open(io.BytesIO(b[view['byteOffset']:][:view['byteLength']])).convert('RGB')
        image.thumbnail((16,16))
        finish={'concrete':50,'porcelain_brown':200}.get(mat['name'],150)
        points=attr(j,b,mesh)
        normals=attr(j,b,mesh,'NORMAL')
        uv=attr(j,b,mesh,'TEXCOORD_0')
        lookup={}
        for i,(point,normal,(u,v)) in enumerate(zip(points,normals,uv)):
            if inner and abs(point[2])>5:
                continue
            rgb=image.getpixel((math.floor(u*image.width)%image.width,math.floor(v*image.height)%image.height))
            lookup[i]=len(vertices)
            x,y,z=transform(role,*point)
            nx,ny,nz=normal
            assert all(math.isfinite(a) for a in (x,y,z,nx,ny,nz))
            vertices.append(struct.pack('<6f4B',x,y,z,nz,ny,nx,*rgb,finish))
        raw=attr(j,b,mesh,None)
        for k in range(0,len(raw),3):
            tri=[t[0] for t in raw[k:k+3]]
            if tri[0] in lookup:
                # Swap longitudinal and transverse axes, reversing winding.
                indices.extend(lookup[i] for i in reversed(tri))
    assert vertices and indices and max(indices)<len(vertices)<65536
    print(name,parts,len(vertices),len(indices)//3)
    return struct.pack('<II',len(vertices),len(indices))+b''.join(vertices)+struct.pack('<%dH'%len(indices),*indices)

def support(role,x,y,z):
    return z, (y*6.1/6 if y<6 else 6.1+(y-6)*1.4/1.8), x

def wire(role,x,y,z):
    # Store a straight reference axis. Runtime endpoints supply the route stagger.
    lateral=z-.30+.012*x
    if role=='contact':
        return lateral*.011/.0062,(y-6)*.011/.0062,x
    return lateral*1.5,(y-6)*1.4/1.8,x

def gantry(role,x,y,z):
    return z*12.4/11.5,y*8.03/9,x

def hanger(role,x,y,z):
    return z,6.1+(y-6)*.70,x

post='opora_konsol_zigzag_'
bridge='poperechina_zhestkaya_4puti'
arms=['console','insul','fix']
chunks=[bake(post+'plus',['pole'],support),
        bake(post+'plus',arms,support),bake(post+'minus',arms,support),
        bake('prolet_50m_plus_minus',['messenger','contact','dropper'],wire),
        bake(bridge,['pole','truss'],gantry),
        bake(bridge,arms,hanger,True)]
Path('Assets/Rail/World/Resources/Catenary.bytes').write_bytes(b'CAT1'+b''.join(chunks))
