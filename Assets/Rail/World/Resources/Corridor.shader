Shader "RailSim/Corridor"
{
    Properties
    {
        _GrassGround("GrassPack ground", 2D) = "white" {}
        _Water39("Water photograph: signed ripple detail, crest and roughness", 2D) = "gray" {}
        _Grain("Tileable stone and grain", 2D) = "gray" {}
        _Ballast29("CC0 crushed stone: value, normal XY, ambient", 2D) = "gray" {}
        _Floor29("CC0 forest bed: value, normal XY, moss", 2D) = "gray" {}
        _SurfaceMaps29("Enabled, relief strength, relief range, pigment", Vector)=(0,0,1,1)
        _TrackScanColour35("Optional scanned track colour", 2D) = "gray" {}
        _TrackScanRelief35("Optional scan relief XY, roughness", 2D) = "gray" {}
        _TrackScan35("Private track material enabled, relief strength", Vector)=(0,.88,1,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "NorthAtmosphere.hlsl"
            TEXTURE2D(_GrassGround); SAMPLER(sampler_GrassGround);
            TEXTURE2D(_Water39); SAMPLER(sampler_Water39);
            TEXTURE2D(_Grain);
            SAMPLER(sampler_Grain);
            TEXTURE2D(_Ballast29);SAMPLER(sampler_Ballast29);
            TEXTURE2D(_Floor29);SAMPLER(sampler_Floor29);
            TEXTURE2D(_TrackScanColour35); SAMPLER(sampler_TrackScanColour35);
            TEXTURE2D(_TrackScanRelief35); SAMPLER(sampler_TrackScanRelief35);
            #ifndef SAMPLE_TEXTURE2D_GRAD
            #define SAMPLE_TEXTURE2D_GRAD(tx,smp,uv,dx,dy) tx.SampleGrad(smp,uv,dx,dy)
            #endif
            float4 _TrackScan35;
            float4 _SurfaceMaps29;
            float _NLUltraLighting;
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
            float trackHash301(float2 p) {
                float3 q=frac(p.xyx*float3(.1031,.1030,.0973));
                q+=dot(q,q.yzx+33.33);
                return frac((q.x+q.y)*q.z);
            }
            float trackNoise301(float2 p) {
                float2 a=floor(p),b=frac(p);b=b*b*(3-2*b);
                return lerp(lerp(trackHash301(a),trackHash301(a+float2(1,0)),b.x),
                    lerp(trackHash301(a+float2(0,1)),trackHash301(a+1),b.x),b.y);
            }
            half4 Frag(Pixel p) : SV_Target
            {
                half3 n = normalize(p.normal);
                half3 view = GetWorldSpaceNormalizeViewDir(p.world);
                // Alpha is a categorical finish code. Unpack the original response
                // before considering the optional scan. The fallback is identical
                // to the old ballast/concrete/rust/steel, even when assets are absent.
                half kind = p.paint.a;
                half tag = floor(kind*255.0h+0.5h);
                bool tbed=tag==101.0h, ttie=tag==51.0h, tweb=tag==1.0h;
                bool tclip=tag==151.0h || tag==2.0h;
                if(tbed)kind=100.0h/255.0h;
                else if(ttie)kind=50.0h/255.0h;
                else if(tweb || tag==2.0h)kind=0.0h;
                else if(tclip)kind=150.0h/255.0h;
                // Texture LOD follows render quality and the existing adaptive
                // surface radius. Meshes, colliders and survey coordinates never change.
                half scanFade=0,scanDetail=0;
                float2 tileUV=0,dx=0,dy=0;
                float3 su=float3(1,0,0),sv=float3(0,0,1);
                // World derivatives computed uniformly even at a material edge.
                // All UV projection, texture distance work and sampling skipped
                // for terrain, buildings, water and with the private layer absent.
                float3 wx=ddx(p.world),wy=ddy(p.world);
                if(_TrackScan35.x>.5 && (tbed||ttie||tweb||tclip))
                {
                    float radius=min(90.0, _SurfaceMaps29.x>.5 ? max(1.0,_SurfaceMaps29.z)*.65 : 52.0);
                    float eyeDist=length(p.world-_WorldSpaceCameraPos.xyz);
                    scanFade=saturate((radius-eyeDist)/max(1.0,radius*.57));
                    if(scanFade>.0001h)
                    {
                        float reliefRadius=min(33.0,radius*.44);
                        scanDetail=saturate((reliefRadius-eyeDist)/max(1.0,reliefRadius*.55));
                        bool steep=tweb || abs(n.y)<.46h;
                        su=steep?(abs(n.z)>.84h?float3(1,0,0):float3(0,0,1)):float3(.94,0,.342);
                        sv=steep?float3(0,1,0):float3(-.342,0,.94);
                        float tileScale=tbed? (1.0/1.75) : ttie?(1.0/.95):tweb?(1.0/.42):(1.0/.28);
                        float2 scanUV=float2(dot(p.world,su),dot(p.world,sv))*tileScale;
                        dx=float2(dot(wx,su),dot(wx,sv))*(tileScale*.4375);
                        dy=float2(dot(wy,su),dot(wy,sv))*(tileScale*.4375);
                        // 448px periodic material + 32px copied toroidal margins on all sides.
                        // Four quadrants, v reversed by PNG importer (row 0 becomes top).
                        float2 quadrant=tbed?float2(0,.5):ttie?float2(.5,.5):tweb?float2(0,0):float2(.5,0);
                        tileUV=quadrant+(.03125+frac(scanUV)*.4375);
                        // Fade photo before the footprint outgrows its gutter.
                        // No frac() derivative discontinuity or cross-class atlas bleed.
                        float dmax=sqrt(max(dot(dx,dx),dot(dy,dy)));
                        scanFade*=saturate((.03125-dmax)/.015625);
                        scanDetail*=saturate((.015625-dmax)/.0078125);
                        float guard=min(1.0,(16.0/1024.0)/max(dmax,0.00001));dx*=guard;dy*=guard;
                    }
                }
                bool scanReplace=scanFade>.999h;
                float2 uv = p.world.xz + p.world.y * float2(.68, .75);
                bool soil=kind>.247h && kind<.288h;
                bool ballast=kind>.375h && kind<.409h;
                bool photo=_SurfaceMaps29.x>.5 && (soil||ballast);
                half3 base = p.paint.rgb;
                half sparkle = 0;
                if(scanReplace) { if(kind>.5h && kind<.7h)sparkle=.55h; }
                else if(photo)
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
                    if(soil && bank<.99h)
                    {
                        half coverage = p.groundUvFade.z;
                        if (_NLUltraLighting > .5)
                            coverage = max(coverage, .85h*saturate((520.0-distance(p.world,_WorldSpaceCameraPos.xyz))*.005));
                        [branch] if(coverage>0){
                            half3 grass=SAMPLE_TEXTURE2D_GRAD(_GrassGround,sampler_GrassGround,p.world.xz*.25,wx.xz*.25,wy.xz*.25).rgb;
                            base=lerp(base,grass,.48h*(1-bank)*coverage);
                        }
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
                        // Both samples come from the supplied image. Do not bake its bright blue into night water.
                        float2 wuv=p.world.xz*.069;float t=_Time.y;
                        half4 a=SAMPLE_TEXTURE2D(_Water39,sampler_Water39,wuv+float2(.010,-.006)*t);
                        float2 bUV=float2(dot(wuv,float2(.8,.6)),dot(wuv,float2(-.6,.8)))*1.71;
                        half4 b=SAMPLE_TEXTURE2D(_Water39,sampler_Water39,bUV+float2(-.009,.013)*t);
                        half2 g=b.rg-.5h;
                        half2 ripple=(a.rg-.5h)+half2(.8h*g.x-.6h*g.y,.6h*g.x+.8h*g.y)*.55h;
                        // Broad swells remain visible beyond the range of the fine normal map.
                        float2 wavePos=p.world.xz;
                        float swell=sin(dot(wavePos,float2(.28,.61))+t*.72);
                        float crossWave=sin(dot(wavePos,float2(-.49,.18))-t*.53+swell*.38);
                        half2 slope=half2(.42,.91)*swell+half2(-.94,.34)*crossWave*.58h;
                        half range=saturate(1-distance(p.world,_WorldSpaceCameraPos.xyz)*.0024);
                        n=normalize(n+half3(slope.x,0,slope.y)*(.038h+.035h*_NLAtmo.y)*(.4h+.6h*range));
                        n=normalize(n+half3(ripple.x,0,ripple.y)*(.46h+.34h*_NLAtmo.y)*range);
                        half crest=smoothstep(.57h,.94h,a.b*.64h+b.b*.36h);
                        half3 deep=half3(.012h,.074h,.102h);
                        base=lerp(deep,base,.54h+.19h*swell+.08h*crossWave);
                        base*=.90h+.16h*a.b+.08h*b.b;
                        base+=half3(.034h,.061h,.066h)*crest*range;
                        base=lerp(base,half3(.019h,.092h,.11h),.15h+.22h*_NLAtmo.x);
                    }
                    half horizon = 1 - saturate(dot(view,n));
                    half3 skyReflection=half3(.44,.67,.85);
                    if(kind>.96h && _SurfaceMaps29.x>.5)
                    {
                        skyReflection=lerp(skyReflection,half3(.47,.52,.57),_NLAtmo.x*.72h);
                        skyReflection=lerp(skyReflection,half3(.54,.36,.33),_NLAtmo.w*.72h);
                        skyReflection=lerp(skyReflection,half3(.11,.15,.23),_NLAtmo.z*.86h);
                    }
                    if(kind>.96h){
                        half3 reflected=reflect(-view,n);
                        half skyBand=smoothstep(-.06h,.30h,reflected.y);
                        half3 reflectedSky=lerp(skyReflection*.56h,skyReflection,skyBand);
                        half horizon2=horizon*horizon;
                        half fresnel=.036h+.86h*(horizon2*horizon2);
                        reflectedSky+=half3(.17h,.14h,.10h)*(1-skyBand)*(1-_NLAtmo.z);
                        base=lerp(base,reflectedSky,fresnel);
                    }else base=lerp(base,skyReflection,horizon*horizon*.64h);
                    sparkle = .9h;
                }
                if(scanFade>.0001h)
                {
                    half3 pc=SAMPLE_TEXTURE2D_GRAD(_TrackScanColour35,sampler_TrackScanColour35,tileUV,dx,dy).rgb;
                    half tint=ttie?clamp(p.paint.r/.35h,.72h,1.20h):tclip?clamp(.65h+2.0h*p.paint.r,.72h,1.16h):1.0h;
                    base=lerp(base,pc*tint,scanFade);
                    if(tclip)sparkle=lerp(sparkle,.12h,scanFade);
                    if(scanDetail>.0001h)
                    {
                        half3 rr=SAMPLE_TEXTURE2D_GRAD(_TrackScanRelief35,sampler_TrackScanRelief35,tileUV,dx,dy).rgb;
                        half3 u=SafeNormalize(su-dot(su,n)*n);
                        half3 v=SafeNormalize(sv-dot(sv,n)*n);
                        half2 slope=(rr.rg*2.0h-1.0h)*(scanDetail*_TrackScan35.y);
                        n=normalize(n+u*slope.x+v*slope.y);
                        if(tclip)sparkle=lerp(sparkle,.22h*(1.0h-rr.b),scanFade*scanDetail);
                    }
                }
                if(tbed||ttie||tweb||ballast){
                    half patches=trackNoise301(p.world.xz*float2(.37,.14));
                    half stain=trackNoise301(p.world.zx*float2(.79,2.2));
                    base*=lerp(.89h,1.13h,patches);
                    half oil=smoothstep(.63h,.86h,patches*.67h+stain*.33h);
                    base=lerp(base,base*(tweb?half3(1.15,.65,.41):half3(.42,.39,.37)),oil*.76h);
                    if(tweb)sparkle=.015h;
                }
                // World-locked drift edges remain stable across camera and chunk changes.
                // Keep signs, lit windows, rail heads and vertical walls unobscured.
                // Orthogonal masonry courses on the hall and the dressed stone portals.
                if(tag==42.0h || tag==43.0h){
                    float2 cell=tag==42.0h?float2(.286,.09):float2(.83,.41);
                    float2 brick=float2(dot(p.world.xz,float2(-n.z,n.x)),p.world.y)/cell;
                    float2 fw=max(fwidth(brick),.0001);
                    brick.x+=frac(.5*floor(brick.y));
                    float2 edge=abs(frac(brick)-.5);
                    half joint=saturate(max((edge.x-.479)/fw.x,(edge.y-.45)/fw.y)+.5);
                    half grain=frac(sin(dot(floor(brick),float2(12.37,7.83)))*73.7);
                    base=lerp(base,lerp(base*(.76h+.43h*grain),half3(.34,.30,.24),joint*.76h),saturate(1-max(fw.x,fw.y)*1.8));
                }
                float depth49=NLBoreDepth49(p.world);
                half shelter=smoothstep(0,12,depth49);
                half cover=0, melt=0;
                if(tag==149.0h && depth49<=0){
                    base=lerp(base,half3(.66h,.78h,.86h),_NLSeason.w);
                    sparkle+=.28h*_NLSeason.w;
                }
                else if(soil || ballast || ttie || tag==50.0h || tag==0.0h || kind>.96h)
                {
                    if(soil){
                        half luma=dot(base,half3(.24h,.64h,.12h));
                        base=lerp(base,half3(.62h,1.22h,.38h)*luma,_NLSeason.x*.66h);
                        base=lerp(base,half3(1.48h,.83h,.29h)*luma,_NLSeason.y*.83h);
                    }
                    if(_NLSnowCover>.001h && depth49<=0)
                    {
                        half2 pattern=SAMPLE_TEXTURE2D_GRAD(_Grain,sampler_Grain,uv*.034,wx.xz*.034,wy.xz*.034).rg;
                        half drift=pattern.r*.65h+pattern.g*.35h;
                        half exposed=smoothstep(.35h,.91h,p.normal.y);
                        half depth=smoothstep(.40h,.76h,drift*.64h+_NLSnowCover*.72h);
                        if(soil || ballast){
                            // Moist depressions and the margins of receding snow in spring.
                            melt=_NLSeason.x*exposed*(1-depth)*(.14h+.65h*smoothstep(.37h,.64h,drift));
                        }
                        cover=depth*exposed*(soil?1.0h:ballast?.79h:ttie?.48h:.68h);
                        if(kind>.96h){
                            // Lake ice damps ripples. Doubly sheltered patches retain powder.
                            half frozen=saturate(_NLSeason.z+.14h*_NLSeason.x);
                            n=normalize(lerp(n,half3(0,1,0),frozen*.94h));
                            base=lerp(base,half3(.20h,.37h,.48h)*(.58h+drift),frozen);
                            cover=depth*frozen*smoothstep(.32h,.68h,drift);
                            sparkle*=1-.8h*frozen;
                        }
                        half textureValue=saturate(dot(base,half3(.33h,.52h,.15h))*2.2h);
                        half3 powder=half3(.76h,.83h,.92h)*(.71h+.25h*drift+.15h*textureValue);
                        base=lerp(base,powder,cover);
                    }
                }
                half3 lit=0;
                // Deep in the bore the final blend uses only the local lamps.
                [branch] if(shelter<1.0h){
                Light sun=GetMainLight();
                #if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE)
                // Outside the shadow atlas URP returns full light. Avoid the texture
                // fetches (including soft filtering) for the out-of-range cascade.
                float4 nlShadow67=TransformWorldToShadowCoord(p.world);
                [branch] if(nlShadow67.z>0.0 && nlShadow67.z<1.0)
                    sun.shadowAttenuation=MainLightRealtimeShadow(nlShadow67);
                #endif
                half diffuse = saturate(dot(n,sun.direction));
                half3 direct = sun.color * sun.shadowAttenuation;
                half3 ambient=max(SampleSH(n),half3(.16,.18,.22)*(1-.52h*_NLAtmo.w-.92h*_NLAtmo.z));
                half wet=(1-shelter)*max(_NLWet.x,melt)*(1-cover)*saturate((n.y-.12h)*1.3h)*smoothstep(.08h,.19h,kind)*(1-smoothstep(.78h,.94h,kind));
                base*=1-.26h*wet;sparkle=max(sparkle,.44h*wet);
                lit = base * (ambient + diffuse * direct + NLExtra(p.world,n));
                if(kind>.886h && kind<.916h)lit+=half3(2.0h,1.43h,.70h)*_NLWet.y;
                else if(kind>.814h && kind<.837h)lit+=half3(.69h,.40h,.16h)*_NLWet.y;
                if(wet>.01h){
                    half rim=1-saturate(dot(n,view));
                    lit+=half3(.20h,.28h,.34h)*wet*(rim*rim*rim)*(.32h+.68h*(1-_NLAtmo.z));
                }
                if (sparkle > 0)
                {
                    half3 h = SafeNormalize(sun.direction + view);
                    half nh=saturate(dot(n,h));
                    if(tag==152.0h){lit+=direct*(.33h*pow(nh,52)+1.49h*pow(nh,285));}
                    else if(kind>.96h)
                    {
                        half glint=.32h*pow(nh,48.0h)+1.62h*pow(nh,384.0h);
                        lit+=direct*glint*(1-.72h*_NLAtmo.x)*(1-.9h*_NLSeason.z);
                    }
                    else lit+=direct*sparkle*pow(nh,62.0h);
                }
                if (_NLUltraLighting > .5)
                {
                    half clearSky = 1 - _NLAtmo.x;
                    half towardSun = saturate(dot(-view,sun.direction));
                    half glow = pow(towardSun, 12.0h);
                    // Backlit haze builds beyond the cab and the immediate track.
                    float3 offset = p.world - _WorldSpaceCameraPos.xyz;
                    half haze = smoothstep(1600.0,160000.0,dot(offset,offset));
                    lit += sun.color * glow * clearSky * haze * (.075h+.14h*_NLAtmo.w);
                    if (kind > .96h || wet > .02h)
                    {
                        // Screen-independent glints follow the light and the actual surface normal.
                        half3 reflectedView = reflect(-view,n);
                        half highlight = saturate(dot(reflectedView,sun.direction));
                        half gloss = kind > .96h ? .48h : .26h*wet;
                        lit += direct * gloss * pow(highlight,96.0h);
                        half grazing = 1 - saturate(dot(n,view));
                        half3 horizonLight = unity_FogColor.rgb * (.35h+.65h*saturate(n.y));
                        lit = lerp(lit,horizonLight,gloss*grazing*grazing*.40h);
                    }
                }
                }
                if(shelter>0){
                    float chain=dot(p.world.xz,_NLTube49.xy)-_NLTube49.z;
                    half pool=saturate(1-abs(frac(chain*.1+.5)-.5)*2);
                    half3 lamps=half3(.082,.091,.115)+half3(.39,.31,.20)*pool*pool;
                    half beam=NLCone(p.world,n,_NLHeadOrigin.xyz,_NLHeadDir.xyz,saturate(_NLWet.z*8));
                    lit=lerp(lit,base*(lamps+half3(1,.87,.61)*beam*2.35h),shelter);
                }
                if(tag==231.0h)lit+=half3(2.2,1.94,1.53);
                if(tag==232.0h)lit+=half3(.09,.79,.51);
                half3 fogged=MixFog(lit,p.fog);
                if(_NLFogDensity>.001h && _NLWet.z>0)
                {
                    half beam=NLCone(p.world,n,_NLHeadOrigin.xyz,_NLHeadDir.xyz,1);
                    fogged=lerp(fogged,lit,saturate(beam*1.35h)*_NLFogDensity);
                }
                return half4(fogged, 1);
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
