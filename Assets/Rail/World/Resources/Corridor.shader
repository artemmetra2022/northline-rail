Shader "RailSim/Corridor"
{
    Properties { _Grain("Tileable stone and grain", 2D) = "gray" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            TEXTURE2D(_Grain);
            SAMPLER(sampler_Grain);
            struct Vertex
            {
                float3 position : POSITION;
                float3 normal : NORMAL;
                half4 paint : COLOR;
            };
            struct Pixel
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half fog : TEXCOORD2;
                half4 paint : COLOR;
            };
            Pixel Vert(Vertex v)
            {
                Pixel o;
                o.world = TransformObjectToWorld(v.position);
                o.clip = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.fog = ComputeFogFactor(o.clip.z);
                o.paint = half4(SRGBToLinear(v.paint.rgb), v.paint.a);
                return o;
            }
            half4 Frag(Pixel p) : SV_Target
            {
                half3 n = normalize(p.normal);
                half3 view = GetWorldSpaceNormalizeViewDir(p.world);
                half kind = p.paint.a;
                float2 uv = p.world.xz + p.world.y * float2(.68, .75);
                half3 grain = SAMPLE_TEXTURE2D(_Grain, sampler_Grain, uv * .62).rgb;
                half3 base = p.paint.rgb;
                half sparkle = 0;
                if (kind < .3)
                {
                    half mottling = SAMPLE_TEXTURE2D(_Grain, sampler_Grain, uv * .02).g;
                    base *= .75h + grain.r * .26h + mottling * .24h;
                }
                else if (kind < .5)
                {
                    base *= .20h + grain.b * 1.28h + grain.r * .35h;
                }
                else if (kind < .7)
                {
                    sparkle = .55h;
                }
                else
                {
                    if (kind > .9)
                    {
                        half2 ripple = SAMPLE_TEXTURE2D(_Grain, sampler_Grain,
                            p.world.xz * float2(.02,.13) + _Time.y * .024).rg - .5h;
                        n = normalize(n + half3(ripple.x,0,ripple.y) * .18h);
                    }
                    half horizon = 1 - saturate(dot(view,n));
                    base = lerp(base, half3(.44,.67,.85), horizon * horizon * .64h);
                    sparkle = .9h;
                }
                Light sun = GetMainLight(TransformWorldToShadowCoord(p.world));
                half diffuse = saturate(dot(n,sun.direction));
                half3 direct = sun.color * sun.shadowAttenuation;
                half3 ambient = max(SampleSH(n), half3(.16,.18,.22));
                half3 lit = base * (ambient + diffuse * direct);
                if (sparkle > 0)
                {
                    half3 h = SafeNormalize(sun.direction + view);
                    lit += direct * sparkle * pow(saturate(dot(n,h)), 62.0h);
                }
                return half4(MixFog(lit, p.fog), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }
    }
}
