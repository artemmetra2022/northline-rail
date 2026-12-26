from pathlib import Path
import math,sys,struct,json,re,os
import numpy as np
from PIL import Image,ImageDraw,ImageFont
import moderngl as gl
import argparse
ap=argparse.ArgumentParser(description='Render actual dispatch snapshots with the project terrain/sky HLSL and external stock lighting. Not Unity.')
ap.add_argument('--data-dir',type=Path,required=True,help='directory with compiled/ and meet.bin')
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
sky,world=[Program(n) for n in ('Afternoon','Corridor')]
noise=tex(Image.open(P/'Assets/Rail/Resources/CloudGrain.png'));grain=tex(Image.open(P/'Assets/Rail/Resources/SurfaceGrain.png'))
cube=np.array([[a,b,c] for a in [-1,1] for b in [-1,1] for c in [-1,1]],'f')
ct=np.array([[0,1,3],[0,3,2],[4,6,7],[4,7,5],[0,4,5],[0,5,1],[2,3,7],[2,7,6],[0,2,6],[0,6,4],[1,5,7],[1,7,3]],'i')
skyV=sky.mesh(dict(position=cube),ct)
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
def cam(eye,target,angle,ratio):
 fw=unit(target-eye);right=unit(np.cross([0,1,0],fw));up=unit(np.cross(fw,right))
 V=np.eye(4);V[:3,:3]=np.vstack([right,up,-fw]);V[:3,3]=-V[:3,:3]@eye
 q=1/math.tan(math.radians(angle)/2);n=.035;z=1550;M=np.array([[q/ratio,0,0,0],[0,q,0,0],[0,0,-(z+n)/(z-n),-2*z*n/(z-n)],[0,0,-1,0]])
 return M@V
fontdir=P/'Assets/Rail/Resources';font=lambda s,b=False:ImageFont.truetype(str(fontdir/('Russo.ttf' if b else 'PTS.ttf')),s)
atlas.update({n:tex(Image.new('RGB',(1,1),c),False) for n,c in [('Clear',(69,244,125)),('Caution',(255,195,65)),('Stop',(253,44,32))]})
labelsProg=ctx.program(vertex_shader="""#version 430
uniform mat4 vp;in vec3 p;in vec2 uv;out vec2 st;void main(){st=uv;gl_Position=vp*vec4(p,1);}""",
fragment_shader="""#version 430
uniform sampler2D face;in vec2 st;out vec4 col;void main(){vec4 c=texture(face,st);if(c.a<.45)discard;col=vec4(pow(c.rgb,vec3(2.2)),1);}""")
source={}
def loadpart(key,part):
 if key not in source:source[key]={n:(v,g) for n,v,g in read(base/(key+'.railmesh'))}
 return source[key][part]
