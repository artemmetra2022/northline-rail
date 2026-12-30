"""Validate the shipped ED4M-0431 package without Unity, GLBs or external modules."""
import gzip
import math
from pathlib import Path
import struct

root=Path(__file__).resolve().parents[2]/'Assets/Rail/Resources'
meshes={}
triangles={}
textures=set()
with gzip.open(root/'Ed301.bytes','rb') as f:
    def unpack(fmt):
        return struct.unpack(fmt,f.read(struct.calcsize(fmt)))
    assert f.read(4)==b'E431'
    while (length:=unpack('B')[0]):
        name=f.read(length).decode('ascii')
        nv,ni,ns=unpack('<iiB')
        assert 0<nv<=500000 and 0<ni<=3000000 and ns and name not in meshes
        slots=[unpack('<Bi') for _ in range(ns)]
        assert sum(count for _,count in slots)==ni
        for mat,count in slots:
            assert 0<count and count%3==0 and 0<=mat<20
            if mat<15:
                textures.add(mat)
        materials={m for m,_ in slots}
        if 'door' in name or name.endswith('trim'):
            assert 16 in materials, name
        if name=='room':
            assert 15 in materials
        points=meshes[name]=[]
        for x,y,z,nx,ny,nz,col,u,v in struct.iter_unpack('<6fI2f',f.read(36*nv)):
            assert all(map(math.isfinite,(x,y,z,nx,ny,nz,u,v)))
            assert .98<nx*nx+ny*ny+nz*nz<1.02,(name,nx,ny,nz)
            points.append((x,y,z))
        assert len(points)==nv
        indices=unpack('<%dI'%ni)
        assert max(indices)<nv
        triangles[name]=ni//3
    assert not f.read(1)
for name in ('wipeL','wipeR'):
    assert max(y for x,y,z in meshes[name])<.18, name
for mat in textures:
    image=root/'Ed431'/f't{mat}.png'
    assert image.read_bytes().startswith(b'\x89PNG\r\n\x1a\n')
    assert Path(str(image)+'.meta').is_file()
assert set('01 02 03 04 06 09 room desk g0 g1 g2 g3 rev brake power wipeL wipeR beams tail upperA upperB lowerA lowerB plant trailer'.split())<=meshes.keys()
for truck,radius in [('M',.525),('P',.4785)]:
    wheel=meshes[truck+'wheel']
    assert triangles[truck+'far']<triangles[truck+'frame']
    for side in (-1,1):
        tread=[math.hypot(y,z) for x,y,z in wheel if .76<side*x<.841]
        assert abs(max(tread)-radius)<.006,(truck,max(tread))
        assert any(abs(y+radius)<.006 and .76<side*x<.841 for x,y,z in wheel)
        assert max(side*x for x,y,z in wheel if math.hypot(y,z)>radius+.01)<.76
for kind,centres,stroke in [('H',(5.604,-9.197),.672),('T',(9.226,-9.226),.661)]:
    assert triangles[kind+'low']<triangles[kind+'shell'] and triangles[kind+'trim']
    for i in range(8):
        leaf=meshes[kind+'door'+str(i)]
        side=-1 if i<4 else 1
        direction=1 if i%2 else -1
        centre=centres[(i//2)%2]
        edge=[direction*(z-centre) for x,y,z in leaf]
        assert abs(min(edge))<.003 and abs(max(edge)-stroke)<.003
        assert min(edge)+stroke>.658
        assert all(1.51<x*side-.012<1.59 for x,y,z in leaf)
assert abs(max(y for x,y,z in meshes['shoe'])-.135)<.001
for height in (5.075,5.6,6.03,6.089,6.15):
    travel=max(0,min(1,(height-5.075)/1.014))
    lower=math.radians(8.175+(37.405-8.175)*travel)
    rise=height-.135-4.585-1.10*math.sin(lower)
    run=.89+1.10*math.cos(lower)-.22
    assert .9<math.hypot(rise,run)/1.77<1.1
for code in ('HRTRRH','HRRH'):
    lengths=[22.1 if c=='H' else 22.05875 for c in code]
    centre=0
    for i,role in enumerate(code):
        if i:
            centre-=(lengths[i-1]+lengths[i])/2
        for door in ((-9.197,5.604) if role=='H' else (-9.226,9.226)):
            z=centre+(-door if i==len(code)-1 else door)
            assert -185<z-3.69 and z+3.69<18
    print(code,len(code)*4,'axles,',len(code)*2,'platform openings')
print('PASS',len(meshes),'parts,',len(textures),'textures,',sum(triangles.values()),'unique triangles')
