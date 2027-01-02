using System;
using System.IO;
using System.Collections.Generic;
using System.IO.Compression;
using UnityEngine;
namespace RailSim
{
    // Bounded, immutable mesh resources. Mesh templates are shared by instances.
    internal sealed class VegAsset : IDisposable
    {
        internal const int Species=8, Levels=3;
        internal readonly Mesh[,] Meshes=new Mesh[Species,Levels];
        internal readonly Material Material,Cards;
        internal readonly Texture2D Atlas,Crowns81;
        // A/B and unsupported-shader fallback keep NF29 intact. One compact set of crown projections.
        internal readonly Material Timber81, Crown81;
        internal readonly Mesh[] Models81=new Mesh[5];
        internal bool Available81=>Timber81&&Crowns81&&Crown81&&Models81[0]&&Models81[1]&&Models81[2]&&Models81[3]&&Models81[4];
        // Last 11% of the full 3D range is shared with the stand. Per-pixel
        // coverage is complementary; CPU thresholds remain the original ones.
        internal void Frame81(Vector3 eye,float near,float mid,float range,Vector4 tail,bool detail){
            var lens=new Vector4(eye.x,eye.y,eye.z,range);
            var lod=new Vector4(detail?near*near:0,mid*mid,near*.89f,1f/(near*.11f));
            Crown81.SetVector("_NLTreeEye74",lens);
            Crown81.SetVector("_NLTreeRear74",tail);
            Crown81.SetVector("_NLTreeLod74",lod);
            Timber81.SetVector("_NLTreeEye74",lens);
            Timber81.SetVector("_NLTreeLod74",lod);
        }
        // NF29 v2: three vertical cards at LOD1, two at LOD2 for each of five
        // trees. Store the authored shape, normal and padded UVs only once.
        readonly Vector4[] basis=new Vector4[25],rectangle=new Vector4[25];
        readonly int[,] trianglesByLod=new int[Species,Levels];
        internal readonly Vector3[,] Extents=new Vector3[Species,Levels];
        internal int TriangleCount(int species,int lod)=>trianglesByLod[species,lod];
        internal static void Layers81(List<Vector3> roots,List<Vector3> axes,List<Vector2> ids,
            List<int> triangles,Vector3 root,Vector3 axis,int species,float distance){
            for(int q=0;q<3;q++){
                int start=roots.Count;
                for(int i=0;i<4;i++){
                    roots.Add(root);axes.Add(axis);
                    ids.Add(new Vector2(12*species+4*q+i,distance));
                }
                triangles.Add(start);triangles.Add(start+1);triangles.Add(start+2);
                triangles.Add(start);triangles.Add(start+2);triangles.Add(start+3);
            }
        }
        // Leaf cards are quads, but the four corners are permuted in the
        // source. In winter each becomes a tapering twig anchored to its own
        // branch. Use a second POSITION channel so indices, draw count and
        // uploaded summer detail remain unchanged. No work on season switches.
        static List<Vector3> Twigs81(Vector3[] pos,Color32[] layer,Vector2[] uv){
            var bare=new List<Vector3>(pos);
            int start=0;
            while(start<pos.Length&&layer[start].a==19)start++;
            if(start==0||start==pos.Length||(pos.Length-start)%4!=0)
                throw new InvalidDataException("NF29 birch branches");
            var tips=new Vector3[(pos.Length-start)/4];
            for(int k=start;k<pos.Length;k+=4){
                var tip=Vector3.zero;
                for(int i=k;i<k+4;i++)tip+=pos[i]*.25f;
                int count=(k-start)/4;
                // Keep part of the original leafy silhouette at each tip.
                tip=Vector3.Lerp(tip,pos[k+count%4],.48f);
                tips[count]=tip;
                var anchor=pos[0];
                float best=float.MaxValue;
                // One in four of the original bark ring's vertices is enough
                // for this short twig. Include the branch terminus as well.
                for(int i=start-1;i>=0;i-=4){
                    var d=pos[i]-tip;
                    float sq=d.sqrMagnitude;
                    if(sq<best){best=sq;anchor=pos[i];}
                }
                // Fork into a neighbouring twig, avoiding radial fans.
                if(count%3!=0)for(int j=Math.Max(0,count-32);j<count;j++){
                    var d=tips[j]-tip;
                    float sq=d.sqrMagnitude;
                    if(sq<best&&sq>.00008f){best=sq;anchor=tips[j];}
                }
                var axis=tip-anchor;
                var cross=Vector3.Cross(axis,count%2==0?Vector3.right:Vector3.forward);
                if(cross.sqrMagnitude<.0000001f)cross=Vector3.Cross(axis,Vector3.up);
                cross=cross.normalized;
                for(int i=k;i<k+4;i++){
                    if(layer[i].a!=20)throw new InvalidDataException("NF29 birch quad");
                    bool end=uv[i].y<.5f;
                    bare[i]=(end?tip:anchor)+cross*((end?.00058f:.00155f)*(uv[i].x<.5f?-1:1));
                }
            }
            return bare;
        }
        internal VegAsset()
        {
            var data=Resources.Load<TextAsset>("Flora29/Meshset");
            var atlas=Resources.Load<Texture2D>("Flora29/Atlas");
            var shader=Resources.Load<Shader>("Flora29/Veg");
            var timber=Resources.Load<Shader>("Flora29/Timber81");
            Crowns81=Resources.Load<Texture2D>("Flora29/Crowns81");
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
                if(timber&&timber.isSupported){
                    Timber81=new Material(timber){name="Лес • стволы и ветви",enableInstancing=SystemInfo.supportsInstancing};
                    Crown81=new Material(timber){name="Лес • ярусные кроны",enableInstancing=false};
                    Timber81.SetTexture("_MainTex",atlas);
                    Crown81.SetTexture("_MainTex",Crowns81);
                    Crown81.EnableKeyword("NL_STAND74");
                }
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
                        bool model=i<5&&l==0&&Timber81;
                        var bark=model?new Vector2[nv]:null;
                        var layers=model?new Color32[nv]:null;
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
                            // Preserve unwrapped coordinates through interpolation. The bark
                            // crosses several repeats per triangle; frac at vertices stretched it.
                            if(model){
                                bark[v]=uv[v];
                                var c=colors[v];
                                layers[v]=new Color32(c.r,c.g,c.b,(byte)cell);
                            }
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
                        if(model){
                            var detail=Models81[i]=new Mesh{name=mesh.name+" · крона 0"};
                            detail.vertices=pos;detail.normals=norm;detail.uv=bark;
                            detail.colors32=layers;detail.triangles=triangles;detail.bounds=bounds;
                            if(i>=3)detail.SetUVs(1,Twigs81(pos,layers,bark));
                            detail.UploadMeshData(true);
                        }
                        mesh.UploadMeshData(true);
                    }
                    Cards.SetVectorArray("_NLCardBasis74",basis);
                    Cards.SetVectorArray("_NLCardUv74",rectangle);
                    Cards.SetVector("_NLCardY74",cardHeight);
                    if(Crown81){
                        Crown81.SetVectorArray("_NLCardBasis74",basis);
                        Crown81.SetVector("_NLCardY74",cardHeight);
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
            foreach(var m in Models81)if(m)UnityEngine.Object.Destroy(m);
            if(Timber81)UnityEngine.Object.Destroy(Timber81);
            if(Crown81)UnityEngine.Object.Destroy(Crown81);
            if(Material)UnityEngine.Object.Destroy(Material);
            if(Cards)UnityEngine.Object.Destroy(Cards);
        }
    }
}

