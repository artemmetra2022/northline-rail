Shader "RailSim/EdGlass301"
{
    Properties {
        _Sky301("Linear horizon HDR", Cube) = "" {}
        _Relief301("Brushed steel normal", 2D) = "gray" {}
        _Weather431("Rain, snow, time, wipe phase", Vector) = (0,0,0,-1)
        _Glow("Emission", Float) = 0
    }
    SubShader {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Cull Off
        Pass {
            Tags { "LightMode"="UniversalForwardOnly" }
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex VS
            #pragma fragment PS
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "../World/Resources/NorthAtmosphere.hlsl"
            TEXTURECUBE(_Sky301); SAMPLER(sampler_Sky301);
            TEXTURE2D(_Relief301); SAMPLER(sampler_Relief301);
            CBUFFER_START(UnityPerMaterial)
            float _Glow;
            float4 _Weather431;
            CBUFFER_END
            struct V {float3 p:POSITION; half3 n:NORMAL; half4 c:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct I {float4 clip:SV_POSITION; float3 w:TEXCOORD0; half3 n:TEXCOORD1; float3 loc:TEXCOORD2; half4 paint:COLOR; half fog:TEXCOORD3;};
            I VS(V v){
                UNITY_SETUP_INSTANCE_ID(v);
                I o;o.w=TransformObjectToWorld(v.p);o.clip=TransformWorldToHClip(o.w);
                o.n=TransformObjectToWorldNormal(v.n);o.paint=v.c;o.loc=v.p;
                o.fog=ComputeFogFactor(o.clip.z);return o;
            }
            float2 Hash431(float2 cell){
                float3 p=frac(cell.xyx*float3(.1031,.1030,.0973));
                p+=dot(p,p.yzx+33.33);
                return frac((p.xx+p.yz)*p.zy);
            }
            // Pane-local coordinates keep the water attached as the camera moves.
            float3 Beads431(float2 uv,float density,float time,float snow){
                float2 grid=uv*density;
                float2 id=floor(grid);
                float2 seed=Hash431(id);
                float age=frac(time*(.28+seed.x*.32)+seed.y);
                float2 offset=frac(grid)-(.18+.64*seed);
                float drift=smoothstep(.55,1.,age)*(1.-snow);
                offset.y+=.16*drift;
                offset.y*=1.-.56*drift;
                float radius=(.07+.13*seed.y+.055*snow)*smoothstep(0.,.16,age)*(1.-smoothstep(.88,1.,age));
                float dist=length(offset);
                float mask=1.-smoothstep(radius,radius+.032,dist);
                float shine=1.-smoothstep(.0,.052,length(offset-float2(-.04,.04)));
                return float3(mask,mask*(.3+.7*seed.x),mask*shine);
            }
            half4 PS(I i):SV_Target {
                half3 n=normalize(i.n),eye=GetWorldSpaceNormalizeViewDir(i.w);
                n*=dot(eye,n)<0?-1:1;
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.w));
                half3 direct=sun.color*sun.shadowAttenuation;
                half day=(1-.94h*_NLAtmo.z-.55h*_NLAtmo.w)*(1-.37h*_NLAtmo.x);
                half3 env=SAMPLE_TEXTURECUBE(_Sky301,sampler_Sky301,reflect(-eye,n)).rgb*day;
                half f=pow(1-saturate(dot(n,eye)),4);
                half3 tint=i.paint.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                tint=SRGBToLinear(tint);
                #endif

                half glint=pow(saturate(dot(reflect(-eye,n),sun.direction)),384);
                half3 reflectance=env*.53h+tint*.3h+direct*glint*1.52h;
                half opacity=.10h+.38h*f+.13h*glint;
                float amount=_Weather431.x;
                if(amount>.001){
                    float snow=_Weather431.y, t=_Weather431.z;
                    bool front=abs(i.loc.x)<1.50;
                    float2 pane=float2(front?i.loc.x:i.loc.z,i.loc.y);
                    float phase=_Weather431.w;
                    if(front && phase>=0.){
                        float2 v=float2(1.236-abs(pane.x),(pane.y-1.273)*1.031);
                        float radius=length(v);
                        float angle=atan2(v.y,max(.001,v.x));
                        float sector=smoothstep(.24,.34,radius)*(1.-smoothstep(1.10,1.15,radius))*step(0.,v.x)*step(-.05,angle)*(1.-smoothstep(.89,.97,angle));
                        float reach=.89*(.5-.5*cos(6.283185*min(phase,.5)));
                        float cleared=phase<1.?smoothstep(angle-.025,angle+.045,reach):1.-smoothstep(1.,2.,phase);
                        amount*=1.-.96*sector*cleared;
                    }
                    float2 flowing=pane;
                    flowing.y+=t*lerp(.15,.056,snow);
                    float3 beads=Beads431(pane,20.,t,snow)+.58*Beads431(flowing,37.,t*.82,snow);
                    float ice=snow*(1.-smoothstep(1.20,1.50,pane.y+.065*Hash431(floor(pane*55.)).x));
                    float coverage=saturate(amount*(beads.x+.72*ice));
                    half3 water=env*.35h+half3(.09,.15,.19)*beads.y+beads.z*.95h;
                    half3 flake=half3(.84,.92,1.)*(.25+.75*saturate(day))*(.8+.2*beads.y);
                    reflectance=lerp(reflectance,lerp(water,flake,snow),coverage);
                    opacity=saturate(opacity+coverage*(.57+.27*snow));
                }
                return half4(MixFog(reflectance,i.fog),opacity);

            }
            ENDHLSL
        }

    }
}
