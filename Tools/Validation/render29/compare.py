"""A/B contact proofs: same captured camera, weather/light inputs, and offline renderer.
No image manipulation besides compositing labels and resizing the contact sheet.
"""
import argparse,hashlib,struct,json
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
p=argparse.ArgumentParser()
p.add_argument('project',type=Path);p.add_argument('before',type=Path);p.add_argument('after',type=Path);p.add_argument('output',type=Path)
p.add_argument('--baseline-zip',type=Path,required=True)
a=p.parse_args()
a.output.mkdir(exist_ok=True,parents=True)
F=a.project/'Assets/Rail/Resources';bold=lambda x: ImageFont.truetype(str(F/'Russo.ttf'),x);plain=lambda x: ImageFont.truetype(str(F/'PTS.ttf'),x)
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
cases={
 '01-sosnovaya':('01  СОСНОВАЯ','День · общий вид платформы и пути'),
 '02-polyana':('02  ЛЕСНАЯ ПОЛЯНА','Сумерки · укрытия, свет и лес'),
 '03-forest':('03  ЛЕСНОЙ ПЕРЕГОН','Дождь · древесный полог, мокрый путь, дальние планы'),
 '04-lake':('04  ОЗЁРНЫЙ БЕРЕГ','День · береговая линия и рельеф'),
 '05-shore':('05  ПРИБРЕЖНЫЙ УЧАСТОК','День · прибрежная кромка'),
 '06-forest-detail':('06  ЛЕСНАЯ КРОМКА','День · обочина и балласт крупно'),
 '07-station-detail':('07  СОСНОВАЯ','День · детали платформы и фасада')}
manifest={'method':'External OpenGL/Mesa, C# active scene geometry, matching captured camera/light, shipped HLSL translated with external URP adapter; not Unity/Android. Synthetic PerlinNoise from existing geometry harness. Approximate glyphs, directional shadow mapping, color/post; not performance measurement.','baseline_zip_sha256':sha(a.baseline_zip),'cases':[]}
pairs=[]
for key,(title,desc) in cases.items():
 bf=a.before/(key+'.bin');af=a.after/(key+'.bin');before=Image.open(a.before/(key+'.jpg'));after=Image.open(a.after/(key+'.jpg'))
 h0,h1=header(bf),header(af)
 assert h0==h1,('camera/weather/light mismatch',key,h0,h1)
 assert before.size==after.size
 w,h=before.size;W=2*w+72;H=h+205
 out=Image.new('RGB',(W,H),(16,30,38));d=ImageDraw.Draw(out)
 d.text((24,12),title,font=bold(39),fill=(234,244,238));d.text((24,59),desc,font=plain(27),fill=(168,196,192))
 d.text((W-24,28),'СЕВЕРНАЯ ЛИНИЯ  /  ASTRA ULTRA',font=bold(24),anchor='ra',fill=(155,196,183))
 x0=24;x1=w+48;y=125
 for x,label,im in [(x0,'ДО  ·  0.2.8',before),(x1,'ПОСЛЕ  ·  0.2.9',after)]:
  d.text((x,91),label,font=bold(23),fill=(242,211,148));out.paste(im,(x,y))
 d.text((24,y+h+14),'Один ракурс, состояние и свет · C# меши, материалы и LOD · внешний технический рендер OpenGL, НЕ UNITY / ANDROID.',font=plain(26),fill=(228,238,238))
 d.text((24,y+h+47),'Тени и экспозиция — адаптер Mesa; рельеф использует детерминированный заменитель PerlinNoise. Не замер FPS.',font=plain(20),fill=(151,183,183))
 path=a.output/(key+'-AB.jpg');out.save(path,quality=95,subsampling=0)
 manifest['cases'].append(dict(scene=key,camera=h0[1],lighting=h0[2],weather=h0[3],before_dump_sha256=sha(bf),after_dump_sha256=sha(af),before_jpg_sha256=sha(a.before/(key+'.jpg')),after_jpg_sha256=sha(a.after/(key+'.jpg')),pair_sha256=sha(path),before_stats=stats(bf),after_stats=stats(af)))
 pairs.append(out)
W=1536;scale=W/pairs[0].width;H=round(pairs[0].height*scale);overview=Image.new('RGB',(W,H*len(pairs)),(16,30,38))
for i,im in enumerate(pairs):overview.paste(im.resize((W,H),Image.Resampling.LANCZOS),(0,i*H))
overview.save(a.output/'Northline-0.2.9-AB.jpg',quality=93,subsampling=0)
manifest['overview_sha256']=sha(a.output/'Northline-0.2.9-AB.jpg')
(a.output/'render29-manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2))
print('PASS: 7 identical camera/lighting headers, paired images and SHA-256 manifest.')

