#ifndef NORTHLINE_SURFACE78
#define NORTHLINE_SURFACE78
#include "NorthAtmosphere.hlsl"

// Global linear repeat map. Never referenced on the lean / hot path.
// RG fine stamped slopes, B runoff, A broad swirls shared with the cloud deck.
TEXTURE2D(_NLPatina78); SAMPLER(sampler_NLPatina78);
float _NLSurface78;

Light NLKey78(float3 p)
{
    Light sun=GetMainLight();
    #if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE)
        float4 at=TransformWorldToShadowCoord(p);
        [branch] if(at.z>0 && at.z<1)
        {
            // Use URP's existing filtered sample and camera-specific end fade.
            // No second PCF kernel, depth prepass or full-screen contact pass.
            half shade=MainLightRealtimeShadow(at);
            sun.shadowAttenuation=lerp(shade,1.0h,GetMainLightShadowFade(p));
        }
    #endif
    return sun;
}

// Approximate the *incident* radiance of the sky for a broad highlight.
// Do not multiply this by direct irradiance (especially on overcast water).
half3 NLHorizon78(half elevation)
{
    half3 zenith=lerp(half3(.083,.246,.51),half3(.32,.39,.45),_NLAtmo.x);
    zenith*=1-.64h*_NLAtmo.w-.95h*_NLAtmo.z;
    half3 high=lerp(unity_FogColor.rgb,zenith,smoothstep(.03h,.66h,elevation));
    half3 low=half3(.077,.086,.073)*(1-.59h*_NLAtmo.w-.93h*_NLAtmo.z);
    return lerp(low,high,smoothstep(-.17h,.05h,elevation));
}

float2 NLModelUV78(float3 localPos)
{
    // Geometry moves, world space does not. Do not let markings swim through a car.
    return float2(localPos.x+localPos.z*.83,localPos.y+localPos.z*.13-localPos.x*.28);
}

// Satin desk paint, not wet exterior paint. Preserve labels, scales, lamps
// and black type. Independent of shadows outside the cab.
half3 NLDesk78(half3 c,float3 localPos,half3 n,half lamp)
{
    UNITY_BRANCH if(_NLSurface78>.75 && lamp==0)
    {
        half4 pat=SAMPLE_TEXTURE2D(_NLPatina78,sampler_NLPatina78,NLModelUV78(localPos)*2.1);
        half mid=saturate(1.0h-abs(dot(c,half3(.22,.69,.09))-.25h)*3.1h);
        half variation=dot(pat.rgb-.5h,half3(.15,.16,.28))+.15h*n.y;
        c*=1+variation*mid;
    }
    return c;
}

// Return extra radiance separately so a black bogie stays black, rather
// than treating sky reflection as part of the manufacturer's livery.
half3 NLEnamel78(inout half3 c,inout half3 n,float3 localPos,float3 world,
                 half3 eye,half3 key,half3 direct)
{
    float3 delta=world-_WorldSpaceCameraPos;
    float range2=dot(delta,delta);
    float limit=1600.0+_NLSurface78*4200.0;
    half nearFade=saturate(2.0-2.0*range2/limit);
    half4 pat=.5h;
    float2 uv=NLModelUV78(localPos);
    // Gradients are taken before the per-pixel distance gate.
    float2 dx=ddx(uv),dy=ddy(uv);
    [branch] if(nearFade>0)
    {
        pat=SAMPLE_TEXTURE2D_GRAD(_NLPatina78,sampler_NLPatina78,uv*.59,dx*.59,dy*.59);
        half3 along=SafeNormalize(cross(n,abs(n.y)>.96h?half3(0,0,1):half3(0,1,0)));
        half2 slope=(pat.rg-.5h)*.132h*nearFade;
        n=SafeNormalize(n+along*slope.x+cross(n,along)*slope.y);
    }
    half low=1-smoothstep(.32h,1.75h,localPos.y);
    half wet=_NLWet.x*saturate(.79h+.37h*n.y);
    half rust=low*(.09h+nearFade*.21h*smoothstep(.32h,.78h,pat.b));
    c*=1-rust*half3(.80,.98,1.16)-wet*.105h;
    c*=1+nearFade*((pat.b-.5h)*.17h+(pat.a-.5h)*.13h);
    half frost=_NLSnowCover*smoothstep(.78h,.985h,n.y)*(1-low);
    c=lerp(c,half3(.65,.73,.81),frost*(.61h+.31h*pat.a));
    half grazing=1-saturate(dot(n,eye));
    half g2=grazing*grazing;
    half fresnel=(.038h+.27h*g2*g2)*(.72h+1.06h*wet);
    half3 reflected=reflect(-eye,n);
    half lobe=pow(saturate(dot(reflected,key)),32.0h+74.0h*wet);
    half3 spec=NLHorizon78(reflected.y)*fresnel + direct*lobe*(.112h+.15h*wet);
    return spec*(1-.63h*low)*(1-.85h*frost);
}

#endif
