Shader "RailSim/DonorCrowd39"
{
  Properties { _MainTex("Clothing",2D)="white"{} _Fade("Visibility",Range(0,1))=1 _Blend("Pose subframe",Range(0,1))=0 _Gait("Gait",Range(0,1))=1 _Anim39("Stride, walking",Vector)=(0,0,0,0) _Tile39("Atlas scale and origin",Vector)=(.4765625,.4765625,0,0) _Shoulder39("Shoulder point",Vector)=(.17,1.42,0,0) }
  SubShader
  {
    Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="AlphaTest"}
    Pass
    {
      Tags{"LightMode"="UniversalForwardOnly"} Cull Back ZWrite On
      HLSLPROGRAM
      #pragma vertex Vert
      #pragma fragment Frag
      #pragma multi_compile_fog
      #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
      #pragma multi_compile_fragment _ _SHADOWS_SOFT
      #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
      #include "../NorthAtmosphere.hlsl"
      TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);
      CBUFFER_START(UnityPerMaterial)
        float _Fade,_Blend,_Gait; float4 _Anim39,_Tile39,_Shoulder39;
      CBUFFER_END
      struct A {float3 p:POSITION;half3 n:NORMAL;float2 uv:TEXCOORD0;float3 delta:TEXCOORD1;float3 rest:TEXCOORD2;};
      struct V {float4 clip:SV_POSITION;float3 world:TEXCOORD0;half3 n:TEXCOORD1;float2 uv:TEXCOORD2;half fog:TEXCOORD3;};
      float2 tilt39(float2 v,float angle){float c=cos(angle),s=sin(angle);return float2(c*v.x-s*v.y,s*v.x+c*v.y);}
      V Vert(A x){
        float3 p=x.p,n=x.n;
        float ph=_Anim39.x*6.2831853,walk=saturate(_Anim39.y)*saturate(_Gait),s=sign(p.x);
        float arm=smoothstep(.145,.28,abs(p.x))*smoothstep(1.09,1.27,p.y);
        float leg=1-smoothstep(.81,1.00,p.y);
        // Original pack is delivered in T-pose. Lower each arm into a neutral,
        // clothed pose; swing it from its own shoulder, opposite the ipsilateral leg.
        if(arm>.0001){
          float2 sh=float2(s*_Shoulder39.x,_Shoulder39.y);
          p.xy=sh+tilt39(p.xy-sh,-s*1.35*arm); n.xy=tilt39(n.xy,-s*1.35*arm);
          float angle=arm*(s*sin(ph)*.30*walk+.035+.022*sin(ph)*(1-walk));
          float2 pivot=float2(sh.y,_Shoulder39.z);p.yz=pivot+tilt39(p.yz-pivot,angle);n.yz=tilt39(n.yz,angle);
        }
        if(leg>.0001){
          float k=1-smoothstep(.35,.52,p.y);float stride=s*sin(ph);
          float bend=.48*saturate(stride)*walk*k;
          p.yz=float2(.46,0)+tilt39(p.yz-float2(.46,0),bend);n.yz=tilt39(n.yz,bend);
          float a=-s*sin(ph)*.37*walk*leg;
          p.yz=float2(.90,0)+tilt39(p.yz-float2(.90,0),a);n.yz=tilt39(n.yz,a);
        }
        float upper=smoothstep(.10,.82,x.p.y);
        p.y+=upper*(.012*(1-cos(2*ph))*walk+.005*sin(ph)*(1-walk));
        p.x+=.014*sin(ph)*upper*walk;
        p.y-=_Anim39.z;V o;o.world=TransformObjectToWorld(p);o.clip=TransformWorldToHClip(o.world);o.n=TransformObjectToWorldNormal(n);
        o.uv=x.uv*_Tile39.xy+_Tile39.zw;o.fog=ComputeFogFactor(o.clip.z);return o;
      }
      half4 Frag(V i):SV_Target
      {
        float2 xy=floor(i.clip.xy);half threshold=frac(52.9829189*frac(dot(xy,float2(.06711056,.00583715))));
        clip(_Fade-threshold-.00001);
        half3 n=normalize(i.n);Light key=GetMainLight(TransformWorldToShadowCoord(i.world));
        half3 albedo=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).rgb;
        half3 c=albedo*(max(SampleSH(n),half3(.22,.23,.24)*(1-.52h*_NLAtmo.w-.93h*_NLAtmo.z))+NLExtra(i.world,n)+key.color*saturate(dot(n,key.direction))*key.shadowAttenuation);
        return half4(MixFog(c,i.fog),1);
      }
      ENDHLSL
    }
  }
}
