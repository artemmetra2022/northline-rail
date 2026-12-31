Shader "RailSim/EdGlass301"
{
    Properties {
        _Sky301("Linear horizon HDR", Cube) = "" {}
        _Relief301("Brushed steel normal", 2D) = "gray" {}
        _Glow("Emission", Float) = 0
    }
    SubShader {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Cull Off
        Pass {
            Tags { "LightMode"="UniversalForwardOnly" }
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex VS
            #pragma fragment PS
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "../World/Resources/NorthAtmosphere.hlsl"
            TEXTURECUBE(_Sky301); SAMPLER(sampler_Sky301);
            TEXTURE2D(_Relief301); SAMPLER(sampler_Relief301);
            CBUFFER_START(UnityPerMaterial)
            float _Glow;
            CBUFFER_END
            struct V {float3 p:POSITION; half3 n:NORMAL; half4 c:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct I {float4 clip:SV_POSITION; float3 w:TEXCOORD0; half3 n:TEXCOORD1; float3 loc:TEXCOORD2; half4 paint:COLOR; half fog:TEXCOORD3;};
            I VS(V v){
                UNITY_SETUP_INSTANCE_ID(v);
                I o;o.w=TransformObjectToWorld(v.p);o.clip=TransformWorldToHClip(o.w);
                o.n=TransformObjectToWorldNormal(v.n);o.paint=v.c;o.loc=v.p;
                o.fog=ComputeFogFactor(o.clip.z);return o;
            }
            half4 PS(I i):SV_Target {
                half3 n=normalize(i.n),eye=GetWorldSpaceNormalizeViewDir(i.w);
                n*=dot(eye,n)<0?-1:1;
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.w));
                half3 direct=sun.color*sun.shadowAttenuation;
                half day=(1-.94h*_NLAtmo.z-.55h*_NLAtmo.w)*(1-.37h*_NLAtmo.x);
                half3 reflected=reflect(-eye,n);
                half3 env=SAMPLE_TEXTURECUBE(_Sky301,sampler_Sky301,reflected).rgb*day;
                half grazing=1-saturate(dot(n,eye));
                half square=grazing*grazing;
                half f=square*square;
                half3 tint=i.paint.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                tint=SRGBToLinear(tint);
                #endif

                half glint=pow(saturate(dot(reflected,sun.direction)),384);
                half3 reflectance=env*.53h+tint*.3h+direct*glint*1.52h;
                return half4(MixFog(reflectance,i.fog),.10h+.38h*f+.13h*glint);

            }
            ENDHLSL
        }

    }
}
