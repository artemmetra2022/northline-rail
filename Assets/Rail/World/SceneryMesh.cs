using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RailSim
{
    // One vertex-coloured mesh per visibility range and stretch of line.
    // Alpha selects a surface response in Corridor.shader.
    internal sealed class SceneryMesh
    {
        internal const byte Matte = 0, Stone = 50, Gravel = 100, Steel = 150, Glass = 200, Window = 210, Fixture = 230, Water = 250;
        readonly List<Vector3> vertices;
        readonly List<Vector3> normals;
        readonly List<Color32> colours;
        readonly List<int> indices;
        readonly List<Mesh> owned;
        Vector3 origin, right, up, forward;

        internal bool lowWire61;
        internal bool HasGeometry => vertices.Count!=0;

        internal SceneryMesh(List<Mesh> ownedMeshes,int capacity=18000)
        {
            owned = ownedMeshes;
            vertices=new List<Vector3>(capacity);normals=new List<Vector3>(capacity);
            colours=new List<Color32>(capacity);indices=new List<int>(capacity*3/2);
        }

        internal static Color32 Paint(int rgb, byte finish = Matte)
        {
            return new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, finish);
        }

        internal void Frame(TrackPose frame)
        {
            origin = frame.Position;
            right = frame.Rotation * Vector3.right;
            up = frame.Rotation * Vector3.up;
            forward = frame.Rotation * Vector3.forward;
        }

        internal Vector3 Point(float x, float y, float z = 0)
        {
            return origin + x * right + y * up + z * forward;
        }

        void Vertex(Vector3 point, Vector3 normal, Color32 colour)
        {
            vertices.Add(point);
            normals.Add(normal);
            colours.Add(colour);
        }

        internal void AppendModule(Vector3[] points,Vector3[] directions,Color32[] paint,
            int[] triangles,Matrix4x4 transform,float spanDelta=0)
        {
            int first=vertices.Count;
            var normalMatrix=transform.inverse.transpose;
            for(int i=0;i<points.Length;i++)
            {
                var point=points[i];
                // Fit the truss between the masts, preserving both end assemblies.
                if(spanDelta!=0)point.x+=Mathf.Clamp(point.x/11.6f,-1f,1f)*spanDelta;
                Vertex(transform.MultiplyPoint3x4(point),
                    normalMatrix.MultiplyVector(directions[i]).normalized,paint[i]);
            }
            foreach(int index in triangles)indices.Add(first+index);
        }

        internal void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color32 colour)
        {
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            int i = vertices.Count;
            Vertex(a, n, colour);
            Vertex(b, n, colour);
            Vertex(c, n, colour);
            Vertex(d, n, colour);
            indices.Add(i);
            indices.Add(i + 1);
            indices.Add(i + 2);
            indices.Add(i);
            indices.Add(i + 2);
            indices.Add(i + 3);
        }

        internal void FacePaint(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color32 ca,Color32 cb,Color32 cc,Color32 cd)
        {
            Vector3 n=Vector3.Cross(b-a,c-a).normalized;int i=vertices.Count;
            Vertex(a,n,ca);Vertex(b,n,cb);Vertex(c,n,cc);Vertex(d,n,cd);
            indices.Add(i);indices.Add(i+1);indices.Add(i+2);indices.Add(i);indices.Add(i+2);indices.Add(i+3);
        }

        internal void Triangle(Vector3 a, Vector3 b, Vector3 c, Color32 colour)
        {
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            int i = vertices.Count;
            Vertex(a, n, colour);
            Vertex(b, n, colour);
            Vertex(c, n, colour);
            indices.Add(i);
            indices.Add(i + 1);
            indices.Add(i + 2);
        }

        internal void TrianglePaint(Vector3 a,Vector3 b,Vector3 c,Color32 ca,Color32 cb,Color32 cc)
        {
            Vector3 n=Vector3.Cross(b-a,c-a).normalized;int i=vertices.Count;
            Vertex(a,n,ca);Vertex(b,n,cb);Vertex(c,n,cc);indices.Add(i);indices.Add(i+1);indices.Add(i+2);
        }

        internal void Box(float x, float y, float z, float w, float h, float length, Color32 colour)
        {
            Solid(Point(x, y, z), right * (w * .5f), up * (h * .5f), forward * (length * .5f), colour);
        }

        internal void Beam(Vector3 from, Vector3 to, float w, float h, Color32 colour)
        {
            Vector3 z = (to - from) * .5f;
            Vector3 x = Vector3.Cross(Vector3.up, z);
            x = x.sqrMagnitude < 1e-8f ? Vector3.right : x.normalized;
            Vector3 y = Vector3.Cross(z, x).normalized;
            Solid(from + z, x * (w * .5f), y * (h * .5f), z, colour);
        }

        void Solid(Vector3 centre, Vector3 x, Vector3 y, Vector3 z, Color32 colour)
        {
            Vector3 a = centre - x - z, b = centre - x + z;
            Vector3 c = centre + x + z, d = centre + x - z;
            Face(a + y, b + y, c + y, d + y, colour);
            Face(a - y, d - y, c - y, b - y, colour);
            Face(a - y, a + y, d + y, d - y, colour);
            Face(d - y, d + y, c + y, c - y, colour);
            Face(c - y, c + y, b + y, b - y, colour);
            Face(b - y, b + y, a + y, a - y, colour);
        }

        internal MeshRenderer Flush(Transform parent, string name, Material material, bool shadows = true)
        {
            var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            part.transform.SetParent(parent, false);
            var mesh=Take61(name);
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return renderer;
        }
        internal Mesh Take61(string name){
            var mesh = new Mesh { name = name };
            owned.Add(mesh);
            if (vertices.Count > 65535)
                mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetColors(colours);
            mesh.SetTriangles(indices, 0);
            mesh.UploadMeshData(true);
            vertices.Clear();
            normals.Clear();
            colours.Clear();
            indices.Clear();
            return mesh;
        }
    }
}
