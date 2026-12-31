Shader "Northline/FieldRain"
{
 SubShader
 {
  Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-3"}
  Pass
  {
   Tags{"LightMode"="UniversalForwardOnly"} Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "NorthAtmosphere.hlsl"
   float4 _NLRainBudget;float _NLSnow39;
   float4 _NLRainEye,_Car,_Forward,_Right,_Up,_Station,_StationRight,_StationDir,_StationUp;
   struct A{float3 p:POSITION;float2 uv:TEXCOORD0;float2 id:TEXCOORD1;};
   struct V{float4 clip:SV_POSITION;float2 uv:TEXCOORD0;half alpha:TEXCOORD1;half light:TEXCOORD2;half leaf:TEXCOORD3;};
   float Hash(float n){return frac(sin(n*43.734+21.132)*43758.5453);}
   bool UnderCover(float3 p)
   {
    float3 d=p-_Car.xyz;float z=dot(d,_Forward.xyz),x=dot(d,_Right.xyz),y=dot(d,_Up.xyz);
    if(abs(x)<1.90 && z>-121.4 && z<11.4 && y<5.15 && y>-.3)return true;
    if(_NLOppOrigin.w>.5h)
    {
      float3 face=normalize(float3(_NLOppDir.x,0,_NLOppDir.z)+float3(.00001,0,0));float3 od=p-_NLOppOrigin.xyz;
      if(abs(dot(od,float3(face.z,0,-face.x)))<2.1 && dot(od,face)>-78.5 && dot(od,face)<1.6 && od.y>-4.5 && od.y<1.6)return true;
    }
    if(_Station.w<.5)return false;
    float3 ds=p-_Station.xyz;float u=dot(ds,_StationRight.xyz),v=dot(ds,_StationDir.xyz);float h=dot(ds,_StationUp.xyz);
    if(_Station.w<2.5)return u>2.42&&u<7.9&&v>-103&&v<-43&&h<5.65;
    if(_Station.w<3.5)return u>2.39&&u<7.24&&v>-114.6&&v<-70.4&&h<4.64;
    return u>3.1&&u<8.72&&(abs(v+107)<12.1||abs(v+62)<12.1)&&h<4.46;
   }
   V Vert(A x)
   {
    V o=(V)0;float id=x.id.x+1;float3 span=float3(38,17,38),eye=_NLRainEye.xyz;
    // All four vertices share an ID. Collapse invisible quads before rasterization.
    o.clip=float4(0,0,0,1);
    bool leaf=_NLSeason.y>.015 && fmod(id,4.0)<.5;
    if((_NLRainBudget.x>0 && id>=_NLRainBudget.x) || (!leaf && _NLAtmo.y==0))return o;
    float3 seed=float3(Hash(id*2.1),Hash(id*4.3),Hash(id*7.7))*span;
    float t=_NLRainEye.w;float3 flow=float3(.95,-(9.8+Hash(id)*4.4),.35);
    if(_NLSnow39>.5){flow=float3(.43,-1.15-.61*Hash(id),.15);seed.x+=.22*sin(t*1.35+id);seed.z+=.13*cos(t+id);}
    float spin=t*2.7+id;
    if(leaf){
      flow=float3(1.48,-.79-.81*Hash(id),.46);
      seed.xz+=float2(.73*sin(spin*.60),.52*cos(spin*.47));
    }
    // World-space periodic lattice: camera travel does not drag precipitation.
    float3 delta=frac((seed+flow*t-eye)/span+.5)*span-span*.5;
    float3 centre=eye+delta;float d=length(delta);
    if(d<=1.6 || d>=18.8)return o;
    if(NLBoreDepth49(centre)>0 || UnderCover(centre))return o;
    float3 across=normalize(cross(float3(0,1,0),delta)+float3(.0001,0,0));
    float3 wp=centre+across*(x.uv.x-.5)*(.019+.008*Hash(id*6))+normalize(flow)*(x.uv.y-.5)*(.22+.12*Hash(id*5));
    if(_NLSnow39>.5){float q=.052+.046*Hash(id);wp=centre+across*(x.uv.x-.5)*q+float3(0,1,0)*(x.uv.y-.5)*q;}
    o.leaf=0;
    if(leaf){
      float2 q=x.uv-.5;
      float c=cos(spin),s=sin(spin);
      q.x*=.55+.45*abs(sin(t*4.3+id));
      q=float2(q.x*c-q.y*s,q.x*s+q.y*c);
      wp=centre+(across*q.x+float3(0,1,0)*q.y)*(.105+.084*Hash(id));
      o.leaf=.1+.9*Hash(id*8.6);
    }
    o.clip=TransformWorldToHClip(wp);o.uv=x.uv;
    o.alpha=saturate((d-1.6)/1.8)*saturate((18.8-d)/4.2)*_NLAtmo.y*(_NLAtmo.z>.6?.22:.38);
    if(leaf){
      float3 side=centre-_Car.xyz;
      float track=abs(dot(side,_Right.xyz));
      o.alpha=_NLSeason.y*.92*saturate((d-1.6)/1.8)*saturate((18.8-d)/4.2)
          *smoothstep(2.3,6.0,track)*saturate(1-_NLSnowCover*1.6);
      // Other IDs remain available for rain during autumn showers.
    }
    if(_NLRainBudget.x>0)o.alpha*=saturate(_NLRainBudget.x-id);
    if(leaf || _NLSnow39<=.5)o.light=saturate(NLHead(centre,float3(0,1,0)));return o;
   }
   half4 Frag(V i):SV_Target
   {
    if(i.leaf>0){
      half2 q=abs(i.uv-.5);
      half shape=1-smoothstep(.41h,.49h,q.x*1.58h+q.y*q.y*2);
      half opacity=shape*i.alpha;
      clip(opacity-.01h);
      half3 amber=lerp(half3(.37h,.064h,.012h),half3(.92h,.52h,.038h),i.leaf);
      return half4(amber*(1-.86*_NLAtmo.z-.39*_NLAtmo.w+.25*i.light),opacity);
    }
    if(_NLSnow39>.5){half flake=(1-smoothstep(.25,.51,length(i.uv-.5)))*i.alpha*1.7;clip(flake-.01h);return half4(.91,.95,1,flake);}
    half a=i.alpha*(1-abs(2*i.uv.x-1))*sin(3.141593*i.uv.y);clip(a-.008h);
    return half4(lerp(half3(.66,.77,.84),half3(1,.88,.68),i.light),a);
   }
   ENDHLSL
  }
 }
}
