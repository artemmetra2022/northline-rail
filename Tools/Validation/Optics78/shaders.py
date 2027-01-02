"""Validate authored stages with glslang and spirv-val; optionally export for Mesa.
The adapter supplies URP transforms, lighting and macros. This is not Unity import.
Call: python shaders.py PROJECT OUTPUT [--matrix] [--export]
Requires glslangValidator, spirv-val and (for export) spirv-cross on PATH.
"""
import argparse, ast, itertools, json, re, subprocess
from pathlib import Path

parser=argparse.ArgumentParser(description=__doc__)
parser.add_argument("project",type=Path)
parser.add_argument("output",type=Path)
parser.add_argument("--matrix",action="store_true")
parser.add_argument("--export",action="store_true")
args=parser.parse_args()
out=args.output.resolve()
out.mkdir(parents=True,exist_ok=True)
root=args.project.resolve()/"Assets/Rail"
resources=["Resources/Afternoon.shader","World/Resources/Corridor.shader","World/Resources/Flora29/Veg.shader","World/Resources/Flora29/Timber81.shader",
           "Resources/EdGlass.shader","Resources/EdMetal.shader","Resources/VL10/Finish.shader",
           "World/Resources/Forest70/ForestSurface.shader"]

# Keep the same matrix, light and fog conventions as the existing external renderer.
base=Path(__file__).resolve().parents[1]/"render29/compile.py"
shim=next(ast.literal_eval(s.value) for s in ast.parse(base.read_text()).body
          if isinstance(s,ast.Assign) and getattr(s.targets[0],"id","")=="shim")
shim=shim.replace("float3 eye,sunDir,sunTint","float3 camera78,sunDir,sunTint")
shim=shim.replace("Pos eye","Pos camera78").replace("normalize(eye-p)","normalize(camera78-p)")
shim=shim.replace("float4(p,1);}\nfloat3 GetWorldSpace","mul(shadowVP,float4(p,1))*.5+.5;}\nfloat3 GetWorldSpace")
shim=shim.replace("float4 q=mul(shadowVP,shadow);float3 v=q.xyz/q.w*.5+.5;","float3 v=shadow.xyz;")
# URP caster bias is an inset, not an expansion along its normal.
shim=shim.replace("world+dir*.006+n*(.03","world-dir*.006-n*(.012")
shim+="""
#define UNITY_BRANCH [branch]
#define TEXTURECUBE(x) TextureCube<float4> x
#define SAMPLE_TEXTURECUBE(tx,smp,uv) tx.Sample(smp,uv)
#define SAMPLE_TEXTURE2D_BIAS(tx,smp,uv,bias) tx.SampleBias(smp,uv,bias)
#define SAMPLE_TEXTURE2D_GRAD(tx,smp,uv,dx,dy) tx.SampleGrad(smp,uv,dx,dy)
#define unity_FogColor movieFog
#define unity_ObjectToWorld objectToWorld
float4 ApplyShadowClamping(float4 p){return p;}
Light GetMainLight(){Light l;l.direction=sunDir;l.color=sunTint;l.shadowAttenuation=1;return l;}
float MainLightRealtimeShadow(float4 param){return GetMainLight(param).shadowAttenuation;}
float GetMainLightShadowFade(float3 p){float3 d=p-camera78;return smoothstep(17545.,24025.,dot(d,d));}
"""
def expand(src,parent):
    def inc(match):
        name=match[1]
        if name.startswith('Packages/'):
            return ''
        f=parent/name
        return expand(f.read_text(),f.parent)
    return re.sub(r'#include\s+"([^"]+)"',inc,src)

def invoke(cmd, **kwargs):
    r=subprocess.run(cmd,capture_output=True,text=True,**kwargs)
    if r.returncode:
        raise RuntimeError(f"{' '.join(map(str,cmd))}\n{r.stdout}\n{r.stderr}")
    return r.stdout

def translate(stem,sp):
    glsl=invoke(['spirv-cross',sp,'--version','450','--separate-shader-objects'])
    for k,i in [('Scene',0),('_Global',1),('UnityPerMaterial',2)]:
        glsl=re.sub(r'layout\(binding = \d+, std140\) uniform '+k,
                    f'layout(binding = {i}, std140) uniform {k}',glsl)
    if 'No extension available for FP16.' in glsl:
        glsl=re.sub(r'#if defined\(GL_AMD_gpu_shader_half_float\).*?#endif\n','',glsl,flags=re.S)
        glsl=glsl.replace('float16_t','float')
    (out/stem).write_text(glsl)
    (out/(stem+'.json')).write_text(invoke(['spirv-cross',sp,'--reflect']))

counts={}
for rel in resources:
    f=root/rel
    source=f.read_text()
    shared='\n'.join(re.findall('HLSLINCLUDE(.*?)ENDHLSL',source,re.S))
    for k,src in enumerate(re.findall('HLSLPROGRAM(.*?)ENDHLSL',source,re.S)):
        if 'ShadowCasterPass.hlsl' in src:
            continue # URP-only pass, not authored here.
        stem=f.stem+('Shadow' if k else '')
        names=re.findall(r'#pragma\s+(vertex|fragment)\s+(\w+)',src)
        assert len(names)==2
        variant_lines=re.findall(r'#pragma\s+multi_compile(?:_local_fragment|_local|_fragment)?\s+(_ .+)',src)
        switches=[s.split() for s in variant_lines]
        combinations=list(itertools.product(*switches)) if args.matrix else []
        default=[next((x for x in group if x in ('_MAIN_LIGHT_SHADOWS_CASCADE','_SHADOWS_SOFT_MEDIUM')),'_') for group in switches]
        variants=[tuple(default)]+[v for v in combinations if list(v)!=default]
        stand=['NL_STAND74' if 'NL_STAND74' in options else setting
               for options,setting in zip(switches,default)]
        if args.export and stand!=default and tuple(stand) not in variants:variants.append(tuple(stand))
        body=expand(re.sub(r'^\s*#pragma[^\n]*','',shared+'\n'+src,flags=re.M),f.parent)
        counts[stem]=0
        for v,variant in enumerate(variants):
            defs=[f'-D{x}=1' for x in variant if x!='_']
            h=out/(stem+'.hlsl')
            h.write_text(shim+body)
            for typ,entry in names:
                stage='vert' if typ=='vertex' else 'frag'
                sp=out/(stem+'.'+stage+'.spv')
                invoke(['glslangValidator','-D','-V','--target-env','vulkan1.1','--auto-map-bindings',
                        '--auto-map-locations','-S',stage,'-e',entry,*defs,'-o',sp,h])
                invoke(['spirv-val','--target-env','vulkan1.1',sp])
                if args.export and not v:translate(stem+'.'+stage,sp)
                if args.export and v and list(variant)==stand:translate(stem+'Stand.'+stage,sp)
                counts[stem]+=1
        print(f'{stem}: {len(variants)} lighting/material combinations × 2 stages')
print(f'PASS: {sum(counts.values())} SPIR-V stages validated (URP adapter, not Unity).')
(out/'checks.json').write_text(json.dumps(counts,indent=2))
