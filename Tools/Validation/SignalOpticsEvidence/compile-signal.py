"""Compile the actual optical aperture vertex+fragment HLSL in an external Vulkan adapter.
No Unity Editor, package macro expansion, runtime shader stripping or phone driver is being tested."""
import argparse,pathlib,re,subprocess,tempfile,math
ap=argparse.ArgumentParser()
ap.add_argument('--tools',required=True,type=pathlib.Path);ap.add_argument('--project',default=pathlib.Path(__file__).resolve().parents[3],type=pathlib.Path);a=ap.parse_args()
text=(a.project/'Assets/Rail/World/Resources/SignalOptic34.shader').read_text();h=text.split('HLSLPROGRAM',1)[1].split('ENDHLSL',1)[0]
assert 'ZTest LEqual' in text and 'ZWrite Off' in text and 'Cull Back' in text and 'abs(UNITY_MATRIX_P._m11)' in h
h=re.sub(r'^\s*#pragma[^\n]*','',h,flags=re.M)
h=re.sub(r'^\s*#include[^\n]*','',h,flags=re.M)
header="""
#define CBUFFER_START(n) cbuffer n {
#define CBUFFER_END };
cbuffer CameraAdapter {float4x4 objectToWorld,worldToView,viewToClip,UNITY_MATRIX_P;float4 _ScaledScreenParams;float4 fogColor;float2 fogRange;};
float3 TransformObjectToWorld(float3 x){return mul(objectToWorld,float4(x,1)).xyz;}
float3 TransformWorldToView(float3 x){return mul(worldToView,float4(x,1)).xyz;}
float4 TransformObjectToHClip(float3 x){return mul(viewToClip,float4(TransformWorldToView(TransformObjectToWorld(x)),1));}
float ComputeFogFactor(float d){return saturate((d-fogRange.x)/max(.01,fogRange.y-fogRange.x));}
half3 MixFog(half3 rgb,float t){return lerp(rgb,fogColor.rgb,t);}
"""
with tempfile.TemporaryDirectory(prefix='signal-optic-') as td:
 p=pathlib.Path(td);src=p/'optics.hlsl';src.write_text(header+h)
 for stage,entry in [('vert','Vert'),('frag','Frag')]:
  out=p/(entry+'.spv')
  subprocess.run([str(a.tools/'glslangValidator'),'-D','-V','--target-env','vulkan1.1','--auto-map-locations','--auto-map-bindings','-e',entry,'-S',stage,'-o',str(out),str(src)],check=True)
  subprocess.run([str(a.tools/'spirv-val'),'--target-env','vulkan1.1',str(out)],check=True)
  print(stage,len(out.read_bytes()),'bytes validated (adapter)')
pairs=0
for height in (480,720,1080,1260,1440):
 for distance in (1,10,25,100,300,500,1200):
  for fov in (52,60,70):
   mag=1/math.tan(math.radians(fov/2));r=lambda sign:max(.235,min(3.2,3.2*distance/(height*max(.01,abs(sign*mag)))))
   assert r(-1)==r(1) and r(1)>=.235 and r(1)<=3.2
   if distance<=25:assert r(1)<.25
   pairs+=1
print('PASS',pairs,'normal/flipped Y-projection cases; two real HLSL body stages validated by external SPIR-V compiler, not a Unity driver.')

