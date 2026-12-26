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
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "GrassWind.hlsl"
            half4 _RootColor, _TipColor;

            struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float fog : TEXCOORD1; };

            V vert(A i)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(i);
                float3 ws = ApplyWind(TransformObjectToWorld(i.pos.xyz), i.uv);
                o.pos = TransformWorldToHClip(ws);
                o.uv = i.uv;
                o.fog = ComputeFogFactor(o.pos.z);
                return o;
            }

            half4 frag(V i) : SV_Target
            {
                Light l = GetMainLight();
                half3 light = l.color * saturate(l.direction.y * 0.7 + 0.3) + SampleSH(float3(0, 1, 0));
                half3 c = lerp(_RootColor.rgb, _TipColor.rgb, i.uv.y) * (0.8 + 0.4 * frac(i.uv.x * 37)) * light;
                return half4(MixFog(c, i.fog), 1);
            }
            ENDHLSL
        }
    }
}
