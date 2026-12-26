from pathlib import Path
import math,sys,struct,json,re,os
import numpy as np
from PIL import Image,ImageDraw,ImageFont
import moderngl as gl
import argparse
ap=argparse.ArgumentParser(description='Optional offscreen verification using the production programmable shaders plus adapter matrices/lights. Not Unity.')
ap.add_argument('--data-dir',type=Path,required=True,help='directory with compiled/, forest.bin, people.bin, weather.bin, cab.bin')
args=ap.parse_args();Q=args.data_dir.resolve();P=Path(__file__).resolve().parents[2];C=Q/'compiled' 
sys.path.insert(0,str(P/'Tools'));from stock_lod import read
ctx=gl.create_standalone_context(backend='egl',require=430)
def unit(v):return v/np.linalg.norm(v)
def f4(x):return np.ascontiguousarray(x,dtype='<f4')
def I(f):return struct.unpack('<i',f.read(4))[0]
def string(f):
 n=shift=0
 while True:
  c=f.read(1)[0];n|=(c&127)<<shift;shift+=7
  if c<128:break
 return f.read(n).decode()
def tex(im,repeat=True):
 im=im.convert('RGB').transpose(Image.Transpose.FLIP_TOP_BOTTOM);x=ctx.texture(im.size,3,im.tobytes());x.build_mipmaps();x.filter=(gl.LINEAR_MIPMAP_LINEAR,gl.LINEAR);x.repeat_x=x.repeat_y=repeat;return x
class Program:
 def __init__(self,name):
  self.name=name;self.p=ctx.program(vertex_shader=(C/(name+'.vert')).read_text(),fragment_shader=(C/(name+'.frag')).read_text())
  self.blocks={}
  for ext in ['vert','frag']:
   j=json.loads((C/(name+'.'+ext+'.json')).read_text())
   for b in j.get('ubos',[]):
    n='_Global' if b['name']=='$Global' else b['name']
    if n in self.blocks:continue
    specs=j['types'][b['type']]['members'];size=self.p[n].size
    self.blocks[n]=(ctx.buffer(reserve=size),specs,bytearray(size))
 def uniforms(self,fields):
  for n,(b,members,values) in self.blocks.items():
   for m in members:
    k=m['name']
    if k not in fields:continue
    v=fields[k]
    if m['type']=='mat4':v=np.asarray(v).T
    raw=f4(np.asarray(v).ravel()).tobytes();off=m['offset'];values[off:off+len(raw)]=raw
   b.write(values);b.bind_to_uniform_block(self.p[n].binding)
 def texture(self,token,t):
  name=next(k for k in self.p if 'Combined'+token in k);self.p[name].value=0;t.use(0)
 def mesh(self,attributes,tri):
  attrs={k:v for k,v in attributes.items() if k in self.p};buffers=[]
  for k,v in attrs.items():buffers.append((ctx.buffer(f4(v).tobytes()),str(v.shape[1])+'f',k))
  ib=ctx.buffer(np.ascontiguousarray(tri,dtype='i4').tobytes())
  return ctx.vertex_array(self.p,buffers,ib,index_element_size=4)
sky,world,exterior,window=[Program(n) for n in ('Afternoon','Corridor','FieldRain','WindRain')]
noise=tex(Image.open(P/'Assets/Rail/Resources/CloudGrain.png'))
grain=tex(Image.open(P/'Assets/Rail/Resources/SurfaceGrain.png'))
fp=(Q/'forest.bin').open('rb');ps=[];ns=[];cs=[];tris=[];base=0
for i in range(I(fp)):
 nv,ni=I(fp),I(fp);a=np.frombuffer(fp.read(nv*28),np.dtype([('p','<f4',(3,)),('n','<f4',(3,)),('c','u1',(4,))]));t=np.frombuffer(fp.read(ni*4),'<i4')
 ps.append(a['p']);ns.append(a['n']);cs.append(a['c']/255);tris.append(t+base);base+=nv
labs=[]
for i in range(I(fp)):
 label=string(fp);size=struct.unpack('<f',fp.read(4))[0];o,x,y=np.frombuffer(fp.read(36),'<f4').reshape(3,3);labs.append((label,size,o,x,y))
frames=np.frombuffer(fp.read(),'<f4').reshape(-1,4,3);assert len(frames)==1601
def pose(s):
 f=np.clip((s-1250)*4,0,len(frames)-1);i=min(int(f),len(frames)-2);q=frames[i]*(1-(f-i))+frames[i+1]*(f-i);q[1:]/=np.linalg.norm(q[1:],axis=-1,keepdims=True);return q
