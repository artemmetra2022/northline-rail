"""Metadata for one side of the A/B proof. Does not modify images."""
import argparse,hashlib,struct,json
from pathlib import Path
def sha(f):
 h=hashlib.sha256()
 with f.open('rb') as r:
  for b in iter(lambda:r.read(1048576),b''):h.update(b)
 return h.hexdigest()
def str0(f):
 n=shift=0
 while True:
  c=f.read(1)[0];n|=(c&127)<<shift;shift+=7
  if c<128:break
 return f.read(n).decode()
def header(path):
 with path.open('rb') as f:
  assert struct.unpack('<I',f.read(4))[0]==0x394C4E43
  name=str0(f);cam=struct.unpack('<8f',f.read(32));light=struct.unpack('<27f',f.read(108))
  state={str0(f):struct.unpack('<4f',f.read(16)) for i in range(struct.unpack('<I',f.read(4))[0])}
  weather={k:v for k,v in state.items() if k.startswith(('_NLAtmo','_NLWet','_NLRain','_NLHead','_NLStationLamp'))}
  return name,cam,light,weather
def stats(path):
 with path.open('rb') as f:
  def I():return struct.unpack('<I',f.read(4))[0]
  def S():return str0(f)
  assert I()==0x394C4E43;S();f.seek(32+108,1)
  for _ in range(I()):S();f.seek(16,1)
  objects=I();tri=0;named={};surfaces={}
  for _ in range(objects):
   title,mesh,mat,shader=S(),S(),S(),S();f.seek(2+32,1)
   for _ in range(I()):S();f.seek(16,1)
   for _ in range(I()):S();f.seek(4,1)
   for _ in range(I()):
    k,v=S(),S()
    if v:surfaces[k]=v
   nv,ni=I(),I();assert ni%3==0;tri+=ni//3;named[mesh]=named.get(mesh,0)+ni//3
   f.seek(nv*44+ni*4,1)
  for _ in range(I()):S();f.seek(4+16+36,1)
  batches=I();plants=plant_tri=cast=0
  for _ in range(batches):
   shader,tex=S(),S();shadow=I();nv,ni=I(),I();f.seek(nv*44+ni*4,1)
   count=I();plants+=count;plant_tri+=count*ni//3;cast+=count if shadow else 0;f.seek(count*64,1)
  assert not f.read(1)
 return dict(active_render_meshes=objects,static_triangles=tri,mesh_triangles_by_name=named,material_textures=surfaces,plant_batches=batches,instanced_plants=plants,plant_triangles=plant_tri,casting_plants=cast)

p=argparse.ArgumentParser()
p.add_argument('data',type=Path);p.add_argument('output',type=Path)
a=p.parse_args()
data=[]
for f in sorted(a.data.glob('*.bin')):
 im=f.with_suffix('.jpg')
 if not im.exists():continue
 name,cam,light,weather=header(f)
 data.append(dict(scene=name,camera=cam,lighting=light,weather=weather,dump_sha256=sha(f),image_sha256=sha(im),**stats(f)))
a.output.write_text(json.dumps(data,ensure_ascii=False,indent=2))
print('Metadata frames:',len(data))

