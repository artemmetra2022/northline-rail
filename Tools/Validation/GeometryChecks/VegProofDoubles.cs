using System;
using System.Collections.Generic;
using System.IO;
namespace UnityEngine
{
    // Geometry harness: record real RenderMeshInstanced submissions, not an independent vegetation generator.
    public static class SystemInfo{public static bool supportsInstancing=true;}
    public struct Matrix4x4
    {
        public float m00,m01,m02,m03,m10,m11,m12,m13,m20,m21,m22,m23,m30,m31,m32,m33;
        public static Matrix4x4 TRS(Vector3 p,Quaternion q,Vector3 s)
        {
            var a=q*Vector3.right*s.x;var b=q*Vector3.up*s.y;var c=q*Vector3.forward*s.z;
            return new Matrix4x4{m00=a.x,m01=b.x,m02=c.x,m03=p.x,m10=a.y,m11=b.y,m12=c.y,m13=p.y,m20=a.z,m21=b.z,m22=c.z,m23=p.z,m33=1};
        }
        public Vector3 MultiplyPoint3x4(Vector3 p)=>new Vector3(m00*p.x+m01*p.y+m02*p.z+m03,m10*p.x+m11*p.y+m12*p.z+m13,m20*p.x+m21*p.y+m22*p.z+m23);
        internal void Write(BinaryWriter f){f.Write(m00);f.Write(m01);f.Write(m02);f.Write(m03);f.Write(m10);f.Write(m11);f.Write(m12);f.Write(m13);f.Write(m20);f.Write(m21);f.Write(m22);f.Write(m23);f.Write(m30);f.Write(m31);f.Write(m32);f.Write(m33);}
    }
    public struct RenderParams
    {
        public Material material;public Bounds worldBounds;public int layer;public Rendering.ShadowCastingMode shadowCastingMode;public bool receiveShadows;public Rendering.LightProbeUsage lightProbeUsage;
        public RenderParams(Material m){material=m;worldBounds=default;layer=0;shadowCastingMode=Rendering.ShadowCastingMode.Off;receiveShadows=false;lightProbeUsage=Rendering.LightProbeUsage.Off;}
    }
    public static class Graphics
    {
        public static void RenderMeshInstanced(RenderParams rp,Mesh mesh,int submesh,List<Matrix4x4> matrices)
        {
            SceneryInstances29.Capture(rp,mesh,submesh,matrices);
        }
    }
    public static class SceneryInstances29
    {
        public sealed class Draw
        {
            public RenderParams Params;public Mesh Mesh;public int Submesh;public Matrix4x4[] Matrices;
        }
        public static readonly List<Draw> Submitted=new List<Draw>();
        public static void Reset()=>Submitted.Clear();
        internal static void Capture(RenderParams rp,Mesh mesh,int submesh,List<Matrix4x4> matrices)
        {Submitted.Add(new Draw{Params=rp,Mesh=mesh,Submesh=submesh,Matrices=matrices.ToArray()});}
        public static void Write(BinaryWriter f)
        {
            f.Write(Submitted.Count);
            foreach(var d in Submitted)
            {
                var m=d.Mesh;f.Write(d.Params.material.shader.name);f.Write(d.Params.material.mainTexture.name);f.Write(d.Params.shadowCastingMode==Rendering.ShadowCastingMode.On?1:0);
                f.Write(m.vertices.Length);f.Write(m.triangles.Length);
                for(int i=0;i<m.vertices.Length;i++)
                {
                    var p=m.vertices[i];var n=m.normals[i];var c=m.colors32[i];var uv=m.uv[i];
                    // Preserve the original dump format for the independent atlas renderer.
                    float x=uv.x*8f,y=(1f-uv.y)*8f;
                    var tile=new Vector2((int)x+8*(int)y,0);
                    uv=new Vector2(System.Math.Max(0f,(x-(int)x-.003f)/.994f),System.Math.Max(0f,(y-(int)y-.003f)/.994f));
                    f.Write(p.x);f.Write(p.y);f.Write(p.z);f.Write(n.x);f.Write(n.y);f.Write(n.z);f.Write(c.r);f.Write(c.g);f.Write(c.b);f.Write(c.a);f.Write(uv.x);f.Write(uv.y);f.Write(tile.x);f.Write(tile.y);
                }
                foreach(int i in m.triangles)f.Write(i);
                f.Write(d.Matrices.Length);foreach(var matrix in d.Matrices)matrix.Write(f);
            }
        }
    }
}
namespace UnityEngine.Rendering{public enum LightProbeUsage{Off}}

