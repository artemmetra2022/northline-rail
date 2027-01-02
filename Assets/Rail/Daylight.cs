using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace RailSim
{
    public sealed class Daylight : MonoBehaviour
    {
        Camera view;
        int rangeRevision39=-1;bool lastQuality,weatherSet,probeDirty=true;int probeKey=-1;float nextProbe;
        WeatherFrame lastWeather;
        internal float Mist => mist;
        float mist;
        bool mistReady;
        CameraOverrideOption initialDepth;
        UniversalAdditionalCameraData cameraData;
        Light sun;
        bool budgetReady;float shadowTarget,shadowTime;
        Material sky;
        Texture2D clouds;
        VolumeProfile profile;
        Bloom bloom;
        ColorAdjustments grade;
        Vignette vignette;
        static readonly int UltraLighting = Shader.PropertyToID("_NLUltraLighting");
        static readonly int Surface78 = Shader.PropertyToID("_NLSurface78");
        static readonly int Patina78 = Shader.PropertyToID("_NLPatina78");
        Texture2D patina;
        ReflectionProbe probe;
        UniversalRenderPipelineAsset pipeline;
        UniversalRenderPipelineAsset previous;

        public void Initialize(Camera camera)
        {
            Selected80=PlayerPrefs.GetInt(MsaaKey80,4)==2?2:4;
            view = camera;
            previous = QualitySettings.renderPipeline as UniversalRenderPipelineAsset;
            pipeline = Instantiate((UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline);
            QualitySettings.renderPipeline = pipeline;
            QualitySettings.vSyncCount = 0;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(.78f, .84f, .88f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.68f, .77f, .91f);
            RenderSettings.ambientEquatorColor = new Color(.56f, .59f, .61f);
            RenderSettings.ambientGroundColor = new Color(.39f, .36f, .33f);

            sun = gameObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, .895f, .745f);
            sun.intensity = 1.55f;
            sun.shadowStrength = .88f;
            sun.shadowBias = .3f;
            sun.shadowNormalBias = .35f;
            sun.transform.rotation = Quaternion.LookRotation(new Vector3(.74f, -.57f, -.46f));
            RenderSettings.sun = sun;
            sky = new Material(Resources.Load<Shader>("Afternoon"));
            clouds = Resources.Load<Texture2D>("CloudGrain");
            sky.SetTexture("_Noise", clouds);
            sky.SetVector("_SunDir", -sun.transform.forward);
            RenderSettings.skybox = sky;

            var volume = gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            profile = volume.profile;
            profile.Add<Tonemapping>().mode.Override(TonemappingMode.ACES);
            bloom = profile.Add<Bloom>();
            grade = profile.Add<ColorAdjustments>();
            vignette = profile.Add<Vignette>();
            vignette.smoothness.Override(.43f);
            vignette.rounded.Override(true);
            GradeWeather(default);
            var cam = camera.GetUniversalAdditionalCameraData();
            cam.renderShadows = true;
            cameraData=cam;
            initialDepth=cam.requiresDepthOption;

            probe = new GameObject("Station reflections").AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
            // Local station reflections fade into sky instead of following the train for 3 km.
            probe.size = new Vector3(110, 50, 260);
            probe.blendDistance = 16;
            probe.resolution = 128;
            probe.farClipPlane = 420;
            probe.hdr = true;
            probe.transform.position = new Vector3(-4, 4, 24);
        }

        bool lightAA67;
        float detail78;
        void SetDetail78()
        {
            // The battery AA governor can intervene even when the frame-time
            // governor is disabled. Never promote a lean/hot surface on cooling.
            Shader.SetGlobalFloat(Surface78,lightAA67?Mathf.Min(.5f,detail78):detail78);
        }
        internal int Samples67=>pipeline?pipeline.msaaSampleCount:0;
        const string MsaaKey80="Northline.UltraMSAA.v1";
        internal int Selected80 {get;private set;}=4;
        bool control80;
        internal bool CanProbe80=>lastQuality&&budgetReady&&!lightAA67;
        // Only a deliberate tap can change the stored Ultra preference.
        // Standard and thermal protection always take precedence, even
        // over the temporary x4 controls of the paired comparison.
        void Resolve80(){
            if(!budgetReady||!pipeline)return;
            int samples=lastQuality&&!lightAA67&&!halfAA78&&(control80||Selected80==4)?4:2;
            if(pipeline.msaaSampleCount!=samples)pipeline.msaaSampleCount=samples;
        }
        internal void ToggleSamples80(){
            if(!lastQuality||!budgetReady)return;
            Selected80=Selected80==2?4:2;
            PlayerPrefs.SetInt(MsaaKey80,Selected80);PlayerPrefs.Save();
            Resolve80();
        }
        internal void Control80(bool active){
            if(active==control80)return;
            control80=active;
            Resolve80();
        }
        internal void ThermalAA67(bool light){
            if(light==lightAA67)return;
            lightAA67=light;
            if(budgetReady && pipeline && lastQuality)
            {
                Resolve80();
                SetDetail78();
            }
        }
        internal float BaseScale59 {get; private set;}=1f;
        bool shortShadows78,halfAA78;
        internal void Probe57(int effect){
            // Isolated probes only. ThermalAA67 would also change surface detail.
            // Keep the near split in metres, atlas, filtering and cascade count.
            if(shortShadows78||effect==6){
                shortShadows78=effect==6;
                pipeline.shadowDistance=shortShadows78?88f:shadowTarget;
                if(lastQuality)pipeline.cascade2Split=shortShadows78?.205f*shadowTarget/88f:.205f;
            }
            if(halfAA78||effect==7){
                halfAA78=effect==7;
                Resolve80();
            }
            cameraData.renderShadows=effect!=3;
            pipeline.renderScale=BaseScale59*(effect==4?.7f:1f);
            view.farClipPlane=(lastQuality?1430:810)*ViewSettings39.Scale*(effect==5?.5f:1f);
        }
        public void Apply(bool ultra,int pressure=0)
        {
            shadowTarget=VisualPlan.ShadowDistance(ultra,pressure);
            view.farClipPlane=(ultra?1430:810)*ViewSettings39.Scale;
            if(rangeRevision39!=ViewSettings39.Revision){rangeRevision39=ViewSettings39.Revision;weatherSet=false;}
            bloom.highQualityFiltering.Override(pressure < 2);
            BaseScale59=LoadGovernor.SceneScale59(ultra,pressure);
            pipeline.renderScale=BaseScale59;
            sun.shadows=pressure>=2?LightShadows.Hard:LightShadows.Soft;
            // Apply runs on pressure changes too. Do not leave the full close-up
            // paths active after a thermal step just because Ultra is still set.
            if(ultra && pressure<2 && !patina)
            {
                patina=Resources.Load<Texture2D>("Patina78");
                if(patina)Shader.SetGlobalTexture(Patina78,patina);
            }
            detail78=ultra && patina && pressure<2 ? (pressure==0?1f:.5f) : 0f;
            SetDetail78();
            if(budgetReady && lastQuality==ultra)return;
            budgetReady=true;shadowTime=Time.unscaledTime;lastQuality=ultra;weatherSet=false;probeDirty=true;
            Resolve80();
            pipeline.mainLightShadowmapResolution = ultra ? 2048 : 1024;
            pipeline.shadowDistance = shadowTarget;
            pipeline.shadowCascadeCount = ultra ? 2 : 1;
            // Put the first split over the bogies, sleepers and nearby platform.
            // Configure the cloned pipeline as well as Lights using local biases.
            if(ultra)pipeline.cascade2Split=.205f;
            pipeline.shadowDepthBias=sun.shadowBias=ultra?.38f:.52f;
            pipeline.shadowNormalBias=sun.shadowNormalBias=ultra?.31f:.48f;

            Shader.SetGlobalFloat(UltraLighting,ultra ? 1f : 0f);
            view.allowHDR = ultra;
            view.allowMSAA = true;
            view.GetUniversalAdditionalCameraData().renderPostProcessing = ultra;
            RenderSettings.fogStartDistance=(ultra?240:140)*ViewSettings39.Scale;
            RenderSettings.fogEndDistance=(ultra?1250:680)*ViewSettings39.Scale;
            QualitySettings.lodBias = ultra ? 1.6f : .85f;
            QualitySettings.realtimeReflectionProbes = ultra;
            probe.enabled = ultra;

        }

        // Keep exposure independent of headlights and instrument brightness.
        void GradeWeather(WeatherFrame frame)
        {
            float dusk = frame.Dusk;
            float night = frame.Night;
            float cloud = frame.Cloud;
            grade.postExposure.Override(.06f + .12f * cloud + .18f * dusk + .36f * night);
            grade.contrast.Override(5f - 3f * cloud - 8f * night);
            grade.saturation.Override(-4f - 5f * cloud + 3f * dusk);
            bloom.threshold.Override(1.12f - .12f * dusk - .19f * night);
            bloom.intensity.Override(.16f + .06f * dusk + .035f * night);
            bloom.scatter.Override(.63f + .06f * dusk);
            vignette.intensity.Override(.16f - .06f * night);
        }

        static Color Tone(Color day,Color dusk,Color night,Color cloud,WeatherFrame a)
        {
            Color baseColor=day*(1-a.Dusk-a.Night)+dusk*a.Dusk+night*a.Night;
            Color grey=cloud*(1-.46f*a.Dusk-.88f*a.Night);return Color.Lerp(baseColor,grey,a.Cloud*.76f);
        }
        // Uniforms shared by terrain, the plant atlas, meadow strips and weather particles.
        // xyz are the spring, autumn and winter weights. Summer is the unmodified scene.
        Vector4 seasons;
        float snowCover;
        bool seasonsReady,seasonSettled;
        Season seasonTarget;
        internal float AutumnWeight=>seasons.y;
        internal void SeasonLight(Season season,RailClimate climate,float dt)
        {
            var target=new Vector4(season==Season.Spring?1:0,season==Season.Autumn?1:0,
                season==Season.Winter?1:0,climate.Ice);
            if(season!=seasonTarget){probeDirty=true;seasonTarget=season;}
            float blend=seasonsReady?Mathf.Clamp01(1-Mathf.Exp(-3.2f*dt)):1;
            var next=Vector4.Lerp(seasons,target,blend);
            if((next-target).sqrMagnitude<.000001f)next=target;
            seasonSettled=(next-target).sqrMagnitude<.0025f;
            if(!seasonsReady || next!=seasons)
            {
                seasons=next;weatherSet=false;
                Shader.SetGlobalVector("_NLSeason",seasons);
            }
            seasonsReady=true;
        }
        public void Weather(WeatherFrame a,WeatherChoice choice,float metres)
        {
            // Smooth shadow range changes without reallocating the atlas.
            float dt=Mathf.Clamp(Time.unscaledTime-shadowTime,0,.10f);shadowTime=Time.unscaledTime;
            float next=shortShadows78?88f:VisualPlan.Approach(pipeline.shadowDistance,shadowTarget,48*dt);
            if(next!=pipeline.shadowDistance)pipeline.shadowDistance=next;
            // Fixed quality budgets. Smooth changes only touch light/sky constants,
            // not URP creation, MSAA targets, shadow cascades or probe rendering.
            // A snowfall builds a deeper cover. Spring keeps pockets of melting snow.
            float cover=seasons.z*.83f+seasons.x*.21f;
            if(choice.Sky==WeatherKind.Snow)cover+=a.Rain*(.17f*seasons.z+.53f*seasons.x+.54f*seasons.y);
            else cover*=1-.6f*a.Wet*(1-seasons.z);
            float nextCover=Mathf.MoveTowards(snowCover,cover,dt*.57f);
            if(!mistReady || nextCover!=snowCover){
                snowCover=mistReady?nextCover:cover;
                Shader.SetGlobalFloat("_NLSnowCover",snowCover);
            }
            float fogTarget=choice.Sky==WeatherKind.Fog ? 1f : 0f;
            float nextMist=mistReady ? Mathf.MoveTowards(mist,fogTarget,dt*.4f) : fogTarget;
            mistReady=true;
            if(nextMist!=mist)
            {
                mist=nextMist;
                weatherSet=false;
                Shader.SetGlobalFloat("_NLFogDensity",mist);
            }
            var depth=mist>0 && !choice.HeadOff ? CameraOverrideOption.On : initialDepth;
            if(cameraData.requiresDepthOption!=depth)cameraData.requiresDepthOption=depth;
            if(!weatherSet || !lastWeather.Same(a))
            {
                lastWeather=a;weatherSet=true;
                RenderSettings.fogStartDistance=a.FogNear(lastQuality)*ViewSettings39.Scale;RenderSettings.fogEndDistance=a.FogFar(lastQuality)*ViewSettings39.Scale;
                RenderSettings.fogColor=Tone(new Color(.78f,.84f,.88f),new Color(.56f,.38f,.37f),new Color(.105f,.141f,.216f),new Color(.58f,.64f,.70f),a);
                RenderSettings.ambientSkyColor=Tone(new Color(.75f,.82f,.91f),new Color(.46f,.43f,.55f),new Color(.12f,.17f,.27f),new Color(.54f,.59f,.67f),a);
                RenderSettings.ambientEquatorColor=Tone(new Color(.59f,.64f,.70f),new Color(.42f,.34f,.36f),new Color(.069f,.091f,.147f),new Color(.43f,.48f,.53f),a);
                RenderSettings.ambientGroundColor=Tone(new Color(.36f,.34f,.31f),new Color(.23f,.19f,.17f),new Color(.044f,.054f,.071f),new Color(.30f,.32f,.33f),a);
                sun.intensity=a.SunPower*(1.04f-.10f*a.Cloud);sun.color=Tone(new Color(1,.895f,.745f),new Color(1,.52f,.30f),new Color(.50f,.65f,.91f),new Color(.83f,.89f,1),a);
                var dir=(new Vector3(.74f,-.57f,-.46f)*(1-a.Dusk-a.Night)+new Vector3(.94f,-.13f,-.31f)*a.Dusk+new Vector3(-.44f,-.66f,-.71f)*a.Night).normalized;
                sun.transform.rotation=Quaternion.LookRotation(dir);sun.shadowStrength=Mathf.Lerp(.79f,.25f,a.Cloud)*(1-.16f*a.Night);
                if(lastQuality)
                {
                    GradeWeather(a);
                    float clear = 1f - a.Cloud;
                    float gold = a.Dusk * clear;
                    float day = (1f - a.Dusk - a.Night) * clear;
                    RenderSettings.ambientSkyColor *= new Color(.97f,1f,1.05f);
                    RenderSettings.ambientEquatorColor *= 1f - .09f * day;
                    RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor,
                        new Color(.89f,.55f,.39f),.32f * gold);
                    RenderSettings.fogStartDistance *= 1f - .32f * day - .45f * gold;
                    sun.color = Color.Lerp(sun.color,new Color(1f,.62f,.34f),.45f * gold);
                    sun.intensity *= 1f + .08f * day + .18f * gold;
                }
                float spring=seasons.x,autumn=seasons.y,winter=seasons.z;
                float daytime=1-a.Night;
                float lower=(winter*.49f+autumn*.30f+spring*.13f)*(1-a.Dusk-a.Night);
                if(lower>0){
                    dir.y*=1-lower;
                    sun.transform.rotation=Quaternion.LookRotation(dir);
                }
                sun.color=Color.Lerp(sun.color,new Color(1f,.72f,.41f),autumn*.52f*daytime);
                sun.color=Color.Lerp(sun.color,new Color(.90f,.94f,1f),winter*.52f*daytime);
                sun.intensity*=1-daytime*(.17f*winter+.07f*autumn);
                RenderSettings.ambientGroundColor+=new Color(.14f,.18f,.24f,0)*winter*(1-.82f*a.Night);
                RenderSettings.fogColor=Color.Lerp(RenderSettings.fogColor,new Color(.79f,.855f,.94f),winter*.48f*daytime);
                RenderSettings.fogColor=Color.Lerp(RenderSettings.fogColor,new Color(.81f,.73f,.59f),autumn*.29f*daytime);
                RenderSettings.fogEndDistance*=1-.18f*spring-.10f*autumn-.27f*winter*a.Rain;
                if(mist>0)
                {
                    Color haze=Color.Lerp(new Color(.73f,.77f,.79f),new Color(.14f,.18f,.24f),a.Darkness);
                    RenderSettings.fogColor=Color.Lerp(RenderSettings.fogColor,haze,mist);
                    RenderSettings.fogStartDistance=Mathf.Lerp(RenderSettings.fogStartDistance,4f,mist);
                    RenderSettings.fogEndDistance=Mathf.Lerp(RenderSettings.fogEndDistance,168f,mist);
                    sun.shadowStrength*=1f-.76f*mist;
                }
                sky.SetVector("_SunDir",-sun.transform.forward);
                Shader.SetGlobalVector("_NLAtmo",new Vector4(a.Cloud,a.Rain,a.Night,a.Dusk));
            }
            int key=(int)seasonTarget*16+(int)choice.Sky*3+(int)choice.Hour;var target=Atmosphere.Target(choice);
            if(lastQuality && seasonSettled && Mathf.Abs(metres)<160 && (probeDirty||key!=probeKey) && Time.unscaledTime>=nextProbe &&
               Mathf.Abs(target.Cloud-a.Cloud)+Mathf.Abs(target.Dusk-a.Dusk)+Mathf.Abs(target.Night-a.Night)<.04f)
            {probe.RenderProbe();probeDirty=false;probeKey=key;nextProbe=Time.unscaledTime+((view.transform.position-probe.transform.position).sqrMagnitude>6400?48f:12f);}
        }

        internal void Lightning40(float pulse)
        {
            if(pulse<=0)return;
            sun.intensity+=pulse*1.18f;
            RenderSettings.fogColor=Color.Lerp(RenderSettings.fogColor,new Color(.58f,.72f,.96f),pulse*.6f);
            RenderSettings.ambientSkyColor+=new Color(.23f,.31f,.46f,0)*pulse;
            // Refresh the base weather before the next pulse, including on pause.
            weatherSet=false;
        }

        void OnDestroy()
        {
            Shader.SetGlobalVector("_NLSeason",Vector4.zero);
            Shader.SetGlobalFloat("_NLSnowCover",0);
            Shader.SetGlobalFloat("_NLFogDensity",0f);
            if(cameraData)cameraData.requiresDepthOption=initialDepth;
            Shader.SetGlobalFloat(UltraLighting,0f);
            Shader.SetGlobalFloat(Surface78,0f);
            if(patina)Shader.SetGlobalTexture(Patina78,null);
            if (pipeline) QualitySettings.renderPipeline = previous;
            if (probe) Destroy(probe.gameObject);
            Destroy(pipeline);
            Destroy(profile);
            Destroy(sky);
        }
    }
}