def point(s,x,y,z=0):
 o,r,u,v=pose(s);return o+r*x+u*y+v*z
worldV=world.mesh(dict(v_position=np.vstack(ps),v_normal=np.vstack(ns),v_paint=np.vstack(cs)),np.concatenate(tris))
cube=np.array([[a,b,c] for a in [-1,1] for b in [-1,1] for c in [-1,1]],'f')
ct=np.array([[0,1,3],[0,3,2],[4,6,7],[4,7,5],[0,4,5],[0,5,1],[2,3,7],[2,7,6],[0,2,6],[0,6,4],[1,5,7],[1,7,3]],'i')
skyV=sky.mesh(dict(position=cube),ct)
count=192;uv=np.tile([[0,0],[0,1],[1,1],[1,0]],(count,1));marker=np.column_stack([np.repeat(np.arange(count),4),np.zeros(count*4)])
ix=(np.arange(count)[:,None]*4+np.array([0,1,2,0,2,3])[None,:]).ravel()
rainV=exterior.mesh(dict(x_uv=uv,x_id=marker),ix)
# Standard moving-stock Lit materials use a small offline light adapter, not Unity Lit.
stockProg=ctx.program(vertex_shader="""#version 430
uniform mat4 vp;in vec3 p;in vec3 n;in vec2 uv;out vec2 st;out vec3 normal;out vec3 wp;
void main(){wp=p;normal=n;st=uv;gl_Position=vp*vec4(p,1);}""",fragment_shader="""#version 430
uniform sampler2D skin;uniform vec3 sun,light,ambient,ground,fog,eye;uniform vec2 frange;uniform float emission,opacity;
in vec2 st;in vec3 normal;in vec3 wp;out vec4 col;
void main(){vec3 rgb=pow(texture(skin,st).rgb,vec3(2.2));vec3 n=normalize(normal);
vec3 result=rgb*(mix(ground,ambient,.5+.5*n.y)+light*max(0,dot(n,sun))+emission);
float f=clamp((distance(wp,eye)-frange.x)/(frange.y-frange.x),0,1);col=vec4(mix(result,fog,f),opacity);}""")
base=P/'Assets/Rail/Stock/Resources/RollingStock'
atlas={k:tex(Image.open(base/f),False) for k,f in [('Enamel','Enamel.png'),('Passenger','body_color.png')]};atlas['Steel']=atlas['Enamel']
for n,c in [('Glass',(91,123,136)),('Lamp',(255,236,177)),('RubyLight',(228,43,33)),('DoorLensR',(243,58,40)),('DoorLensL',(84,20,19)),('Plate',(144,151,145))]:atlas[n]=tex(Image.new('RGB',(1,1),c),False)
for n in ('Walker','Hiker','Senior'):atlas[n]=tex(Image.open(P/('Assets/Rail/World/Resources/People/'+n+'.png')),False)
stock=[]
def batch(p,n,uv,key,t,em=0,opacity=1):
 a=ctx.buffer(f4(np.column_stack([p,n,uv])).tobytes());ib=ctx.buffer(np.ascontiguousarray(t,'i4').tobytes());vao=ctx.vertex_array(stockProg,[(a,'3f 3f 2f','p','n','uv')],ib,index_element_size=4);stock.append((vao,key,em,opacity))
