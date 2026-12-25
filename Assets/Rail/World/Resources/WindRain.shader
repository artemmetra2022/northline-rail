Shader "Northline/WindRain"
{
 Properties{_Map("Last wiped film",2D)="black"{}}
 SubShader
 {
  Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+15"}
  Pass
  {
   Tags{"LightMode"="UniversalForwardOnly"} Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_Map);SAMPLER(sampler_Map);float4 _NLAtmo,_NLWet;
   struct V{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float side:TEXCOORD1;};
   V Vert(float3 p:POSITION,float2 uv:TEXCOORD0,float2 id:TEXCOORD1){V o;o.pos=TransformObjectToHClip(p);o.uv=uv;o.side=id.x;return o;}
   float Hash(float2 p){float3 v=frac(float3(p.xyx)*float3(.1031,.11369,.13787));v+=dot(v,v.yzx+19.19);return frac((v.x+v.y)*v.z);}
   half2 Drop(float2 uv,float2 scale,float time,float seed)
   {
    float2 g=uv*scale;g.y+=time;float2 c=floor(g),f=frac(g)-.5;
    float h=Hash(c+seed);float2 off=float2(Hash(c+seed+8),Hash(c+seed+19))-.5;
    f-=off*.49;float2 q=f/float2(.088+.093*h,.16+.15*h);
    float d=dot(q,q);half body=1-smoothstep(.72,1.05,d);
    half shine=(1-smoothstep(.0,.32,length(q-float2(-.26,.34))))*body;
    return half2(body,shine);
   }
   half4 Frag(V i):SV_Target
   {
    float2 mapuv=float2(i.side>.5?1-i.uv.x:i.uv.x,i.uv.y);
    half film=SAMPLE_TEXTURE2D(_Map,sampler_Map,mapuv).r;
    float2 physical=i.uv;physical.x+=i.side*2.7;
    half2 drops=Drop(physical,float2(39,12),_NLWet.w*.26,5)+.60h*Drop(physical,float2(65,24),_NLWet.w*.07,36);
    half edge=smoothstep(0,.026,min(min(i.uv.x,1-i.uv.x),min(i.uv.y,1-i.uv.y)));
    half alpha=saturate(drops.x)*film*.48h*edge;clip(alpha-.009h);
    half3 tint=lerp(half3(.24,.34,.41),half3(.83,.91,.96),saturate(drops.y*1.5h+.18h));tint*=1-.43h*_NLAtmo.z;
    return half4(tint,alpha);
   }
   ENDHLSL
  }
 }
}
