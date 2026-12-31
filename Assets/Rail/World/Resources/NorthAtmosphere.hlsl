#ifndef NORTHLINE_ATMOSPHERE
#define NORTHLINE_ATMOSPHERE
// Globals shared by the railway, platforms, passenger and rain shaders.
// cloud, rain, night, dusk; surface wetness, station power, headlight power, clock.
float4 _NLAtmo,_NLWet;
float4 _NLSeason; // spring, autumn, winter, wire frost
float _NLSnowCover;
float _NLFogDensity;
float4 _NLTube49,_NLMouthA49,_NLMouthB49;
float _NLTubeSide49;
float NLBoreDepth49(float3 p){
    if(_NLTube49.w==0 || p.y>_NLTube49.w)return -1;
    float side=dot(p.xz,float2(_NLTube49.y,-_NLTube49.x))-_NLTubeSide49;
    if(abs(side)>18)return -1;
    return min(dot(p.xz,_NLMouthA49.xy)+_NLMouthA49.z,dot(p.xz,_NLMouthB49.xy)+_NLMouthB49.z);
}
float4 _NLHeadOrigin,_NLHeadDir,_NLOppOrigin,_NLOppDir;
float4 _NLStationLamp0,_NLStationLamp1,_NLStationLamp2;
half NLLamp(float3 p,half3 n,float4 light)
{
 float3 v=light.xyz-p;float d2=dot(v,v),radius=light.w;
 [branch] if(v.y<=0 || d2*radius>=1)return 0;
 half a=saturate(1-d2*radius);half above=saturate(v.y*1.7);
 return a*a*above*(.18h+.82h*saturate(dot(n,v*rsqrt(max(d2,.2)))));
}
half NLCone(float3 p,half3 n,float3 origin,float3 direction,half strength)
{
 [branch] if(strength==0)return 0;
 float3 d=p-origin;float forward=dot(d,direction);
 [branch] if(forward<=0 || forward>=156)return 0;
 float d2=dot(d,d);float side2=max(0,d2-forward*forward);
 half edge=saturate(1-side2/max(1.0,forward*forward*.1056));
 half reach=saturate((156-forward)/55)*saturate(forward*.7);
 [branch] if(edge==0)return 0;
 half incident=saturate(dot(n,-d*rsqrt(max(.2,d2))));
 return strength*reach*edge*edge*(.22h+.78h*incident)*(1+1.6h*_NLFogDensity);
}
half NLHead(float3 p,half3 n)
{
 half v=NLCone(p,n,_NLHeadOrigin.xyz,_NLHeadDir.xyz,_NLWet.z);
 [branch] if(_NLOppOrigin.w>.5h)v+=NLCone(p,n,_NLOppOrigin.xyz,_NLOppDir.xyz,.20h+1.15h*_NLAtmo.z+.26h*_NLAtmo.y);
 return v;
}
half3 NLExtra(float3 p,half3 n)
{
 half3 a=half3(1,.83,.57)*NLHead(p,n);
 [branch] if(_NLWet.y>.001h)
   a+=half3(1,.70,.41)*_NLWet.y*1.28h*(NLLamp(p,n,_NLStationLamp0)+NLLamp(p,n,_NLStationLamp1)+NLLamp(p,n,_NLStationLamp2));
 return a;
}
#endif
