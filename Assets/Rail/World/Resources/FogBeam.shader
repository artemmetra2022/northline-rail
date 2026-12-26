Shader "Northline/FogBeam"
{
    Properties { _Steps("Integration samples",Float)=16 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-5" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Front ZWrite Off ZTest Always Blend One One ColorMask RGB
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "NorthAtmosphere.hlsl"
            float _Steps;
            struct Varyings { float4 position:SV_POSITION; float3 world:TEXCOORD0; };
            Varyings Vert(float3 vertexOS:POSITION)
            {
                Varyings o;
                o.world=TransformObjectToWorld(vertexOS);
                o.position=TransformWorldToHClip(o.world);
                return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                float3 ray=i.world-_WorldSpaceCameraPos;
                float exitDistance=max(length(ray),.001);
                ray/=exitDistance;
                float depth=SampleSceneDepth(GetNormalizedScreenSpaceUV(i.position));
                float solid=LinearEyeDepth(depth,_ZBufferParams)/max(.001,-TransformWorldToViewDir(ray).z);
                float end=min(exitDistance,solid);
                float3 origin=_WorldSpaceCameraPos-_NLHeadOrigin.xyz;
                float3 axis=_NLHeadDir.xyz;
                // Bound samples to the portion of the sight line inside the shaft.
                float z=dot(origin,axis);
                float dz=dot(ray,axis);
                float start=0;
                if(abs(dz)>.0001)
                {
                    float2 caps=(float2(0,156)-z)/dz;
                    start=max(start,min(caps.x,caps.y));
                    end=min(end,max(caps.x,caps.y));
                }
                float3 lateral=ray-axis*dz;
                float3 offset=origin-axis*z;
                float radius=.21+.185*z;
                float spread=.185*dz;
                float a=dot(lateral,lateral)-spread*spread;
                float b=dot(offset,lateral)-radius*spread;
                float c=dot(offset,offset)-radius*radius;
                float disc=max(0,b*b-a*c);
                if(abs(a)>.000001)
                {
                    float2 roots=(-b+float2(-1,1)*sqrt(disc))/a;
                    if(a>0) { start=max(start,roots.x); end=min(end,roots.y); }
                    else if(dz>0) start=max(start,roots.x);
                    else end=min(end,roots.y);
                }
                clip(end-start-.001);
                float stepSize=(end-start)/_Steps;
                float sum=0;
                [loop] for(int j=0;j<(int)_Steps;j++)
                {
                    float t=start+(j+.5)*stepSize;
                    float forward=z+t*dz;
                    float width=.21+.185*forward;
                    float3 side=offset+lateral*t;
                    float profile=saturate(1-dot(side,side)/max(.001,width*width));
                    float fade=saturate(1-forward/156);
                    sum+=profile*profile*fade*fade/(1+.027*forward+.012*t);
                }
                float energy=(1-exp2(-sum*stepSize*.032))*_NLFogDensity;
                return half4(half3(1,.87,.65)*energy*(.29+.17*_NLWet.z),0);
            }
            ENDHLSL
        }
    }
}
