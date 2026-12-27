using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;

namespace RailSim.Editor
{
    public static partial class AndroidBuild
    {
        const string GrassSource = "Assets/GrassPack/";
        const string GrassOutput = Generated + "/Resources/GrassPack/";

        static Material GrassMaterial(string name, Shader shader)
        {
            string path = GrassOutput + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        static void PrepareGrass()
        {
            if (!AssetDatabase.IsValidFolder(GrassOutput.TrimEnd('/')))
                AssetDatabase.CreateFolder(Generated + "/Resources", "GrassPack");
            var shader = Need<Shader>(GrassSource + "GrassWindURP.shader");
            var blades = GrassMaterial("Blades", shader);
            var seeds = GrassMaterial("Seeds", shader);
            ColorUtility.TryParseHtmlString("#A8925A", out var root);
            ColorUtility.TryParseHtmlString("#D8C07A", out var tip);
            seeds.SetColor("_RootColor", root);
            seeds.SetColor("_TipColor", tip);
            var ground = GrassMaterial("Ground", Shader.Find("Universal Render Pipeline/Lit"));
            ground.SetTexture("_BaseMap", Need<Texture2D>(GrassSource + "grass.png"));
            ground.SetFloat("_Smoothness", .12f);
            var plane = Object.Instantiate(Need<GameObject>(GrassSource + "ground.obj"));
            try
            {
                plane.name = "Ground";
                foreach (var renderer in plane.GetComponentsInChildren<MeshRenderer>())
                    renderer.sharedMaterial = ground;
                PrefabUtility.SaveAsPrefabAsset(plane, Generated + "/GrassGround.prefab");
            }
            finally { Object.DestroyImmediate(plane); }

            var patch = new GameObject("Verge");
            try
            {
                var field = new GameObject("Meadow");
                field.transform.SetParent(patch.transform, false);
                var near = GrassLevel(field, "TallGrass", "Near", 4, blades, seeds);
                var far = GrassLevel(field, "TallGrass", "Far", 16, blades, seeds);
                var clump = new GameObject("Close grass");
                clump.transform.SetParent(patch.transform, false);
                var xl = GrassLevel(clump, "TallGrass_XL", "XL", 3, blades, seeds);
                var close = clump.AddComponent<LODGroup>();
                // GrassVerge controls distance. Keep XL visible through 80 m at 90° FOV and Ultra bias.
                close.SetLODs(new[] { new LOD(.045f, new Renderer[] {xl}) });
                close.localReferencePoint = Vector3.up;
                close.size = 5f;
                var lod = field.AddComponent<LODGroup>();
                lod.SetLODs(new[] {
                    new LOD(.30f, new Renderer[] {near}),
                    new LOD(.105f, new Renderer[] {far})
                });
                lod.localReferencePoint = Vector3.up * .55f;
                lod.size = 9f;
                PrefabUtility.SaveAsPrefabAsset(patch, GrassOutput + "Verge.prefab");
            }
            finally { Object.DestroyImmediate(patch); }
        }

        static MeshRenderer GrassLevel(GameObject patch, string source, string level, int stride,
            Material blades, Material seeds)
        {
            bool tall = source == "TallGrass_XL";
            var model = Need<GameObject>(GrassSource + source + ".obj");
            var points = new List<Vector3>();
            var coords = new List<Vector2>();
            var leaves = new List<int>();
            var heads = new List<int>();
            foreach (var filter in model.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = filter.sharedMesh;
                var positions = mesh.vertices;
                var uv = mesh.uv;
                var slots = filter.GetComponent<MeshRenderer>().sharedMaterials;
                if (uv.Length != positions.Length || slots.Length != mesh.subMeshCount)
                    throw new BuildFailedException("GrassPack: invalid UV or material slots in " + source);
                var remap = new Dictionary<int,int>();
                for (int sub = 0; sub < mesh.subMeshCount; sub++)
                {
                    string slotName = slots[sub] ? slots[sub].name : "";
                    bool seed = tall && (slotName == "Seeds" ||
                        (slotName != "Blades" && mesh.subMeshCount == 2 && sub == 1));
                    var indices = seed ? heads : leaves;
                    var triangles = mesh.GetTriangles(sub);
                    for (int t = 0; t < triangles.Length; t += 3)
                    {
                        // Each blade and its seed head share one height key in UV.x.
                        uint key = (uint)Mathf.RoundToInt(uv[triangles[t]].x * 100000);
                        uint hash = unchecked(key * 2654435761u);
                        if ((hash >> 12) % stride != 0) continue;
                        for (int k = 0; k < 3; k++)
                        {
                            int index = triangles[t+k];
                            if (!remap.TryGetValue(index, out int mapped))
                            {
                                mapped = points.Count;
                                remap.Add(index, mapped);
                                points.Add(filter.transform.TransformPoint(positions[index]));
                                coords.Add(uv[index]);
                            }
                            indices.Add(mapped);
                        }
                    }
                }
            }
            if (leaves.Count == 0 || (tall && heads.Count == 0))
                throw new BuildFailedException("GrassPack: missing blades or seed heads in " + source);
            string path = GrassOutput + level + ".asset";
            var output = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!output)
            {
                output = new Mesh {name = level};
                AssetDatabase.CreateAsset(output, path);
            }
            output.Clear();
            output.indexFormat = points.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            output.SetVertices(points);
            output.SetUVs(0, coords);
            output.subMeshCount = tall ? 2 : 1;
            output.SetTriangles(leaves, 0);
            if (tall) output.SetTriangles(heads, 1);
            var bounds = output.bounds;
            bounds.Expand(new Vector3(3f, 1f, 3f));
            output.bounds = bounds;
            EditorUtility.SetDirty(output);
            var child = new GameObject(level, typeof(MeshFilter), typeof(MeshRenderer));
            child.transform.SetParent(patch.transform, false);
            child.transform.localScale = tall ? Vector3.one : new Vector3(.69f,1,1);
            child.GetComponent<MeshFilter>().sharedMesh = output;
            var renderer = child.GetComponent<MeshRenderer>();
            renderer.sharedMaterials = tall ? new[] { blades, seeds } : new[] { blades };
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return renderer;
        }
    }
}
