Shader "RailSim/Timber81"
{
    Properties {
        _MainTex("Local NF29 atlas",2D)="white"{}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull Off
        ZWrite On
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
        #include "../NorthAtmosphere.hlsl"
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        float _NLSurface78;
        float4 _NLTreeEye74, _NLTreeLod74;
        // A tree has the same habit and colours in the light, shadow and
        // stand passes. No time, angle, vertex order or distance in the seed.
        float3 Seed81(float3 root)
        {
            float3 p=frac(root.xzx*float3(.1031,.1030,.0973));
            p+=dot(p,p.yzx+33.33);
            return frac((p.xxy+p.yxx)*p.zyx);
        }
        float2 Curve81(float3 root,float y,float3 seed)
        {
            float phase=dot(root.xz,float2(.045,.031));
            float gust=sin(_Time.y*1.25+phase)+.36*sin(_Time.y*2.35+phase*1.65);
            float2 bend=(seed.xy-.5)*float2(.075,.052);
            return y*(bend*(1.35-.35*y)+float2(.85,.51)*gust*(.006+.012*_NLAtmo.y)*y);
        }
        float Foot81(float cell,float y,float seed)
        {
            // The broad-crowned fir and the birches have unnaturally massive
            // buttresses when scaled up. Taper into the scaffold, not the roots.
            float thin=cell==7?.45:cell==19?.27:0;
            float limit=cell==7?.22:.36;
            return 1-thin*(1.17-.34*seed)*(1-smoothstep(limit*.60,limit,y));
        }
        float3 Branch81(float3 p,float3 root,float3 seed,float cell)
        {
            // Continuous deformation of wood AND leaves: no detached branches.
            // Alternate flared crowns and taller leaders. Feet stay planted.
            float y=saturate(p.y);
            // Remove the pronounced identical dogleg on the lower stem of
            // PineC. Each leader now grows in its own direction, from the foot.
            if(cell==7||cell==8){
                float crotch=smoothstep(0,.18,y)*(1-smoothstep(.22,.54,y));
                p.xz-=float2(.022,.032)*crotch;
                p.xz+=float2(.041,.107)*(seed.x-.5)*smoothstep(0,.32,y)*(1-y);
            }
            float2 width=1+(seed.zy-.5)*float2(.39,.30)*(.92-abs(1.05-1.6*y));
            // Taller, open-grown and wind-swept crowns; radial modulation
            // breaks the repetitive shelves of even-aged conifers.
            float2 dir=p.xz*rsqrt(max(.003,dot(p.xz,p.xz)));
            float layer=dot(dir,float2(seed.y,seed.z)-.5);
            float rim=saturate(dot(p.xz,p.xz)*21);
            width*=Foot81(cell,y,seed.y)*(1+rim*layer*.13);
            p.y+=rim*(layer*.092+(seed.z-.5)*.069)*(1-y);
            if(cell==8)p.y+=rim*(layer*.043-.032+(seed.x-.5)*.022);
            p.xz=p.xz*width+Curve81(root,y,seed);
            p.y+=y*(1-y)*(seed.x-.5)*.24;
            return p;
        }
        float Fade81(float sq)
        {
            return saturate((sqrt(sq)-_NLTreeLod74.z)*_NLTreeLod74.w);
        }
        float Grain81(float2 xy)
        {
            // Stable screen-door coverage, no changing frame seed. The two
            // meshes use opposite sides of this exact same threshold.
            return .001+.998*frac(52.982*frac(dot(floor(xy),float2(.06711056,.00583715))));
        }
        float2 Tile81(float cell)
        {
            float row=floor(cell*.125);
            return float2(cell-8*row,8-row)*.125;
        }
        float2 Coord81(float2 uv,float2 tile)
        {
            return tile+(.003+.994*uv)*float2(.125,-.125);
        }
        // The large, solid scallops of the old PineC now carry an open
        // spray of spruce needles from the same atlas. One sample per fan.
        float2 Spray81(float2 uv,float cell){
            if(cell==8)return Coord81(float2(.336+.327*saturate((uv.x-.169)*1.53),
                                            .668+.329*uv.y),Tile81(1));
            return Coord81(saturate(uv),Tile81(cell));
        }
        bool Wood81(float cell) {return cell==2||cell==7||cell==13||cell==19;}
        ENDHLSL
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
            #if defined(NL_STAND74)
            float4 _NLCardBasis74[25];
            float4 _NLCardY74,_NLTreeRear74;
            // Measured envelopes around the alpha-tested projections. Three
            // contiguous bands share their exact boundary (incl. deformation).
            float2 Outline81(int species,int row)
            {
                float4 level=species==0?float4(0,.35,.72,1):
                             species==1?float4(0,.15,.22,1):
                             species==2?float4(0,.51,.56,1):
                             species==3?float4(0,.37,.45,1):float4(0,.28,.36,1);
                float4 span=species==0?float4(1,.83,.44,.17):
                            species==1?float4(.24,.24,1,1):
                            species==2?float4(.15,.16,1,1):
                            species==3?float4(.18,.20,1,1):float4(.21,.21,1,1);
                return float2(level[row],span[row]);
            }
            #endif
            struct A {
                float3 position:POSITION;
                float2 uv:TEXCOORD0;
                #if defined(NL_STAND74)
                float3 axis:TEXCOORD1;
                #else
                float3 normal:NORMAL;
                half4 color:COLOR;
                float3 frost:TEXCOORD1;
                #endif
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct V {
                float4 clip:SV_POSITION;
                float3 world:TEXCOORD0;
                float4 atlas:TEXCOORD1;
                half3 sky:TEXCOORD2;
                half3 key:TEXCOORD3;
                half4 season:TEXCOORD4;
                float4 air:TEXCOORD5;
            };
            V Vert(A a)
            {
                UNITY_SETUP_INSTANCE_ID(a);
                V o;
                half3 n,base;
                float y,fade,leaf,deciduous;
                #if defined(NL_STAND74)
                float3 root=a.position;
                float3 d=root-_NLTreeEye74.xyz;
                float sq=dot(d,d);
                float behind=(_NLTreeRear74.x-a.uv.y)*_NLTreeRear74.y-_NLTreeRear74.z;
                fade=(_NLTreeLod74.x>0&&behind<=100)?Fade81(sq):1;
                if(sq>_NLTreeEye74.w||behind>=400||fade<=0){
                    o=(V)0;o.clip=float4(2,2,2,1);return o;
                }
                float3 seed=Seed81(root);
                int id=(int)a.uv.x, species=id/12, section=(id/4)%3, corner=id%4;
                int view=min(3,(int)(seed.z*4));
                int index=species*5+(view==3?4:view);
                float2 edge=Outline81(species,section+(corner>=2?1:0));
                float sx=edge.y*((corner==1||corner==2)?1:-1);
                y=lerp(_NLCardY74.x,_NLCardY74.y,edge.x);
                float2 axis=a.axis.xy,ortho=float2(-axis.y,axis.x);
                float width=length(axis)*length(_NLCardBasis74[index].xy);
                // Face the real lens, never snap between azimuth bins. Off-axis
                // cameras retain the same root-anchored shape. A slight lean
                // keeps the crown visible from raised observation positions.
                float3 sight=_WorldSpaceCameraPos-root;
                float2 normal=dot(sight.xz,sight.xz)>.0001?normalize(sight.xz):float2(0,-1);
                float2 right=float2(-normal.y,normal.x);
                float2 bend=Curve81(root,saturate(y),seed);
                float2 drift=axis*bend.x+ortho*bend.y;
                float lean=saturate((abs(sight.y)*rsqrt(max(1.,dot(sight,sight)))-.5)*2);
                float2 crown=right*sx*width*(1.08+.22*(seed.y-.5))
                    *Foot81(species==1?7:species>=3?19:0,saturate(y),seed.y)
                    +drift-normal*width*.43*lean*y;
                float height=a.axis.z*smoothstep(0,50,400-behind);
                o.world=root+float3(crown.x,height*(y+y*(1-y)*(seed.x-.5)*.24),crown.y);
                // Rows 0-4: full crowns. Rows 5-6: the two winter skeletons.
                // All seven rows are baked from these same near meshes.
                bool bare=species>=3&&_NLSeason.z>.5;
                float2 uv=(2+252*float2(.5+sx*.5,edge.x))*(1./256.);
                o.atlas=float4((view+uv.x)*.25,1-(species+(bare?2:0)+uv.y)*.125,bare?1:0,0);
                float2 shell=normal*.36+right*sx*.78;
                n=normalize(half3(shell.x,.07+y*.76,shell.y));
                deciduous=species>=3?1:0;
                leaf=1;
                base=half3(1.20,1.20,1.20);
                #else
                float3 root=TransformObjectToWorld(float3(0,0,0));
                float3 d=root-_NLTreeEye74.xyz;
                float sq=dot(d,d);
                float3 seed=Seed81(root);
                fade=Fade81(sq);
                float cell=floor(a.color.a*255+.5);
                bool twig=cell==20&&_NLSeason.z>.5;
                if(twig){a.position=a.frost;cell=19;}
                float3 local=Branch81(a.position,root,seed,cell);
                o.world=TransformObjectToWorld(local);
                y=saturate(a.position.y);
                bool wood=Wood81(cell);
                o.atlas=wood?float4(cell==7?a.uv*float2(2,1.8):a.uv,cell==7?float2(-.625,.875):Tile81(cell)):float4(Spray81(a.uv,cell),0,0);
                deciduous=cell==20?1:0;
                leaf=wood?0:1;
                n=TransformObjectToWorldNormal(a.normal);
                if(!wood){
                    // Wrap the light around each branch, not the paper face of
                    // its cutout. The underside is cooler than the sunlit tips.
                    float3 shell=o.world-root;
                    shell.y=(y-.36)*5;
                    n=normalize(n*.52+SafeNormalize(shell)*.72+half3(0,.33,0));
                }
                base=SRGBToLinear(a.color.rgb);
                if(cell==7)base*=half3(.69,.78,.85);
                if(twig)base*=half3(.37,.31,.27);
                if(cell==8)base*=lerp(half3(.67,.75,.86),half3(1.12,1.16,1.27),
                                      saturate(1-a.uv.y+seed.y*.17));
                if(cell==20)base*=.74+.48*saturate(a.uv.y+.19*seed.z);
                if(wood)base*=lerp(half3(.66,.69,.74),half3(1.06,1.04,.96),seed.y);
                #endif
                o.clip=TransformWorldToHClip(o.world);
                float3 eye=root-_WorldSpaceCameraPos;
                float depth=dot(eye,eye);
                o.air=float4(ComputeFogFactor(o.clip.z),.16*_NLSurface78*smoothstep(1600.,160000.,depth),fade,
                    smoothstep(_NLTreeLod74.y*.24,_NLTreeLod74.y*2,depth));
                half3 tint=lerp(half3(.81,.93,1.06),half3(1.17,1.08,.82),seed.x);
                tint*=.88+.20*seed.y;
                base*=lerp(1,tint,leaf)*(.74+.32*y)*(1-.12*_NLWet.x);
                Light sun=GetMainLight();
                half3 ambient=max(SampleSH(n),half3(.16,.18,.22)*(1-.52*_NLAtmo.w-.92*_NLAtmo.z));
                half lambert=dot(n,sun.direction);
                half scatter=lerp(saturate(lambert),saturate(.38+.52*lambert),leaf);
                o.sky=base*(ambient+NLExtra(o.world,n));
                o.key=base*sun.color*(.11+.78*scatter);
                o.season=half4(deciduous,seed.z*.65+y*.35,saturate(.35+.42*n.y+.37*y),leaf);
                return o;
            }
            half4 Frag(V p):SV_Target
            {
                #if defined(NL_STAND74)
                half4 rgba=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,p.atlas.xy);
                // Keep thin distant needles and trunks through the mips.
                clip(rgba.a-(p.atlas.z>.5?.17h-.12h*p.air.w:.37h-.15h*p.air.w));
                if(p.air.z<1)clip(p.air.z-Grain81(p.clip.xy));
                #else
                float2 uv=p.atlas.xy;
                float2 dx=ddx(uv),dy=ddy(uv);
                if(p.season.w<.5h){
                    float2 bark=frac(uv);
                    // PineC uses just the dark mature part of Scots bark.
                    // Reflect the vertical repeat to prevent bright horizontal
                    // rings from repeating the orange leader at ground level.
                    if(p.atlas.z<0)bark.y=.46+.53*abs(2*bark.y-1);
                    uv=Coord81(bark,abs(p.atlas.zw));
                    dx*=float2(.12425,-.12425);dy*=float2(.12425,-.12425);
                }
                half4 rgba=SAMPLE_TEXTURE2D_GRAD(_MainTex,sampler_MainTex,uv,dx,dy);
                clip(rgba.a-.40h);
                if(p.air.z>0)clip(Grain81(p.clip.xy)-p.air.z);
                #endif
                half3 tex=rgba.rgb;
                UNITY_BRANCH if(any(_NLSeason.xyz!=0)||_NLSnowCover>0){
                    half green=saturate((tex.g-min(tex.r,tex.b))*10)*p.season.w;
                    half leaf=green*p.season.x;
                    half lum=dot(tex,half3(.24,.65,.11));
                    half3 gold=lerp(half3(1.88,.42,.074),half3(2.07,1.29,.19),p.season.y);
                    tex=lerp(tex,lum*gold,_NLSeason.y*leaf);
                    tex=lerp(tex,lum*half3(.78,1.51,.45),_NLSeason.x*leaf*.87);
                    tex=lerp(tex,lum*half3(.74,.61,.52),_NLSeason.z*leaf);
                    half powder=smoothstep(.35,.91,_NLSnowCover*p.season.z+.23*lum);
                    tex=lerp(tex,half3(.64,.73,.83)*(.54+.55*lum),powder*green);
                }
                half shadow=1;
                #if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE)
                // No cascade lookup once the real URP shadow distance is past.
                [branch] if(GetMainLightShadowFade(p.world)<1){
                    float4 sc=TransformWorldToShadowCoord(p.world);
                    if(sc.z>0&&sc.z<1)shadow=MainLightRealtimeShadow(sc);
                }
                #endif
                half3 lit=tex*(p.sky+p.key*shadow);
                return half4(MixFog(lerp(lit,unity_FogColor.rgb,p.air.y),p.air.x),1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            ZWrite On
            ZTest LEqual
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            float3 _LightDirection;
            float3 _LightPosition;
            struct A {
                float3 position:POSITION;
                float3 normal:NORMAL;
                float2 uv:TEXCOORD0;
                half4 color:COLOR;
                float3 frost:TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct V {float4 clip:SV_POSITION;float4 data:TEXCOORD0;};
            V ShadowVert(A a){
                UNITY_SETUP_INSTANCE_ID(a);
                float3 root=TransformObjectToWorld(float3(0,0,0));
                float cell=floor(a.color.a*255+.5);
                bool twig=cell==20&&_NLSeason.z>.5;
                if(twig){a.position=a.frost;cell=19;}
                float3 world=TransformObjectToWorld(Branch81(a.position,root,Seed81(root),cell));
                float3 normal=TransformObjectToWorldNormal(a.normal);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 dir=normalize(_LightPosition-world);
                #else
                float3 dir=_LightDirection;
                #endif
                V o;
                o.clip=TransformWorldToHClip(ApplyShadowBias(world,normal,dir));
                #if UNITY_REVERSED_Z
                o.clip.z=min(o.clip.z,o.clip.w*UNITY_NEAR_CLIP_VALUE);
                #else
                o.clip.z=max(o.clip.z,o.clip.w*UNITY_NEAR_CLIP_VALUE);
                #endif
                float3 d=root-_NLTreeEye74.xyz;
                o.data=float4(Spray81(a.uv,cell),Wood81(cell)?1:0,Fade81(dot(d,d)));
                return o;
            }
            half4 ShadowFrag(V p):SV_Target{
                if(p.data.w>0)clip(Grain81(p.clip.xy)-p.data.w);
                // The bark is opaque; repeated atlas lookup is unnecessary.
                if(p.data.z<.5)clip(SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,p.data.xy).a-.40h);
                return 0;
            }
            ENDHLSL
        }
    }
}
