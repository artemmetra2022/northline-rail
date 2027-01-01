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
        internal readonly Material Material,Cards;
        internal readonly Texture2D Atlas;
        // NF29 v2: three vertical cards at LOD1, two at LOD2 for each of five
        // trees. Store the authored shape, normal and padded UVs only once.
        readonly Vector4[] basis=new Vector4[25],rectangle=new Vector4[25];
        readonly int[,] trianglesByLod=new int[Species,Levels];
        internal readonly Vector3[,] Extents=new Vector3[Species,Levels];
        internal int TriangleCount(int species,int lod)=>trianglesByLod[species,lod];
        internal VegAsset()
        {
            var data=Resources.Load<TextAsset>("Flora29/Meshset");
            var atlas=Resources.Load<Texture2D>("Flora29/Atlas");
            var shader=Resources.Load<Shader>("Flora29/Veg");
            if(!data||!atlas||!shader||!shader.isSupported||atlas.width!=4096||atlas.height!=2048)
                throw new InvalidDataException("Licensed flora pack or atlas unavailable");
            Atlas=atlas;
            try
            {
                Material=new Material(shader){name="Flora29 · cutout atlas",enableInstancing=SystemInfo.supportsInstancing};
                Material.SetTexture("_MainTex",atlas);
                Cards=new Material(shader){name="Flora29 · stands",enableInstancing=false};
                Cards.SetTexture("_MainTex",atlas);
                Cards.EnableKeyword("NL_STAND74");
                using(var stream=new MemoryStream(data.bytes,false))
                using(var gzip=new GZipStream(stream,CompressionMode.Decompress))
                using(var r=new BinaryReader(gzip))
                {
                    if(r.ReadUInt32()!=0x3932464e||r.ReadUInt16()!=2||r.ReadUInt16()!=Species)
                        throw new InvalidDataException("NF29 header");
                    var cardHeight=Vector4.zero;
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
                        if(i<5&&l!=0){
                            int count=l==1?3:2;
                            if(nv!=count*4)throw new InvalidDataException("NF29 card count");
                            for(int q=0;q<count;q++){
                                int k=q*4,index=i*5+(l==1?0:3)+q;
                                var a=pos[k];var n=norm[k];var b=pos[k+2];
                                if(Mathf.Abs(a.x+b.x)+Mathf.Abs(a.z+b.z)+Mathf.Abs(n.y)>.0001f)
                                    throw new InvalidDataException("NF29 nonvertical card");
                                if(index==0)cardHeight=new Vector4(a.y,b.y,0,0);
                                if(a.y!=cardHeight.x||b.y!=cardHeight.y)throw new InvalidDataException("NF29 card height");
                                basis[index]=new Vector4(a.x,a.z,n.x,n.z);
                                rectangle[index]=new Vector4(uv[k].x,uv[k].y,uv[k+2].x,uv[k+2].y);
                            }
                        }
                        var mesh=new Mesh{name="Flora29 species "+i+" LOD "+l};
                        Meshes[i,l]=mesh;mesh.vertices=pos;mesh.normals=norm;mesh.uv=uv;mesh.colors32=colors;mesh.triangles=triangles;trianglesByLod[i,l]=ni/3;
                        mesh.RecalculateBounds();var bounds=mesh.bounds;bounds.Expand(new Vector3(.10f,.04f,.10f));mesh.bounds=bounds;
                        Extents[i,l]=new Vector3(Mathf.Max(Mathf.Abs(bounds.center.x)+bounds.size.x*.5f,Mathf.Abs(bounds.center.z)+bounds.size.z*.5f)*1.415f,bounds.center.y-bounds.size.y*.5f,bounds.center.y+bounds.size.y*.5f);
                        mesh.UploadMeshData(true);
                    }
                    Cards.SetVectorArray("_NLCardBasis74",basis);
                    Cards.SetVectorArray("_NLCardUv74",rectangle);
                    Cards.SetVector("_NLCardY74",cardHeight);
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
            if(Cards)UnityEngine.Object.Destroy(Cards);
        }
    }
}

