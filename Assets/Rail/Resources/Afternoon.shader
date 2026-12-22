Shader "Northline/Afternoon"
{
    Properties { _Noise("Cloud noise", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Noise);
            SAMPLER(sampler_Noise);
            float3 _SunDir;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 ray : TEXCOORD0;
            };

            Varyings Vert(float3 position : POSITION)
            {
                Varyings o;
                o.position = TransformObjectToHClip(position);
                o.ray = position;
                return o;
            }

            half4 Frag(Varyings v) : SV_Target
            {
                float3 dir = normalize(v.ray);
                float y = saturate(dir.y);
                float alignment = saturate(dot(dir, _SunDir));
                float3 horizon = float3(.57, .674, .75);
                float3 sky = lerp(horizon, float3(.048, .23, .53), 1 - exp(-4.3 * y));
                sky += float3(1,.79,.51) * (.24 * pow(alignment, 8) + .44 * pow(alignment, 240));
                sky += float3(4,3.8,2.9) * smoothstep(.99993,.99998,alignment);

                float2 uv = dir.xz / (y + .059) * .014 + _Time.y * float2(.00012,.00005);
                float detail = 0;
                float amplitude = .5;
                [unroll] for (int i=0; i<5; ++i)
                {
                    detail += SAMPLE_TEXTURE2D(_Noise, sampler_Noise, uv).r * amplitude;
                    uv = mul(float2x2(1.74,1.10,-1.10,1.74), uv);
                    amplitude *= .51;
                }
                float cover = smoothstep(.48,.69,detail) * smoothstep(.03,.34,y);
                float3 cloud = lerp(float3(1.18,1.13,1.03),float3(.65,.72,.81),smoothstep(.52,.84,detail));
                sky = lerp(sky,cloud,cover * .94);
                return half4(sky,1);
            }
            ENDHLSL
        }
    }
}
