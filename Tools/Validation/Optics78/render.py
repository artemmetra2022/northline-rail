"""Reproducible external material bench, not a Unity or Android screenshot.
Render exported production vertex/fragment programs with software Mesa/EGL.
Scene: captured TrackWorks, landscape and VegPlan; shipped ED4M head plus a
test trailer or desk, or VL10 body. Shadow atlas, ambient approximation,
tree LOD selection and display curve are external. No game overlays or particles.
"""
from pathlib import Path
import numpy as np
from PIL import Image
import argparse, gzip, json, math, struct
import moderngl as gl
p=argparse.ArgumentParser(description=__doc__)
p.add_argument('project',type=Path)
p.add_argument('data',type=Path)
p.add_argument('--width',type=int,default=1280)
p.add_argument('--msaa',type=int,choices=(0,4),default=4)
p.add_argument('--views',nargs='+',default=['day','rain','snow','night','dusk','cab','desk','bogie','lake','fog','spring','lean','warm','hot','vl10','train','winter'])
args=p.parse_args()
root=args.project.resolve()/'Assets'
data=args.data.resolve()
ctx=gl.create_standalone_context(backend='egl',require=450)
print('Offscreen',ctx.info['GL_RENDERER'])
def raw(v,dtype='f4'):
    return np.ascontiguousarray(v,dtype=dtype).tobytes()
def unit(x):
    return x/np.linalg.norm(x)
def view(eye,target):
    f=unit(target-eye)
    r=unit(np.cross([0,1,0],f))
    up=np.cross(f,r)
    m=np.eye(4)
    m[:3,:3]=np.vstack([r,up,-f])
    m[:3,3]=-m[:3,:3]@eye
    return m
def perspective(eye,target,fov,aspect,near=.035):
    q=1/math.tan(math.radians(fov)/2)
    z=1430
    return np.array([[q/aspect,0,0,0],[0,q,0,0],[0,0,-(z+near)/(z-near),-2*z*near/(z-near)],[0,0,-1,0]])@view(eye,target)
def xform(offset,scale=1):
    m=np.eye(4)
    m[:3,:3]*=scale
    m[:3,3]=offset
    return m

class Surface:
    def __init__(self,name,coverage=False):
        frag='#version 450\nout float v;void main(){v=1.;}' if coverage else (data/(name+'.frag')).read_text()
        self.p=ctx.program(vertex_shader=(data/(name+'.vert')).read_text(),fragment_shader=frag)
        self.blocks={}
        for stage in ['vert','frag']:
            j=json.loads((data/(name+'.'+stage+'.json')).read_text())
            for b in j.get('ubos',[]):
                n=b['name'].replace('$','_')
                if n in self.blocks or n not in self.p:continue
                size=self.p[n].size
                self.blocks[n]=(ctx.buffer(reserve=size),j['types'][b['type']]['members'],size)
    def set(self,params,textures):
        for name,(buf,members,size) in self.blocks.items():
            dest=bytearray(size)
            for m in members:
                if m['name'] not in params: continue
                x=params[m['name']]
                if m['type']=='mat4': x=x.T
                b=raw(x)
                off=m['offset']
                dest[off:off+len(b)]=b
            buf.write(dest)
            buf.bind_to_uniform_block(self.p[name].binding)
        for i,k in enumerate(n for n in self.p if 'Combined' in n):
            tx=k.split('Combined')[1].split('sampler')[0]
            self.p[k].value=i
            textures[tx].use(i)
    def mesh(self,attributes,indices):
        vs=[(ctx.buffer(raw(a)),str(a.shape[1])+'f',k) for k,a in attributes.items() if k in self.p]
        return ctx.vertex_array(self.p,vs,ctx.buffer(raw(indices,'i4')),index_element_size=4)

sky,track,metal,glass,finish=[Surface(name) for name in ['Afternoon','Corridor','EdMetal','EdGlass','Finish']]
edDepth=Surface('EdMetalShadow') if (data/'EdMetalShadow.vert').is_file() else None
vlDepth=Surface('FinishShadow')
def prepare(t):
    t.build_mipmaps()
    t.filter=(gl.LINEAR_MIPMAP_LINEAR,gl.LINEAR)
    return t
