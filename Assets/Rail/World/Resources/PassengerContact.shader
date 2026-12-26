Shader "RailSim/PassengerContact"
{
 SubShader
 {
  Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent-5" "RenderType"="Transparent"}
  Pass
  {
   Tags{"LightMode"="UniversalForwardOnly"} Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   struct A{float3 p:POSITION;half4 color:COLOR;};struct V{float4 clip:SV_POSITION;half4 color:COLOR;};
   V Vert(A x){V o;o.clip=TransformObjectToHClip(x.p);o.color=x.color;return o;}
   half4 Frag(V i):SV_Target{return i.color;}
   ENDHLSL
  }
 }
}
