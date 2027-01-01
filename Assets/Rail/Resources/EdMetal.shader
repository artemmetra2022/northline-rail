Shader "RailSim/EdMetal301"
{
    Properties {
        _Atlas431("ED4M albedo", 2D) = "white" {}
        _Sky301("Linear horizon HDR", Cube) = "" {}
        _Relief301("Brushed steel normal", 2D) = "gray" {}
        _Interior61("Cab lighting", Float) = 0
        _Glow("Emission", Float) = 0
    }
    SubShader {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off
        Pass {
            Tags { "LightMode"="UniversalForwardOnly" }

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
            TEXTURE2D(_Atlas431); SAMPLER(sampler_Atlas431);
            TEXTURECUBE(_Sky301); SAMPLER(sampler_Sky301);
            TEXTURE2D(_Relief301); SAMPLER(sampler_Relief301);
            CBUFFER_START(UnityPerMaterial)
            float _Glow, _Interior61;
            float4 _CabLight301;
            CBUFFER_END
            struct V {float3 p:POSITION; half3 n:NORMAL; half4 c:COLOR; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct I {float4 clip:SV_POSITION; float3 w:TEXCOORD0; half3 n:TEXCOORD1; float3 loc:TEXCOORD2; half4 paint:COLOR; half fog:TEXCOORD3; float2 uv:TEXCOORD4;};
            I VS(V v){
                UNITY_SETUP_INSTANCE_ID(v);
                I o;o.w=TransformObjectToWorld(v.p);o.clip=TransformWorldToHClip(o.w);
                o.n=TransformObjectToWorldNormal(v.n);o.paint=v.c;o.uv=v.uv;o.loc=v.p;
                o.fog=ComputeFogFactor(o.clip.z);return o;
            }
            half4 PS(I i):SV_Target {
                // Keep sub-pixel printing and moving highlights stable on the driver's desk.
                half4 albedo=SAMPLE_TEXTURE2D_BIAS(_Atlas431,sampler_Atlas431,i.uv,_Interior61*.45);
                clip(albedo.a-.35h);
                half3 n=SafeNormalize(i.n),eye=GetWorldSpaceNormalizeViewDir(i.w);
                UNITY_BRANCH if(_Interior61>.5){
                    half3 baseColor=i.paint.rgb;
                    #ifndef UNITY_COLORSPACE_GAMMA
                    baseColor=SRGBToLinear(baseColor);
                    #endif
                    Light daylight=GetMainLight();
                    half skyLight=saturate(1-.90h*_NLAtmo.z-.42h*_NLAtmo.w-.24h*_NLAtmo.x);
                    half3 fill=half3(.39,.43,.48)*skyLight+.09h+half3(.35,.32,.28)*_CabLight301.w;
                    half3 diffuse=daylight.color*(.08h+.20h*abs(dot(n,daylight.direction)));
                    half3 c=NLDesk78(baseColor*albedo.rgb,i.loc,n,_Glow);
                    // A cool bounce from the windshield and warm return from
                    // the floor. No moving shadows or specular disc over gauges.
                    half exposure=saturate(.44h+.49h*n.y+.20h*n.x);
                    half3 bounce=lerp(half3(.72,.67,.63),half3(1.09,1.17,1.26),exposure);
                    fill=lerp(fill,fill*bounce,_NLSurface78*skyLight);
                    return half4(c*i.paint.a*(fill+diffuse+_Glow),1);
                }
                n*=dot(eye,n)<0?-1:1;
                Light sun=NLKey78(i.w);
                half3 direct=sun.color*sun.shadowAttenuation;
                half day=(1-.94h*_NLAtmo.z-.55h*_NLAtmo.w)*(1-.37h*_NLAtmo.x);
                half3 tint=i.paint.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                tint=SRGBToLinear(tint);
                #endif
                tint*=albedo.rgb;
                float3 localLight=i.w-_CabLight301.xyz;
                half bulb=_CabLight301.w*saturate((dot(localLight,localLight)-59)*.035)*saturate((123-dot(localLight,localLight))*.06);
                half3 cabin=half3(.34,.31,.24)*bulb;
                UNITY_BRANCH if(_NLSurface78>0 && _Glow==0)
                {
                    // This path replaces, rather than adds to, the old cubemap
                    // and rivet texture. Keep the baked AO on the paint.
                    half3 coat=NLEnamel78(tint,n,i.loc,i.w,eye,sun.direction,direct);
                    half3 sky=max(SampleSH(n),half3(.135,.155,.19)*day+.043h);
                    half contact=lerp(.75h,1.0h,smoothstep(.02h,1.63h,i.loc.y));
                    half3 light=(sky+cabin)*contact+direct*saturate(dot(n,sun.direction))+NLExtra(i.w,n);
                    return half4(MixFog(tint*i.paint.a*light+coat*(.28h+.72h*i.paint.a),i.fog),1);
                }
                half3 env=half3(.13,.16,.19)*day;
                UNITY_BRANCH if(dot(_WorldSpaceCameraPos-i.w,_WorldSpaceCameraPos-i.w)<22500)
                    env=SAMPLE_TEXTURECUBE(_Sky301,sampler_Sky301,reflect(-eye,n)).rgb*day;
                half grazing=1-saturate(dot(n,eye));
                half square=grazing*grazing;
                half f=square*square;
                float2 uv=i.loc.xz+float2(i.loc.y*.83,i.loc.y*.04);
                half3 m=SAMPLE_TEXTURE2D(_Relief301,sampler_Relief301,uv*2.3).rgb;
                half3 tangent=SafeNormalize(cross(n,abs(n.y)>.97?half3(0,0,1):half3(0,1,0)));
                n=normalize(n+(.22h*(m.x-.5h))*tangent+(.22h*(m.y-.5h))*cross(n,tangent));
                half grime=(1-smoothstep(.22h,1.84h,i.loc.y))*.21h;
                half grimeMask=saturate((m.z-.28)*1.6);
                tint*=1-grime*grimeMask;
                half rough=clamp(.34h+.22h*m.b+grime-.16h*_NLWet.x,.18h,.86h);
                half nh=saturate(dot(n,SafeNormalize(eye+sun.direction)));
                half3 ambient=max(SampleSH(n),half3(.11,.13,.15)*day+.036h);
                ambient+=cabin;

                half3 lit=tint*i.paint.a*(ambient+direct*saturate(dot(n,sun.direction))+NLExtra(i.w,n)+_Glow);
                lit+=direct*pow(nh,exp2(10-7*rough))*(1-rough)*.43h;
                lit+=env*(.024h+.19h*f)*(1-rough);
                return half4(MixFog(lit,i.fog),1);

            }
            ENDHLSL
        }
        // The standard Lit pass samples _BaseMap, not this atlas, and would
        // cast opaque rectangles across cut-out grilles and window openings.
        Pass {
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Cast
            #pragma fragment Mask
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_Atlas431); SAMPLER(sampler_Atlas431);
            CBUFFER_START(UnityPerMaterial)
            float _Glow, _Interior61;
            float4 _CabLight301;
            CBUFFER_END
            float3 _LightDirection;
            struct Vertex {float3 p:POSITION;half3 n:NORMAL;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct Varyings {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
            Varyings Cast(Vertex v){
                UNITY_SETUP_INSTANCE_ID(v);
                Varyings o;
                float3 p=TransformObjectToWorld(v.p);
                half3 n=TransformObjectToWorldNormal(v.n);
                o.pos=ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p,n,_LightDirection)));
                o.uv=v.uv;
                return o;
            }
            half4 Mask(Varyings i):SV_Target {
                clip(SAMPLE_TEXTURE2D(_Atlas431,sampler_Atlas431,i.uv).a-.35h);
                return 0;
            }
            ENDHLSL
        }
    }
}