def load(path):
    im=Image.open(path).convert('RGBA').transpose(Image.Transpose.FLIP_TOP_BOTTOM)
    meta=Path(str(path)+'.meta').read_text()
    t=prepare(ctx.texture(im.size,4,im.tobytes(),internal_format=0x8c43 if 'sRGBTexture: 1' in meta else None))
    t.repeat_x=t.repeat_y='wrapU: 1' not in meta
    # llvmpipe 19.1.7 can return NaN from anisotropic lookups on constant-UV
    # train atlas faces. Use trilinear filtering on those maps in both builds.
    t.anisotropy=1 if path.parent.name in ('Ed431','VL10') else 4 if 'aniso: 4' in meta else 2
    return t
textures={}
for k,n in dict(_Noise='CloudGrain',_Grain='SurfaceGrain',_Quarry71='Track71/Quarry',_Tooling71='Track71/Tooling',
                _Water39='Environment39/LakeWave39',_Floor29='Surfaces29/Floor29',_Ballast29='Surfaces29/Ballast29',
                _NLPatina78='Patina78').items():
    paths=list(root.glob('Rail/**/Resources/'+n+'.png'))
    if paths:textures[k]=load(paths[0])
textures['_GrassGround']=load(root/'GrassPack/grass.png')
environment=np.fromfile(data/'environment.bin','<f4').reshape(-1,3)
env=ctx.texture_cube((32,32),3,dtype='f4')
for i,c in enumerate(environment[:6144].reshape(6,32,32,3)):
    env.write(i,raw(c))
textures['_Sky301']=prepare(env)
textures['_Relief301']=prepare(ctx.texture((128,128),3,raw(environment[6144:]),dtype='f4'))
white=prepare(ctx.texture((1,1),4,b'\xff'*4))
maps={i:load(root/('Rail/Resources/Ed431/t%d.png'%i)) for i in [*range(6),*range(7,15)]}
cube=np.array([[a,b,c] for a in [-1,1] for b in [-1,1] for c in [-1,1]],'f')
ct=[[0,1,3],[0,3,2],[4,6,7],[4,7,5],[0,4,5],[0,5,1],[2,3,7],[2,7,6],[0,2,6],[0,6,4],[1,5,7],[1,7,3]]
skyV=sky.mesh(dict(position=cube),ct)
shadowProg=ctx.program(vertex_shader="""#version 450
uniform mat4 vp;in vec3 p;void main(){gl_Position=vp*vec4(p,1);}""",fragment_shader="""#version 450
out float col;void main(){col=gl_FragCoord.z;}""")
shadow=ctx.depth_texture((2048,2048))
shadow.compare_func=''
shadow.filter=(gl.NEAREST,gl.NEAREST)
shadow.repeat_x=shadow.repeat_y=False
sfbo=ctx.framebuffer(depth_attachment=shadow)
textures['_Shadow29']=shadow
def cast(p,t):
    return ctx.vertex_array(shadowProg,[(ctx.buffer(raw(p)),'3f','p')],ctx.buffer(raw(t,'i4')),index_element_size=4)

with (data/'rail.bin').open('rb') as f:
    nv,ni=struct.unpack('<ii',f.read(8))
    r=np.frombuffer(f.read(nv*28),np.dtype([('p','<f4',(3,)),('n','<f4',(3,)),('c','u1',(4,))]))
    ix=np.frombuffer(f.read(ni*4),'<i4')
    assert not f.read(1)
