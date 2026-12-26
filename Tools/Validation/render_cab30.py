"""External OpenGL views of captured C# cab and scenery. No Unity/Android pixels.
URP/Lit uses an explicit approximate light model; UGUI uses the bundled PTS.ttf rasterized by FreeType.
Run render29/dump.py and render29/compile.py first. Mesa EGL/GL 4.3; numpy/Pillow/moderngl.
"""
import argparse,json,struct,math
from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw,ImageFont
import moderngl as gl
p=argparse.ArgumentParser()
p.add_argument('project',type=Path);p.add_argument('data',type=Path);p.add_argument('--size',type=int,default=1420)
p.add_argument('--only',nargs='*')
a=p.parse_args();P=a.project.resolve();Q=a.data.resolve();C=Q/'compiled'
ctx=gl.create_standalone_context(backend='egl',require=430)
def unit(v):return v/np.linalg.norm(v)
def f4(x):return np.ascontiguousarray(x,dtype='<f4')
def I(f):return struct.unpack('<i',f.read(4))[0]
def F(f,n):return np.frombuffer(f.read(n*4),'<f4').copy()
def B(f):return f.read(1)==b'\1'
def S(f):
 n=shift=0
 while True:
  c=f.read(1)[0];n|=(c&127)<<shift;shift+=7
  if c<128:break
 return f.read(n).decode()
def D(f,value):return {S(f):value(f) for j in range(I(f))}
def texture(im,repeat=True,srgb=False):
 im=im.convert('RGBA').transpose(Image.Transpose.FLIP_TOP_BOTTOM);x=ctx.texture(im.size,4,im.tobytes(),internal_format=0x8c43 if srgb else None);x.build_mipmaps();x.filter=(gl.LINEAR_MIPMAP_LINEAR,gl.LINEAR);x.repeat_x=x.repeat_y=repeat;return x
images={}
def resource(key):
 if key not in images:
  items=[x for x in P.glob('Assets/**/Resources/'+key+'.png')];assert len(items)==1,(key,items)
  path=items[0];meta=path.with_suffix('.png.meta');srgb='sRGBTexture: 1' in meta.read_text() if meta.exists() else False
  images[key]=texture(Image.open(path),srgb=srgb)
 return images[key]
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
 def textures(self,fields):
  for slot,name in enumerate(k for k in self.p if 'Combined' in k):
   matches=[k for k in fields if 'Combined'+k+'sampler' in name]
   assert len(matches)==1,(self.name,name,list(fields))
   self.p[name].value=slot;fields[matches[0]].use(slot)
 def mesh(self,attributes,tri):
  attrs={k:v for k,v in attributes.items() if k in self.p};buffers=[]
  for k,v in attrs.items():buffers.append((ctx.buffer(f4(v).tobytes()),str(v.shape[1])+'f',k))
  ib=ctx.buffer(np.ascontiguousarray(tri,dtype='i4').tobytes())
  return ctx.vertex_array(self.p,buffers,ib,index_element_size=4)
programs={}
def program(n):
 if n not in programs:programs[n]=Program(n)
 return programs[n]
