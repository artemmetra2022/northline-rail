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
    public static partial class AndroidBuild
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
                var soft = fields.FindProperty("m_SoftShadowsSupported");
                if (soft == null)
                    throw new BuildFailedException("Pinned URP soft-shadow field not found. Check the installed URP version.");
                soft.boolValue = true;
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
            // The vegetation material was formerly created only at runtime. Unity's
            // default Strip Unused policy can discard its instanced variants during a build.
            var atlas = Need<Texture2D>(World + "Flora29/Atlas.png");
            var crowns = Need<Texture2D>(World + "Flora29/Crowns81.png");
            void Seed(string resource,string path,bool instanced){
                var shader=Need<Shader>(World+"Flora29/"+resource+".shader");
                path=Generated+"/Resources/"+path+".mat";
                var material=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(!material){
                    material=new Material(shader);
                    AssetDatabase.CreateAsset(material,path);
                }
                material.shader=shader;
                material.enableInstancing=instanced;
                material.SetTexture("_MainTex",instanced?atlas:crowns);
                if(!instanced){
                    material.EnableKeyword("NL_STAND74");
                }
                else material.DisableKeyword("NL_STAND74");
                EditorUtility.SetDirty(material);
            }
            Seed("Veg","NorthlineFloraInstancing",true);
            Seed("Timber81","Timber81Instancing",true);
            Seed("Timber81","Timber81Stands",false);
            foreach (string model in new[]{"EdMetal","EdGlass"})
            {
                string path301=Generated+"/Resources/"+model+"Instancing.mat";
                var material301=AssetDatabase.LoadAssetAtPath<Material>(path301);
                var shader301=Need<Shader>("Assets/Rail/Resources/"+model+".shader");
                if(!material301){
                    material301=new Material(shader301){enableInstancing=true};
                    AssetDatabase.CreateAsset(material301,path301);
                }else if(!material301.enableInstancing||material301.shader!=shader301){
                    material301.shader=shader301;material301.enableInstancing=true;EditorUtility.SetDirty(material301);
                }
            }
            PrepareGrass();
            ChizhikBuilder.Prepare();
            AssetDatabase.SaveAssets();
        }

        const string World = "Assets/Rail/World/Resources/";
        static T Need<T>(string path) where T : UnityEngine.Object
        {
            var item = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!item) throw new BuildFailedException("Missing or incorrectly imported " + typeof(T).Name + ": " + path);
            return item;
        }

        static void ValidateWorldAssets()
        {
            Need<Shader>("Assets/Rail/Resources/Afternoon.shader");
            Need<Shader>(World+"Forest70/ForestSurface.shader");
            foreach (var name in new[] {"Corridor","FieldRain","Passenger","PassengerContact","StationType","WindRain","Flora29/Veg","SignalOptic34"})
                Need<Shader>(World + name + ".shader");
            foreach (var name in new[] {"Flora29/Meshset","Shore29/boulder_01","Shore29/coast_rocks_05","Shore29/rock_07","Traffic/DispatchProxy","People/HikerPoses","People/SeniorPoses","People/WalkerPoses","TrackWorkers34/InspectionPoses","TrackWorkers34/VergeBrushPoses"})
                Need<TextAsset>(World + name + ".bytes");
            foreach (var name in new[] {"People/Hiker","People/Senior","People/Walker","Surfaces29/Ballast29","Surfaces29/Floor29","TrackWorkers34/Inspection","TrackWorkers34/VergeBrush"})
                Need<Texture2D>(World + name + ".png");
            var atlas=Need<Texture2D>(World + "Flora29/Atlas.png");
            if(atlas.width!=4096 || atlas.height!=2048)
                throw new BuildFailedException("Flora atlas must import at 4096 x 2048; check the target override.");
            var seed=Need<Material>(Generated + "/Resources/NorthlineFloraInstancing.mat");
            if(!seed.enableInstancing || seed.shader != Need<Shader>(World + "Flora29/Veg.shader") || seed.GetTexture("_MainTex") != atlas)
                throw new BuildFailedException("Invalid Flora29 GPU-instancing preservation material.");
            var projections=Need<Texture2D>(World+"Flora29/Crowns81.png");
            if(projections.width!=1024||projections.height!=2048)
                throw new BuildFailedException("Invalid tree projection atlas.");
            foreach(bool instanced in new[]{true,false}){
                var tree=Need<Material>(Generated+"/Resources/Timber81"+(instanced?"Instancing":"Stands")+".mat");
                if(tree.enableInstancing!=instanced||tree.IsKeywordEnabled("NL_STAND74")==instanced||
                   tree.shader!=Need<Shader>(World+"Flora29/Timber81.shader")||tree.GetTexture("_MainTex")!=(instanced?atlas:projections))
                    throw new BuildFailedException("Timber81 material variant mismatch.");
            }
        }

        static partial void ValidateAdditionalFleet35();
        [MenuItem("Northline/Diagnostics/Validate assets")]
        public static void ValidateAssets()
        {
            ValidateWorldAssets();
            ValidateAdditionalFleet35();
            const string stock = "Assets/Rail/Stock/Resources/RollingStock/";
            foreach (string name in new[] { "EP20", "Coach" })
            {
                var reference = AssetDatabase.LoadAssetAtPath<StockModel>(stock + name + ".railmesh");
                int expected = name == "EP20" ? 10 : 11;
                if (!reference || reference.Parts == null || reference.Parts.Length != expected)
                    throw new BuildFailedException("Invalid stock model: " + name);
                var required = new System.Collections.Generic.HashSet<string>(name=="EP20"
                    ? new[] { "Body","Front","Centre","Rear","Axle0","Axle1","Axle2","Axle3","Axle4","Axle5" }
                    : new[] { "Body","Front","Rear","Axle0","Axle1","Axle2","Axle3","DoorRF","DoorRR","DoorLF","DoorLR" });
                foreach(var part in reference.Parts)
                    if(!part.Mesh || !required.Remove(part.Mesh.name))
                        throw new BuildFailedException("Unexpected or duplicate stock part in " + name);
                if(required.Count!=0) throw new BuildFailedException("Missing stock pivot in " + name);
                ulong lastTriangles = ulong.MaxValue;
                foreach (string suffix in new[] { "", "Mid", "Far" })
                {
                    string path = stock + name + suffix + ".railmesh";
                    var model = AssetDatabase.LoadAssetAtPath<StockModel>(path);
                    if (!model || model.Parts == null || model.Parts.Length != expected)
                        throw new BuildFailedException("Invalid rolling stock import: " + path);
                    if(name=="EP20"){
                        StockModel.Part body=default;foreach(var part in model.Parts)if(part.Mesh.name=="Body")body=part;
                        if(!body.Mesh || model.PlayerCollectorBody!=body.Mesh || !model.PlayerCollectorHead || !model.TrafficCollectorRaised ||
                           model.PlayerCollectorHead.vertexCount<3 || model.TrafficCollectorRaised.vertexCount<3 ||
                           model.PlayerCollectorHead.subMeshCount!=body.Materials.Length || model.TrafficCollectorRaised.subMeshCount!=body.Materials.Length)
                            throw new BuildFailedException("Invalid compact EP20 collector split in "+path);
                    }
                    ulong triangles = 0;
                    for (int i = 0; i < expected; i++)
                    {
                        var part = model.Parts[i];
                        var near = reference.Parts[i];
                        if (!part.Mesh || part.Mesh.vertexCount == 0 || !near.Mesh || part.Mesh.name != near.Mesh.name ||
                            part.Materials == null || near.Materials == null || part.Mesh.subMeshCount != part.Materials.Length ||
                            part.Materials.Length != near.Materials.Length)
                            throw new BuildFailedException("Invalid mesh/binding in " + path);
                        if (name=="Coach" && part.Mesh.name.StartsWith("Door") &&
                            (part.Materials.Length!=2 || part.Materials[0]!="Passenger" || part.Materials[1]!="Glass"))
                            throw new BuildFailedException("Invalid door leaf/window material in " + path);
                        if (name=="Coach" && part.Mesh.name=="Body" &&
                            (System.Array.IndexOf(part.Materials,"DoorLensR")<0 || System.Array.IndexOf(part.Materials,"DoorLensL")<0))
                            throw new BuildFailedException("Missing platform indicators in " + path);
                        for (int j = 0; j < part.Materials.Length; j++)
                        {
                            if (part.Materials[j] != near.Materials[j] || part.Mesh.GetIndexCount(j) == 0)
                                throw new BuildFailedException("Missing stock material slot in " + path);
                            triangles += part.Mesh.GetIndexCount(j) / 3;
                        }
                    }
                    if (triangles >= lastTriangles) throw new BuildFailedException("LOD did not reduce geometry: " + path);
                    lastTriangles = triangles;
                }
            }
            foreach (string texture in new[] { "body_color", "Enamel", "nrm0", "rough0" })
                if (!AssetDatabase.LoadAssetAtPath<Texture2D>(stock + texture + ".png"))
                    throw new BuildFailedException("Missing stock texture: " + texture);
            foreach (string noise in new[] { "CloudGrain", "SurfaceGrain" })
                if (!AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Rail/Resources/" + noise + ".png"))
                    throw new BuildFailedException("Missing baked noise: " + noise);
            foreach (string face in new[] { "PTS", "Russo" })
            {
                var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Rail/Resources/" + face + ".ttf");
                if (!font || !font.dynamic)
                    throw new BuildFailedException("Missing dynamic font: " + face);
            }
        }

        public static void ValidateAndroidPacing34()
        {
            // Serialized androidUseSwappy: 1 must resolve to the actual player setting.
            // This is an import/build configuration check, not proof of any device's FPS.
            if (!PlayerSettings.Android.optimizedFramePacing)
                throw new BuildFailedException("Android Optimized Frame Pacing (Swappy) must be enabled.");
        }

        internal static bool PreparedForBuild { get; private set; }

        // Explicit opt-in, deliberately outside Assets and outside the APK.
        static bool Fresh12Preview(string assets) =>
            File.Exists(Path.Combine(assets, "..", ".fresh12-preview"));
        static string Fresh12Identifier(bool preview) =>
            preview ? "com.northline.rail.trees81" : "com.northline.rail";
        static string Fresh12Title(bool preview, string original) =>
            preview ? "Северная линия" : original;

        public static void Build()
        {
            // Keep tool caches inside the GameCI project mount. Never archive
            // the Gradle home itself (credentials, properties and daemon logs).
            if (Application.isBatchMode && Directory.Exists("/github/workspace"))
            {
                System.Environment.SetEnvironmentVariable("GRADLE_USER_HOME", Path.GetFullPath("Library/NorthlineGradle"));
                System.Environment.SetEnvironmentVariable("BEE_CACHE_DIRECTORY", Path.GetFullPath("Library/NorthlineBee"));
            }
            ValidateAndroidPacing34();
            PrepareRendering();
            ValidateAssets();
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
            BuildReport report;
            bool preview = Fresh12Preview(Application.dataPath);
            string originalName = PlayerSettings.productName;
            string originalId = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
            PreparedForBuild = true;
            try
            {
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, Fresh12Identifier(preview));
                if (preview) PlayerSettings.productName = Fresh12Title(true, originalName);
                Debug.Log($"Northline Android target: {Fresh12Identifier(preview)} / {PlayerSettings.productName}");
                report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { "Assets/Scenes/North.unity" },
                    locationPathName = "build/Android/Northline.apk",
                    target = BuildTarget.Android,
                    options = BuildOptions.None
                });
            }
            finally
            {
                PreparedForBuild = false;
                if (preview)
                {
                    PlayerSettings.productName = originalName;
                    PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, originalId);
                }
            }
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"Android build failed: {report.summary.totalErrors} errors");
            Debug.Log($"Northline APK built: {report.summary.totalSize} bytes.");
        }
    }

    // Cover direct Android player builds in addition to the custom GameCI entry point.
    public sealed class NorthlineBuildGuard : IPreprocessBuildWithReport
    {
        public int callbackOrder => -100;
        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.Android) return;
            AndroidBuild.ValidateAndroidPacing34();
            if (!AndroidBuild.PreparedForBuild) AndroidBuild.PrepareRendering();
            AndroidBuild.ValidateAssets();
        }
    }
}
