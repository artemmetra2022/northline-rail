using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RailSim
{
    // The driver looks along +Z. Each instrument is built with its face toward -Z.
    // Fixed parts share a mesh and a submesh per finish. Only moving parts get pivots.
    internal sealed class CabGeometry
    {
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly Dictionary<Material, List<int>> surfaces = new Dictionary<Material, List<int>>();
        readonly List<Mesh> owned;

        public CabGeometry(List<Mesh> owned)
        {
            this.owned = owned;
        }

        public void Rod(Material finish, Vector3 start, Vector3 end, float radius)
        {
            Vector3 axis = end - start;
            Plate(finish, (start + end) / 2f, new Vector3(radius * 2f, radius * 2f, axis.magnitude),
                radius, 0f, Quaternion.FromToRotation(Vector3.forward, axis));
        }

        public void Disc(Material finish, Vector3 center, float radius, float thickness, float bevel = 0f)
        {
            Plate(finish, center, new Vector3(radius * 2f, radius * 2f, thickness), radius, bevel);
        }

        // Extrude a rounded outline with a small chamfer to catch light on the rim.
        public void Plate(Material finish, Vector3 center, Vector3 size, float corner = 0f,
            float bevel = 0f, Quaternion? orientation = null)
        {
            if (!surfaces.TryGetValue(finish, out var indices))
            {
                indices = new List<int>();
                surfaces.Add(finish, indices);
            }

            var rotation = orientation ?? Quaternion.identity;
            var half = size * .5f;
            corner = Mathf.Min(corner, Mathf.Min(half.x, half.y));
            bevel = Mathf.Min(bevel, Mathf.Min(corner, half.z));
            bool disc = half.x == corner && half.y == corner;
            int steps = disc ? (corner > .02f ? 12 : 4) : (corner > 0f ? 3 : 0);
            int count = 4 * (disc ? steps : steps + 1);
            var face = new Vector3[count];
            var rim = new Vector3[count];
            var back = new Vector3[count];

            for (int i = 0; i < count; ++i)
            {
                int quadrant = i / (count / 4);
                float phase = steps == 0 ? 0f : (i % (count / 4)) / (float)steps;
                float angle = (quadrant + phase) * Mathf.PI * .5f;
                var radial = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                var anchor = new Vector3(quadrant == 0 || quadrant == 3 ? half.x - corner : corner - half.x,
                    quadrant < 2 ? half.y - corner : corner - half.y, -half.z);
                face[i] = center + rotation * (anchor + radial * (corner - bevel));
                rim[i] = center + rotation * (anchor + radial * corner + Vector3.forward * bevel);
                back[i] = center + rotation * (anchor + radial * corner + Vector3.forward * size.z);
            }

            int first = vertices.Count;
            vertices.AddRange(face);
            vertices.AddRange(back);
            for (int i = 1; i < count - 1; ++i)
            {
                indices.Add(first);
                indices.Add(first + i + 1);
                indices.Add(first + i);
                indices.Add(first + count);
                indices.Add(first + count + i);
                indices.Add(first + count + i + 1);
            }
            for (int i = 0; i < count; ++i)
            {
                int next = (i + 1) % count;
                if (bevel > 0f)
                    Quad(indices, face[i], face[next], rim[next], rim[i]);
                Quad(indices, rim[i], rim[next], back[next], back[i]);
            }
        }

        void Quad(List<int> indices, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int offset = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            vertices.Add(d);
            indices.Add(offset);
            indices.Add(offset + 1);
            indices.Add(offset + 2);
            indices.Add(offset);
            indices.Add(offset + 2);
            indices.Add(offset + 3);
        }

        public Transform Build(Transform parent, string name, Vector3 position)
        {
            var mesh = new Mesh { name = name };
            if (vertices.Count > ushort.MaxValue)
                mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.subMeshCount = surfaces.Count;
            var materials = new Material[surfaces.Count];
            int section = 0;
            foreach (var surface in surfaces)
            {
                materials[section] = surface.Key;
                mesh.SetTriangles(surface.Value, section, false);
                ++section;
            }
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            owned.Add(mesh);

            var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.GetComponent<MeshRenderer>();
            renderer.sharedMaterials = materials;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return part.transform;
        }
    }
}
