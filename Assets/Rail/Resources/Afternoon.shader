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
            float3 _SunDir;float4 _NLAtmo,_NLWet;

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

                float2 uv = dir.xz / (y + .059) * .014 + _NLWet.w * float2(.00012,.00005);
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
                float cloudiness=_NLAtmo.x,night=_NLAtmo.z,dusk=_NLAtmo.w;
                float3 twilight=lerp(float3(.79,.345,.19),float3(.074,.10,.245),smoothstep(0,.82,y));
                twilight+=float3(1,.35,.12)*(.24*pow(alignment,16)+2.4*smoothstep(.9997,.99996,alignment));
                float3 dark=lerp(float3(.035,.056,.103),float3(.005,.011,.036),smoothstep(0,.68,y));
                float stars=frac(sin(dot(floor(dir.xz/(y+.24)*155),float2(12.9898,78.233)))*43758.5453);
                dark+=smoothstep(.9983,.9998,stars)*smoothstep(.08,.38,y)*.42;
                dark+=float3(.49,.62,.91)*(.028*pow(alignment,45)+1.55*smoothstep(.99984,.99997,alignment));
                sky=sky*(1-night-dusk)+twilight*dusk+dark*night;
                float3 overcast=lerp(float3(.52,.61,.68),float3(.25,.32,.40),smoothstep(0,.62,y));
                overcast*=.64+.57*smoothstep(.28,.79,detail);
                overcast*=1-.42*dusk-.89*night;
                sky=lerp(sky,overcast,cloudiness*(.73+.22*_NLAtmo.y));
                return half4(sky,1);
            }
            ENDHLSL
        }
    }
}