sky,world,rain,glass=[program(n) for n in ('Afternoon','Corridor','FieldRain','WindRain')]
noise=resource('CloudGrain');grain=resource('SurfaceGrain')
cube=np.array([[a,b,c] for a in [-1,1] for b in [-1,1] for c in [-1,1]],'f')
ct=np.array([[0,1,3],[0,3,2],[4,6,7],[4,7,5],[0,4,5],[0,5,1],[2,3,7],[2,7,6],[0,2,6],[0,6,4],[1,5,7],[1,7,3]],'i')
skyV=sky.mesh(dict(position=cube),ct)
shadowProg=ctx.program(vertex_shader="""#version 430
uniform mat4 vp;in vec3 p;void main(){gl_Position=vp*vec4(p,1);}""",fragment_shader="""#version 430
out float col;void main(){col=gl_FragCoord.z;}""")
shadow=ctx.depth_texture((2048,2048));shadow.compare_func='';shadow.filter=(gl.NEAREST,gl.NEAREST);shadow.repeat_x=shadow.repeat_y=False
sfbo=ctx.framebuffer(depth_attachment=shadow)
glowProg=ctx.program(vertex_shader="""#version 430
uniform mat4 vp;in vec3 p;void main(){gl_Position=vp*vec4(p,1);}""",fragment_shader="""#version 430
uniform vec3 emission;out vec4 col;void main(){col=vec4(emission,1);}""")
labelsProg=ctx.program(vertex_shader="""#version 430
uniform mat4 vp;in vec3 p;in vec2 uv;out vec2 st;void main(){st=uv;gl_Position=vp*vec4(p,1);}""",fragment_shader="""#version 430
uniform sampler2D face;in vec2 st;out vec4 col;void main(){vec4 c=texture(face,st);if(c.a<.46)discard;col=vec4(pow(c.rgb,vec3(2.2)),1);}""")
def view(eye,target):
 fw=unit(target-eye);right=unit(np.cross([0,1,0],fw));up=unit(np.cross(fw,right))
 V=np.eye(4);V[:3,:3]=np.vstack([right,up,-fw]);V[:3,3]=-V[:3,:3]@eye
 return V
def cam(eye,target,angle,ratio,n=.052):
 q=1/math.tan(math.radians(angle)/2);z=1430;M=np.array([[q/ratio,0,0,0],[0,q,0,0],[0,0,-(z+n)/(z-n),-2*z*n/(z-n)],[0,0,-1,0]])
 return M@view(eye,target)
def shade_matrix(eye,target,sun):
 centre=eye+unit(target-eye)*45
 V=view(centre+sun*160,centre);r=112;n=0;z=390
 O=np.array([[1/r,0,0,0],[0,1/r,0,0],[0,0,-2/(z-n),-(z+n)/(z-n)],[0,0,0,1]])
 return O@V
def basicvao(prog,positions,indices):
 return ctx.vertex_array(prog,[(ctx.buffer(f4(positions).tobytes()),'3f','p')],ctx.buffer(np.ascontiguousarray(indices,'i4').tobytes()),index_element_size=4)
fontdir=P/'Assets/Rail/Resources';font=lambda s:ImageFont.truetype(str(fontdir/'Russo.ttf'),s)
def labels(f):
 boards=[]
 for j in range(I(f)):
  name=S(f);size=F(f,1)[0];ink=F(f,4);pos,r,u=F(f,9).reshape(3,3)
  # TextMesh glyph sizing uses an explicitly documented external approximation;
  # captured text, color, size and transforms are the production data.
  if not name:continue
  ft=font(90);box=ft.getbbox(name);w=max(1,box[2]-box[0])+4;h=105
  im=Image.new('RGBA',(w,h),(0,0,0,0));ImageDraw.Draw(im).text((2,0),name,font=ft,fill=tuple(np.uint8(np.clip(ink,0,1)*255)))
  ch=size*8.6;cw=ch*w/h
  v=np.array([pos-r*cw/2-u*ch/2,pos-r*cw/2+u*ch/2,pos+r*cw/2+u*ch/2,pos+r*cw/2-u*ch/2])
  tv=texture(im,False); vv=ctx.vertex_array(labelsProg,[(ctx.buffer(f4(np.column_stack([v,[[0,0],[0,1],[1,1],[1,0]]])).tobytes()),'3f 2f','p','uv')],ctx.buffer(np.array([0,1,2,0,2,3],'i4').tobytes()),index_element_size=4);boards.append((vv,tv))
 return boards
