using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace RailSim.Editor
{
    // Generate with the installed version of URP so all renderer shader references are native.
    public static class AndroidBuild
    {
        const string Generated = "Assets/Generated";
        const string PipelinePath = Generated + "/Northline.asset";

        [InitializeOnLoadMethod]
        static void OnLoad()
        {
            if (!Application.isBatchMode)
                EditorApplication.delayCall += PrepareRendering;
        }

        [MenuItem("Northline/Prepare rendering")]
        public static void PrepareRendering()
        {
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (!pipeline)
            {
                if (!AssetDatabase.IsValidFolder(Generated))
                    AssetDatabase.CreateFolder("Assets", "Generated");
                const string rendererPath = Generated + "/Forward.asset";
                var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
                if (!renderer)
                {
                    renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                    renderer.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(
                        "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
                    if (!renderer.postProcessData)
                        throw new BuildFailedException("Missing URP post-processing resources");
                    AssetDatabase.CreateAsset(renderer, rendererPath);
                }
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                var fields = new SerializedObject(pipeline);
                fields.FindProperty("m_SoftShadowsSupported").boolValue = true;
                fields.ApplyModifiedPropertiesWithoutUndo();
                pipeline.supportsHDR = true;
                pipeline.shadowDistance = 155;
                pipeline.shadowCascadeCount = 2;
                pipeline.mainLightShadowmapResolution = 2048;
                pipeline.msaaSampleCount = 4;
                AssetDatabase.CreateAsset(pipeline, PipelinePath);
            }
            GraphicsSettings.defaultRenderPipeline = pipeline;
            QualitySettings.renderPipeline = pipeline;

            // Preserve shader variants referenced only by materials built at runtime.
            if (!AssetDatabase.IsValidFolder(Generated + "/Resources"))
                AssetDatabase.CreateFolder(Generated, "Resources");
            foreach (string variant in new[] { "Paint", "LitGlow", "CoachPaint", "Window" })
            {
                string path = Generated + "/Resources/" + variant + ".mat";
                if (AssetDatabase.LoadAssetAtPath<Material>(path)) continue;
                var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                if (variant == "LitGlow") mat.EnableKeyword("_EMISSION");
                if (variant == "CoachPaint")
                {
                    mat.EnableKeyword("_NORMALMAP");
                    mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                }
                if (variant == "Window")
                {
                    mat.SetFloat("_Surface", 1f);
                    mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                }
                AssetDatabase.CreateAsset(mat, path);
            }
            AssetDatabase.SaveAssets();
        }

        static void ValidateAssets()
        {
            const string stock = "Assets/Rail/Stock/Resources/RollingStock/";
            foreach (string name in new[] { "EP20", "Coach" })
            {
                string path = stock + name + ".railmesh";
                var model = AssetDatabase.LoadAssetAtPath<StockModel>(path);
                int expected = name == "EP20" ? 10 : 7;
                if (!model || model.Parts == null || model.Parts.Length != expected)
                    throw new BuildFailedException("Invalid rolling stock import: " + path);
                foreach (var part in model.Parts)
                    if (!part.Mesh || part.Mesh.vertexCount == 0 || part.Mesh.subMeshCount != part.Materials.Length)
                        throw new BuildFailedException("Invalid mesh in " + path);
            }
            foreach (string texture in new[] { "body_color", "Enamel", "nrm0", "rough0" })
                if (!AssetDatabase.LoadAssetAtPath<Texture2D>(stock + texture + ".png"))
                    throw new BuildFailedException("Missing stock texture: " + texture);
            foreach (string face in new[] { "PTS", "Russo" })
            {
                var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Rail/Resources/" + face + ".ttf");
                if (!font || !font.dynamic)
                    throw new BuildFailedException("Missing dynamic font: " + face);
            }
        }

        public static void Build()
        {
            PrepareRendering();
            ValidateAssets();
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.northline.rail");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.useCustomKeystore = false;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            EditorUserBuildSettings.buildAppBundle = false;
            Directory.CreateDirectory("build/Android");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/North.unity" },
                locationPathName = "build/Android/Northline.apk",
                target = BuildTarget.Android,
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"Android build failed: {report.summary.totalErrors} errors");
            Debug.Log($"Northline APK built: {report.summary.totalSize} bytes.");
        }
    }
}
