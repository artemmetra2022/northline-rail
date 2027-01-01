Shader "RailSim/Flora29"
{
    Properties { _MainTex("CC0 foliage atlas",2D)="white"{} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull Off
        ZWrite On
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_local _ NL_STAND74
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "../NorthAtmosphere.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            float _NLSurface78;
            #if defined(NL_STAND74)
            // Individual 100 m renderer, not an instance. Vertex carries root,
            // chainage, a scaled local X axis and height; card dimensions and
            // atlas coordinates come from the same NF29 templates as LOD0.
            float4 _NLCardBasis74[25],_NLCardUv74[25];
            float4 _NLCardY74,_NLTreeEye74,_NLTreeRear74,_NLTreeLod74;
            #endif
            struct A
            {
                float3 position:POSITION;
                #if defined(NL_STAND74)
                float3 axis:TEXCOORD1;
                #else
                float3 normal:NORMAL;
                #endif
                float2 uv:TEXCOORD0;
                half4 color:COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct V
            {
                float4 clip:SV_POSITION;
                float3 world:TEXCOORD0;
                half3 normal:TEXCOORD1;
                float2 uv:TEXCOORD2;
                half fog:TEXCOORD3;
                half4 color:COLOR;
                half2 varietyAir:TEXCOORD4;
            };
            V Vert(A a)
            {
                UNITY_SETUP_INSTANCE_ID(a);
                V o;
                #if defined(NL_STAND74)
                float3 root=a.position;
                float3 delta=root-_NLTreeEye74.xyz;
                float sq=dot(delta,delta);
                float behind=(_NLTreeRear74.x-a.uv.y)*_NLTreeRear74.y-_NLTreeRear74.z;
                int id=(int)a.uv.x, species=id/12, which=(id/4)%3, corner=id%4;
                bool distant=sq>=_NLTreeLod74.y || behind>200;
                // All four corners make the same decision. Reject by collapsing
                // off-screen, before accessing the (absent) third distant card.
                if (sq>_NLTreeEye74.w || behind>=400 || (distant && which==2) ||
                    (sq<_NLTreeLod74.x && behind<=100)){
                    o=(V)0;
                    o.clip=float4(2,2,2,1);
                    return o;
                }
                int index=species*5+(distant?3+min(which,1):which);
                float4 basis=_NLCardBasis74[index],rect=_NLCardUv74[index];
                bool right=corner==1||corner==2, upper=corner>=2;
                float y=upper?_NLCardY74.y:_NLCardY74.x;
                float2 xz=right?-basis.xy:basis.xy;
                float3 local=float3(xz.x,y,xz.y);
                a.uv=float2(right?rect.z:rect.x,upper?rect.w:rect.y);
                a.color=half4(1,1,1,species>=3?1:0);
                #else
                float3 root=TransformObjectToWorld(float3(0,0,0));
                float3 local=a.position;
                #endif
                // Continuous world travelling gust, increasing with rain. Root remains stationary.
                float phase=dot(root.xz,float2(.045,.031));
                float wind=(sin(_Time.y*1.25+phase)+.36*sin(_Time.y*2.35+phase*1.65))*(.006+.012*_NLAtmo.y);
                local.xz+=wind*local.y*local.y*float2(.85,.51);
                #if defined(NL_STAND74)
                float2 axis=a.axis.xy,perp=float2(-axis.y,axis.x);
                float2 planar=axis*local.x+perp*local.z;
                float height=a.axis.z*smoothstep(0,50,400-behind);
                o.world=root+float3(planar.x,height*local.y,planar.y);
                float2 normal=normalize(axis*basis.z+perp*basis.w);
                o.normal=half3(normal.x,0,normal.y);
                #else
                o.world=TransformObjectToWorld(local);
                o.normal=TransformObjectToWorldNormal(a.normal);
                #endif
                o.clip=TransformWorldToHClip(o.world);
                o.uv=a.uv;
                o.fog=ComputeFogFactor(o.clip.z);
                float rnd=frac(sin(dot(root.xz,float2(12.9898,78.233)))*43758.5453);
                float3 viewOffset=root-_WorldSpaceCameraPos;
                // Match the distant ground's aerial perspective. Root, not the
                // moving canopy, controls the depth so the veil does not flutter.
                o.varietyAir=half2(saturate(rnd*.78+local.y*.22),
                    .16*_NLSurface78*smoothstep(1600.0,160000.0,dot(viewOffset,viewOffset)));
                float tint=lerp(.83,1.06,rnd);
                o.color=half4(SRGBToLinear(a.color.rgb)*half3(tint,lerp(.91,1.04,rnd),lerp(.84,1.02,rnd)),a.color.a);
                return o;
            }
            half4 Frag(V p, FRONT_FACE_TYPE face:FRONT_FACE_SEMANTIC):SV_Target
            {
                half4 rgba=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,p.uv);
                clip(rgba.a-.40h);
                half3 n=normalize(p.normal)*IS_FRONT_VFACE(face,1,-1);
                Light sun=GetMainLight();
                #if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE)
                // Outside the shadow atlas URP returns full light. Avoid the texture
                // fetches (including soft filtering) for the out-of-range cascade.
                float4 nlShadow67=TransformWorldToShadowCoord(p.world);
                [branch] if(nlShadow67.z>0.0 && nlShadow67.z<1.0)
                    sun.shadowAttenuation=MainLightRealtimeShadow(nlShadow67);
                #endif
                half3 ambient=max(SampleSH(n),half3(.16,.18,.22)*(1-.52h*_NLAtmo.w-.92h*_NLAtmo.z));
                half diffuse=.16h+.72h*saturate(dot(n,sun.direction));
                half3 albedo=rgba.rgb*p.color.rgb*(1-.12h*_NLWet.x);
                // With zero seasonal weights and no snow all four blends are identities.
                UNITY_BRANCH if(any(_NLSeason.xyz!=0) || _NLSnowCover>0)
                {
                    half green=saturate((albedo.g-min(albedo.r,albedo.b))*12.0h);
                    half leaf=green*p.color.a;
                    half lum=dot(albedo,half3(.24h,.65h,.11h));
                    // Retain cool dark conifers alongside ochre and copper birches.
                    half variety=p.varietyAir.x;
                    half3 gold=lerp(half3(1.72h,.39h,.061h),half3(2.12h,1.24h,.14h),variety);
                    albedo=lerp(albedo,lum*gold,_NLSeason.y*leaf);
                    albedo=lerp(albedo,lum*half3(.81h,1.49h,.32h),_NLSeason.x*leaf*.87h);
                    albedo=lerp(albedo,lum*half3(.67h,.53h,.42h),_NLSeason.z*leaf);
                    half shelf=saturate(.48h+.50h*abs(n.y)+.3h*variety);
                    half powder=smoothstep(.43h,.89h,_NLSnowCover*shelf+.22h*lum);
                    albedo=lerp(albedo,half3(.64h,.73h,.83h)*(.54h+.55h*lum),powder*green);
                }
                half3 lit=albedo*(ambient+diffuse*sun.color*sun.shadowAttenuation+NLExtra(p.world,n));
                lit=lerp(lit,unity_FogColor.rgb,p.varietyAir.y);
                return half4(MixFog(lit,p.fog),1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "../NorthAtmosphere.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            float3 _LightDirection;
            float3 _LightPosition;
            struct ShadowA
            {
                float3 position:POSITION;
                float3 normal:NORMAL;
                float2 uv:TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct ShadowV {float4 clip:SV_POSITION;float2 uv:TEXCOORD0;};
            ShadowV ShadowVert(ShadowA a)
            {
                UNITY_SETUP_INSTANCE_ID(a);
                float3 root=TransformObjectToWorld(float3(0,0,0));
                float3 local=a.position;
                float phase=dot(root.xz,float2(.045,.031));
                float wind=(sin(_Time.y*1.25+phase)+.36*sin(_Time.y*2.35+phase*1.65))*(.006+.012*_NLAtmo.y);
                local.xz+=wind*local.y*local.y*float2(.85,.51);
                float3 world=TransformObjectToWorld(local);
                float3 normal=TransformObjectToWorldNormal(a.normal);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDirectionWS=normalize(_LightPosition-world);
                #else
                float3 lightDirectionWS=_LightDirection;
                #endif
                ShadowV o;
                o.clip=TransformWorldToHClip(ApplyShadowBias(world,normal,lightDirectionWS));
                #if UNITY_REVERSED_Z
                o.clip.z=min(o.clip.z,o.clip.w*UNITY_NEAR_CLIP_VALUE);
                #else
                o.clip.z=max(o.clip.z,o.clip.w*UNITY_NEAR_CLIP_VALUE);
                #endif
                o.uv=a.uv;
                return o;
            }
            half4 ShadowFrag(ShadowV p):SV_Target
            {
                clip(SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,p.uv).a-.40h);
                return 0;
            }
            ENDHLSL
        }
    }
}
