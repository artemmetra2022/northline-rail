Shader "Northline/ContactArc40"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+15" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Off ZWrite Off ZTest LEqual Blend SrcAlpha One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Input { float3 pos:POSITION; half4 tint:COLOR; float2 uv:TEXCOORD0; };
            struct Output { float4 clip:SV_POSITION; half4 tint:COLOR; float2 uv:TEXCOORD0; };
            Output Vert(Input v)
            {
                Output o;
                o.clip=TransformWorldToHClip(v.pos);
                o.tint=v.tint;
                o.uv=v.uv;
                return o;
            }
            half4 Frag(Output i):SV_Target
            {
                half f=saturate(1.0h-dot(i.uv,i.uv));
                return half4(i.tint.rgb*(1.0h+3.0h*f*f),i.tint.a*f*f);
            }
            ENDHLSL
        }
    }
}
