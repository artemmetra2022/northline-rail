Shader "Custom/GrassWindURP"
{
    Properties
    {
        _RootColor ("Root color", Color) = (0.15, 0.28, 0.09, 1)
        _TipColor ("Tip color", Color) = (0.56, 0.75, 0.24, 1)
        _WindStrength ("Wind strength", Range(0, 1)) = 0.18
        _WindSpeed ("Wind speed", Range(0, 8)) = 2
        _WindDir ("Wind direction", Vector) = (1, 0, 0.5, 0)
    }
    SubShader
    {
        Tags { "DisableBatching"="True" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_instancing
            #pragma multi_compile_local _ NL_FIELD78
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "GrassWind.hlsl"
            half4 _RootColor, _TipColor;

            float4 _NLGrassRanges, _NLFieldWindow, _NLSeason;
            float _NLSnowCover;
            struct A {
                float4 pos : POSITION;
                float2 uv : TEXCOORD0;
                #if !defined(NL_FIELD78)
                float2 layer : TEXCOORD1;
                #endif
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float fog : TEXCOORD1; float3 world : TEXCOORD2; };

            V vert(A i)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(i);
                float3 ws = TransformObjectToWorld(i.pos.xyz);
                #if defined(NL_FIELD78)
                // 20-byte rolling meadow stream. The sign stores the exact
                // 0/1 bend mask; no quantisation of wind phase or chainage.
                float chainage = i.uv.y;
                i.uv = float2(i.uv.x == -4.0 ? 0.0 : abs(i.uv.x), i.uv.x < 0.0 ? 1.0 : 0.0);
                #endif
                float variation = frac(i.uv.x * 47.31);
                float fade;
                #if defined(NL_FIELD78)
                {
                    // Fade by track position, leaving the full lateral meadow visible.
                    float gap = _NLFieldWindow.y - abs(chainage - _NLFieldWindow.x);
                    fade = smoothstep(0.0, 75.0 + 35.0 * variation, gap);
                    ws.y -= (1.0 - fade) * i.uv.y * i.uv.x;
                }
                #else
                {
                    float reach = i.layer.x < 1.5 ? _NLGrassRanges.x :
                        i.layer.x < 2.5 ? _NLGrassRanges.y :
                        i.layer.x < 3.5 ? _NLGrassRanges.z :
                        i.layer.x < 4.5 ? _NLFieldWindow.z : _NLFieldWindow.w;
                    float d = distance(ws, _WorldSpaceCameraPos.xyz);
                    // Vary the onset by stem, not per 10 m prefab row. The same
                    // stem stays rooted in place as the other tiers fill in.
                    float gap = reach * (1.0 - 0.12 * variation) - d;
                    fade = smoothstep(0.0, max(14.0, reach * (0.39 + variation * 0.12)), gap);
                    // Only local Y changes. Preserve tilt and nonuniform parent scales.
                    float deltaY=i.pos.y*(_NLGrassRanges.w*fade-1.0);
                    ws+=mul((float3x3)GetObjectToWorldMatrix(),float3(0,deltaY,0));
                }
                #endif
                ws.y -= 0.35 * (1.0 - smoothstep(0.0, 0.2, fade));
                float crush=saturate(_NLSeason.x*.32+_NLSeason.y*.17+_NLSnowCover*(1.14-.21*variation));
                ws.y -= i.uv.x*i.uv.y*fade*crush;
                fade*=1-crush;
                // A rooted or fully faded vertex has exactly zero bend.
                [branch] if (i.uv.y != 0 && fade > 0) ws = ApplyWind(ws, float2(i.uv.x * fade, i.uv.y));
                o.world = ws;
                o.pos = TransformWorldToHClip(ws);
                o.uv = i.uv;
                o.fog = ComputeFogFactor(o.pos.z);
                return o;
            }

            half4 frag(V i) : SV_Target
            {
                Light l=GetMainLight();
                #if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE)
                // Outside the shadow atlas URP returns full light. Avoid the texture
                // fetches (including soft filtering) for the out-of-range cascade.
                float4 nlShadow67=TransformWorldToShadowCoord(i.world);
                [branch] if(nlShadow67.z>0.0 && nlShadow67.z<1.0)
                    l.shadowAttenuation=MainLightRealtimeShadow(nlShadow67);
                #endif
                half3 light = l.color * l.shadowAttenuation * saturate(l.direction.y * 0.7 + 0.3) + SampleSH(float3(0, 1, 0));
                half3 blade=lerp(_RootColor.rgb,_TipColor.rgb,i.uv.y);
                blade=lerp(blade,lerp(half3(.047,.11,.015),half3(.39,.61,.104),i.uv.y),_NLSeason.x*.72);
                blade=lerp(blade,lerp(half3(.081,.037,.012),half3(.56,.30,.064),i.uv.y),_NLSeason.y*.91);
                blade=lerp(blade,lerp(half3(.17,.14,.12),half3(.68,.72,.74),i.uv.y),_NLSeason.z);
                half3 c = blade * (0.8 + 0.4 * frac(i.uv.x * 37)) * light;
                return half4(MixFog(c, i.fog), 1);
            }
            ENDHLSL
        }
    }
}
