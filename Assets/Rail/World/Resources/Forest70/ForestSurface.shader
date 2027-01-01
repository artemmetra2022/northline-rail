Shader "RailSim/ForestSurface70"
{
    Properties
    {
        _MainTex("sRGB atlas", 2D) = "white" {}
        _Relief("Rail normal", 2D) = "bump" {}
        _Metal("Rail packed roughness / metalness", 2D) = "white" {}
        _Tint("Linear tint", Vector) = (1,1,1,1)
        _Emission("Linear radiance", Vector) = (0,0,0,0)
        _Rail("Rail relief", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "../NorthSurface78.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_Relief); SAMPLER(sampler_Relief);
            TEXTURE2D(_Metal); SAMPLER(sampler_Metal);
            CBUFFER_START(UnityPerMaterial)
                float4 _Tint, _Emission;
                float _Rail;
            CBUFFER_END
            struct Pixel {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half4 tangent : TEXCOORD2;
                float2 uv : TEXCOORD3;
                half fog : TEXCOORD4;
            };
            Pixel Vert(float3 pos:POSITION, float3 normal:NORMAL, float4 tangent:TANGENT,float2 uv:TEXCOORD0)
            {
                Pixel o;
                o.world=TransformObjectToWorld(pos);
                o.clip=TransformWorldToHClip(o.world);
                o.fog=ComputeFogFactor(o.clip.z);
                o.normal=TransformObjectToWorldNormal(normal);
                o.tangent=half4(mul((float3x3)unity_ObjectToWorld,tangent.xyz),tangent.w);
                o.uv=uv;
                return o;
            }
            half4 Frag(Pixel p):SV_Target
            {
                half3 tex=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,p.uv).rgb;
                half3 n=normalize(p.normal);
                half gloss=0;
                if(_Rail>.5){
                    half3 t=normalize(p.tangent.xyz);
                    half3 b=cross(n,t)*p.tangent.w;
                    half3 map=SAMPLE_TEXTURE2D(_Relief,sampler_Relief,p.uv).xyz*2-1;
                    half2 mr=SAMPLE_TEXTURE2D(_Metal,sampler_Metal,p.uv).gb;
                    n=normalize(n*map.z+.65h*(t*map.x+b*map.y));
                    gloss=(.2h+mr.y)*(1-mr.x);
                }
                Light sun=NLKey78(p.world);
                sun.color*=sun.shadowAttenuation;
                half3 baseColor=tex*_Tint.rgb;
                half upward=saturate((n.y-.52h)*3);
                baseColor=lerp(baseColor,half3(.78,.82,.85),upward*saturate(_NLSnowCover)*(.83h-.51h*_Rail));
                baseColor*=1-.20h*upward*_NLWet.x;
                half3 ambient=max(SampleSH(n),half3(.16,.18,.22)*(1-.52h*_NLAtmo.w-.92h*_NLAtmo.z));
                half3 lit=baseColor*(ambient+sun.color*saturate(dot(n,sun.direction))+NLExtra(p.world,n));
                if(_Rail>.5 || (_NLSurface78>0 && _NLWet.x>.01h)){
                    half3 view=GetWorldSpaceNormalizeViewDir(p.world);
                    if(_Rail>.5)
                        lit+=sun.color*min(gloss,.78h)*pow(saturate(dot(n,SafeNormalize(sun.direction+view))),48);
                    half grazing=1-saturate(dot(n,view));
                    half wet=upward*_NLWet.x*(1-_NLSnowCover);
                    half reflectance=(gloss*.18h+wet*.38h)*grazing*grazing;
                    lit+=NLHorizon78(reflect(-view,n).y)*reflectance*_NLSurface78;
                }
                lit+=tex*_Emission.rgb*(.24h+.83h*_NLWet.y);
                return half4(MixFog(lit,p.fog),1);
            }
            ENDHLSL
        }
        UsePass "RailSim/Corridor/ShadowCaster"
    }
}
