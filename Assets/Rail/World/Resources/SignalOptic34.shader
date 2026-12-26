Shader "RailSim/SignalOptic34"
{
    Properties { _SignalColor("Aspect", Color) = (0,1,.36,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+20" "RenderType"="Opaque" }
        Pass
        {
            Name "Signal optical aperture"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Back
            ZTest LEqual
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _SignalColor;
            CBUFFER_END
            struct V { float4 position:POSITION; float2 uv:TEXCOORD0; };
            struct P { float4 clip:SV_POSITION; float2 uv:TEXCOORD0; half fog:TEXCOORD1; half distantGlow:TEXCOORD2; };
            P Vert(V v)
            {
                P o;
                float3 centreWS=TransformObjectToWorld(float3(0,0,0));
                float depth=max(.01,-TransformWorldToView(centreWS).z);
                // Optical point-spread: keep a high-contrast core at least
                // 3.2 render-target pixels wide; near field uses actual .47m.
                // Still in the mast's rail-oriented plane; depth and occluders apply.
                float physical=max(.01,.235*length(mul((float3x3)unity_ObjectToWorld,float3(1,0,0))));
                float radius=clamp(3.2*depth/(max(1.0,_ScaledScreenParams.y)*max(.01,abs(UNITY_MATRIX_P._m11))),physical,3.2);
                float3 pos=v.position.xyz*(radius/physical);
                o.clip=TransformObjectToHClip(pos);
                // Native near lenses use the physical Fresnel mesh and authored URP material; this is only its distant optical footprint.
                o.distantGlow=physical<.18 ? smoothstep(44,72,depth) : 1;
                o.uv=v.uv;
                o.fog=ComputeFogFactor(o.clip.z);
                return o;
            }
            half4 Frag(P p):SV_Target
            {
                half r=length(p.uv*2-1);
                // saturated centre, soft optical edge. Standard URP fog and
                // opaque scene depth keep rain, obstructions and rear aspects honest.
                half alpha=1-smoothstep(.70h,.99h,r);
                half3 rgb=MixFog(_SignalColor.rgb,p.fog);
                return half4(rgb,alpha*p.distantGlow);
            }
            ENDHLSL
        }
    }
}
