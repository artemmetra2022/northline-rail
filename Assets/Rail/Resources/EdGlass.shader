Shader "RailSim/EdGlass301"
{
    Properties {
        _Sky301("Linear horizon HDR", Cube) = "" {}
        _Relief301("Brushed steel normal", 2D) = "gray" {}
        _Interior61("Cab lighting", Float) = 0
        _EngineRoom69("Ermak glass", Float) = 0
        _Glow("Emission", Float) = 0
        _Vl10Cab74("VL10 cab", Float) = 0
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
            #include "../World/Resources/NorthSurface78.hlsl"
            TEXTURECUBE(_Sky301); SAMPLER(sampler_Sky301);
            TEXTURE2D(_Relief301); SAMPLER(sampler_Relief301);
            CBUFFER_START(UnityPerMaterial)
            float _Glow,_EngineRoom69,_Interior61,_Vl10Cab74;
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
                half3 n=SafeNormalize(i.n),eye=GetWorldSpaceNormalizeViewDir(i.w);
                n*=dot(eye,n)<0?-1:1;
                Light sun=GetMainLight();
                if(_Interior61<.5&&_EngineRoom69<.5)sun=NLKey78(i.w);
                half3 direct=sun.color*sun.shadowAttenuation;
                half day=(1-.94h*_NLAtmo.z-.55h*_NLAtmo.w)*(1-.37h*_NLAtmo.x);
                half3 reflected=reflect(-eye,n);
                half grazing=1-saturate(dot(n,eye));
                half square=grazing*grazing;
                half f=square*square;
                // Original shell glazing is shared by the two sections. Keep
                // driver windows transparent and darken only the machinery bays.
                if(_EngineRoom69>.5 && i.loc.x < -1.50 && i.loc.z < 5){
                    half horizon=saturate(reflected.y*2.7h+.45h);
                    half3 sky=lerp(half3(.035,.065,.072),half3(.36,.52,.62),horizon)*day;
                    half3 body=half3(.035,.064,.076)*(.35h+.65h*day);
                    half3 spec=direct*pow(saturate(dot(reflected,sun.direction)),128);
                    return half4(MixFog(lerp(body,sky,.26h+.68h*f)+spec*.85h,i.fog),.78h+.19h*f);
                }
                half3 tint=i.paint.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                tint=SRGBToLinear(tint);
                #endif

                half glint=pow(saturate(dot(reflected,sun.direction)),lerp(384,64,_Interior61))*(1-.82h*_Interior61);
                // Part 29 includes both side lights and windshields. Only
                // suppress the solar disc on its lateral panes (also used by
                // both extracted sashes); keep transparency and reflections.
                if(_Vl10Cab74>.5 && abs(i.loc.x)>1.30 && abs(i.loc.x)<1.405 &&
                    i.loc.z>5.98 && i.loc.z<7.02)glint=0;
                UNITY_BRANCH if(_NLSurface78>0)
                {
                    // Works even on stock with no _Sky301 cube. The cab glass
                    // stays nearly clear and the wet pane owns rain and wiping.
                    half inside=max(_Interior61,_Vl10Cab74);
                    half3 sky=NLHorizon78(reflected.y);
                    half3 pore=lerp(half3(.035,.076,.085),half3(.008,.015,.022),_NLAtmo.z);
                    half3 reflection=lerp(pore,sky,.53h+.39h*f);
                    half3 pane=reflection+tint*(.038h*day)+direct*glint*.56h;
                    half opacity=lerp(.20h+.47h*f,.046h+.12h*f,inside);
                    return half4(MixFog(pane,i.fog),opacity);
                }
                half3 env=SAMPLE_TEXTURECUBE(_Sky301,sampler_Sky301,reflected).rgb*day;
                half3 reflectance=env*.53h+tint*.3h+direct*glint*1.52h;
                return half4(MixFog(reflectance,i.fog),.10h+.38h*f+.13h*glint);

            }
            ENDHLSL
        }

    }
}