# Captured MeshRenderer material and point-light parameters are used as supplied.
# CabLit30 is deliberately *not* an implementation of URP Lit; it is an
# external linear-space trilight/Lambert + Blinn specular material inspection.
cabProg=ctx.program(vertex_shader="""#version 430
uniform mat4 vp;in vec3 p;in vec3 n;out vec3 pos;out vec3 norm;
void main(){pos=p;norm=n;gl_Position=vp*vec4(p,1);}""",fragment_shader="""#version 430
uniform vec3 eye,tint,emission,sky,ground,equator,sunDir,sunTint,lightPos,lightTint;
uniform float metal,smoothness,lightRange,lightPower;
in vec3 pos;in vec3 norm;out vec4 col;
void main(){
 vec3 n=norm/max(.0001,length(norm)),v=(eye-pos)/max(.0001,length(eye-pos));
 vec3 a=n.y>0?mix(equator,sky,n.y):mix(equator,ground,-n.y);
 vec3 light=sunTint*max(0,dot(n,sunDir))*.65;
 vec3 local=lightPos-pos;float d=length(local);vec3 ld=local/max(.001,d);
 float att=lightPower*pow(max(0,1-pow(d/max(.001,lightRange),2)),2)/max(.15,d*d);
 light+=lightTint*att*max(0,dot(n,ld));
 vec3 h=(v+ld)/max(.0001,length(v+ld));
 float spec=pow(clamp(dot(n,h),0,1),mix(5,90,smoothness))*att*(.055+.48*metal);
 col=vec4(tint*(a+light)*(1-.32*metal)+emission+lightTint*spec,1);
}""")
textProg=ctx.program(vertex_shader="""#version 430
uniform mat4 vp;in vec3 p;in vec2 uv;out vec2 st;void main(){st=uv;gl_Position=vp*vec4(p,1);}""",
fragment_shader="""#version 430
uniform sampler2D face;in vec2 st;out vec4 col;void main(){vec4 c=texture(face,st);if(c.a<.004)discard;col=vec4(pow(c.rgb,vec3(2.2)),c.a);}""")
def cab_data(file):
 f=file.with_suffix('.cab').open('rb');origin=F(f,3);near=F(f,1)[0];lights=[]
 for _ in range(I(f)):
  pos=F(f,3);col=F(f,4)[:3];power,rng=F(f,2);lights.append((pos,col,power,rng))
 boards=[];print(file.stem,'cab lights',len(lights),end='; ')
 for _ in range(I(f)):
  txt,resource=S(f),S(f);size,align=I(f),I(f);ink=F(f,4);pos,r,u=F(f,9).reshape(3,3);rw,rh=F(f,2)
  assert resource=='PTS'
  if not txt:continue
  # The captured RectTransform extents and actual font size are in Unity canvas
  # units. Generate a world-anchored quad, including overflow and real alignment.
  ft=ImageFont.truetype(str(fontdir/'PTS.ttf'),max(1,size*2));ascent,descent=ft.getmetrics()
  textw=float(ft.getlength(txt))/2
  x0=0 if align==2 else rw-textw if align==1 else (rw-textw)/2
  # Coordinates of actual rect pivot at centre (Unity default RectTransform).
  if x0<0:left=math.floor(x0)-2
  else:left=0
  right=max(math.ceil(x0+textw)+2,math.ceil(rw))
  ww=max(1,right-left);hh=max(1,math.ceil(max(rh,(ascent+descent)/2)))
  im=Image.new('RGBA',(ww*2,hh*2),(0,0,0,0))
  ImageDraw.Draw(im).text(((x0-left)*2,hh+ascent-(ascent+descent)/2),txt,font=ft,anchor='ls',fill=tuple(np.uint8(np.clip(ink,0,1)*255)))
  v=np.array([pos+r*(left-rw/2)-u*hh/2,pos+r*(left-rw/2)+u*hh/2,pos+r*(right-rw/2)+u*hh/2,pos+r*(right-rw/2)-u*hh/2])
  tv=texture(im,False);vv=ctx.vertex_array(textProg,[(ctx.buffer(f4(np.column_stack([v,[[0,0],[0,1],[1,1],[1,0]]])).tobytes()),'3f 2f','p','uv')],ctx.buffer(np.array([0,1,2,0,2,3],'i4').tobytes()),index_element_size=4)
  boards.append((vv,tv))
 count=I(f);maptexture=None
 if count:
  mw,mh=I(f),I(f);assert count==mw*mh;raw=f.read(count);maptexture=ctx.texture((mw,mh),1,raw)
  maptexture.repeat_x=maptexture.repeat_y=False;maptexture.filter=(gl.LINEAR,gl.LINEAR)
 assert not f.read(1);f.close();print(len(boards),'captured labels; rain map',count,flush=True)
 return origin,near,lights,boards,maptexture