def F(f,n):return np.frombuffer(f.read(n*4),'<f4').copy()
file=(Q/'meet.bin').open('rb');assert I(file)==0x374D444E and I(file)==4
scenes=[]
for z in range(4):
 tag=string(file);elapsed,us,uskm,aiarc,ai,tail,aikm=F(file,7);red=ord(file.read(1));et,wt=I(file),I(file);wait=F(file,1)[0];originalEye=F(file,3);oppOrigin=F(file,4);oppDir=F(file,4)
 start,end=I(file),I(file);frames=F(file,(end-start+1)*12).reshape(-1,4,3)
 ps=[];ns=[];colors=[];inds=[];nverts=0;stock.clear();nobj=I(file)
 for n in range(nobj):
  title=string(file);mat=string(file);nv,ni=I(file),I(file);a=np.frombuffer(file.read(nv*28),np.dtype([('p','<f4',(3,)),('n','<f4',(3,)),('c','u1',(4,))]));t=np.frombuffer(file.read(ni*4),'<i4')
  if mat in ['Clear','Caution','Stop'] and title=='Lens':batch(a['p'],a['n'],np.zeros((nv,2)),mat,t,2.4);continue
  if len(t)==0:continue
  ps.append(a['p']);ns.append(a['n']);colors.append(a['c']/255);inds.append(t+nverts);nverts+=nv
 worldV=world.mesh(dict(v_position=np.vstack(ps),v_normal=np.vstack(ns),v_paint=np.vstack(colors)),np.concatenate(inds))
 parts=I(file);trafficParts=0
 for n in range(parts):
  key=string(file);part=string(file);op=ord(file.read(1));v,gs=loadpart(key,part);q=F(file,12).reshape(4,3);wx=q[0]+v[:,:3]@q[1:];wn=v[:,3:6]@q[1:]
  trafficParts+=op
  for mat,t in gs:batch(wx,wn,v[:,6:],mat,t,2.7 if mat=='Lamp' and key.startswith('EP20') else .95 if mat in ['Lamp','RubyLight','DoorLensR'] else 0,.50 if mat=='Glass' else 1)
 stock.sort(key=lambda t:t[3]<.9);board=[]
 for n in range(I(file)):
  name=string(file);size=F(file,1)[0];q=F(file,12).reshape(4,3)
  if 'БЕРЕГОВОЙ' in name:cw,ch=3.92,.47
  elif len(name)<4:cw,ch=.85,.58
  else:continue
  im=Image.new('RGBA',(480,max(48,round(480*ch/cw))),(0,0,0,0));dr=ImageDraw.Draw(im);sz=int(im.height*.80);ft=font(sz,True)
  while dr.textlength(name,font=ft)>im.width*.94:sz-=1;ft=font(sz,True)
  dr.text((im.width/2,im.height/2),name,font=ft,anchor='mm',fill=(244,244,219,255))
  q0=q[0];r=q[1]*cw/2;u=q[2]*ch/2;v=np.array([q0-r-u,q0-r+u,q0+r+u,q0+r-u])
  tv=ctx.texture(im.size,4,im.transpose(Image.Transpose.FLIP_TOP_BOTTOM).tobytes());tv.build_mipmaps();tv.filter=(gl.LINEAR_MIPMAP_LINEAR,gl.LINEAR)
  vv=ctx.vertex_array(labelsProg,[(ctx.buffer(f4(np.column_stack([v,[[0,0],[0,1],[1,1],[1,0]]])).tobytes()),'3f 2f','p','uv')],ctx.buffer(np.array([0,1,2,0,2,3],'i4').tobytes()),index_element_size=4);board.append((vv,tv))
 def pose(s):
  j=np.clip(s-start,0,end-start);ix=min(int(j),len(frames)-2);q=frames[ix]*(1-(j-ix))+frames[ix+1]*(j-ix);return q
 def point(s,x,y):
  o,r,u,v=pose(s);return o+r*x+u*y
 # Camera viewpoints are technical outside views, geometry and time come from the captured runtime.
 if tag=='hold':eye=point(us-36,-10,15);target=point(us+25,3,2.25);angle=52
 elif tag=='points':eye=point(tail+35,24,28);target=point(ai+25,5.0,2);angle=50
 elif tag=='passing':eye=point(us+31,-4.8,6.70);target=point(us-13,3.70,2.6);angle=53
 else:eye=point(ai-35,-28,31);target=point(ai+6,3.0,1.8);angle=53
 def draw(w=940,h=490):
  rb=ctx.texture((w,h),4,dtype='f2');z=ctx.depth_renderbuffer((w,h));fb=ctx.framebuffer([rb],z);fb.use();fb.clear(.04,.06,.10,1,depth=1);ctx.disable(gl.CULL_FACE|gl.BLEND|gl.DEPTH_TEST)
  vp=cam(eye,target,angle,w/h);origin=point(us+10.55,0,3.8);headDir=pose(us+10.55)[3]-.041*pose(us+10.55)[2];sun=unit(np.array([-.65,.65,-.38]));light=np.array([1.37,1.24,1.01]);amb=np.array([.50,.59,.65]);ground=np.array([.28,.25,.23]);fog=np.array([.68,.74,.80])
  fd=dict(eye=eye,worldToClip=vp,objectToWorld=np.eye(4),_Time=(1,elapsed,elapsed*2,elapsed*3),strength=1,_SunDir=sun,sunDir=sun,sunTint=light,
     movieFog=(*fog,190),movieAmbient=(*amb,1140),movieGround=(*ground,0),_NLAtmo=(.12,0,0,0),_NLWet=(0,0,.18,elapsed),
     _NLHeadOrigin=(*origin,0),_NLHeadDir=(*headDir,0),_NLOppOrigin=oppOrigin,_NLOppDir=oppDir,_NLStationLamp0=(0,-9999,0,1),_NLStationLamp1=(0,-9999,0,1),_NLStationLamp2=(0,-9999,0,1))
  so=np.eye(4);so[:3,:3]*=690;so[:3,3]=eye;sky.uniforms(dict(fd,objectToWorld=so));sky.texture('_Noise',noise);skyV.render()
  ctx.enable(gl.DEPTH_TEST);ctx.depth_func='<=';world.uniforms(fd);world.texture('_Grain',grain);worldV.render()
  stockProg['vp'].write(f4(vp.T).tobytes())
  for n,v in [('sun',sun),('light',light),('ambient',amb),('ground',ground),('fog',fog),('eye',eye),('frange',(190,1140))]:stockProg[n].value=tuple(v)
  stockProg['skin'].value=0
  for vao,key,em,op in stock:
   if op<.9:ctx.enable(gl.BLEND);ctx.blend_func=gl.SRC_ALPHA,gl.ONE_MINUS_SRC_ALPHA
   atlas[key].use(0);stockProg['emission'].value=em;stockProg['opacity'].value=op;vao.render()
  labelsProg['vp'].write(f4(vp.T).tobytes());labelsProg['face'].value=0
  for v,t in board:t.use(0);v.render()
  raw=np.frombuffer(fb.read(components=3,dtype='f4'),'<f4').reshape(h,w,3)[::-1].copy();fb.release();rb.release();z.release();assert np.isfinite(raw).all()
  lin=np.clip(np.maximum(raw,0)/(.87+.60*np.maximum(raw,0)),0,1);out=np.where(lin<.00313,12.92*lin,1.055*np.power(lin,1/2.4)-.055)
  return Image.fromarray(np.uint8(out*255))
 im=draw()
 # Diagnostic crops from the actual active signal heads, not painted lamps.
 if tag in ('hold','passing','late'):
  if tag=='late':eye=point(3557,3.6,4.9);target=point(3550,4.0,4.65);desc='БОКОВОЙ'
  else:eye=point(4012,3.0,4.65);target=point(4020,3.2,4.81);desc='ВХОДНОЙ'
  angle=18;crop=draw(150,109);tagDraw=ImageDraw.Draw(im);tagDraw.rounded_rectangle((766,14,930,156),7,fill=(16,36,45));im.paste(crop,(773,20))
  tagDraw.text((848,141),desc,font=font(13,True),fill=(227,236,227),anchor='mm')
 im.save(Q/('phase-'+tag+'.jpg'),quality=92,optimize=True)
 scenes.append((tag,im,elapsed,us,ai,tail,aikm,red,et,wt,wait))
 print(tag,'elapsed',round(float(elapsed),2),'player',round(float(us),2),'opposing',round(float(ai),2),'tail',round(float(tail),2),'red',red,'points',et,wt,'detailed traffic parts',trafficParts,'static meshes',nobj)
