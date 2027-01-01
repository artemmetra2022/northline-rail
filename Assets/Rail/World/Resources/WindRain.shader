Shader "Northline/WindRain"
{
 Properties{_Vent74("Open sashes",Vector)=(0,0,0,0) _EdSideWet("ED side rain",Float)=0 _Map("Last wiped film",2D)="black"{} _GlassSnow39("Glass snow",Float)=0}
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
   TEXTURE2D(_Map);SAMPLER(sampler_Map);float4 _NLAtmo,_NLWet,_Vent74;float _EdSideWet,_GlassSnow39,_SideSnow39;
   struct V{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float side:TEXCOORD1;float corner:TEXCOORD2;float chain:TEXCOORD3;};
   V Vert(float3 p:POSITION,float2 uv:TEXCOORD0,float2 id:TEXCOORD1){V o;o.pos=TransformObjectToHClip(p);o.uv=uv;o.side=id.x;o.corner=id.y;o.chain=p.z;return o;}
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
   float Value39(float2 xy){
    float2 g=floor(xy),t=frac(xy);t=t*t*(3-2*t);
    return lerp(lerp(Hash(g),Hash(g+float2(1,0)),t.x),lerp(Hash(g+float2(0,1)),Hash(g+1),t.x),t.y);
   }
   half Frost39(float2 uv,float2 scale,float key){
    float2 xy=uv*scale+key,cell=floor(xy),d=frac(xy)-.5;
    float seed=Hash(cell+key);d-=(float2(Hash(cell+5.73),Hash(cell+19.27))-.5)*.62;
    float edge=.045+.265*seed*seed;d.x*=.63+.9*Hash(cell+8.41);
    return (1-smoothstep(edge*.43,edge+.028,length(d)))*smoothstep(.20,.64,seed);
   }
   half4 Frag(V i):SV_Target
   {
    float2 mapuv=float2(i.side>.5?1-i.uv.x:i.uv.x,i.uv.y);
    // Cut only the open aperture: keep the other side and fixed lights wet.
    if(i.side>1.5 && (i.side<2.5?_Vent74.x:_Vent74.y)>.5)
        clip(max(_Vent74.z-i.chain,i.chain-_Vent74.w));
    // Side panes have no wiper mask.
    half film=i.side>1.5 ? (_GlassSnow39>.5?_SideSnow39:_EdSideWet) : SAMPLE_TEXTURE2D(_Map,sampler_Map,mapuv).r;
    // Dry glass contributes zero opacity in both weather modes.
    clip(film>0 ? 1.0 : -1.0);
    float2 physical=i.uv;physical.x+=i.side*2.7;
    half edge=smoothstep(0,.026,min(min(i.uv.x,1-i.uv.x),min(i.uv.y,1-i.uv.y)));
    half alpha;
    if(_GlassSnow39>.5){
        if(i.side>1.5){
            // Rounded gasket and a persistent uneven snow line on the sill.
            float radius=max(.035,i.corner);
            float2 q=abs(i.uv-.5)-(.5-radius);
            float rim=radius-length(max(q,0))-min(max(q.x,q.y),0);
            edge=smoothstep(.002,.026,rim);
            float driftLine=Value39(float2(physical.x*8,i.side*17));
            float bank=.035+.17*film+.085*driftLine+.10*pow(abs(2*i.uv.x-1),3);
            float settled=1-smoothstep(bank-.08,bank+.055,i.uv.y);
            float rimIce=1-smoothstep(.014,.14,rim);
            film*=saturate(.07+.87*settled+.39*rimIce+.18*driftLine);
            float2 falling=physical+float2(.013,.18)*_NLWet.w;
            half flakes=Frost39(falling,float2(39,26),13);
            film*=.73h+.23h*flakes;
            physical.y+=.012*driftLine;
        }
        float drift=Value39(physical*float2(9,5)+13);
        half fine=Frost39(physical,float2(153,76),7),soft=Frost39(physical,float2(73,37),29);
        half ridge=saturate((.27-i.uv.y)*2.8+.16*drift);
        alpha=film*edge*(ridge*ridge*.40h+drift*drift*.095h+(fine*.48h+soft*.63h)*(.32h+.88h*drift));
        clip(alpha-.012h);return half4(lerp(half3(.59,.71,.79),half3(.98,.995,1),saturate(fine*.50h+soft*.43h+ridge*.24h+drift*.32h))*(1-.32h*_NLAtmo.z),saturate(alpha));}
    // Even the brightest possible drop cannot reach the existing alpha threshold here.
    clip(film*.48h*edge-.008h);
    half2 drops=Drop(physical,float2(39,12),_NLWet.w*.26,5)+.60h*Drop(physical,float2(65,24),_NLWet.w*.07,36);
    alpha=saturate(drops.x)*film*.48h*edge;clip(alpha-.009h);
    half3 tint=lerp(half3(.24,.34,.41),half3(.83,.91,.96),saturate(drops.y*1.5h+.18h));tint*=1-.43h*_NLAtmo.z;
    return half4(tint,alpha);
   }
   ENDHLSL
  }
 }
}
