"""Stationary screen-space silhouette across the two old LOD boundaries.
Counts surviving MSAA samples of single trees at fixed apparent height, not FPS.
Uses the actual shader exports from shaders.py --export, see trees.py."""
import math
import numpy as np
from trees import (ctx,gl,data,args,models,near,flora,vegetation,stands,submit,
    foliageTextures,layers,basis,rect,perspective)
def check():
    w=192
    rb=ctx.renderbuffer((w,w),4,samples=4)
    db=ctx.depth_renderbuffer((w,w),samples=4)
    fb=ctx.framebuffer([rb],db);fb.use()
    ctx.enable(gl.DEPTH_TEST)
    ctx.disable(gl.CULL_FACE|gl.BLEND)
    sun=np.array([.25,.84,-.30])
    height=14
    counts={80:[],81:[]}
    legs=0;remote=[];winter=[]
    for species in range(5):
        for az in (0.,.77,1.59,2.52):
            root=np.array([14+species*9,0,-1+az*3],dtype=np.float32)
            x,z=np.float32(math.cos(az)*height),np.float32(math.sin(az)*height)
            m=np.array([[x,0,-z,root[0]],[0,height,0,0],[z,0,x,root[2]],[0,0,0,1]])
            layout=dict(a_position=np.tile(root,(12,1)),a_axis=np.tile([x,z,height],(12,1)),
                a_uv=np.column_stack([np.arange(12)+species*12,np.zeros(12)]))
            faces=4*np.arange(3)[:,None]+[0,1,2,0,2,3]
            for version in (80,81):
                draw=stands[version]
                sheet=draw.mesh(layout,faces)
                close=vegetation if version==80 else near
                branches=flora[species,0][0] if version==80 else models[species][0]
                def render(d,actual=False,bare=False):
                    eye=root+[0,0,-d]
                    extent=math.tan(math.radians(32))*w/936 if actual else 9/d
                    vp=perspective(eye,root+[0,7,0],math.degrees(2*math.atan(extent)),1,.021)
                    base=dict(camera78=eye,worldToClip=vp,objectToWorld=m,shadowVP=np.eye(4),
                        _Time=(.4,8,16,24),_NLCardBasis74=basis,_NLCardUv74=rect,
                        _NLCardY74=[-.02,1.02,0,0],_NLTreeEye74=[*eye,1140**2],
                        _NLTreeLod74=[72**2,270**2,72*.89,1/(72*.11)],
                        _NLTreeRear74=[0]*4,sunDir=sun,sunTint=(1,1,1),movieAmbient=[1,1,1,600])
                    base["_NLSeason"]=(0,0,int(bare),1)
                    def frame():
                        fb.clear(depth=1)
                        if d<72:
                            close.set(base,foliageTextures)
                            branches.render()
                        draw.set(base,layers[version])
                        sheet.render()
                    # Read final coverage once per sample; occlusion queries would
                    # count intersections within each 3D tree more than once.
                    frame()
                    ctx.depth_func='>'
                    cover=submit(full)[1]
                    ctx.depth_func='<='
                    return cover
                values=np.array([render(d) for d in np.arange(63.75,72.51,.25)])
                far=np.array([render(d) for d in [269.75,270,270.25]])
                if values.min()<=0 or far.min()<=0:raise ValueError((version,species,az,values,far))
                jumps=np.abs(np.diff(values))/values.max()
                counts[version].append([jumps.max(),np.abs(np.diff(far)).max()/far.max(),values[0],values[-1],far[-1]])
                if version==81:
                    if species>=3:
                        bare=np.array([render(d,False,True) for d in np.arange(63.75,72.51,.25)])
                        assert bare.min()>0
                        winter.append(np.abs(np.diff(bare)).max()/bare.max())
                    for d in [90,155,269,270,271,375,500,700,900,1100,1139]:
                        remote.append((render(d,True),species,az,d,False))
                        if species>=3:remote.append((render(d,True,True),species,az,d,True))
                sheet.release()
                legs+=len(values)+len(far)
    for version,values in counts.items():
        a=np.array(values)
        print(version, 'mean/worst largest relative coverage step at near and far',a[:,:2].mean(0),a[:,:2].max(0),flush=True)
        for k,r in enumerate(a.reshape(5,4,5)):
            print(version,k,np.round(r.mean(0),4))
    print('288 separate bare-birch near renders, mean/worst maximum coverage step:',np.mean(winter),max(winter))
    print(len(remote),'single trees to 1139 m at nominal lens; least visible sample count:',min(remote))
    assert min(remote)[0]>0
    print(legs,'renders, single-tree coverage only; not a popping or stutter guarantee')
    assert all(np.mean(counts[81],axis=0)[:2]<np.mean(counts[80],axis=0)[:2])
prog=ctx.program(vertex_shader="""#version 450
void main(){ vec2 p=vec2((gl_VertexID<<1)&2,gl_VertexID&2); gl_Position=vec4(p*2.-1.,1.,1.); }""",
                 fragment_shader="""#version 450
out float result;void main(){result=1.;}""")
quad=ctx.vertex_array(prog,[])
# Submit exactly one fullscreen triangle.
def full():quad.render(vertices=3)
check()
