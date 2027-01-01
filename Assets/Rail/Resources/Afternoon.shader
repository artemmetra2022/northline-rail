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
            TEXTURE2D(_NLPatina78); SAMPLER(sampler_NLPatina78);
            float _NLUltraLighting, _NLFogDensity, _NLSurface78;
            float4 _NLSeason;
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
                sky=lerp(sky,float3(.64,.75,.91),_NLSeason.z*(.25+.28*(1-y)));
                sky=lerp(sky,float3(.85,.62,.34),_NLSeason.y*.34*exp(-7*y));
                sky=lerp(sky,float3(.55,.79,.94),_NLSeason.x*.19);
                sky += float3(1,.79,.51) * (.24 * pow(alignment, 8) + .44 * pow(alignment, 240));
                sky += float3(4,3.8,2.9) * smoothstep(.99993,.99998,alignment);

                float2 uv = dir.xz / (y + .059) * .014 + _NLWet.w * float2(.00012,.00005);
                float detail=0,litEdge=0,lowCloud=0;
                UNITY_BRANCH if(_NLSurface78>0)
                {
                    // Instead of five bands of point noise, advect two layers of
                    // pre-warped optical density and probe along the sun direction.
                    float2 deck=dir.xz/(y+.081)*.104+float2(.127,.29)+_NLWet.w*float2(.00041,.00016);
                    lowCloud=SAMPLE_TEXTURE2D(_NLPatina78,sampler_NLPatina78,deck).a;
                    float fine=SAMPLE_TEXTURE2D(_NLPatina78,sampler_NLPatina78,
                        float2(-deck.y,deck.x)*3.54+_NLWet.w*.00017).a;
                    detail=.69*lowCloud+.31*fine;
                    UNITY_BRANCH if(_NLSurface78>.75)
                    {
                        float sunward=SAMPLE_TEXTURE2D(_NLPatina78,sampler_NLPatina78,
                            deck+_SunDir.xz*.021).a;
                        litEdge=clamp((lowCloud-sunward)*1.9,-.35,.67);
                    }
                }
                else
                {
                    float amplitude = .5;
                    [unroll] for (int i=0; i<5; ++i)
                    {
                        detail += SAMPLE_TEXTURE2D(_Noise, sampler_Noise, uv).r * amplitude;
                        uv = mul(float2x2(1.74,1.10,-1.10,1.74), uv);
                        amplitude *= .51;
                    }
                }
                float cover = smoothstep(.48+.011*_NLSurface78,.69-.022*_NLSurface78,detail)
                            * smoothstep(.03,.34-.047*_NLSurface78,y);
                float3 cloud = lerp(float3(1.18,1.13,1.03),float3(.65,.72,.81),smoothstep(.52,.84,detail));
                cloud+=litEdge*float3(.75,.68,.54);
                sky = lerp(sky,cloud,cover * .94);
                float cloudiness=_NLAtmo.x,night=_NLAtmo.z,dusk=_NLAtmo.w;
                sky*=1-night-dusk;
                UNITY_BRANCH if(dusk!=0){
                    float3 twilight=lerp(float3(.79,.345,.19),float3(.074,.10,.245),smoothstep(0,.82,y));
                    twilight+=float3(1,.35,.12)*(.24*pow(alignment,16)+2.4*smoothstep(.9997,.99996,alignment));
                    sky+=twilight*dusk;
                }
                UNITY_BRANCH if(night!=0){
                    float3 dark=lerp(float3(.035,.056,.103),float3(.005,.011,.036),smoothstep(0,.68,y));
                    float stars=frac(sin(dot(floor(dir.xz/(y+.24)*155),float2(12.9898,78.233)))*43758.5453);
                    dark+=smoothstep(.9983,.9998,stars)*smoothstep(.08,.38,y)*.42;
                    dark+=float3(.49,.62,.91)*(.028*pow(alignment,45)+1.55*smoothstep(.99984,.99997,alignment));
                    sky+=dark*night;
                }
                UNITY_BRANCH if(cloudiness!=0){
                    float3 overcast=lerp(float3(.52,.61,.68),float3(.25,.32,.40),smoothstep(0,.62,y));
                    overcast*=.64+.57*smoothstep(.28,.79,detail)+.26*litEdge;
                    overcast*=1-.42*dusk-.89*night;
                    sky=lerp(sky,overcast,cloudiness*(.73+.22*_NLAtmo.y));
                }
                if (_NLUltraLighting > .5)
                {
                    // A second cloud deck moves more slowly above the broken low clouds.
                    float2 highUV = dir.xz / (y + .095) * float2(.063,.19);
                    highUV += _NLWet.w * float2(.00018,-.00007);
                    float veil=0;
                    UNITY_BRANCH if(dusk+night<1 && cloudiness!=1)
                    {
                        UNITY_BRANCH if(_NLSurface78>0)
                            veil=smoothstep(.43,.79,SAMPLE_TEXTURE2D(_NLPatina78,sampler_NLPatina78,highUV).a);
                        else veil=smoothstep(.44,.81,SAMPLE_TEXTURE2D(_Noise,sampler_Noise,highUV).r);
                    }
                    float clear = 1 - cloudiness;
                    float day = saturate(1 - dusk - night);
                    float sunward = pow(alignment, 12);
                    float visible = smoothstep(.015,.23,y);
                    float3 warm = lerp(float3(1,.89,.73),float3(1,.46,.21),dusk);
                    sky = lerp(sky,float3(.82,.86,.92),veil*visible*day*clear*(1-cover)*.20);
                    // Light the cloud edges facing the low sun and shade the dense cores.
                    float rim = 4 * cover * (1 - cover);
                    float3 sunsetCloud = lerp(float3(.17,.14,.23),float3(.65,.31,.23),sunward);
                    float3 nightCloud = float3(.021,.032,.066);
                    sky = lerp(sky,sunsetCloud*dusk + nightCloud*night + sky*day,cover*clear*.87);
                    sky+=cover*litEdge*clear*(float3(.83,.42,.22)*dusk+float3(.022,.035,.067)*night);
                    sky += warm * clear * (day+dusk) * sunward * (.15 + .72*rim);
                    // A cool antisolar belt above a warmer band of low haze.
                    float band78=smoothstep(.015,.10,y)*(1-smoothstep(.12,.37,y));
                    float3 air=lerp(unity_FogColor.rgb,float3(.91,.42,.23),dusk*sunward);
                    sky=lerp(sky,air,.31*band78*clear*_NLSurface78);
                    sky += float3(.29,.44,.74) * night * clear * pow(alignment,22) * (.13+.16*rim);
                    // Match distant geometry at the skyline while retaining the sun disc.
                    float haze = (1-smoothstep(.0,.145,y)) * (1-smoothstep(.98,.9999,alignment));
                    sky = lerp(sky,unity_FogColor.rgb,haze*.93);
                }
                sky=lerp(sky,unity_FogColor.rgb,_NLFogDensity*(1-.18*smoothstep(.03,.6,y)));
                return half4(sky,1);
            }
            ENDHLSL
        }
    }
}