rail=track.mesh(dict(v_position=r['p'],v_normal=r['n'],v_paint=r['c']/255),ix)
railShadow=cast(r['p'],ix)
vegetation=Surface('Veg')
foliageDepth=Surface('VegShadow')
foliageTextures=dict(textures,_MainTex=load(root/'Rail/World/Resources/Flora29/Atlas.png'))
flora={}
flora_inputs={}
placements=[]
with (data/'land.bin').open('rb') as f:
    for species in range(8):
        for lod in range(3):
            nv,ni=struct.unpack('<ii',f.read(8))
            verts=np.frombuffer(f.read(nv*36),np.dtype([('p','<f4',(3,)),('n','<f4',(3,)),('c','u1',(4,)),('uv','<f4',(2,))]))
            ix=np.frombuffer(f.read(ni*4),'<i4')
            fields=dict(a_position=verts['p'],a_normal=verts['n'],a_color=verts['c']/255,a_uv=verts['uv'])
            flora_inputs[species,lod]=(fields,ix)
            flora[species,lod]=(vegetation.mesh(fields,ix),foliageDepth.mesh(fields,ix))
    while (species:=struct.unpack('<i',f.read(4))[0])>=0:
        placements.append((species,np.frombuffer(f.read(64),'<f4').reshape(4,4)))
    nv,ni=struct.unpack('<ii',f.read(8))
    verts=np.frombuffer(f.read(nv*28),np.dtype([('p','<f4',(3,)),('n','<f4',(3,)),('c','u1',(4,))]))
    ix=np.frombuffer(f.read(ni*4),'<i4')
    ground=track.mesh(dict(v_position=verts['p'],v_normal=verts['n'],v_paint=verts['c']/255),ix)
    soilShadow=cast(verts['p'],ix)
    lakeEye,lakeTarget=np.frombuffer(f.read(24),'<f4').reshape(2,3)
    assert not f.read(1)
def stands(eye,target):
    direction=unit(target-eye)
    for kind,m in placements:
        delta=m[:3,3]-eye
        sq=delta@delta
        if sq>420**2 or sq>60**2 and direction@delta<.43*math.sqrt(sq):continue
        if kind>=5 and sq>92**2:continue
        near,mid=(26,76) if kind>=5 else (72,270)
        vao,shadowVao=flora[kind,0 if sq<near**2 else 1 if sq<mid**2 else 2]
        yield m,vao,shadowVao if sq<55**2 else None
with gzip.open(root/'Rail/Resources/Ed301.bytes','rb') as f:
    assert f.read(4)==b'E431'
    ed={}
    while (n:=f.read(1)[0]):
        name=f.read(n).decode()
        nv,ni,k=struct.unpack('<iiB',f.read(9))
        slots=[struct.unpack('<Bi',f.read(5)) for _ in range(k)]
        vert=np.frombuffer(f.read(nv*36),np.dtype([('p','<f4',(3,)),('n','<f4',(3,)),('c','u1',(4,)),('uv','<f4',(2,))]))
        ix=np.frombuffer(f.read(ni*4),'<i4')
        ed[name]=(slots,vert,ix)
def assemble(interior):
    batches=[]
    def add(name,y,z,x=0,cab=False):
        slots,v,ix=ed[name]
        start=0
        for mat,length in slots:
            indices=ix[start:start+length]
            start+=length
            if len(indices)==0:continue
            prog=glass if mat in (15,16) else metal
            params=dict(objectToWorld=xform([x,y,z]),_Interior61=float(cab),_Glow={18:2.3,19:.85,12:.48}.get(mat,0))
            attrs=dict(v_p=v['p'],v_n=v['n'],v_c=v['c']/255,v_uv=v['uv'])
            vao=prog.mesh(attrs,indices)
            caster=None
            if prog is metal and not cab:
                # The upstream stock pass in 77 does not clip the ED atlas.
                caster=edDepth.mesh(attrs,indices) if edDepth else cast(v['p'],indices)
            batches.append((prog,vao,params,maps.get(mat,white),caster))
    if not interior:
        for i,t in enumerate(['H','T']):
            z=220-i*22.079375
            for name in [t+'shell',t+'trim',['01','03'][i],*[t+'door'+str(d) for d in range(8)]]:
                add(name,.225,z)
            if i:add('trailer',.225,z)
            for bogie in [z-7.5,z+7.5]:
                add('Pframe',.4785-.251,bogie)
                for wheel in [bogie-1.20,bogie+1.20]:
                    add('Pwheel',.4785,wheel)
    add('desk',1.336,229.51,cab=True)
    if interior:
        add('room',1.336,229.51,cab=True)
        for name,x,y,z in [('power',.482,.869,.075),('rev',.3,.882,.078),('brake',1.325,.985,-.103),
                            ('g0',.343,1.05056,.28643),('g1',.993,1.077,.29189),('g2',.993,1.07739,.29003),('g3',.993,.96927,.26966)]:
            add(name,1.336+y,229.51+z,x,cab=True)
        for mesh,x,y,z in np.fromfile(data/'keys.bin','<f4').reshape(-1,4):
            add('key'+str(int(mesh)),1.336+y,229.51+z,x,cab=True)
    return sorted(batches,key=lambda x:x[0] is glass)
