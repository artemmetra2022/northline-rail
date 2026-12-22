using System.IO;
using System.IO.Compression;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;

namespace RailSim.Editor
{
    // Baked geometry only. The originals require Blender and a meshopt + Basis Universal decoder.
    // The stream stores each part in pivot space, in metres (right, up, forward).
    [ScriptedImporter(1, "railmesh")]
    public sealed class StockImporter : ScriptedImporter
    {
        public override void OnImportAsset(AssetImportContext context)
        {
            using var file = File.OpenRead(context.assetPath);
            using var compressed = new GZipStream(file, CompressionMode.Decompress);
            using var reader = new BinaryReader(compressed);
            int count = reader.ReadInt32();
            var model = ScriptableObject.CreateInstance<StockModel>();
            model.Parts = new StockModel.Part[count];
            for (int i = 0; i < count; i++)
            {
                string part = reader.ReadString();
                var mesh = ReadMesh(reader, part, out var slots);
                model.Parts[i] = new StockModel.Part { Mesh = mesh, Materials = slots };
                context.AddObjectToAsset(part, mesh);
            }
            context.AddObjectToAsset("Stock", model);
            context.SetMainObject(model);
        }

        private static Mesh ReadMesh(BinaryReader reader, string part, out string[] slots)
        {
            int count = reader.ReadInt32();
            var vertices = new Vector3[count];
            var normals = new Vector3[count];
            var uv = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                vertices[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                normals[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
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
            if (System.Array.IndexOf(slots, "Passenger") >= 0)
                mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
