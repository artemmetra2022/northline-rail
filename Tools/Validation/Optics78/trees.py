"""Software *tree* comparison. Uses the same command line as render.py.
No vehicle/dashboard mask, particle effects, full grass field, or Android timing.
The A/B files come from Gpu78/run.py --trees81 OUT; glslang export required.
"""
import ctypes as C
import json
import numpy as np
from PIL import Image
from render import (args,data,gl,ctx,Surface,foliageTextures,foliageDepth,vegetation,
    track,textures,flora,flora_inputs,sky,skyV,shadowProg,sfbo,view,perspective,
    cast,raw,xform,load,root)
layers={80:foliageTextures,81:dict(foliageTextures,_MainTex=load(root/'Rail/World/Resources/Flora29/Crowns81.png'))}
near=Surface('Timber81')
casters=Surface('Timber81Shadow')
stands={80:Surface('VegStand'),81:Surface('Timber81Stand')}
models={}
coverage={}
for version,name in [(80,'Veg'),(81,'Timber81')]:
    coverage[version]=(Surface(name,True),Surface(name+'Stand',True),{})
with (data/'trees81.bin').open('rb') as f:
    for species in range(5):
        attrs,ix=flora_inputs[species,0]
        nv,ni=np.fromfile(f,'<i4',2)
        assert nv==len(attrs['a_position']) and ni==len(ix)
        v=np.fromfile(f,np.dtype([('layer','u1',(4,)),('uv','<f4',(2,))]),nv)
        attrs=dict(attrs,a_color=v['layer']/255,a_uv=v['uv'])
        attrs['a_frost']=np.fromfile(f,'<f4',nv*3).reshape(nv,3) if species>=3 else attrs['a_position']
        for ver,(program,_,meshes) in coverage.items():
            meshes[species]=program.mesh(attrs if ver==81 else flora_inputs[species,0][0],ix)
        models[species]=(near.mesh(attrs,ix),casters.mesh(attrs,ix))
    basis,rect=np.fromfile(f,'<f4',200).reshape(2,25,4)
    assert not f.read(1)

# OpenGL's fragment invocation query includes helper lanes and killed fragments.
# These are renderer-specific workload counters, not timings or an FPS forecast.
lib=C.CDLL('libGL.so.1')
assert 'GL_ARB_pipeline_statistics_query' in ctx.extensions
def submit(call):
    ids=(C.c_uint*2)()
    lib.glGenQueries(2,ids)
    for k,target in enumerate((0x82F4,0x8914)):lib.glBeginQuery(target,ids[k])
    call()
    for target in (0x82F4,0x8914):lib.glEndQuery(target)
    result=[]
    for i in ids:
        r=C.c_uint()
        lib.glGetQueryObjectuiv(i,0x8866,C.byref(r))
        result.append(r.value)
    lib.glDeleteQueries(2,ids)
    assert ctx.error=='GL_NO_ERROR'
    return result