def render(file):
 f=file.open('rb');assert I(f)==0x394C4E43;tag=S(f);metres,fov=F(f,2);eye,target=F(f,6).reshape(2,3)
 sun=F(f,3);sunColor=F(f,4)[:3];power,strength=F(f,2);fog,ambient,equator,ground=F(f,16).reshape(4,4);near,far=F(f,2)
 origin,nearClip,lights,cabBoards,wipeMap=cab_data(file)
 globals=D(f,lambda f:F(f,4));groups={};cabDraw=[];paneDraw=[];shadowP=[];shadowI=[];shadowN=0;raindraw=[];glows=[]
 nobj=I(f);total=0
 for j in range(nobj):
  title,mesh,mat,shader=S(f),S(f),S(f),S(f);receive,cast=B(f),B(f);tint,emit=F(f,8).reshape(2,4)
  vec=D(f,lambda f:F(f,4));nums=D(f,lambda f:F(f,1)[0]);tex=D(f,S)
  nv,ni=I(f),I(f);d=np.frombuffer(f.read(nv*44),np.dtype([('p','<f4',(3,)),('n','<f4',(3,)),('c','u1',(4,)),('uv','<f4',(2,)),('uv2','<f4',(2,))]));t=np.frombuffer(f.read(ni*4),'<i4')
  if not ni:continue
  total+=ni//3
  if title.startswith('Rain proof/'):
   raindraw.append((rain.mesh(dict(x_uv=d['uv'],x_id=d['uv2']),t),vec));continue
  if shader=='CabLit30':
   # QA marker distinguishes Art.Glow from ordinary Lit surfaces with enabled
   # cabin-fill emission. Actual Art.Glow base colour is black in Unity.
   base=np.zeros(3) if nums.get('_QA_Glow',0)>0 else tint[:3]**2.2
   vv=ctx.vertex_array(cabProg,[(ctx.buffer(f4(np.column_stack([d['p'],d['n']])).tobytes()),'3f 3f','p','n')],ctx.buffer(np.ascontiguousarray(t,'i4').tobytes()),index_element_size=4)
   cabDraw.append((vv,base,emit[:3],nums.get('_Metallic',0),nums.get('_Smoothness',.08 if nums.get('_QA_Glow',0)>0 else .28)));continue
  if shader.endswith('WindRain'):
   paneDraw.append(glass.mesh(dict(p=d['p'],uv=d['uv'],id=d['uv2']),t));continue
  if mat in ('Clear','Caution','Stop'):
   glows.append((basicvao(glowProg,d['p'],t),emit[:3]));continue
  shader=shader.split('/')[-1] if shader else 'Corridor'
  if cast:shadowP.append(d['p']);shadowI.append(t+shadowN);shadowN+=nv
  # Distinct material state; arrays flattened solely as hash keys.
  key=(shader,receive,tuple(sorted((k,v) for k,v in tex.items())),tuple(sorted(nums.items())),tuple(sorted((k,tuple(v)) for k,v in vec.items())))
  if key not in groups:groups[key]=[[],[],[],[],[],[],0]
  g=groups[key];g[0].append(d['p']);g[1].append(d['n']);g[2].append(d['c']);g[3].append(d['uv']);g[4].append(d['uv2']);g[5].append(t+g[6]);g[6]+=nv
 boards=labels(f);inst=[];totalInst=0;totalInstTri=0
 for j in range(I(f)):
  shader=S(f).split('/')[-1];tx=S(f);cast=I(f);nv,ni=I(f),I(f)
  d=np.frombuffer(f.read(nv*44),np.dtype([('p','<f4',(3,)),('n','<f4',(3,)),('c','u1',(4,)),('uv','<f4',(2,)),('uv2','<f4',(2,))]));t=np.frombuffer(f.read(ni*4),'<i4')
  count=I(f);mats=F(f,count*16).reshape(count,4,4);totalInst+=count;totalInstTri+=count*ni//3
  prog=program(shader);vao=prog.mesh(dict(a_position=d['p'],a_normal=d['n'],a_color=d['c']/255,a_uv=d['uv'],a_tile=d['uv2']),t)
  shadowDraw=None
  if cast:
   sh=program(shader+'Shadow');sv=sh.mesh(dict(a_position=d['p'],a_normal=d['n'],a_uv=d['uv'],a_tile=d['uv2']),t);shadowDraw=(sh,sv)
  inst.append((prog,vao,resource(tx),mats,shadowDraw))
 assert not f.read(1);f.close()
 draws=[]
 for (shader,receive,tex,nums,vec),g in groups.items():
  prog=program(shader)
  pp,nn,col,uv,uv2=map(np.vstack,g[:5]);tri=np.concatenate(g[5]);paint=col/255
  attrib={}
  for k in prog.p:
   if k in ('v_position','v_p','x_p','a_position','a_p','position'):attrib[k]=pp
   elif k in ('v_normal','v_n','x_normal','a_normal','a_n','normal'):attrib[k]=nn
   elif k in ('v_paint','v_color','x_color','a_color','a_paint','paint','color'):attrib[k]=paint
   elif k in ('v_uv','x_uv','a_uv','uv'):attrib[k]=uv
   elif k in ('v_uv2','x_id','a_uv2','uv2'):attrib[k]=uv2
  texs={'_Grain':grain,'_Shadow29':shadow}
  for k,v in tex:
   if v:texs[k]=resource(v)
  draws.append((prog,prog.mesh(attrib,tri),dict(nums,**dict(vec),receiveShadow=float(receive)),texs))
 sap=shade_matrix(eye,target,sun);sfbo.use();sfbo.clear(1,1,1,1,depth=1);ctx.disable(gl.CULL_FACE|gl.BLEND);ctx.enable(gl.DEPTH_TEST);ctx.depth_func='<='
 if shadowN:
  svo=basicvao(shadowProg,np.vstack(shadowP),np.concatenate(shadowI));shadowProg['vp'].write(f4(sap.T).tobytes());svo.render();svo.release()
 for prog,vao,tx,mats,shadowDraw in inst:
  if shadowDraw:
   sh,sv=shadowDraw;sh.textures({'_MainTex':tx})
   for matrix in mats:
    sh.uniforms(dict(globals,worldToClip=sap,objectToWorld=matrix,_Time=(.4,8,16,24),_LightDirection=sun));sv.render()
 w=a.size;h=round(w*9/16);rb=ctx.texture((w,h),4,dtype='f2');z=ctx.depth_renderbuffer((w,h));fb=ctx.framebuffer([rb],z);fb.use();fb.clear(.04,.06,.10,1,depth=1);ctx.disable(gl.CULL_FACE|gl.BLEND|gl.DEPTH_TEST)
 vp=cam(eye,target,fov,w/h,nearClip);fd=dict(globals,eye=eye,worldToClip=vp,objectToWorld=np.eye(4),shadowVP=sap,_Time=(.4,8,16,24),strength=strength,_SunDir=sun,sunDir=sun,sunTint=(sunColor**2.2)*power,movieFog=(*(fog[:3]**2.2),near),movieAmbient=(*(ambient[:3]**2.2),far),movieEquator=(*(equator[:3]**2.2),0),movieGround=(*(ground[:3]**2.2),0),receiveShadow=0)
 so=np.eye(4);so[:3,:3]*=690;so[:3,3]=eye;sky.uniforms(dict(fd,objectToWorld=so));sky.textures({'_Noise':noise});skyV.render()
 ctx.enable(gl.DEPTH_TEST)
 for prog,vao,props,texs in draws:
  prog.uniforms(dict(fd,**props));prog.textures(texs);vao.render()
 for prog,vao,tx,mats,shadowDraw in inst:
  prog.textures({'_MainTex':tx,'_Shadow29':shadow})
  for matrix in mats:
   prog.uniforms(dict(fd,objectToWorld=matrix,receiveShadow=1.));vao.render()
 glowProg['vp'].write(f4(vp.T).tobytes())
 for vao,em in glows:glowProg['emission'].value=tuple(em);vao.render()
 labelsProg['vp'].write(f4(vp.T).tobytes());labelsProg['face'].value=0
 for vao,t in boards:t.use(0);vao.render()
 # Depth-tested production cabin geometry, then world-space text on the
 # captured RectTransform planes. No screen-space text or fake instrument art.
 cabProg['vp'].write(f4(vp.T).tobytes());cabProg['eye'].value=tuple(eye)
 cabProg['sky'].value=tuple(ambient[:3]**2.2);cabProg['ground'].value=tuple(ground[:3]**2.2);cabProg['equator'].value=tuple(equator[:3]**2.2)
 cabProg['sunDir'].value=tuple(sun);cabProg['sunTint'].value=tuple((sunColor**2.2)*power)
 lp,lc,li,lr=lights[0] if lights else (origin,np.ones(3),0.,1.)
 cabProg['lightPos'].value=tuple(lp);cabProg['lightTint'].value=tuple(lc**2.2);cabProg['lightPower'].value=float(li);cabProg['lightRange'].value=float(lr)
 for vao,base,emit,met,sm in cabDraw:
  cabProg['tint'].value=tuple(base);cabProg['emission'].value=tuple(emit);cabProg['metal'].value=float(met);cabProg['smoothness'].value=float(sm);vao.render()
 ctx.enable(gl.BLEND);ctx.blend_func=gl.SRC_ALPHA,gl.ONE_MINUS_SRC_ALPHA;ctx.depth_mask=False
 textProg['vp'].write(f4(vp.T).tobytes());textProg['face'].value=0
 for vao,t in cabBoards:t.use(0);vao.render()
 if paneDraw:
  assert wipeMap is not None
  glass.uniforms(fd);glass.textures({'_Map':wipeMap})
  for vao in paneDraw:vao.render()

 for vao,props in raindraw:rain.uniforms(dict(fd,**props));vao.render()
 ctx.depth_mask=True;ctx.disable(gl.BLEND)
 raw=np.frombuffer(fb.read(components=3,dtype='f4'),'<f4').reshape(h,w,3)[::-1].copy();fb.release();rb.release();z.release();
 if not np.isfinite(raw).all():
  rows,cols=np.where(~np.isfinite(raw).all(axis=2)); print("nonfinite",len(rows), "bounds", min(rows),max(rows),min(cols),max(cols),flush=True); raise AssertionError("nonfinite")
 lin=np.clip(np.maximum(raw,0)/(.87+.60*np.maximum(raw,0)),0,1);out=np.where(lin<.00313,12.92*lin,1.055*np.power(lin,1/2.4)-.055)
 im=Image.fromarray(np.uint8(out*255));im.save(Q/(tag+'.jpg'),quality=95,subsampling=0)
 print(tag,'objects',nobj,'triangles',total,'shader batches',[(g[0].name,len(g[2])) for g in draws],'rain',len(raindraw),'instanced plants',totalInst,'plant triangles',totalInstTri,flush=True)
 for _,vao,_,_ in draws:vao.release()
 for vao,*_ in cabDraw:vao.release()
 for vao,t in cabBoards:vao.release();t.release()
 for vao in paneDraw:vao.release()
 if wipeMap is not None:wipeMap.release()
 return im
for file in sorted(Q.glob('*.bin')):
 if not a.only or file.stem in a.only:render(file)