for i in range(5):
 loco=i==0;s=1500.4 if loco else 1500.4-11-27.1*(i-.5);hh=6.765 if loco else 9.5;fr,ba=pose(s+hh),pose(s-hh)
 vForward=unit(fr[0]-ba[0]);vRight=unit(np.cross(fr[2]+ba[2],vForward));vUp=np.cross(vForward,vRight);body=np.vstack([.5*(fr[0]+ba[0]),vRight,vUp,vForward]);pivots=[fr,pose(s),ba] if loco else [fr,ba]
 for n,v,gs in read(base/(('EP20' if loco else 'Coach')+'Mid.railmesh')):
  pos=v[:,:3].copy();norm=v[:,3:6].copy()
  if n=='Body' or n.startswith('Door'):
   q=body
   if n in ('DoorRF','DoorRR'):pos[:,0]+=.24;pos[:,2]+=1.075 if n=='DoorRR' else -1.075
  elif n in ('Front','Centre','Rear'):q={'Front':fr,'Centre':pose(s),'Rear':ba}[n]
  else:
   k=int(n[4:]);q=pivots[k//2];rad=.625 if loco else .46;ang=1500.4/rad;co,si=math.cos(ang),math.sin(ang)
   rot=np.array([[1,0,0],[0,co,si],[0,-si,co]],'f');pos=pos@rot;norm=norm@rot;pos[:,1]+=rad;pos[:,2]+=(1 if k%2==0 else -1)*(1.45 if loco else 1.25)
  wx=q[0]+pos@q[1:];wn=norm@q[1:]
  for key,t in gs:batch(wx,wn,v[:,6:],key,t,3 if key=='Lamp' and loco else 1.1 if key in ['RubyLight','Lamp','DoorLensR'] else 0,.49 if key=='Glass' else 1)
ph=(Q/'people.bin').open('rb')
for sn in range(I(ph)):
 centre,travel,tick=struct.unpack('<ffi',ph.read(12))
 for j in range(I(ph)):
  name=string(ph);nv,ni=I(ph),I(ph);v=np.frombuffer(ph.read(nv*32),'<f4').reshape(nv,8);t=np.frombuffer(ph.read(ni*4),'<i4')
  if sn==1:batch(v[:,:3],v[:,3:6],v[:,6:],name,t)
stock.sort(key=lambda t:t[3]<.9)
# Real C# profiles, weather-controller uniforms and both photos of the physical film map.
f=(Q/'weather.bin').open('rb');states=[]
for i in range(3):
 vals=np.frombuffer(f.read(47*4),'<f4');assert len(vals)==47
 d={k:vals[a:b] for k,(a,b) in {'_NLAtmo':(0,4),'_NLWet':(4,8),'_NLHeadOrigin':(8,12),'_NLHeadDir':(12,16),'_NLStationLamp0':(16,20),'_NLStationLamp1':(20,24),'_NLStationLamp2':(24,28),'fog':(28,31),'ambient':(31,34),'ground':(34,37),'sunTint':(37,40),'sunDir':(40,43)}.items()}
 d['sunTint']=d['sunTint']*vals[44];d['frange']=vals[45:47];states.append(d)
before=np.frombuffer(f.read(384),'u1').reshape(12,32).copy();after=np.frombuffer(f.read(384),'u1').reshape(12,32).copy()
def field(d,eye,vp,obj):
 a=dict(d,eye=eye,worldToClip=vp,objectToWorld=obj,_Time=(.15,3,6,9),strength=1,_SunDir=d['sunDir'],
   movieFog=(*d['fog'],d['frange'][0]),movieAmbient=(*d['ambient'],d['frange'][1]),movieGround=(*d['ground'],0))
 f=pose(1500.4);s=pose(1500);a.update(_NLRainEye=(*eye,d['_NLWet'][3]),_Car=f[0],_Forward=f[3],_Right=f[1],_Up=f[2],_Station=(*s[0],3),_StationRight=s[1],_StationDir=s[3],_StationUp=s[2]);return a
def cam(eye,target,angle,ratio):
 fw=unit(target-eye);right=unit(np.cross([0,1,0],fw));up=unit(np.cross(fw,right))
 V=np.eye(4);V[:3,:3]=np.vstack([right,up,-fw]);V[:3,3]=-V[:3,:3]@eye
 q=1/math.tan(math.radians(angle)/2);n=.035;z=1550;M=np.array([[q/ratio,0,0,0],[0,q,0,0],[0,0,-(z+n)/(z-n),-2*z*n/(z-n)],[0,0,-1,0]])
 return M@V
def maptex(arr):
 t=ctx.texture((32,12),1,arr.tobytes());t.filter=(gl.LINEAR,gl.LINEAR);t.repeat_x=t.repeat_y=False;return t
# Exact generated cabin, arm and blade geometry snapshots. The standard-Lit
# cabin material response below is an external approximation; glass uses HLSL.
cp=ctx.program(vertex_shader="""#version 430
uniform mat4 vp;in vec3 p;in vec3 n;in vec3 tint;in vec3 glow;out vec3 c;out vec3 e;out vec3 norm;out vec3 wp;void main(){wp=p;c=tint;e=glow;norm=n;gl_Position=vp*vec4(p,1);}""",
fragment_shader="""#version 430
uniform vec3 sun,light,ambient,ground,lamp;in vec3 c;in vec3 e;in vec3 norm;in vec3 wp;out vec4 col;
void main(){vec3 n=norm*inversesqrt(max(1.e-7,dot(norm,norm))),d=lamp-wp;float r=dot(d,d);float fill=.40*max(0,dot(n,normalize(d)))*clamp(1-r/5.5,0,1);
col=vec4(pow(clamp(c,0,1),vec3(2.2))*(mix(ground,ambient,.5+.5*n.y)+light*max(0,dot(n,sun))*.45+vec3(1,.72,.44)*fill)+e,1);}""")
textp=ctx.program(vertex_shader="""#version 430
uniform mat4 vp;in vec3 p;in vec2 uv;out vec2 st;void main(){st=uv;gl_Position=vp*vec4(p,1);}""",
fragment_shader="""#version 430
uniform sampler2D letters;in vec2 st;out vec4 col;void main(){vec4 c=texture(letters,st);if(c.a<.14)discard;col=vec4(pow(c.rgb,vec3(2.2)),c.a);}""")
textV=[]
cabV=[];cabfile=(Q/'cab.bin').open('rb');cabF=pose(1500.4);cabOrigin=point(1500.4,.75,3.59,9.35)
for stage in range(2):
 cols=[];idx=[];offset=0
 for o in range(I(cabfile)):
  label=string(cabfile);count=I(cabfile);v=np.frombuffer(cabfile.read(count*24),'<f4').reshape(-1,6)
  wx=cabOrigin+v[:,:3]@cabF[1:];wn=v[:,3:]@cabF[1:]
  for j in range(I(cabfile)):
   tint=np.frombuffer(cabfile.read(12),'<f4');emit=np.frombuffer(cabfile.read(12),'<f4');ni=I(cabfile);ids=np.frombuffer(cabfile.read(ni*4),'<i4')
   used,remap=np.unique(ids,return_inverse=True)
   cols.append(np.column_stack([wx[used],wn[used],np.tile(tint,(len(used),1)),np.tile(emit,(len(used),1))]));idx.append(remap+offset);offset+=len(used)
 txts=[]
 for _ in range(I(cabfile)):
  text=string(cabfile);anchor=I(cabfile);color=np.frombuffer(cabfile.read(12),'<f4');o,x,y=np.frombuffer(cabfile.read(36),'<f4').reshape(3,3)
  if not text or np.linalg.norm(x)<.001:continue
  W=int(max(48,min(768,round(np.linalg.norm(x)/np.linalg.norm(y)*100))));H=100
  im=Image.new('RGBA',(W,H),(0,0,0,0));dr=ImageDraw.Draw(im);sz=68;fnt=ImageFont.truetype(str(P/'Assets/Rail/Resources/PTS.ttf'),sz)
  while dr.textlength(text,font=fnt)>W*.98 and sz>11:sz-=1;fnt=ImageFont.truetype(str(P/'Assets/Rail/Resources/PTS.ttf'),sz)
  a=['mm','rm','lm'][anchor];tx=W/2 if anchor==0 else W if anchor==1 else 0
  dr.text((tx,H/2),text,font=fnt,anchor=a,fill=tuple(np.uint8(np.clip(color,0,1)*255))+(255,))
  t=ctx.texture((W,H),4,im.transpose(Image.Transpose.FLIP_TOP_BOTTOM).tobytes());t.build_mipmaps();t.filter=(gl.LINEAR_MIPMAP_LINEAR,gl.LINEAR)
  v=cabOrigin+np.array([o-x-y,o-x+y,o+x+y,o+x-y])@cabF[1:];arr=f4(np.column_stack([v,[[0,0],[0,1],[1,1],[1,0]]]))
  vao=ctx.vertex_array(textp,[(ctx.buffer(arr.tobytes()),'3f 2f','p','uv')],ctx.buffer(np.array([0,1,2,0,2,3],'i4').tobytes()),index_element_size=4);txts.append((vao,t))
 textV.append(txts)
 cabV.append(ctx.vertex_array(cp,[(ctx.buffer(f4(np.vstack(cols)).tobytes()),'3f 3f 3f 3f','p','n','tint','glow')],ctx.buffer(np.concatenate(idx).astype('i4').tobytes()),index_element_size=4))
def frame(state,w,h,interior=False,mask=None,stage=0,head=True,onlyWorld=False,wetness=None,stationPower=None,streaks=True):
 d={k:np.array(v).copy() for k,v in states[state].items()};d['_NLWet'][3]=7.1
 if not head:d['_NLWet'][2]=0
 if wetness is not None:d['_NLWet'][0]=wetness
 if stationPower is not None:d['_NLWet'][1]=stationPower
 rb=ctx.texture((w,h),4,dtype='f2');z=ctx.depth_renderbuffer((w,h));fb=ctx.framebuffer([rb],z);fb.use();fb.clear(.02,.03,.05,1,depth=1);ctx.disable(gl.CULL_FACE|gl.BLEND|gl.DEPTH_TEST)
 if not interior:eye=point(1519,5.1,3.4);target=point(1480,.9,2.57);fov=58
 else:
  pp=pose(1500.4);eye=point(1500.4,.75,3.59,9.35);target=eye+pp[3]*22-pp[2]*3.05-pp[1]*2;fov=55
 vp=cam(eye,target,fov,w/h);ident=np.eye(4);skyobj=np.eye(4);skyobj[:3,:3]*=700;skyobj[:3,3]=eye
 fd=field(d,eye,vp,ident);sky.uniforms(field(d,eye,vp,skyobj));sky.texture('_Noise',noise);skyV.render()
 ctx.enable(gl.DEPTH_TEST);ctx.depth_func='<=';world.uniforms(fd);world.texture('_Grain',grain);worldV.render()
 if not interior and not onlyWorld:
  stockProg['vp'].write(f4(vp.T).tobytes())
  for k,v in [('sun',d['sunDir']),('light',d['sunTint']),('ambient',d['ambient']),('ground',d['ground']),('fog',d['fog']),('eye',eye),('frange',d['frange'])]:stockProg[k].value=tuple(v)
  stockProg['skin'].value=0
  for vao,key,em,op in stock:
   if op<.9:ctx.enable(gl.BLEND);ctx.blend_func=gl.SRC_ALPHA,gl.ONE_MINUS_SRC_ALPHA
   atlas[key].use(0);stockProg['emission'].value=em if head or key!='Lamp' else 0;stockProg['opacity'].value=op;vao.render()
 ctx.enable(gl.BLEND);ctx.blend_func=gl.SRC_ALPHA,gl.ONE_MINUS_SRC_ALPHA
 if state==2 and not onlyWorld and streaks:exterior.uniforms(fd);rainV.render()
 if interior and not onlyWorld:
  ctx.disable(gl.BLEND);cp['vp'].write(f4(vp.T).tobytes())
  lamp=cabOrigin+np.array([-.72,.36,-.12])@cabF[1:]
  for k,v in [('sun',d['sunDir']),('light',d['sunTint']),('ambient',d['ambient']),('ground',d['ground']),('lamp',lamp)]:cp[k].value=tuple(v)
  cabV[stage].render();ctx.enable(gl.BLEND);textp['vp'].write(f4(vp.T).tobytes());textp['letters'].value=0
  for vao,t in textV[stage]:t.use(0);vao.render()
 if mask is not None:
  f=pose(1500.4);points=[];uv=[];sides=[];inds=[];sn=-math.sin(math.radians(19));co=math.cos(math.radians(19))
  for i in range(2):
   for j in range(4):
    x=1 if j>=2 else 0;y=1 if j in (1,2) else 0;loc=np.array([-.75+(-.666 if i==0 else .666)+(x*2-1)*.62,-.228+co*.529*y-sn*.012,1.236+sn*.529*y+co*.012])
    points.append(eye+loc@f[1:]);uv.append([x,y]);sides.append([i,0])
   inds.extend([4*i,4*i+1,4*i+2,4*i,4*i+2,4*i+3])
  vv=window.mesh(dict(p=np.array(points),uv=np.array(uv),id=np.array(sides)),inds);mt=maptex(mask);window.uniforms(fd);window.texture('_Map',mt);vv.render();mt.release()
 raw=np.frombuffer(fb.read(components=3,dtype='f4'),'<f4').reshape(h,w,3)[::-1].copy();fb.release();rb.release();z.release()
 # Fixed display transfer on every state; no per-image exposure correction.
 raw=np.maximum(raw,0);lin=np.clip(raw/(.83+.58*raw),0,1);srgb=np.where(lin<.00313,12.92*lin,1.055*np.power(lin,1/2.4)-.055)
 return Image.fromarray(np.uint8(srgb*255)),raw
day,dv=frame(0,850,450);dusk,sv=frame(1,850,450);night,nv=frame(2,850,450);off,ov=frame(2,850,450,head=False)
wet,wb=frame(2,730,310,True,before);wiped,wa=frame(2,730,310,True,after,1);none,wd=frame(2,730,310,True,np.zeros_like(after));_,wd1=frame(2,730,310,True,np.zeros_like(after),1)
_,landOn=frame(2,400,240,interior=True,onlyWorld=True);_,landOff=frame(2,400,240,interior=True,head=False,onlyWorld=True);print("terrain-only lamp differential:",np.abs(landOn-landOff).mean());assert np.abs(landOn-landOff).max()>.02
_,plights=frame(2,400,240,onlyWorld=True);_,pdark=frame(2,400,240,onlyWorld=True,stationPower=0)
_,pDry=frame(2,400,240,onlyWorld=True,wetness=0);_,noStreaks=frame(2,850,450,streaks=False)
mask=lambda a,b:float(np.abs(a-b).mean())
stationEffect=mask(plights,pdark);surfaceEffect=mask(plights,pDry);streakPixels=int((np.max(np.abs(nv-noStreaks),axis=2)>.0005).sum())
print('station lights / wet surface differential:',stationEffect,surfaceEffect,'night rain pixels:',streakPixels)
assert stationEffect>.0004 and surfaceEffect>.0002 and streakPixels>35
print('renderer',ctx.info['GL_RENDERER'],'day/dusk/night means',*[round(float(x.mean()),4) for x in (dv,sv,nv)],'headlight differential',float(np.abs(nv-ov).mean()))
deltaWet=np.abs(wb-wd).mean(axis=2);deltaWipe=np.abs(wa-wd1).mean(axis=2);print('wet/wiped affected pixels',int((deltaWet>.003).sum()),int((deltaWipe>.003).sum()),'L1',deltaWet.mean(),deltaWipe.mean())
assert dv.mean()>sv.mean()>nv.mean()>0 and np.abs(nv-ov).mean()>.0001
assert (deltaWet>.003).sum()>1500 and deltaWipe.mean()<deltaWet.mean()*.85
fontdir=P/'Assets/Rail/Resources';font=lambda s,b=False:ImageFont.truetype(str(fontdir/('Russo.ttf' if b else 'PTS.ttf')),s)
out=Image.new('RGB',(1500,1004),(14,29,39));dr=ImageDraw.Draw(out)
dr.text((27,17),'ПОГОДА НА СЕВЕРНОЙ ЛИНИИ',font=font(43,True),fill=(234,241,226));dr.text((1470,42),'ТЕХНИЧЕСКИЙ ВИД  /  0.2.6',font=font(19,True),fill=(139,190,181),anchor='rm')
dr.text((28,87),'Лесная Поляна     ·     один ракурс, три сочетания неба и света',font=font(23),fill=(239,195,112))
for i,(im,txt) in enumerate([(day,'Ясный день'),(dusk,'Пасмурный вечер'),(night,'Дождливая ночь')]):
 x=25+i*488;out.paste(im.resize((474,274),Image.Resampling.LANCZOS),(x,145));dr.text((x,438),txt,font=font(26,True),fill=(229,236,230))
dr.text((27,512),'ДОЖДЬ НА ЛОБОВОМ СТЕКЛЕ',font=font(29,True),fill=(233,240,226))
for i,(im,txt) in enumerate([(wet,'До включения щёток'),(wiped,'После прохода щётки')]):
 x=25+i*734;out.paste(im.resize((714,304),Image.Resampling.LANCZOS),(x,572));dr.text((x,892),txt,font=font(24,True),fill=(232,237,229))
dr.text((26,950),'Геометрия, карта стекла и погодные шейдеры проекта; внешний программный рендер OpenGL, не кадр Unity или Android.',font=font(20),fill=(156,185,194))
out.save(Q/'Northline-0.2.6-Weather.jpg',quality=92,optimize=True)

metrics={"renderer":ctx.info["GL_RENDERER"],"night_day_mean_linear":[float(dv.mean()),float(sv.mean()),float(nv.mean())],
 "terrain_headlight_l1":mask(landOn,landOff),"station_lights_l1":stationEffect,"wet_surface_l1":surfaceEffect,"visible_rain_pixels":streakPixels,
 "glass_deposition_l1":float(deltaWet.mean()),"glass_post_wipe_l1":float(deltaWipe.mean()),"comparison":"same camera, geometry, material inputs and fixed display transform; software EGL/OpenGL and a URP API adapter, not Unity"}
(Q/'weather-observations.json').write_text(json.dumps(metrics,indent=2))