def capture(mark,version):
    detail=[];strips=[];scene=[];hulls=[]
    with (data/f'{mark}-{version}.bin').open('rb') as f:
        eye,forward,tail=np.fromfile(f,'<f4',9).reshape(3,3)
        while (kind:=int(np.fromfile(f,'<i4',1)[0]))>=0:
            level,mode=np.fromfile(f,'<i4',2)
            a,b,h,x,y,z=np.fromfile(f,'<f4',6)
            m=np.array([[a,0,-b,x],[0,h,0,y],[b,0,a,z],[0,0,0,1]])
            assert kind>=5 or level==0
            detail.append((kind,level,mode,m))
        while (n:=int(np.fromfile(f,'<i4',1)[0]))>=0:
            v=np.fromfile(f,'<f4',8*n).reshape(n,8)
            ix=4*np.arange(n//4)[:,None]+[0,1,2,0,2,3]
            layout=dict(a_position=v[:,:3],a_axis=v[:,3:6],a_uv=v[:,6:])
            strips.append(stands[version].mesh(layout,ix))
            hulls.append(coverage[version][1].mesh(layout,ix))
        assert not f.read(1)
    with (data/f'{mark}-scene.bin').open('rb') as f:
        while len(d:=np.fromfile(f,'<i4',2)):
            nv,ni=d
            v=np.fromfile(f,np.dtype([('p','<f4',(3,)),('n','<f4',(3,)),('c','u1',(4,))]),nv)
            ix=np.fromfile(f,'<i4',ni)
            scene.append((track.mesh(dict(v_position=v['p'],v_normal=v['n'],v_paint=v['c']/255),ix),cast(v['p'],ix)))
    return eye,forward,tail,scene,detail,strips,hulls

def render81(mark,weather,version):
    eye,forward,tail,scene,detail,strips,hulls=capture(mark,version)
    a=np.fromfile(data/(weather+'.bin'),'<f4')
    sun=a[:3];tint=a[3:6]**2.2*a[6]
    fog,ambient,equator,earth=a[8:20].reshape(4,3)**2.2
    w=args.width;h=round(w*936/2048)
    vp=perspective(eye,eye+forward,64,w/h,.021)
    centre=eye+forward*15
    ortho=np.diag([1/72,1/72,-2/190,1])
    ortho[2,3]=-1
    shadowVP=ortho@view(centre+sun*95,centre)
    fields=dict(camera78=eye,worldToClip=vp,objectToWorld=np.eye(4),shadowVP=shadowVP,_Time=(.4,8,16,24),
                strength=a[7],_SunDir=sun,sunDir=sun,sunTint=tint,movieFog=(*fog,a[20]),
                movieAmbient=(*ambient,a[21]),movieGround=(*earth,0),movieEquator=(*equator,0),
                _NLWet=a[22:26],_NLSeason=a[26:30],_NLAtmo=a[30:34],_NLSnowCover=a[34],_NLFogDensity=a[35],
                _NLUltraLighting=a[36],_NLSurface78=a[37],_SurfaceMaps29=[1,.92,145,1],receiveShadow=1.,
                _NLCardBasis74=basis,_NLCardUv74=rect,_NLCardY74=[-.02,1.02,0,0],
                _NLTreeEye74=[*eye,1140**2],_NLTreeLod74=[72**2,270**2,72*.89,1/(72*.11)],
                _NLTreeRear74=[*tail,0],_LightDirection=sun)
    for j in range(3):fields['_NLStationLamp'+str(j)]=(0,-9999,0,1)
    sfbo.use();sfbo.clear(depth=1)
    ctx.disable(gl.CULL_FACE|gl.BLEND)
    ctx.enable(gl.DEPTH_TEST)
    ctx.depth_func='<='
    shadowProg['vp'].write(raw(shadowVP.T))
    for _,v in scene:v.render()
    def batch(shadow=False,meadow=False):
        for kind,level,mode,m in detail:
            if (kind>=5)!=meadow:continue
            if (shadow and mode==0) or (not shadow and mode==2):continue
            new=version==81 and not meadow
            owner=(casters if new else foliageDepth) if shadow else (near if new else vegetation)
            vao=(models[kind] if new else flora[kind,level])[int(shadow)]
            owner.set(dict(fields,worldToClip=shadowVP if shadow else vp,objectToWorld=m),foliageTextures)
            vao.render()
    shadow=submit(lambda:batch(shadow=True))
    rb=ctx.renderbuffer((w,h),4,dtype='f2',samples=args.msaa)
    db=ctx.depth_renderbuffer((w,h),samples=args.msaa)
    fb=ctx.framebuffer([rb],db)
    fb.use();fb.clear(depth=1)
    ctx.disable(gl.DEPTH_TEST)
    sky.set(dict(fields,objectToWorld=xform(eye,610)),textures);skyV.render()
    ctx.enable(gl.DEPTH_TEST)
    track.set(fields,textures)
    for vao,_ in scene:vao.render()
    batch(meadow=True)
    branches=submit(batch)
    def crown():
        stands[version].set(fields,layers[version])
        for vao in strips:vao.render()
    cards=submit(crown)
    tex=ctx.renderbuffer((w,h),4,dtype='f2')
    target=ctx.framebuffer([tex])
    ctx.copy_framebuffer(target,fb)
    hdr=np.frombuffer(target.read(components=3,dtype='f4'),'<f4').reshape(h,w,3)[::-1].copy()
    assert np.isfinite(hdr).all()
    v=np.maximum(hdr,0)
    linear=np.clip(v/(.87+.60*v),0,1)
    display=np.where(linear<.00313,12.92*linear,1.055*linear**(1/2.4)-.055)
    Image.fromarray(np.uint8(display*255)).save(data/f'view-{mark}-{weather}-{version}.png')
    # Replay the same transformed vertices with a constant fragment,
    # no depth rejection, no alpha test, no actual lighting. This measures
    # only projected input area (sample count), including overlap and holes.
    fb.use()
    ctx.disable(gl.DEPTH_TEST)
    solid,sheet,full=coverage[version]
    def area():
        for kind,level,mode,m in detail:
            if kind>=5 or mode==2:continue
            solid.set(dict(fields,objectToWorld=m),foliageTextures)
            full[kind].render()
    def sheets():
        sheet.set(fields,foliageTextures)
        for vao in hulls:vao.render()
    out=dict(near=branches,shadow=shadow,cards=cards,projectedNear=submit(area)[1],projectedCards=submit(sheets)[1])
    print(mark,weather,version,out,flush=True)
    for obj in [target,tex,fb,db,rb,*strips,*hulls,*[m for t in scene for m in t]]:obj.release()
    return out

if __name__=='__main__':
    views=args.views if args.views and args.views[0].isdigit() else [5900,6950,7048,7150,7250]
    results={}
    for s in views:
        for weather in (('day','spring','rain','snow','night') if int(s)==7048 else ('day',)):
            results[str(s)+weather]=[render81(s,weather,n) for n in (80,81)]
    (data/'trees81.json').write_text(json.dumps(results,indent=2))