assert file.read(1)==b'' and len(scenes)==4 and scenes[0][7]==1 and scenes[2][7]==0
W,H=1540,1180;out=Image.new('RGB',(W,H),(15,30,39));d=ImageDraw.Draw(out)
d.text((28,20),'СКРЕЩЕНИЕ НА БЕРЕГОВОМ',font=font(43,True),fill=(234,241,226));d.text((1508,42),'СЕВЕРНАЯ ЛИНИЯ   /   0.2.7',font=font(19,True),fill=(136,186,180),anchor='rm')
d.text((31,87),'№707 на главном пути    ·    встречный №706 на боковом    ·    четыре состояния диспетчера',font=font(21),fill=(245,201,112))
heads={'hold':'01  Ожидание у входного','points':'02  Хвост освободил горловину','passing':'03  Составы разъезжаются','late':'04  Поздний №707: встречный ждёт'}
for i,(tag,im,sec,us,ai,tail,km,red,et,wt,wait) in enumerate(scenes):
 x=25+(i%2)*759;y=144+(i//2)*489
 out.paste(im.resize((734,365),Image.Resampling.LANCZOS),(x,y));d.text((x,y+381),heads[tag],font=font(24,True),fill=(228,238,228))
 info=f'+{int(sec)//60:02}:{int(sec)%60:02}    №707: {us/1000:.2f} км    №706: {ai/1000:.2f} км  ·  {km:.0f} км/ч'.replace('.',',')
 d.text((x,y+424),info,font=font(19),fill=(154,193,188))
d.text((28,1138),'Положения, сигналы, стрелки и меши из C#; внешний программный рендер OpenGL, не кадр Unity или Android.',font=font(20),fill=(161,185,194))
out.save(Q/'Northline-0.2.7-Dispatch.jpg',quality=92,optimize=True)
