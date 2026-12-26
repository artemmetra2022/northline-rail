"""External offline renderer compiler. The shipped HLSL forward stages are used unmodified
except for an explicit Unity adapter; no URP validation or image equivalence is claimed.
"""
from pathlib import Path
import tempfile,re,argparse,subprocess
p=argparse.ArgumentParser()
p.add_argument('project',type=Path);p.add_argument('output',type=Path)
p.add_argument('--tools',type=Path,required=True,help='directory containing glslangValidator, spirv-val, spirv-cross')
p.add_argument('--extra',nargs='*',default=[],help='additional Shader resource stems relative to Assets/Rail')
a=p.parse_args()
r=a.project.resolve()/'Assets/Rail';out=a.output.resolve();out.mkdir(parents=True,exist_ok=True)
shim='''
#define TEXTURE2D(x) Texture2D<float4> x
#define SAMPLER(x) SamplerState x
#define SAMPLE_TEXTURE2D(tx,smp,uv) tx.Sample(smp,uv)
#define CBUFFER_START(x) cbuffer x {
#define CBUFFER_END };
#define _WorldSpaceCameraPos eye
#define UNITY_VERTEX_INPUT_INSTANCE_ID
#define UNITY_SETUP_INSTANCE_ID(x)
#define UNITY_NEAR_CLIP_VALUE -1.0
#define FRONT_FACE_TYPE bool
#define FRONT_FACE_SEMANTIC SV_IsFrontFace
#define IS_FRONT_VFACE(face,a,b) ((face)?(a):(b))
cbuffer Scene {float4x4 objectToWorld,worldToClip,shadowVP;float4 _Time;float3 eye,sunDir,sunTint;float strength;float4 movieFog,movieAmbient,movieGround,movieEquator;float receiveShadow;};
TEXTURE2D(_Shadow29);
SAMPLER(sampler_Shadow29);
float3 TransformObjectToWorld(float3 p){return mul(objectToWorld,float4(p,1)).xyz;}
float4 TransformWorldToHClip(float3 p){return mul(worldToClip,float4(p,1));}
float4 TransformObjectToHClip(float3 p){return TransformWorldToHClip(TransformObjectToWorld(p));}
float3 TransformObjectToWorldNormal(float3 n){return normalize(mul((float3x3)objectToWorld,n));}
float4 TransformWorldToShadowCoord(float3 p){return float4(p,1);}
float3 GetWorldSpaceNormalizeViewDir(float3 p){return normalize(eye-p);}
float3 ApplyShadowBias(float3 world,float3 n,float3 dir){return world+dir*.006+n*(.03*(1-saturate(dot(n,dir))));}
float3 SafeNormalize(float3 v){return v*rsqrt(max(.0000001,dot(v,v)));}
float ComputeFogFactor(float z){return saturate((abs(z)-movieFog.w)/max(1.0,movieAmbient.w-movieFog.w));}
float3 MixFog(float3 a,float f){return lerp(a,movieFog.rgb,f);}
float3 SRGBToLinear(float3 v){return pow(max(v,0),2.2);}
float3 SampleSH(float3 n){return n.y>=0?lerp(movieEquator.rgb,movieAmbient.rgb,saturate(n.y)):lerp(movieEquator.rgb,movieGround.rgb,saturate(-n.y));}
struct Light{float3 direction,color;float shadowAttenuation;};
Light GetMainLight(float4 shadow){
 Light s;s.direction=sunDir;s.color=sunTint;s.shadowAttenuation=1;
 float4 q=mul(shadowVP,shadow);float3 v=q.xyz/q.w*.5+.5;
 if(receiveShadow>.5 && all(v>0.0) && all(v<1.0)){
   float shade=0;
   [unroll]for(int x=-1;x<=1;x++){[unroll]for(int y=-1;y<=1;y++){float d=_Shadow29.SampleLevel(sampler_Shadow29,v.xy+float2(x,y)/2048.0,0).r;shade+=v.z-0.0007<=d?1.0:0.0;}}
   s.shadowAttenuation=lerp(1,shade/9.0,strength);
 }
 return s;
}
'''
files=['Resources/Afternoon.shader','World/Resources/Corridor.shader','World/Resources/FieldRain.shader']+a.extra
with tempfile.TemporaryDirectory() as t:
 for rel in files:
  f=r/rel
  for i,s in enumerate(re.findall(r'HLSLPROGRAM(.*?)ENDHLSL',f.read_text(),re.S)):
   if 'ShadowCasterPass.hlsl' in s:continue
   if i>0 and f.stem!='Veg':continue
   stem=f.stem+('Shadow' if i>0 else '')
   names=re.findall(r'#pragma\s+(vertex|fragment)\s+(\w+)',s);assert len(names)==2
   s=re.sub(r'^\s*#pragma[^\n]*','',s,flags=re.M)
   def inc(m):
    n=m.group(1)
    if n.startswith('Packages/'):return ''
    x=f.parent/n
    return re.sub(r'#include\s+"([^"]+)"',inc,x.read_text())
   s=re.sub(r'#include\s+"([^"]+)"',inc,s)
   h=Path(t)/(stem+'.hlsl');h.write_text(shim+s)
   for typ,entry in names:
    stage={'vertex':'vert','fragment':'frag'}[typ];sp=Path(t)/(stem+'.'+stage+'.spv')
    subprocess.run([str(a.tools/'glslangValidator'),'-D','-V','--target-env','vulkan1.1','--auto-map-locations','--auto-map-bindings','-S',stage,'-e',entry,'-o',str(sp),str(h)],check=True)
    subprocess.run([str(a.tools/'spirv-val'),'--target-env','vulkan1.1',str(sp)],check=True)
    dest=out/(stem+'.'+stage)
    subprocess.run([str(a.tools/'spirv-cross'),str(sp),'--version','450','--separate-shader-objects','--output',str(dest)],check=True)
    # llvmpipe has no vendor FP16 GLSL extensions. Keep the rounded SPIR-V constant values;
    # remove only the optional half-type cast for this external FP32 display path.
    glsl=dest.read_text()
    glsl=re.sub(r'layout\(binding = \d+, std140\) uniform _Global','layout(binding = 1, std140) uniform _Global',glsl)
    if 'No extension available for FP16.' in glsl:
     glsl=re.sub(r'#if defined\(GL_AMD_gpu_shader_half_float\).*?#endif\n','',glsl,flags=re.S)
     glsl=glsl.replace('float16_t','float')
     if re.search(r'\bf16|\bi16|\bu16',glsl):raise ValueError('unsupported explicit FP16 vector/integer operation')
    dest.write_text(glsl)
    with (out/(stem+'.'+stage+'.json')).open('w') as stream:subprocess.run([str(a.tools/'spirv-cross'),str(sp),'--reflect'],stdout=stream,check=True)


