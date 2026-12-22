Shader "RailSim/StationType"
{
    Properties { _MainTex("Font", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            struct Pixel
            {
                float4 clip : SV_POSITION;
                float2 uv : TEXCOORD0;
                half fog : TEXCOORD1;
                half4 color : COLOR;
            };
            Pixel Vert(float4 position : POSITION, float2 uv : TEXCOORD0, half4 color : COLOR)
            {
                Pixel o;
                o.clip = TransformObjectToHClip(position.xyz);
                o.uv = uv;
                o.fog = ComputeFogFactor(o.clip.z);
                o.color = color;
                return o;
            }
            half4 Frag(Pixel p) : SV_Target
            {
                clip(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, p.uv).a - .46h);
                return half4(MixFog(p.color.rgb, p.fog), 1);
            }
            ENDHLSL
        }
    }
}
