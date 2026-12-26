using System.IO;
using System.IO.Compression;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;

namespace RailSim.Editor
{
    // Baked geometry only. The originals require Blender and a meshopt + Basis Universal decoder.
    // The stream stores each part in pivot space, in metres (right, up, forward).
    [ScriptedImporter(3, "railmesh")]
    public sealed class StockImporter : ScriptedImporter
    {
        public override void OnImportAsset(AssetImportContext context)
        {
            using var file = File.OpenRead(context.assetPath);
            using var compressed = new GZipStream(file, CompressionMode.Decompress);
            using var reader = new BinaryReader(compressed);
            // The shipped EP20 meshes have converted positions but source-axis normals.
            // Correct only these three legacy assets; the coach already uses Unity axes.
            string modelName = Path.GetFileNameWithoutExtension(context.assetPath);
            bool legacyEP20Normals = modelName == "EP20" || modelName == "EP20Mid" || modelName == "EP20Far";
            int count = reader.ReadInt32();
            var model = ScriptableObject.CreateInstance<StockModel>();
            model.Parts = new StockModel.Part[count];
            for (int i = 0; i < count; i++)
            {
                string part = reader.ReadString();
                var mesh = ReadMesh(reader, part, legacyEP20Normals, out var slots);
                // Retain one common cut Body and two compact collector geometry products.
                if (legacyEP20Normals && part=="Body")
                {
                    CollectorSplit35.Build(mesh, modelName, out model.PlayerCollectorBody, out model.PlayerCollectorHead,out model.TrafficCollectorRaised);
                    UnityEngine.Object.DestroyImmediate(mesh);
                    mesh=model.PlayerCollectorBody;
                    context.AddObjectToAsset("PlayerCollectorHead", model.PlayerCollectorHead);
                    context.AddObjectToAsset("TrafficCollectorRaised",model.TrafficCollectorRaised);
                }
                model.Parts[i] = new StockModel.Part { Mesh = mesh, Materials = slots };
                context.AddObjectToAsset(part, mesh);
            }
            context.AddObjectToAsset("Stock", model);
            context.SetMainObject(model);
        }

        private static Mesh ReadMesh(BinaryReader reader, string part, bool legacyEP20Normals, out string[] slots)
        {
            int count = reader.ReadInt32();
            var vertices = new Vector3[count];
            var normals = new Vector3[count];
            var uv = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                vertices[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                var normal = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                normals[i] = legacyEP20Normals ? new Vector3(-normal.y, normal.z, normal.x) : normal;
                uv[i] = new Vector2(reader.ReadSingle(), reader.ReadSingle());
            }

            var mesh = new Mesh
            {
                indexFormat = count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16,
                vertices = vertices,
                normals = normals,
                uv = uv,
                subMeshCount = reader.ReadInt32()
            };
            slots = new string[mesh.subMeshCount];
            for (int slot = 0; slot < slots.Length; slot++)
            {
                slots[slot] = reader.ReadString();
                var indices = new int[reader.ReadInt32()];
                for (int i = 0; i < indices.Length; i++)
                    indices[i] = reader.ReadInt32();
                mesh.SetTriangles(indices, slot, false);
            }
            mesh.name = part;
            if (System.Array.IndexOf(slots, "Passenger") >= 0 || System.Array.IndexOf(slots, "Ext39") >= 0 || System.Array.IndexOf(slots, "AuthorBlack") >= 0 || System.Array.Exists(slots,s=>s.StartsWith("Cab38_",System.StringComparison.Ordinal)))
                mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            if(System.Array.IndexOf(slots,"Crowd39")>=0)mesh.bounds=new Bounds(new Vector3(0,.92f,.01f),new Vector3(1.20f,1.95f,1.12f));
            return mesh;
        }
    }
}
