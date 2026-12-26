Shader "RailSim/Passenger"
{
  Properties { _MainTex("Clothing",2D)="white"{} _Fade("Visibility",Range(0,1))=1 _Blend("Pose subframe",Range(0,1))=0 _Gait("Gait",Range(0,1))=1 }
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
      #include "NorthAtmosphere.hlsl"
      TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);
      CBUFFER_START(UnityPerMaterial)
        float _Fade,_Blend,_Gait;
      CBUFFER_END
      struct A {float3 p:POSITION;half3 n:NORMAL;float2 uv:TEXCOORD0;float3 delta:TEXCOORD1;float3 rest:TEXCOORD2;};
      struct V {float4 clip:SV_POSITION;float3 world:TEXCOORD0;half3 n:TEXCOORD1;float2 uv:TEXCOORD2;half fog:TEXCOORD3;};
      V Vert(A x){V o;float3 q=x.p+lerp(x.rest,x.delta*_Blend,_Gait);o.world=TransformObjectToWorld(q);o.clip=TransformWorldToHClip(o.world);o.n=TransformObjectToWorldNormal(x.n);o.uv=x.uv;o.fog=ComputeFogFactor(o.clip.z);return o;}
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
