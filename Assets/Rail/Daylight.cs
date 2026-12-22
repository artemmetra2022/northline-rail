using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace RailSim
{
    public sealed class Daylight : MonoBehaviour
    {
        Camera view;
        Light sun;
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
            Application.targetFrameRate = 60;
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
            clouds = CloudNoise();
            sky.SetTexture("_Noise", clouds);
            sky.SetVector("_SunDir", -sun.transform.forward);
            RenderSettings.skybox = sky;

            var volume = gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            profile = volume.profile;
            profile.Add<Tonemapping>().mode.Override(TonemappingMode.Neutral);
            var bloom = profile.Add<Bloom>();
            bloom.threshold.Override(1.03f);
            bloom.intensity.Override(.16f);
            bloom.scatter.Override(.59f);
            bloom.highQualityFiltering.Override(true);
            var grade = profile.Add<ColorAdjustments>();
            grade.saturation.Override(7);
            grade.contrast.Override(6);
            var cam = camera.GetUniversalAdditionalCameraData();
            cam.renderShadows = true;

            probe = new GameObject("Station reflections").AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
            probe.size = Vector3.one * 9000;
            probe.resolution = 128;
            probe.farClipPlane = 420;
            probe.hdr = true;
            probe.transform.position = new Vector3(-4, 4, 24);
        }

        public void Apply(bool ultra)
        {
            pipeline.renderScale = ultra ? 1f : .76f;
            pipeline.msaaSampleCount = ultra ? 4 : 2;
            pipeline.mainLightShadowmapResolution = ultra ? 2048 : 1024;
            pipeline.shadowDistance = ultra ? 155 : 68;
            pipeline.shadowCascadeCount = ultra ? 2 : 1;
            sun.shadows = ultra ? LightShadows.Soft : LightShadows.Hard;
            view.farClipPlane = ultra ? 1430 : 810;
            view.allowHDR = ultra;
            view.allowMSAA = true;
            view.GetUniversalAdditionalCameraData().renderPostProcessing = ultra;
            RenderSettings.fogStartDistance = ultra ? 240 : 140;
            RenderSettings.fogEndDistance = ultra ? 1250 : 680;
            QualitySettings.lodBias = ultra ? 1.6f : .85f;
            QualitySettings.realtimeReflectionProbes = ultra;
            probe.enabled = ultra;
            if (ultra) probe.RenderProbe();
        }

        static Texture2D CloudNoise()
        {
            const int size = 256;
            var noise = new Texture2D(size, size, TextureFormat.RGBA32, true, true)
            {
                filterMode = FilterMode.Trilinear,
                wrapMode = TextureWrapMode.Repeat
            };
            var rng = new System.Random(271);
            var pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; ++i)
            {
                byte n = (byte)rng.Next(256);
                pixels[i] = new Color32(n, n, n, 255);
            }
            noise.SetPixels32(pixels);
            noise.Apply(true, true);
            return noise;
        }

        void OnDestroy()
        {
            if (pipeline) QualitySettings.renderPipeline = previous;
            if (probe) Destroy(probe.gameObject);
            Destroy(pipeline);
            Destroy(profile);
            Destroy(clouds);
            Destroy(sky);
        }
    }
}
