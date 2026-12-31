Shader "Northline/VL10"
{
 Properties {
    _MainTex("Original livery",2D)="white"{}
    _Tint("Paint",Color)=(1,1,1,1)
    _Clip("Openings",Float)=0
    _Cab("Interior",Float)=0
    _Ermak62("Ermak",Float)=0
    _Lamp("Lamp",Float)=0
 }
 SubShader {
    Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
    Cull Off
    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
    TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);
    CBUFFER_START(UnityPerMaterial)
    half4 _Tint;
    float _Clip,_Cab,_Lamp,_Ermak62;
    CBUFFER_END
    float _NLSnowCover;
    float4 _NLAtmo;
    struct Input { float3 pos:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0; };
    struct Output { float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float3 world:TEXCOORD1;half3 n:TEXCOORD2;half fog:TEXCOORD3; };
    Output Vert(Input v){
        Output o;
        o.world=TransformObjectToWorld(v.pos);
        o.pos=TransformWorldToHClip(o.world);
        o.uv=v.uv;o.n=TransformObjectToWorldNormal(v.n);
        o.fog=ComputeFogFactor(o.pos.z);return o;
    }
    half4 Paint(Output i){
        half4 t=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);
        clip(t.a-_Clip);return t*_Tint;
    }
    ENDHLSL
    Pass {
        Tags{"LightMode"="UniversalForwardOnly"}
        HLSLPROGRAM
        #pragma vertex Vert
        #pragma fragment Frag
        #pragma multi_compile_fog
        #pragma multi_compile_local_fragment _ NL_DESK_SOLID NL_DESK_CUTOUT
        #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
        half4 Frag(Output i):SV_Target {
            #if defined(NL_DESK_SOLID)
            half3 c=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).rgb*_Tint.rgb;
            #else
            half3 c=Paint(i).rgb;
            #endif
            half3 n=normalize(i.n);
            #if defined(NL_DESK_SOLID) || defined(NL_DESK_CUTOUT)
            // Closed form of the existing _Cab=1, _Ermak62=1 lighting.
            Light sun=GetMainLight();
            half3 sky=max(SampleSH(n),half3(.055,.058,.065));
            half3 light=.15+sky*.81+sun.color*.10*saturate(dot(n,sun.direction));
            return half4(MixFog(c*light+_Lamp*c,i.fog),1);
            #else
            Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
            half3 sky=max(SampleSH(n),half3(.055,.058,.065));
            half3 light=sky+sun.color*saturate(dot(n,sun.direction))*sun.shadowAttenuation*.72;
            half3 cabLight=lerp(.12+sky*.65+light*.23,.15+sky*.81+sun.color*.10*saturate(dot(n,sun.direction)),_Ermak62);
            light=lerp(light,cabLight,_Cab);
            half shell=_Ermak62*(1-_Cab);
            c*=1-.13h*shell*saturate(_NLAtmo.y);
            half frost=saturate(_NLSnowCover)*smoothstep(.76h,.98h,n.y)*shell;
            c=lerp(c,half3(.72,.79,.85),frost*.68h);
            return half4(MixFog(c*light+_Lamp*lerp(half3(1,.84,.59)*_Tint.rgb,c,_Cab),i.fog),1);
            #endif
        }
        ENDHLSL
    }
    Pass {
        Tags{"LightMode"="ShadowCaster"}
        ColorMask 0
        HLSLPROGRAM
        #pragma vertex Vert
        #pragma fragment Shadow
        half4 Shadow(Output i):SV_Target {Paint(i);return 0;}
        ENDHLSL
    }
 }
}
