#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>Compiles the preconverted B85600M geometry into native Unity assets.</summary>
public static class ChizhikBuilder
{
    const string Home = "Assets/Chizhik";
    const string Source = Home + "/Models/Chizhik.bytes";
    const string PrefabPath = "Assets/Generated/Resources/Chizhik018.prefab";

    internal static void Prepare()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath)) return;
        Scene stage = default(Scene);
        try
        {
            var pipeline = GraphicsSettings.currentRenderPipeline;
            string pipelineName = pipeline ? pipeline.GetType().Name : "";
            string shaderName = pipelineName.Length == 0 ? "Standard" :
                pipelineName.Contains("Universal") ? "Universal Render Pipeline/Lit" :
                pipelineName.Contains("HDRenderPipeline") ? "HDRP/Lit" : null;
            Shader shader = shaderName == null ? null : Shader.Find(shaderName);
            if (!shader) throw new InvalidOperationException("Не найден шейдер " + (shaderName ?? pipelineName));
            using (var rd = new BinaryReader(File.OpenRead(Source), Encoding.UTF8))
            {
                if (rd.ReadInt32() != 85600) throw new InvalidDataException(Source);
                stage = EditorSceneManager.NewPreviewScene();
                string output = Folder("Assets/Generated", "Chizhik");
                string mats = Folder(output, "Materials");
                string meshes = Folder(output, "Meshes");
                string clips = Folder(output, "Animations");
                Progress("Материалы", .04f);
                var materials = new Material[Number(rd, 1, 512)];
                for (int i = 0; i < materials.Length; i++)
                    materials[i] = ReadMaterial(rd, shader, mats);

                var nodes = new Transform[Number(rd, 1, 2048)];
                var parents = new int[nodes.Length];
                var lookup = new Dictionary<string, Transform>(StringComparer.OrdinalIgnoreCase);
                Transform root = null;
                long triangles = 0;
                for (int i = 0; i < nodes.Length; i++)
                {
                    string name = Name(rd);
                    Progress(name, .14f + i * .63f / nodes.Length);
                    var go = new GameObject(name);
                    SceneManager.MoveGameObjectToScene(go, stage);
                    Transform tr = nodes[i] = go.transform;
                    lookup.Add(name, tr);
                    parents[i] = Number(rd, -1, nodes.Length - 1);
                    if (parents[i] < 0)
                    {
                        if (root) throw new InvalidDataException("Несколько корневых объектов");
                        root = tr;
                    }
                    tr.localPosition = Vec(rd);
                    triangles += ReadMesh(rd, go, materials, meshes);
                }
                if (!root) throw new InvalidDataException("Корневой объект не найден");
                for (int i = 0; i < nodes.Length; i++)
                {
                    if (parents[i] < 0) continue;
                    Transform parent = nodes[parents[i]];
                    if (parent.IsChildOf(nodes[i])) throw new InvalidDataException("Цикл в иерархии");
                    nodes[i].SetParent(parent, false);
                }
                Progress("Анимации", .80f);
                int clipCount = ReadAnimations(rd, nodes, root, clips);
                if (rd.BaseStream.Position != rd.BaseStream.Length)
                    throw new InvalidDataException("Неизвестная версия данных " + Source);

                foreach (string key in new[] { "Tail_A", "Headlights_B", "Indicator_LA",
                    "Indicator_RA", "Indicator_LB", "Indicator_RB" })
                    foreach (Renderer lamp in lookup[key].GetComponentsInChildren<Renderer>(true))
                        lamp.enabled = false;

                Progress("Префабы", .95f);
                var tram = root.gameObject;
                var driver = tram.AddComponent<ChizhikController>();
                driver.SetPantographs(false, false);
                driver.SetManualSpeed(0);
                var prefab = Save(tram, PrefabPath);
                Debug.Log($"Чижик • {output} • {shaderName} • {triangles:N0} треугольников, " +
                    $"{nodes.Length} узлов, {materials.Length} материалов, {clipCount} клипов.", prefab);

            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
            if (stage.IsValid()) EditorSceneManager.ClosePreviewScene(stage);
        }
    }

    static void Progress(string label, float value)
    {
        if (!Application.isBatchMode)
            EditorUtility.DisplayProgressBar("Чижик • В85600М", label, value);
    }

    static GameObject Save(GameObject tram, string path)
    {
        var asset = PrefabUtility.SaveAsPrefabAsset(tram, path, out bool ok);
        if (!ok || !asset) throw new IOException(path);
        return asset;
    }

    // CreateFolder returns the GUID of a fresh folder even if the name already exists.
    static string Folder(string parent, string name)
    {
        string unique = AssetDatabase.GenerateUniqueAssetPath(parent + "/" + name);
        string guid = AssetDatabase.CreateFolder(parent, Path.GetFileName(unique));
        if (string.IsNullOrEmpty(guid)) throw new IOException(unique);
        string path = AssetDatabase.GUIDToAssetPath(guid);
        if (!AssetDatabase.IsValidFolder(path)) throw new IOException(unique);
        return path;
    }

    static void Store(UnityEngine.Object asset, string folder, string extension)
    {
        string path = folder + "/" + asset.name + extension;
        if (File.Exists(path)) throw new IOException(path);
        AssetDatabase.CreateAsset(asset, path);
        if (!AssetDatabase.Contains(asset)) throw new IOException(path);
    }

    static int Number(BinaryReader r, int min, int max)
    {
        int value = r.ReadInt32();
        if (value < min || value > max)
            throw new InvalidDataException("Данные вне допустимого диапазона, позиция " + r.BaseStream.Position);
        return value;
    }

    static string Str(BinaryReader r)
    {
        int size = Number(r, 0, 512);
        byte[] bytes = r.ReadBytes(size);
        if (bytes.Length != size) throw new EndOfStreamException();
        return Encoding.UTF8.GetString(bytes);
    }

    static string Name(BinaryReader r)
    {
        string name = Str(r);
        if (name.Length == 0) throw new InvalidDataException("Пустое имя");
        foreach (char c in name)
            if (!char.IsLetterOrDigit(c) && c != '_' && c != '-' && c != ' ')
                throw new InvalidDataException("Недопустимое имя " + name);
        return name;
    }

    static Vector3 Vec(BinaryReader r) => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());

    static int ReadMesh(BinaryReader r, GameObject go, Material[] materials, string folder)
    {
        int count = Number(r, 0, 2000000);
        if (count == 0) return 0;
        var positions = new Vector3[count];
        var normals = new Vector3[count];
        var uv = new Vector2[count];
        for (int i = 0; i < count; i++)
        {
            positions[i] = Vec(r);
            normals[i] = Vec(r);
            uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle());
        }
        int submeshes = Number(r, 1, materials.Length);
        var mesh = new Mesh {
            name = go.name, indexFormat = count >= 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16,
            vertices = positions, normals = normals, uv = uv, subMeshCount = submeshes
        };
        var slots = new Material[submeshes];
        int triangles = 0;
        for (int i = 0; i < submeshes; i++)
        {
            slots[i] = materials[Number(r, 0, materials.Length - 1)];
            int n = Number(r, 3, 6000000);
            if (n % 3 != 0) throw new InvalidDataException(go.name);
            var indices = new int[n];
            for (int j = 0; j < n; j++) indices[j] = Number(r, 0, count - 1);
            mesh.SetTriangles(indices, i, false);
            triangles += n / 3;
        }
        mesh.RecalculateBounds();
        Store(mesh, folder, ".asset");
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterials = slots;
        return triangles;
    }

    static void Float(Material m, string key, float value)
    {
        if (m.HasProperty(key)) m.SetFloat(key, value);
    }

    static Material ReadMaterial(BinaryReader r, Shader shader, string folder)
    {
        string name = Name(r);
        string file = Str(r);
        Texture2D texture = null;
        if (!string.IsNullOrEmpty(file))
        {
            if (file.IndexOfAny(new[] {'/', '\\', ':'}) >= 0 ||
                !file.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException(file);
            string path = Home + "/Textures/" + file;
            texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (!texture)
            {
                if (!File.Exists(path)) throw new FileNotFoundException("Missing tram texture", path);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
                texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }
            if (!texture)
            {
                // Persist the decoded PNG so the prefab retains its reference in Android builds.
                string key = "Tram_" + Path.GetFileNameWithoutExtension(file);
                texture = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "/" + key + ".asset");
                if (!texture)
                {
                    var decoded = new Texture2D(2, 2, TextureFormat.RGBA32, true, false);
                    if (!ImageConversion.LoadImage(decoded, File.ReadAllBytes(path), false))
                    {
                        UnityEngine.Object.DestroyImmediate(decoded);
                        throw new InvalidDataException("Cannot decode tram texture: " + path);
                    }
                    decoded.name = key;
                    Store(decoded, folder, ".asset");
                    texture = decoded;
                    Debug.LogWarning("Chizhik: recovered texture from source PNG: " + path);
                }
            }
        }
        var color = new Color(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
        float metallic = r.ReadSingle(), smooth = r.ReadSingle(), emit = r.ReadSingle();
        bool standard = shader.name == "Standard";
        bool hd = shader.name == "HDRP/Lit";
        bool cut = file == "Identity.png";
        bool glass = !cut && color.a < .999f;
        var m = new Material(shader) {name = name};
        m.SetColor(standard ? "_Color" : "_BaseColor", color);
        if (texture)
            m.SetTexture(standard ? "_MainTex" : hd ? "_BaseColorMap" : "_BaseMap", texture);
        Float(m, "_Metallic", metallic);
        Float(m, standard ? "_Glossiness" : "_Smoothness", smooth);
        Float(m, "_Mode", glass ? 2f : cut ? 1f : 0f);
        Float(m, "_Surface", glass ? 1f : 0f);
        Float(m, "_SurfaceType", glass ? 1f : 0f);
        Float(m, "_AlphaClip", cut ? 1f : 0f);
        Float(m, "_AlphaCutoffEnable", cut ? 1f : 0f);
        Float(m, "_Cutoff", .48f);
        Float(m, "_AlphaCutoff", .48f);

        if (glass)
        {
            Float(m, "_Blend", 0f);
            Float(m, "_BlendMode", 0f);
            Float(m, "_SrcBlend", (float)BlendMode.SrcAlpha);
            Float(m, "_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            Float(m, "_SrcBlendAlpha", (float)BlendMode.One);
            Float(m, "_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            Float(m, "_ZWrite", 0f);
            Float(m, "_TransparentZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword(standard ? "_ALPHABLEND_ON" : "_SURFACE_TYPE_TRANSPARENT");
            m.SetShaderPassEnabled("ShadowCaster", false);
            m.renderQueue = (int)RenderQueue.Transparent;
        }
        if (cut)
        {
            m.SetOverrideTag("RenderType", "TransparentCutout");
            m.EnableKeyword("_ALPHATEST_ON");
            m.renderQueue = (int)RenderQueue.AlphaTest;
        }
        if (emit > 0f)
        {
            Color radiance = new Color(color.r * emit, color.g * emit, color.b * emit, 1f);
            m.SetColor(hd ? "_EmissiveColor" : "_EmissionColor", radiance);
            if (texture) m.SetTexture(hd ? "_EmissiveColorMap" : "_EmissionMap", texture);
            if (hd && texture) m.EnableKeyword("_EMISSIVE_COLOR_MAP");
            if (!hd) m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
        }

        // Let the active SRP set its pass and keyword combinations. No direct
        // assembly reference to URP or HDRP is needed in a built-in project.
        if (!standard)
        {
            var editor = Editor.CreateEditor(m);
            try
            {
                if (editor is MaterialEditor inspector)
                    inspector.customShaderGUI?.ValidateMaterial(m);
            }
            finally { if (editor) UnityEngine.Object.DestroyImmediate(editor); }
        }
        Store(m, folder, ".mat");
        return m;
    }

    static int ReadAnimations(BinaryReader r, Transform[] nodes, Transform root, string folder)
    {
        int count = Number(r, 1, 512);
        // The tram uses procedural animation by default. This alternative
        // controller is unbound until explicitly assigned to an Animator.
        var controller = AnimatorController.CreateAnimatorControllerAtPath(folder + "/Chizhik.controller");
        if (!controller) throw new IOException(folder);
        var graph = controller.layers[0].stateMachine;
        graph.defaultState = graph.AddState("Idle", new Vector3(300f, 50f, 0f));
        for (int i = 0; i < count; i++)
        {
            var clip = new AnimationClip { name = Name(r), frameRate = 30f, legacy = false };
            bool loop = Number(r, 0, 1) != 0;
            int curveCount = Number(r, 1, 4096);
            for (int k = 0; k < curveCount; k++)
            {
                Transform node = nodes[Number(r, 0, nodes.Length - 1)];
                string prop = Str(r);
                string path = AnimationUtility.CalculateTransformPath(node, root);
                var binding = EditorCurveBinding.FloatCurve(path, typeof(Transform), prop);
                var keys = new Keyframe[Number(r, 1, 100000)];
                for (int j = 0; j < keys.Length; j++)
                {
                    float time = r.ReadSingle(), value = r.ReadSingle();
                    if (j > 0 && time <= keys[j - 1].time)
                        throw new InvalidDataException(clip.name + "/" + prop + ": нарушен порядок ключей");
                    keys[j] = new Keyframe(time, value);
                }
                var curve = new AnimationCurve(keys);
                // Broken linear handles allow different slopes on either side of each key.
                for (int j = 0; j < keys.Length; j++)
                {
                    AnimationUtility.SetKeyBroken(curve, j, true);
                    AnimationUtility.SetKeyLeftTangentMode(curve, j, AnimationUtility.TangentMode.Linear);
                    AnimationUtility.SetKeyRightTangentMode(curve, j, AnimationUtility.TangentMode.Linear);
                }
                AnimationUtility.SetEditorCurve(clip, binding, curve);
            }
            var options = AnimationUtility.GetAnimationClipSettings(clip);
            options.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, options);
            Store(clip, folder, ".anim");
            var state = graph.AddState(clip.name, new Vector3(300f + 280f * (i % 3), 140f + 80f * (i / 3), 0f));
            state.motion = clip;
            EditorUtility.SetDirty(state);
        }
        EditorUtility.SetDirty(graph);
        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssetIfDirty(controller);
        return count;
    }
}
#endif
