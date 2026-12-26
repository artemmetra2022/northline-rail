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
        Light sun;
        bool budgetReady;float shadowTarget,shadowTime;
        Material sky;
        Texture2D clouds;
        VolumeProfile profile;
        ReflectionProbe probe;
        UniversalRenderPipelineAsset pipeline;
        UniversalRenderPipelineAsset previous;

        public void Initialize(Camera camera)
        {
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
            profile.Add<Tonemapping>().mode.Override(TonemappingMode.Neutral);
            var bloom = profile.Add<Bloom>();
            bloom.threshold.Override(1.03f);
            bloom.intensity.Override(.095f);
            bloom.scatter.Override(.59f);
            bloom.highQualityFiltering.Override(true);
            var grade = profile.Add<ColorAdjustments>();
            grade.saturation.Override(2);
            grade.contrast.Override(3);
            var cam = camera.GetUniversalAdditionalCameraData();
            cam.renderShadows = true;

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

        public void Apply(bool ultra,int pressure=0)
        {
            shadowTarget=VisualPlan.ShadowDistance(ultra,pressure);
            view.farClipPlane=(ultra?1430:810)*ViewSettings39.Scale;
            if(rangeRevision39!=ViewSettings39.Revision){rangeRevision39=ViewSettings39.Revision;weatherSet=false;}
            if(budgetReady && lastQuality==ultra)return; // only distance changes under adaptive pressure
            budgetReady=true;shadowTime=Time.unscaledTime;lastQuality=ultra;weatherSet=false;probeDirty=true;
            pipeline.renderScale = ultra ? 1f : .76f;
            pipeline.msaaSampleCount = ultra ? 4 : 2;
            pipeline.mainLightShadowmapResolution = ultra ? 2048 : 1024;
            pipeline.shadowDistance = shadowTarget;
            pipeline.shadowCascadeCount = ultra ? 2 : 1;
            sun.shadows = ultra ? LightShadows.Soft : LightShadows.Hard;
            
            view.allowHDR = ultra;
            view.allowMSAA = true;
            view.GetUniversalAdditionalCameraData().renderPostProcessing = ultra;
            RenderSettings.fogStartDistance=(ultra?240:140)*ViewSettings39.Scale;
            RenderSettings.fogEndDistance=(ultra?1250:680)*ViewSettings39.Scale;
            QualitySettings.lodBias = ultra ? 1.6f : .85f;
            QualitySettings.realtimeReflectionProbes = ultra;
            probe.enabled = ultra;

        }

        static Color Tone(Color day,Color dusk,Color night,Color cloud,WeatherFrame a)
        {
            Color baseColor=day*(1-a.Dusk-a.Night)+dusk*a.Dusk+night*a.Night;
            Color grey=cloud*(1-.46f*a.Dusk-.88f*a.Night);return Color.Lerp(baseColor,grey,a.Cloud*.76f);
        }
        public void Weather(WeatherFrame a,WeatherChoice choice,float metres)
        {
            // Pressure changes only the shadow draw distance, not target allocation.
            float dt=Mathf.Clamp(Time.unscaledTime-shadowTime,0,.10f);shadowTime=Time.unscaledTime;
            float next=VisualPlan.Approach(pipeline.shadowDistance,shadowTarget,48*dt);
            if(next!=pipeline.shadowDistance)pipeline.shadowDistance=next;
            // Fixed quality budgets. Smooth changes only touch light/sky constants,
            // not URP creation, MSAA targets, shadow cascades or probe rendering.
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
                sky.SetVector("_SunDir",-sun.transform.forward);
                Shader.SetGlobalVector("_NLAtmo",new Vector4(a.Cloud,a.Rain,a.Night,a.Dusk));
            }
            int key=(int)choice.Sky*3+(int)choice.Hour;var target=Atmosphere.Target(choice);
            if(lastQuality && Mathf.Abs(metres)<160 && (probeDirty||key!=probeKey) && Time.unscaledTime>=nextProbe &&
               Mathf.Abs(target.Cloud-a.Cloud)+Mathf.Abs(target.Dusk-a.Dusk)+Mathf.Abs(target.Night-a.Night)<.04f)
            {probe.RenderProbe();probeDirty=false;probeKey=key;nextProbe=Time.unscaledTime+12f;}
        }

        void OnDestroy()
        {
            if (pipeline) QualitySettings.renderPipeline = previous;
            if (probe) Destroy(probe.gameObject);
            Destroy(pipeline);
            Destroy(profile);
            Destroy(sky);
        }
    }
}
