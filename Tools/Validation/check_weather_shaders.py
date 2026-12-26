"""Compile the shipped programmable passes to Vulkan SPIR-V with glslang and validate them.
A small adapter implements Unity transforms/lights/texture macros. This is not Unity's
shader importer, a driver benchmark or a substitute for testing the actual URP variants.
"""
from pathlib import Path
import tempfile,re,argparse,subprocess,shutil
ap=argparse.ArgumentParser();ap.add_argument('--glslang',default=shutil.which('glslangValidator'));ap.add_argument('--spirv-val',default=shutil.which('spirv-val'));ap.add_argument('--export-glsl',type=Path);ap.add_argument('--spirv-cross',default=shutil.which('spirv-cross'));args=ap.parse_args()
if not args.glslang or not args.spirv_val:ap.error('Install glslangValidator and spirv-val, or pass their absolute paths.')
root=Path(__file__).resolve().parents[2]/'Assets/Rail'
shim='''
#define TEXTURE2D(x) Texture2D<float4> x
#define SAMPLER(x) SamplerState x
#define SAMPLE_TEXTURE2D(tx,smp,uv) tx.Sample(smp,uv)
#define CBUFFER_START(x) cbuffer x {
#define CBUFFER_END };
cbuffer Scene {float4x4 objectToWorld,worldToClip;float4 _Time;float3 eye,sunDir,sunTint;float strength;float4 movieFog,movieAmbient,movieGround;};
#define _WorldSpaceCameraPos eye
float3 TransformObjectToWorld(float3 p){return mul(objectToWorld,float4(p,1)).xyz;}
float4 TransformWorldToHClip(float3 p){return mul(worldToClip,float4(p,1));}
float4 TransformObjectToHClip(float3 p){return TransformWorldToHClip(TransformObjectToWorld(p));}
float3 TransformObjectToWorldNormal(float3 n){return normalize(mul((float3x3)objectToWorld,n));}
float4 TransformWorldToShadowCoord(float3 p){return float4(p,1);}
float3 GetWorldSpaceNormalizeViewDir(float3 p){return normalize(eye-p);}
float3 SafeNormalize(float3 v){return v*rsqrt(max(.0000001,dot(v,v)));}
float ComputeFogFactor(float z){return saturate((abs(z)-movieFog.w)/max(1.0,movieAmbient.w-movieFog.w));}
float3 MixFog(float3 a,float f){return lerp(a,movieFog.rgb,f);}
float3 SRGBToLinear(float3 v){return pow(max(v,0),2.2);}
float3 SampleSH(float3 n){return lerp(movieGround.rgb,movieAmbient.rgb,saturate(.5+.5*n.y));}
struct Light{float3 direction,color;float shadowAttenuation;};
Light GetMainLight(float4 shadow){Light s;s.direction=sunDir;s.color=sunTint;s.shadowAttenuation=strength;return s;}
'''
files=['Resources/Afternoon.shader','World/Resources/Corridor.shader','World/Resources/Passenger.shader','World/Resources/Environment39/Crowd39.shader',
       'World/Resources/StationType.shader','World/Resources/WindRain.shader','World/Resources/FieldRain.shader','World/Resources/PassengerContact.shader']
outcomes=[]
with tempfile.TemporaryDirectory(prefix='northline-hlsl-') as td:
 tmp=Path(td)
 for rel in files:
  f=root/rel
  for number,src in enumerate(re.findall(r'HLSLPROGRAM(.*?)ENDHLSL',f.read_text(),re.S)):
   if 'ShadowCasterPass.hlsl' in src:continue # untouched URP-library-only pass, not authored here
   names=re.findall(r'#pragma\s+(vertex|fragment)\s+(\w+)',src);assert len(names)==2
   src=re.sub(r'^\s*#pragma[^\n]*','',src,flags=re.M)
   def inc(m):
    n=m.group(1)
    if n.startswith('Packages/'):return ''
    x=f.parent/n
    if not x.is_file():raise RuntimeError('Missing project shader include '+n)
    return x.read_text()
   src=re.sub(r'#include\s+"([^"]+)"',inc,src)
   h=tmp/(f.stem+str(number)+'.hlsl');h.write_text(shim+src)
   for typ,entry in names:
    stage='vert' if typ=='vertex' else 'frag';sp=tmp/(f.stem+stage+'.spv')
    cmd=[args.glslang,'-D','-V','--target-env','vulkan1.1','--auto-map-locations','--auto-map-bindings','-S',stage,'-e',entry,'-o',str(sp),str(h)]
    r=subprocess.run(cmd,capture_output=True,text=True)
    if r.returncode:raise SystemExit(f'{rel}/{stage}\n{r.stdout}\n{r.stderr}')
    subprocess.run([args.spirv_val,'--target-env','vulkan1.1',str(sp)],check=True)
    outcomes.append((f.stem,stage,sp.stat().st_size))
    if args.export_glsl:
     if not args.spirv_cross:ap.error('Provide spirv-cross for OpenGL translation.')
     args.export_glsl.mkdir(parents=True,exist_ok=True)
     dest=args.export_glsl/(f.stem+'.'+stage)
     subprocess.run([args.spirv_cross,str(sp),'--version','450','--separate-shader-objects','--output',str(dest)],check=True)
     with dest.with_suffix('.'+stage+'.json').open('w') as stream:subprocess.run([args.spirv_cross,str(sp),'--reflect'],stdout=stream,check=True)
print('PASS:',len(outcomes),'authored vertex/fragment stages compiled to SPIR-V and validated with a headless URP adapter;',sum(x[2] for x in outcomes),'binary bytes.')
for n in sorted(set(x[0] for x in outcomes)):print('   ',n,':',', '.join(k for s,k,b in outcomes if s==n))
