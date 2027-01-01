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
        _Quarry71("Railway • granite, concrete, oxide and clips", 2D) = "gray" {}
        _Tooling71("Railway • tangent slope and roughness", 2D) = "gray" {}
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
            #include "NorthSurface78.hlsl"
            TEXTURE2D(_GrassGround); SAMPLER(sampler_GrassGround);
            TEXTURE2D(_Water39); SAMPLER(sampler_Water39);
            TEXTURE2D(_Grain);
            SAMPLER(sampler_Grain);
            TEXTURE2D(_Ballast29);SAMPLER(sampler_Ballast29);
            TEXTURE2D(_Floor29);SAMPLER(sampler_Floor29);
            TEXTURE2D(_Quarry71); SAMPLER(sampler_Quarry71);
            TEXTURE2D(_Tooling71); SAMPLER(sampler_Tooling71);
            #ifndef SAMPLE_TEXTURE2D_GRAD
            #define SAMPLE_TEXTURE2D_GRAD(tx,smp,uv,dx,dy) tx.SampleGrad(smp,uv,dx,dy)
            #endif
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
                // TrackWorks packs metric transverse position and phase into
                // top faces only. Decode *before* sRGB conversion/interpolation.
                half tag=floor(v.paint.a*255.0h+.5h);
                if(tag==103.0h)
                {
                    o.groundUvFade=float3((v.paint.r-.5)*3.24,v.paint.g*25.5,
                                           v.paint.b>.002h?4.0/7.0:.625);
                    v.paint.rgb=half3(127,120,113)/255.0h;
                }
                else if(tag==53.0h)
                {
                    o.groundUvFade.xy=(v.paint.rg-.5)*float2(2.71,.25);
                    v.paint.rgb=lerp(half3(146,141,131),half3(176,172,160),v.paint.b)/255.0h;
                }
                else if(tag==154.0h)
                {
                    o.groundUvFade=float3(v.paint.r*2-1,(v.paint.gb*255-127)/126);
                    v.paint.rgb=half3(192,198,201)/255.0h;
                }
                else if(tag==4.0h)
                {
                    o.groundUvFade.x=v.paint.r*(255.0/240.0);
                    v.paint.rgb=half3(111,107,101)/255.0h;
                }
                else if(_SurfaceMaps29.x>.5 && ((v.paint.a>.247h && v.paint.a<.288h)||(v.paint.a>.375h && v.paint.a<.409h)))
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
                // Decode only Northline's own railway finish tags. Terrain and
                // buildings keep the established corridor material response.
                half kind=p.paint.a;
                half tag=floor(kind*255.0h+.5h);
                bool tbed=tag==101||tag==103,ttie=tag==51||tag==53,tweb=tag==1||tag==4;
                bool fixing=tag==2||tag==151,head=tag==152||tag==154;
                bool permanent=tbed||ttie||tweb||fixing||head;
                if(tbed)kind=100.0h/255.0h;
                if(ttie)kind=50.0h/255.0h;
                if(tweb)kind=0;
                if(fixing||head)kind=150.0h/255.0h;
                float3 dp71x=ddx(p.world),dp71y=ddy(p.world);
                float2 uv = p.world.xz + p.world.y * float2(.68, .75);
                bool soil=kind>.247h && kind<.288h;
                bool ballast=kind>.375h && kind<.409h;
                bool photo=!permanent && _SurfaceMaps29.x>.5 && (soil||ballast);
                half3 base = p.paint.rgb;
                half sparkle = 0;
                half contact78=0,polish78=0,patch78=.5h,waterMask78=0,undercar78=0;
                half3 waterSky78=0;
                float3 toEye78=p.world-_WorldSpaceCameraPos;
                float rangeSq78=dot(toEye78,toEye78);
                float2 width78=fwidth(p.groundUvFade.xy);
                if(permanent)
                {
                    // Bayer-free mip transitions. A projected 1.65 m square of
                    // granite is roughly 40 clasts across. UVs wrap inside a
                    // 32-texel gutter, independently of world origin and curves.
                    half gloss=head?.62h:fixing?.21h:.015h;
                    float distance71=sqrt(rangeSq78);
                    half near78=1-smoothstep(32.0,94.0,distance71);
                    // Soft sky occlusion from the active leading body only.
                    // The lens transform follows the selected cab even with
                    // the headlamp off. Do not shade an adjacent track/bridge.
                    UNITY_BRANCH if(_NLSurface78>0 && _NLHeadDir.w>0 && distance71<94)
                    {
                        float3 toLens=_NLHeadOrigin.xyz-p.world;
                        float along=dot(toLens.xz,_NLHeadDir.xz);
                        float across=abs(dot(toLens.xz,float2(-_NLHeadDir.z,_NLHeadDir.x)));
                        float end=min(along,_NLHeadDir.w-along);
                        half side=1-smoothstep(.88,1.97,across);
                        half below=smoothstep(2.2,2.9,toLens.y)*(1-smoothstep(5.3,6.1,toLens.y));
                        undercar78=side*smoothstep(-.44,1.98,end)*below*near78;
                    }
                    half edge78=abs(p.groundUvFade.x);
                    half underRail78=abs(edge78-.797h);
                    if(tag==103)
                    {
                        // Integrated into the existing triangles. Filter the regular
                        // pitch before it beats against the pixel grid in cab view.
                        half endMask=1-smoothstep(1.33h,1.49h,edge78);
                        half dist=abs(frac(p.groundUvFade.y)-.5)*p.groundUvFade.z;
                        half footprint=1-smoothstep(.112h,.216h,dist);
                        footprint=lerp(.30h,footprint,1-smoothstep(.12h,.53h,width78.y));
                        half railShade=1-smoothstep(.057h,.24h,underRail78);
                        contact78=saturate(.70h*footprint*endMask+.42h*railShade)*near78;
                    }
                    else if(tag==53)
                    {
                        half2 seat=half2(underRail78,abs(p.groundUvFade.y));
                        half2 margin=max(seat-half2(.144h,.077h),0);
                        half contact=1-smoothstep(.00009h,.0076h,dot(margin,margin));
                        contact78=(.51h*contact+.18h*(1-smoothstep(.105h,.33h,underRail78)))*near78;
                        half edgeWear=smoothstep(.103h,.125h,seat.y)*(1-smoothstep(.02h,.09h,width78.y));
                        contact78+=.18h*edgeWear*near78;
                    }
                    else if(tag==154)
                    {
                        // A gently rounded crown with a polished running band. The
                        // encoded frame rotates with the line, including on curves.
                        half across=p.groundUvFade.x;
                        half resolved=1-smoothstep(.24h,1.15h,width78.x);
                        polish78=lerp(.68h,1-smoothstep(.53h,.91h,edge78),resolved);
                        half3 right=half3(p.groundUvFade.y,0,p.groundUvFade.z);
                        n=SafeNormalize(n+right*across*(.087h+.25h*edge78*edge78)*resolved);
                    }
                    [branch] if(distance71<86)
                    {
                        float3 a=float3(.8,0,.6),b=float3(-.6,0,.8);
                        if(abs(n.y)<.5h){
                            a=SafeNormalize(float3(-n.z,0,n.x));
                            b=float3(0,1,0);
                        }
                        float pitch=tbed?1.65:ttie?1.08:tweb?.41:.29;
                        float2 tile=float2(dot(a,p.world),dot(b,p.world))/pitch;
                        float2 grx=float2(dot(a,dp71x),dot(b,dp71x))*(.4375/pitch);
                        float2 gry=float2(dot(a,dp71y),dot(b,dp71y))*(.4375/pitch);
                        float spread=max(dot(grx,grx),dot(gry,gry));
                        // 32 texel gutters. Keep the mip-filtered granite visible
                        // beyond the nearest sleepers instead of fading to solid grey.
                        half fade71=(1-smoothstep(44,86,distance71))*(1-smoothstep(.00015,.00076,spread));
                        float2 origin=float2(ttie||fixing||head?.5:0,tbed||ttie?.5:0);
                        float2 tc=origin+.03125+.4375*frac(tile);
                        [branch] if(fade71>.001h)
                        {
                            half3 pigment=SAMPLE_TEXTURE2D_GRAD(_Quarry71,sampler_Quarry71,tc,grx,gry).rgb;
                            if(head)pigment=base*(.91h+.96h*pigment.r);
                            else if(tag==2)pigment=lerp(base,pigment,.30h);
                            else if(ttie)pigment*=clamp(.66h+p.paint.r*.85h,.81h,1.15h);
                            base=lerp(base,pigment,fade71);
                            [branch] if(distance71<34)
                            {
                                half3 detail71=SAMPLE_TEXTURE2D_GRAD(_Tooling71,sampler_Tooling71,tc,grx,gry).rgb;
                                half near71=fade71*(1-smoothstep(14,34,distance71));
                                half2 slope=(detail71.xy*2-1)*near71*(head?.09h:tbed?1.06h:.81h);
                                float3 drift=a*slope.x+b*slope.y;
                                n=normalize(n+drift-n*dot(drift,n));
                                if(tbed)
                                {
                                    half crevice=1-smoothstep(.04h,.21h,dot(pigment,half3(.24,.63,.13)));
                                    contact78+=.21h*crevice*near71;
                                }
                                if(fixing)gloss=lerp(gloss,.42h*(1-detail71.z),near71);
                            }
                        }
                    }
                    if(tag==154)base*=lerp(half3(.25,.18,.13),half3(.74,.80,.85),polish78);
                    if(tag==4)
                    {
                        // Dark fillets below the head and along the sole, then
                        // a narrow silver shoulder next to the wheel contact band.
                        half y=p.groundUvFade.x;
                        half crease=(1-smoothstep(.015h,.17h,abs(y-.75h)))+.5h*(1-smoothstep(.04h,.25h,y));
                        half shoulder=smoothstep(.88h,1.0h,y);
                        base*=half3(.79,.58,.47)*(1-.55h*crease);
                        base=lerp(base,half3(.24,.23,.22),shoulder*.81h);
                        contact78+=.21h*crease;
                    }
                    if(tag==103||tag==53)
                    {
                        // Iron fines collect immediately beside each rail foot.
                        half dust=(1-smoothstep(.06h,.42h,underRail78))*near78;
                        base*=1-half3(.13,.32,.43)*dust;
                    }
                    sparkle=gloss;
                }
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
                            half3 grass=SAMPLE_TEXTURE2D_GRAD(_GrassGround,sampler_GrassGround,p.world.xz*.25,dp71x.xz*.25,dp71y.xz*.25).rgb;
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
                        // Disturb the two large lobes with the drifting, filtered
                        // crest channel so no evenly spaced bands reach the shore.
                        float2 wavePos=p.world.xz;
                        float2 chop=(float2(a.b,b.b)-.5)*_NLSurface78;
                        float swell=sin(dot(wavePos,float2(.28,.61))+t*.72+chop.y*5.2);
                        float crossWave=sin(dot(wavePos,float2(-.49,.18))-t*.53+swell*.38-chop.x*3.4);
                        half2 slope=half2(.42,.91)*swell+half2(-.94,.34)*crossWave*.58h;
                        half range=saturate(1-distance(p.world,_WorldSpaceCameraPos.xyz)*.0024);
                        n=normalize(n+half3(slope.x,0,slope.y)*(.038h+.035h*_NLAtmo.y)*(.4h+.6h*range)
                                    *(1-.51h*_NLSurface78));
                        n=normalize(n+half3(ripple.x,0,ripple.y)*(.46h+.34h*_NLAtmo.y)*range);
                        half crest=smoothstep(.57h,.94h,a.b*.64h+b.b*.36h);
                        half3 deep=half3(.012h,.074h,.102h);
                        base=lerp(deep,base,.54h+(.19h*swell+.08h*crossWave)*(1-.67h*_NLSurface78));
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
                        UNITY_BRANCH if(_NLSurface78>0)
                        {
                            waterMask78=fresnel;
                            waterSky78=NLHorizon78(reflected.y);
                        }
                        else base=lerp(base,reflectedSky,fresnel);
                    }else base=lerp(base,skyReflection,horizon*horizon*.64h);
                    sparkle = .9h;
                }
                bool stone78=tbed||ttie||tweb||ballast;
                // One repeatable, mip-filtered RGBA sample, not eight value hashes.
                // Broad pigment also breaks up tiling in the meadow and on masonry.
                UNITY_BRANCH if(_NLSurface78>0)
                {
                    if(stone78||soil||tag==50||tag==42||tag==43||tag==0)
                    {
                        float2 tex78=uv*float2(.054,.037);
                        half4 pat=SAMPLE_TEXTURE2D_GRAD(_NLPatina78,sampler_NLPatina78,tex78,
                            (dp71x.xz+dp71x.y*float2(.68,.75))*float2(.054,.037),
                            (dp71y.xz+dp71y.y*float2(.68,.75))*float2(.054,.037));
                        patch78=pat.a*.69h+pat.b*.31h;
                        if(soil)
                            base*=lerp(half3(.66,.68,.67),half3(1.43,1.28,1.04),patch78);
                        else if(!stone78)
                        {
                            base*=.79h+.42h*patch78;
                            half3 relief=half3(pat.r-.5h,pat.g-.5h,pat.b-.5h);
                            n=SafeNormalize(n+relief*(.15h*saturate(1-rangeSq78*.0007)));
                        }
                    }
                }
                else if(stone78)
                {
                    patch78=SAMPLE_TEXTURE2D_GRAD(_Grain,sampler_Grain,uv*.017,dp71x.xz*.017,dp71y.xz*.017).g;
                }
                if(stone78){
                    half patches=patch78;
                    half stain=saturate(.58h-p.normal.y+n.y);
                    base*=lerp(.68h,1.26h,patches);
                    half oil=smoothstep(.63h,.86h,patches*.67h+stain*.33h);
                    base=lerp(base,base*(tweb?half3(1.12,.83,.69):half3(.42,.39,.37)),oil*.76h);
                    if(tweb)sparkle=.046h;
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
                        half2 pattern=SAMPLE_TEXTURE2D_GRAD(_Grain,sampler_Grain,uv*.034,dp71x.xz*.034,dp71y.xz*.034).rg;
                        half drift=lerp(pattern.r*.65h+pattern.g*.35h,patch78,.51h*_NLSurface78);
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
                        half3 powder=half3(.76h,.83h,.92h)*(.62h+.34h*drift+.22h*textureValue);
                        base=lerp(base,powder,cover);
                    }
                }
                half3 lit=0;
                // Deep in the bore the final blend uses only the local lamps.
                [branch] if(shelter<1.0h){
                Light sun=NLKey78(p.world);
                half diffuse = saturate(dot(n,sun.direction));
                half3 direct = sun.color * sun.shadowAttenuation;
                half3 ambient=max(SampleSH(n),half3(.16,.18,.22)*(1-.52h*_NLAtmo.w-.92h*_NLAtmo.z));
                half wet=(1-shelter)*max(_NLWet.x,melt)*(1-cover)*saturate((n.y-.12h)*1.3h)*smoothstep(.08h,.19h,kind)*(1-smoothstep(.78h,.94h,kind));
                wet*=.48h+.52h*smoothstep(.23h,.61h,patch78);
                base*=1-.26h*wet;sparkle=max(sparkle,.44h*wet);
                half3 local=NLExtra(p.world,n);
                lit=base*(ambient*(1-.92h*contact78)+(diffuse*direct+local)*(1-.57h*contact78));
                if(waterMask78>0)
                    lit=lerp(lit,waterSky78,waterMask78*(1-saturate(_NLSeason.z+cover)));
                if(kind>.886h && kind<.916h)lit+=half3(2.0h,1.43h,.70h)*_NLWet.y;
                else if(kind>.814h && kind<.837h)lit+=half3(.69h,.40h,.16h)*_NLWet.y;
                if(wet>.01h){
                    half rim=1-saturate(dot(n,view));
                    half3 film=lerp(half3(.20h,.28h,.34h)*(.32h+.68h*(1-_NLAtmo.z)),
                                    unity_FogColor.rgb*(.25h+.67h*patch78),_NLSurface78);
                    lit+=film*wet*(rim*rim*rim)*(1-.85h*contact78);
                }
                if (sparkle > 0)
                {
                    half3 h = SafeNormalize(sun.direction + view);
                    half nh=saturate(dot(n,h));
                    if(head){
                        half polish=tag==154?polish78:.73h;
                        half facing=1-saturate(dot(view,n));
                        half rim=facing*facing*polish;
                        lit+=direct*(.18h*pow(nh,52)+.62h*polish*pow(nh,236));
                        lit+=rim*(unity_FogColor.rgb*.53h+local*.22h);
                    }
                    else if(kind>.96h)
                    {
                        half glint=.24h*pow(nh,48.0h)+.94h*pow(nh,300.0h);
                        lit+=direct*glint*(1-.72h*_NLAtmo.x)*(1-.9h*_NLSeason.z);
                    }
                    else lit+=direct*sparkle*pow(nh,62.0h)*(1-.81h*contact78);
                }
                if (_NLUltraLighting > .5)
                {
                    half clearSky = 1 - _NLAtmo.x;
                    half towardSun = saturate(dot(-view,sun.direction));
                    half glow = pow(towardSun, 12.0h);
                    // Backlit haze builds beyond the cab and the immediate track.
                    half haze = smoothstep(1600.0,160000.0,rangeSq78);
                    lit += sun.color * glow * clearSky * haze * (.075h+.14h*_NLAtmo.w);
                    // Soft low haze well before linear fog starts. Leave signals,
                    // emissive signs and the area immediately ahead unobscured.
                    if(kind<.8h)
                        lit=lerp(lit,unity_FogColor.rgb,haze*_NLSurface78*(.12h+.11h*glow));
                    if (kind > .96h || wet > .02h)
                    {
                        // Screen-independent glints follow the light and the actual surface normal.
                        half3 reflectedView = reflect(-view,n);
                        half highlight = saturate(dot(reflectedView,sun.direction));
                        half gloss = kind > .96h ? .29h*(1-_NLSeason.z) : .22h*wet;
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
                    lit=lerp(lit,base*(lamps+half3(1,.87,.61)*beam*2.35h)*(1-.65h*contact78),shelter);
                }
                lit*=1-.54h*undercar78;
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
