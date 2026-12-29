"""Inspect the generated runtime bytes, independent of Unity or Blender."""
import gzip,struct,math,sys
from pathlib import Path
from collections import defaultdict
sys.dont_write_bytecode=True
import model
path=Path(__file__).resolve().parents[2]/'Assets/Rail/Resources/Ed301.bytes'
raw=gzip.decompress(path.read_bytes())
assert raw[:4]==b'ED31'
meshes=defaultdict(list);i=4
while raw[i]:
 n=raw[i];name=raw[i+1:i+n+1].decode();i+=n+1
 count,=struct.unpack_from('<i',raw,i);i+=4
 assert 0<count<21845 and name not in meshes
 for _ in range(count):
  col,*v=struct.unpack_from('<I9f',raw,i);i+=40
  a,b,c=v[:3],v[3:6],v[6:]
  assert all(map(math.isfinite,v))
  normal=model.cross(model.sub(b,a),model.sub(c,a))
  assert sum(x*x for x in normal)>1e-22,(name,a,b,c)
  meshes[name].extend([a,b,c])
assert i+1==len(raw)
def near(a,b):assert abs(a-b)<.0001,(a,b)
for name,polys in model.parts.items():
 for window in (False,True):
  expected=[]
  for color,vs in polys:
   if (color==model.glass)!=window:continue
   for j in range(1,len(vs)-1):expected.extend((vs[0],vs[j],vs[j+1]))
  if not expected:continue
  actual=meshes[name+('_glass' if window else '')]
  assert len(expected)==len(actual)
  for x,y in zip(expected,actual):
   for a,b in zip(x,y):near(a,b)
for key,radius in [('M',.525),('P',.4785)]:
 points=meshes[key+'wheel']
 for sign in (-1,1):
  tread=[math.hypot(y,z) for x,y,z in points if .747<sign*x<.876]
  near(max(tread),radius)
  assert max(sign*x for x,y,z in points if math.hypot(y,z)>radius+.005)<.76
  assert any(abs(y+radius)<.00001 and .76<sign*x<.876 for x,y,z in points)
for head in (True,False):
 t='H' if head else 'T';points=meshes[t+'shell']
 near(max(x for x,y,z in points if 1.44<y<1.8 and abs(z)<9),1.761)
 assert any(abs(y-1.398)<.0001 for x,y,z in points)
 for door in [-9.25,5.85 if head else 9.25]:
  assert not any(abs(z-door)<.64 and abs(x)>1.61 and 1.42<y<3.33 for x,y,z in points)
  for j in [-1,1]:
   leaf=[z*j+1.024 for x,y,z in meshes['leaf']]
   assert min(leaf)>.68 and max(leaf)<1.37
near(max(y for x,y,z in meshes['shoe']),0)
for h in (4.91,6.03,6.089,6.15):
 rise=(h-4.571)*.5;span=math.sqrt(1.18**2-rise**2)
 near(math.hypot(rise,span),1.18)
# At right-hand platform doors the trailing cab is flipped 180 degrees.
for code in ('HRTRRH','HRRH'):
 lengths=[22.1 if c=='H' else 22.05875 for c in code];centre=0
 for n,role in enumerate(code):
  if n:
   joint=(lengths[n-1]+lengths[n])/2
   assert 0<=joint-2*11.029<.022
   centre-=joint
  for door in (-9.25,5.85 if role=='H' else 9.25):
   z=centre+(-door if n==len(code)-1 else door)
   assert -185<z-3.69 and z+3.69<18
 print(code,len(code)*4,'axles,',len(code)*2,'platform openings, joints OK')
print('PASS',len(meshes),'parts,',sum(map(len,meshes.values()))//3,'unique triangles,',path.stat().st_size,'packed bytes')
