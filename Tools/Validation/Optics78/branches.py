"""Bake all 28 tree projections with depth and 4x MSAA using the project's own
NF29 trees and the winter geometry emitted by Gpu78 --trees81. The horizontal
extent and camera direction are those of each respective NF29 card. No external
assets. Run: python branches.py PROJECT OUT_DIR/trees81.bin OUTPUT.png
"""
from pathlib import Path
from PIL import Image
import moderngl as gl
import gzip,numpy as np,sys
project,source,output=map(Path,sys.argv[1:])
ctx=gl.create_standalone_context(backend="egl")
trees={}
flora=project/'Assets/Rail/World/Resources/Flora29'
with source.open("rb") as f,gzip.open(flora/'Meshset.bytes') as g:
    g.read(8)
    for k in range(5):
        n,m=np.fromfile(f,'<i4',2)
        detail=np.fromfile(f,np.dtype([('layer','u1',(4,)),('uv','<f4',(2,))]),n)
        if k>=3:v=np.fromfile(f,'<f4',n*3).reshape(n,3)
        for level in range(3):
            nv,ni=np.frombuffer(g.read(8),'<i4')
            model=np.frombuffer(g.read(nv*52),'<f4').reshape(nv,13)
            indices=g.read(ni*2)
            if level==0:
                assert (n,m)==(nv,ni)
                fields=[model[:,3:6],detail['uv'],detail['layer']]
                trees[k]=(np.column_stack([model[:,:3]]+fields),indices)
                if k>=3:trees[k+2]=(np.column_stack([v]+fields),indices)
    basis=np.fromfile(f,'<f4',100).reshape(25,4)

size=(1024,2048)
samples=ctx.texture(size,4,samples=4)
screen=ctx.framebuffer([samples],ctx.depth_renderbuffer(size,samples=4))
screen.use()
screen.clear(0,0,0,0)
ctx.enable(gl.DEPTH_TEST)
shader=ctx.program(vertex_shader="""#version 330
in vec3 position,normal;
in vec4 color;
in vec2 uv;
uniform vec2 axis;
uniform bool winter;
out vec3 shade;
out vec2 coord;
flat out float tile;
void main(){
    vec3 p=position;
    tile=color.w;
    bool twig=winter&&tile==20.;
    if(twig)tile=19.;
    float y=p.y;
    if(tile==7.||tile==8.)
        p.xz-=vec2(.022,.032)*smoothstep(0.,.18,y)*(1.-smoothstep(.22,.54,y));
    float angle=dot(p.xz,normalize(axis));
    float radius=length(p.xz);
    if(tile==8.)p.y-=.032*clamp(radius*radius*21.,0.,1.);
    float x=dot(p.xz,-axis)/dot(axis,axis);
    float z=dot(p.xz,normalize(vec2(-axis.y,axis.x)));
    gl_Position=vec4(x,(p.y+.02)/.52-1.,z,1.);
    vec3 c=pow(color.rgb/255.,vec3(2.2));
    coord=uv;
    if(tile==8.){
        coord=vec2(.336+.327*clamp((uv.x-.169)*1.53,0.,1.),.668+.329*uv.y);
        c*=mix(vec3(.67,.75,.86),vec3(1.12,1.16,1.27),clamp(1.085-uv.y,0.,1.));
        tile=1.;
    }else if(tile==7.){
        coord*=vec2(2.,1.8);c*=vec3(.69,.78,.85);
    }else if(tile==20.)c*=.74+.48*clamp(uv.y+.095,0.,1.);
    if(twig)c*=vec3(.37,.31,.27);
    // Retain internal occlusion and light on the branch tips only; sky,
    // sun, fog, precipitation and seasons are all applied by the game.
    shade=c*(.74+.14*normal.y+.31*clamp(radius*4.,0.,1.)+.22*abs(angle));
}""",fragment_shader="""#version 330
uniform sampler2D atlas;
in vec3 shade;
in vec2 coord;
flat in float tile;
out vec4 outPixel;
void main(){
    float k=tile==7.?13.:tile;
    vec2 grid=vec2(mod(k,8.),floor(k/8.));
    bool wood=k==2.||k==13.||k==19.;
    vec2 t=wood?fract(coord):clamp(coord,0.,1.);
    if(tile==7.)t.y=.46+.53*abs(2.*t.y-1.);
    vec2 uv=(grid+.003+.994*t)/8.;
    vec4 texel=textureGrad(atlas,uv,dFdx(coord)*.12425,dFdy(coord)*.12425);
    if(!wood&&texel.a<.4)discard;
    outPixel=vec4(pow(shade*texel.rgb,vec3(1./2.2)),1.);
}
""")
art=Image.open(flora/'Atlas.png').convert('RGBA')
atlas=ctx.texture(art.size,4,art.tobytes(),internal_format=0x8c43)
atlas.build_mipmaps()
atlas.use(0)
for k,(v,idx) in trees.items():
    vertices=ctx.buffer(v.astype('f4').tobytes())
    vao=ctx.vertex_array(shader,[(vertices,'3f 3f 2f 4f','position','normal','uv','color')],ctx.buffer(idx),index_element_size=2)
    for j,view in enumerate((0,1,2,4)):
        shader['axis']=tuple(basis[(k if k<5 else k-2)*5+view,:2])
        shader['winter']=k>=5
        ctx.viewport=(256*j+2,k*256+2,252,252)
        vao.render()
resolved=ctx.simple_framebuffer(size,components=4)
resolved.use()
ctx.disable(gl.DEPTH_TEST)
samples.use(0)
resolver=ctx.program(vertex_shader="""#version 330
void main(){vec2 p=vec2((gl_VertexID<<1)&2,gl_VertexID&2);gl_Position=vec4(p*2.-1.,0.,1.);}""",
    fragment_shader="""#version 330
uniform sampler2DMS layers;
out vec4 result;
void main(){
    vec4 v=vec4(0.);
    for(int i=0;i<4;i++)v+=texelFetch(layers,ivec2(gl_FragCoord.xy),i);
    // Straight alpha with coverage on fine twigs. A neutral dark foliage
    // colour in clear texels avoids white rims in external mip generators.
    vec3 rgb=v.a>0.?v.rgb/v.a:vec3(.18,.22,.11);
    result=vec4(rgb,v.a*.25);
}""")
ctx.vertex_array(resolver,[]).render(vertices=3)
# Bottom row is the first row in the file; the shader uses 1-v coordinates.
Image.frombytes("RGBA",size,resolved.read(components=4)).save(output,optimize=True)