outer=assemble(False)
inner=assemble(True)
def assemble_vl():
    # One straight section; omit the interior, moving collector and overlays.
    batches=[]
    folder=root/'Rail/Resources/VL10'
    textures={-1:white}
    with gzip.open(folder/'stock.bytes') as f:
        assert f.read(4)==b'VL10'
        for _ in range(struct.unpack('<i',f.read(4))[0]):
            part,x,y,z,nv,nslots=struct.unpack('<ifffii',f.read(24))
            v=np.frombuffer(f.read(nv*32),'<f4').reshape(nv,8)
            attrs=dict(v_pos=v[:,:3],v_n=v[:,3:6],v_uv=v[:,6:])
            if part<=7:y-=.032 # bogie pose; wheels are parented with worldPositionStays
            for _ in range(nslots):
                tex,kind,count=struct.unpack('<iii',f.read(12))
                ix=np.frombuffer(f.read(count*2),'<u2')
                if 9<=part<=62 or not count:continue
                assert kind!=1
                if tex not in textures:
                    textures[tex]=load(next(p for p in folder.glob('t%d.*'%tex) if p.suffix in ('.png','.jpg')))
                tint=np.array([.21,.225,.23,1])**2.2 if kind==3 else [1]*4
                cutoff=0 if kind!=2 or tex==0 else .075 if tex==5 else .42
                props=dict(objectToWorld=xform([x,y,z+220]),_Tint=tint,_Clip=cutoff)
                batches.append((finish,finish.mesh(attrs,ix),props,textures[tex],vlDepth.mesh(attrs,ix)))
    return batches
locomotive=assemble_vl()

def camera(name):
    if name in ('cab','desk'):
        # Default EdRig301.Camera or driver focus without yaw/pitch input.
        o,pitch,fov=((.735,1.565,-.51),10,63) if name=='cab' else ((.69,1.56,-.65),38,66)
        eye=np.array([0,1.336,229.51])+o
        return eye,eye+[0,-math.tan(math.radians(pitch)),1],fov
    if name in ('winter','train'):name='rain'
    options={'bogie':([-3.28,.96,231.38],[-.7,.73,227.83],52),
             'vl10':([-5.48,1.22,234.25],[0,2.1,224],48),
             'lake':(lakeEye,lakeTarget,56),
             'dusk':([3.11,1.14,238.4],[.10,.99,227.25],45),
             'rain':([-4.59,1.20,235.75],[-.24,1.88,228.04],49)}
    pos,dest,angle=options.get(name,([-.53,.90,237.8],[.31,.04,241.5],56))
    return np.array(pos),np.array(dest),angle

