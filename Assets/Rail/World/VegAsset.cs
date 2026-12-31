using System;
using System.IO;
using System.IO.Compression;
using UnityEngine;
namespace RailSim
{
    // Bounded, immutable mesh resources. One atlas; mesh templates are shared by instances.
    internal sealed class VegAsset : IDisposable
    {
        internal const int Species=8, Levels=3;
        internal readonly Mesh[,] Meshes=new Mesh[Species,Levels];
        internal readonly Material Material;
        readonly int[,] trianglesByLod=new int[Species,Levels];
        internal readonly Vector3[,] Extents=new Vector3[Species,Levels];
        internal int TriangleCount(int species,int lod)=>trianglesByLod[species,lod];
        internal VegAsset()
        {
            var data=Resources.Load<TextAsset>("Flora29/Meshset");
            var atlas=Resources.Load<Texture2D>("Flora29/Atlas");
            var shader=Resources.Load<Shader>("Flora29/Veg");
            if(!data||!atlas||!shader||!shader.isSupported||atlas.width!=4096||atlas.height!=2048||!SystemInfo.supportsInstancing)
                throw new InvalidDataException("Licensed flora pack, atlas or instancing unavailable");
            Material=new Material(shader){name="Flora29 · cutout atlas",enableInstancing=true};
            Material.SetTexture("_MainTex",atlas);
            try
            {
                using(var stream=new MemoryStream(data.bytes,false))
                using(var gzip=new GZipStream(stream,CompressionMode.Decompress))
                using(var r=new BinaryReader(gzip))
                {
                    if(r.ReadUInt32()!=0x3932464e||r.ReadUInt16()!=2||r.ReadUInt16()!=Species)
                        throw new InvalidDataException("NF29 header");
                    for(int i=0;i<Species;i++)
                    for(int l=0;l<Levels;l++)
                    {
                        var nv=r.ReadInt32();var ni=r.ReadInt32();
                        if(nv<4||nv>10000||ni<6||ni>30000||ni%3!=0||(l==1&&ni!=18)||(l==2&&ni!=12))
                            throw new InvalidDataException("NF29 dimensions");
                        var pos=new Vector3[nv];var norm=new Vector3[nv];var uv=new Vector2[nv];
                        var colors=new Color32[nv];
                        float bottom=float.MaxValue,top=float.MinValue;
                        for(int v=0;v<nv;v++)
                        {
                            pos[v]=new Vector3(F(r),F(r),F(r));norm[v]=new Vector3(F(r),F(r),F(r));
                            uv[v]=new Vector2(F(r),F(r));var tile=new Vector2(F(r),F(r));
                            colors[v]=new Color32(B(F(r)),B(F(r)),B(F(r)),(byte)(i<3?0:255)); // alpha marks deciduous foliage and ground cover at every LOD
                            if(Mathf.Abs(pos[v].x)>2||Mathf.Abs(pos[v].z)>2||pos[v].y<-.03f||pos[v].y>1.03f||
                                tile.x<0||tile.x>63||tile.y<0||tile.y>1||norm[v].sqrMagnitude<.1f)
                                throw new InvalidDataException("NF29 vertex");
                            // Resolve the padded 8x8 atlas once for both forward and shadow passes.
                            int cell=(int)(tile.x+.5f);
                            float u=(uv[v].x-(float)Math.Floor(uv[v].x))*.994f+.003f;
                            float w=(uv[v].y-(float)Math.Floor(uv[v].y))*.994f+.003f;
                            uv[v]=new Vector2(((cell&7)+u)*.125f,1f-((cell>>3)+w)*.125f);
                            bottom=Mathf.Min(bottom,pos[v].y);top=Mathf.Max(top,pos[v].y);
                        }
                        if(bottom>.01f||top<.98f)throw new InvalidDataException("NF29 root/height");
                        var triangles=new int[ni];for(int t=0;t<ni;t++){triangles[t]=r.ReadUInt16();if(triangles[t]>=nv)throw new InvalidDataException("NF29 index");}
                        var mesh=new Mesh{name="Flora29 species "+i+" LOD "+l};
                        Meshes[i,l]=mesh;mesh.vertices=pos;mesh.normals=norm;mesh.uv=uv;mesh.colors32=colors;mesh.triangles=triangles;trianglesByLod[i,l]=ni/3;
                        mesh.RecalculateBounds();var bounds=mesh.bounds;bounds.Expand(new Vector3(.10f,.04f,.10f));mesh.bounds=bounds;
                        Extents[i,l]=new Vector3(Mathf.Max(Mathf.Abs(bounds.center.x)+bounds.size.x*.5f,Mathf.Abs(bounds.center.z)+bounds.size.z*.5f)*1.415f,bounds.center.y-bounds.size.y*.5f,bounds.center.y+bounds.size.y*.5f);
                        mesh.UploadMeshData(true);
                    }
                    if(gzip.ReadByte()!=-1)throw new InvalidDataException("NF29 trailing data");
                }
            }
            catch{Dispose();throw;}
        }
        static byte B(float value)=>(byte)Mathf.RoundToInt(Mathf.Clamp01(value)*255);
        static float F(BinaryReader r)
        {
            float n=r.ReadSingle();if(float.IsNaN(n)||float.IsInfinity(n))throw new InvalidDataException("NF29 nonfinite");
            return n;
        }
        public void Dispose()
        {
            foreach(var m in Meshes)if(m)UnityEngine.Object.Destroy(m);
            if(Material)UnityEngine.Object.Destroy(Material);
        }
    }
}

