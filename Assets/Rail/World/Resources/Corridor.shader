Shader "RailSim/Corridor"
{
    Properties
    {
        _Grain("Tileable stone and grain", 2D) = "gray" {}
        _Ballast29("CC0 crushed stone: value, normal XY, ambient", 2D) = "gray" {}
        _Floor29("CC0 forest bed: value, normal XY, moss", 2D) = "gray" {}
        _SurfaceMaps29("Enabled, relief strength, relief range, pigment", Vector)=(0,0,1,1)
    }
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
            #include "NorthAtmosphere.hlsl"
            TEXTURE2D(_Grain);
            SAMPLER(sampler_Grain);
            TEXTURE2D(_Ballast29);SAMPLER(sampler_Ballast29);
            TEXTURE2D(_Floor29);SAMPLER(sampler_Floor29);
            float4 _SurfaceMaps29;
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
                float3 groundUvFade : TEXCOORD3;
                half4 paint : COLOR;
            };
            Pixel Vert(Vertex v)
            {
                Pixel o;
                o.world = TransformObjectToWorld(v.position);
                o.clip = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.fog = ComputeFogFactor(o.clip.z);
                // Continuous world coordinates. Costly detail normals fade rather than
                // alias along the horizon. Trilinear mips filter the photo value itself.
                o.groundUvFade=0;
                if(_SurfaceMaps29.x>.5 && ((v.paint.a>.247h && v.paint.a<.288h)||(v.paint.a>.375h && v.paint.a<.409h)))
                {
                    float2 uv=float2(dot(o.world.xz,float2(.94,.342)),dot(o.world.xz,float2(-.342,.94)));
                    uv+=float2(.21*sin(o.world.z*.019+o.world.x*.011),.19*sin(o.world.x*.023-o.world.z*.013));
                    o.groundUvFade=float3(uv,saturate((1-length(o.world-_WorldSpaceCameraPos.xyz)/max(1.0,_SurfaceMaps29.z))*1.6));
                }

                o.paint = half4(SRGBToLinear(v.paint.rgb), v.paint.a);
                return o;
            }
            half4 Frag(Pixel p) : SV_Target
            {
                half3 n = normalize(p.normal);
                half3 view = GetWorldSpaceNormalizeViewDir(p.world);
                half kind = p.paint.a;
                float2 uv = p.world.xz + p.world.y * float2(.68, .75);
                bool soil=kind>.247h && kind<.288h;
                bool ballast=kind>.375h && kind<.409h;
                bool photo=_SurfaceMaps29.x>.5 && (soil||ballast);
                half3 base = p.paint.rgb;
                half sparkle = 0;
                if(photo)
                {
                    half4 scan;half bank=soil?saturate((kind*255.0h-65.0h)/7.0h):0;half moss=0;
                    if(ballast)scan=SAMPLE_TEXTURE2D(_Ballast29,sampler_Ballast29,p.groundUvFade.xy*.50);
                    else
                    {
                        scan=SAMPLE_TEXTURE2D(_Floor29,sampler_Floor29,p.groundUvFade.xy*(1.0/3.0));moss=scan.a;
                        // Mixed pebbled fore-shore, limited to the small terrain band at actual water.
                        if(bank>.015h){half4 stone=SAMPLE_TEXTURE2D(_Ballast29,sampler_Ballast29,p.groundUvFade.xy*.44);
                            scan.rgb=lerp(scan.rgb,stone.rgb,bank);scan.r*=lerp(1,stone.a*.19h+.81h,bank);}
                    }
                    half detail=p.groundUvFade.z;
                    base*=.43h+1.12h*scan.r;
                    if(ballast)base*=.74h+.26h*scan.a;
                    else base*=lerp(lerp(half3(1.22h,.92h,.73h),half3(.81h,1.08h,.82h),moss*_SurfaceMaps29.w),half3(1.04h,1.00h,.94h),bank);
                    if(detail>.005h)
                    {
                        // Normal map axes correspond to the same rotated world XZ basis.
                        half3 u=half3(.94h,0,.342h);u=normalize(u-dot(u,n)*n);
                        half3 v=normalize(cross(u,n));
                        half2 slope=(scan.gb*2-1)*(_SurfaceMaps29.y*detail*(ballast?1.18h:.73h));
                        n=normalize(n+u*slope.x+v*slope.y);
                    }
                }
                else if (kind < .3)
                {
                    half3 grain=SAMPLE_TEXTURE2D(_Grain,sampler_Grain,uv*.62).rgb;
                    half mottling = SAMPLE_TEXTURE2D(_Grain, sampler_Grain, uv * .02).g;
                    base *= .75h + grain.r * .26h + mottling * .24h;
                }
                else if (kind < .5)
                {
                    half3 grain=SAMPLE_TEXTURE2D(_Grain,sampler_Grain,uv*.62).rgb;
                    base *= .20h + grain.b * 1.28h + grain.r * .35h;
                }
                else if (kind < .7)
                {
                    sparkle = .55h;
                }
                else
                {
                    if (kind > .96)
                    {
                        half2 ripple = SAMPLE_TEXTURE2D(_Grain, sampler_Grain,
                            p.world.xz * float2(.02,.13) + _Time.y * .024).rg - .5h;
                        if(_SurfaceMaps29.x>.5)
                        {
                            half2 crossing=SAMPLE_TEXTURE2D(_Grain,sampler_Grain,p.world.zx*float2(.055,.108)-_Time.y*.017).rg-.5h;
                            ripple=ripple+crossing.yx*(.42h+.45h*_NLAtmo.y);
                        }
                        n=normalize(n+half3(ripple.x,0,ripple.y)*(.18h+(_SurfaceMaps29.x*.065h*_NLAtmo.y)));
                    }
                    half horizon = 1 - saturate(dot(view,n));
                    half3 skyReflection=half3(.44,.67,.85);
                    if(kind>.96h && _SurfaceMaps29.x>.5)
                    {
                        skyReflection=lerp(skyReflection,half3(.47,.52,.57),_NLAtmo.x*.72h);
                        skyReflection=lerp(skyReflection,half3(.54,.36,.33),_NLAtmo.w*.72h);
                        skyReflection=lerp(skyReflection,half3(.11,.15,.23),_NLAtmo.z*.86h);
                    }
                    base=lerp(base,skyReflection,horizon*horizon*.64h);
                    sparkle = .9h;
                }
                Light sun = GetMainLight(TransformWorldToShadowCoord(p.world));
                half diffuse = saturate(dot(n,sun.direction));
                half3 direct = sun.color * sun.shadowAttenuation;
                half3 ambient=max(SampleSH(n),half3(.16,.18,.22)*(1-.52h*_NLAtmo.w-.92h*_NLAtmo.z));
                half wet=_NLWet.x*saturate((n.y-.12h)*1.3h)*smoothstep(.08h,.19h,kind)*(1-smoothstep(.78h,.94h,kind));
                base*=1-.26h*wet;sparkle=max(sparkle,.44h*wet);
                half3 lit = base * (ambient + diffuse * direct + NLExtra(p.world,n));
                if(kind>.886h && kind<.916h)lit+=half3(2.0h,1.43h,.70h)*_NLWet.y;
                else if(kind>.814h && kind<.837h)lit+=half3(.69h,.40h,.16h)*_NLWet.y;
                if(wet>.01h)lit+=half3(.20h,.28h,.34h)*wet*pow(1-saturate(dot(n,view)),3.0h)*(.32h+.68h*(1-_NLAtmo.z));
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