def render(name):
    weather={'bogie':'day','lake':'day','cab':'day','desk':'day','train':'day','vl10':'day','winter':'snow'}.get(name,name)
    a=np.fromfile(data/(weather+'.bin'),'<f4')
    sun=a[:3];tint=a[3:6]**2.2*a[6]
    fog,ambient,equator,earth=a[8:20].reshape(4,3)**2.2
    eye,target,angle=camera(name)
    w=args.width;h=round(w*9/16)
    vp=perspective(eye,target,angle,w/h,.073 if name in ('cab','desk') else .035)
    batches=inner if name in ('cab','desk') else locomotive if name=='vl10' else outer
    centre=eye+unit(target-eye)*3
    ortho=np.diag([1/24,1/24,-2/90,1])
    ortho[2,3]=-1
    shadowVP=ortho@view(centre+sun*45,centre)
    beam=np.fromfile(data/('beam-vl10.bin' if name=='vl10' else 'beam.bin'),'<f4')
    fields=dict(camera78=eye,worldToClip=vp,objectToWorld=np.eye(4),shadowVP=shadowVP,_Time=(.4,8,16,24),
                strength=a[7],_SunDir=sun,sunDir=sun,sunTint=tint,movieFog=(*fog,a[20]),
                movieAmbient=(*ambient,a[21]),movieGround=(*earth,0),movieEquator=(*equator,0),
                _NLWet=a[22:26],_NLSeason=a[26:30],_NLAtmo=a[30:34],_NLSnowCover=a[34],_NLFogDensity=a[35],
                _NLUltraLighting=a[36],_NLSurface78=a[37],_SurfaceMaps29=[1,.92,145,1],receiveShadow=1.,
                _NLHeadOrigin=beam[:4],_NLHeadDir=beam[4:])
    for j in range(3):fields['_NLStationLamp'+str(j)]=(0,-9999,0,1)
    sfbo.use()
    sfbo.clear(depth=1)
    ctx.disable(gl.CULL_FACE|gl.BLEND)
    ctx.enable(gl.DEPTH_TEST)
    ctx.depth_func='<='
    shadowProg['vp'].write(raw(shadowVP.T))
    railShadow.render()
    soilShadow.render()
    for prog,_,props,atlas,caster in batches:
        if caster:
            depth=vlDepth if prog is finish else edDepth
            if depth:
                depth.set(dict(fields,worldToClip=shadowVP,_LightDirection=sun,**props),
                          dict(textures,_Atlas431=atlas,_MainTex=atlas))
            else:shadowProg['vp'].write(raw((shadowVP@props['objectToWorld']).T))
            caster.render()
    trees=list(stands(eye,target))
    for matrix,_,shadowVao in trees:
        if shadowVao:
            foliageDepth.set(dict(fields,worldToClip=shadowVP,objectToWorld=matrix,_LightDirection=sun),foliageTextures)
            shadowVao.render()
    rb=ctx.renderbuffer((w,h),4,dtype='f2',samples=args.msaa)
    db=ctx.depth_renderbuffer((w,h),samples=args.msaa)
    fb=ctx.framebuffer([rb],db)
    fb.use()
    fb.clear(depth=1)
    ctx.disable(gl.DEPTH_TEST)
    sky.set(dict(fields,objectToWorld=xform(eye,610)),textures)
    skyV.render()
    ctx.enable(gl.DEPTH_TEST)
    track.set(fields,textures)
    ground.render()
    rail.render()
    for matrix,vao,_ in trees:
        vegetation.set(dict(fields,objectToWorld=matrix),foliageTextures)
        vao.render()
    for prog,vao,props,atlas,_ in batches:
        if prog is glass:
            ctx.enable(gl.BLEND)
            ctx.blend_func=gl.SRC_ALPHA,gl.ONE_MINUS_SRC_ALPHA
            fb.depth_mask=False
        prog.set(dict(fields,**props),dict(textures,_Atlas431=atlas,_MainTex=atlas))
        vao.render()
    fb.depth_mask=True
    ctx.disable(gl.BLEND)
    if args.msaa:
        resolved=ctx.renderbuffer((w,h),4,dtype='f2')
        target=ctx.framebuffer([resolved])
        ctx.copy_framebuffer(target,fb)
    else: target=fb
    hdr=np.frombuffer(target.read(components=3,dtype='f4'),'<f4').reshape(h,w,3)[::-1].copy()
    if args.msaa:
        target.release();resolved.release()
    assert np.isfinite(hdr).all(),name
    # Fixed display curve on both builds, no automatic exposure or retouching.
    v=np.maximum(hdr,0)
    linear=np.clip(v/(.87+.60*v),0,1)
    display=np.where(linear<.00313,12.92*linear,1.055*linear**(1/2.4)-.055)
    im=Image.fromarray(np.uint8(display*255))
    im.save(data/(name+'.png'))
    stats=dict(mean_srgb=float(display.mean()),clipped_channels_pct=float((v>=2.175).mean())*100)
    print(name,'mean sRGB',round(stats['mean_srgb'],4),'clipped channels %',round(stats['clipped_channels_pct'],3),flush=True)
    fb.release();db.release();rb.release()
    return stats
if __name__=='__main__':
    stats=dict(renderer=ctx.info['GL_RENDERER'],width=args.width,msaa=args.msaa)
    stats['views']={name:render(name) for name in args.views}
    (data/'render.json').write_text(json.dumps(stats,indent=2))
