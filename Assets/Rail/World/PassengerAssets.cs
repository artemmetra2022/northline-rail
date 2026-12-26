using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;
namespace RailSim
{
    // Baked idle/walk streams are shared by all characters of a given appearance.
    // Unity copies them to GPU storage; no Animator/rig/IK updates run per person.
    internal sealed class PassengerAssets
    {
        internal readonly Material Skin;
        internal readonly Mesh[][] Clips=new Mesh[2][];
        internal readonly int[] Idle=new int[2],Walk=new int[2];
        internal int TriangleCount(int lod)=>triangles[lod];
        readonly int[] triangles=new int[2];
        readonly bool donor39;readonly int donorId39;
        static byte[] soleSamples39;
        static float Millimetres39(int at){return (short)(soleSamples39[at]|(soleSamples39[at+1]<<8))*.0001f;}
        float Sole39(float phase,float gait,int lod){
            float g=Mathf.Clamp01(gait)*4f;int g0=Mathf.Min(3,(int)g);
            float v=Mathf.Repeat(phase,1f)*64f;int k=(int)v&63;
            int a=(((lod*20+donorId39)*5+g0)*64+k)*2,b=a+(((k+1)&63)-k)*2;
            return Mathf.Lerp(Mathf.Lerp(Millimetres39(a),Millimetres39(b),v-(int)v),
                Mathf.Lerp(Millimetres39(a+128),Millimetres39(b+128),v-(int)v),g-g0);
        }
        internal PassengerAssets(int id,Shader shader)
        {
            donor39=true;donorId39=id;
            if(soleSamples39==null){var asset=Resources.Load<TextAsset>("Environment39/Soles39");if(!asset||asset.bytes.Length!=25600)throw new InvalidDataException("Crowd39 sole map");soleSamples39=asset.bytes;}
            var near=Resources.Load<StockModel>("Environment39/Crowd39Near");
            var far=Resources.Load<StockModel>("Environment39/Crowd39Far");
            if(id<0||id>=20||!near||!far||near.Parts.Length!=20||far.Parts.Length!=20)throw new InvalidDataException("Crowd39 inventory");
            string expected="NPC"+(id+1).ToString("00");Skin=new Material(shader){name="Пассажир "+(id+1)};
            var tex=Resources.Load<Texture2D>("Environment39/CrowdAtlas"+(id/4));if(!tex)throw new InvalidDataException("Crowd39 atlas");
            Skin.SetTexture("_MainTex",tex);int cell=id%4;
            Skin.SetVector("_Tile39",new Vector4(488f/1024,488f/1024,((cell%2)*512+12)/1024f,((1-cell/2)*512+12)/1024f));
            float[] shoulder={1.405f,1.387f,1.404f,1.413f,1.441f,1.436f,1.446f,1.424f,1.320f,1.292f,1.286f,1.280f,1.290f,1.387f,1.317f,1.371f,1.359f,1.332f,1.366f,1.344f};
            Skin.SetVector("_Shoulder39",new Vector4(.167f,shoulder[id],0,0));
            for(int l=0;l<2;l++){
                var m=(l==0?near:far).Parts[id].Mesh;if(!m||m.name!=expected)throw new InvalidDataException("Crowd39 order");
                Idle[l]=Walk[l]=1;triangles[l]=(int)(m.GetIndexCount(0)/3);Clips[l]=new[]{m,m};
            }
        }
        internal void Pose39(MaterialPropertyBlock b,float phase,bool walking,float strength,int lod){
            if(donor39)b.SetVector("_Anim39",new Vector4(phase,walking?1:0,Sole39(phase,walking?strength:0,lod),0));}
        internal PassengerAssets(string name,Shader shader)
        {
            var raw=Resources.Load<TextAsset>("People/"+name+"Poses");var atlas=Resources.Load<Texture2D>("People/"+name);
            if(!raw||!atlas)throw new InvalidDataException("Missing licensed passenger asset "+name);
            Skin=new Material(shader){name="Passenger "+name};Skin.SetTexture("_MainTex",atlas);
            Read(raw.bytes,name);
        }
        void Read(byte[] data,string label)
        {
            using(var s=new MemoryStream(data,false))using(var gz=new GZipStream(s,CompressionMode.Decompress))
            using(var r=new BinaryReader(gz))
            {
                if(r.ReadUInt32()!=0x35504c4e || r.ReadUInt16()!=1 || r.ReadUInt16()!=2)throw new InvalidDataException("NLP5 header");
                for(int l=0;l<2;l++)
                {
                    int nv=r.ReadUInt16(),ni=r.ReadUInt16(),idle=r.ReadByte(),walk=r.ReadByte(),count=idle+walk;
                    if(nv<16 || nv>3000 || ni%3!=0 || ni<3 || ni>(l==0?5500:1350) || idle!=(l==0?6:2)||walk!=(l==0?16:4))throw new InvalidDataException("NLP5 dimensions");
                    Idle[l]=idle;Walk[l]=walk;triangles[l]=ni/3;
                    var uv=new Vector2[nv];for(int i=0;i<nv;i++)uv[i]=new Vector2(r.ReadUInt16()/65535f,r.ReadUInt16()/65535f);
                    var tri=new int[ni];for(int i=0;i<ni;i++){tri[i]=r.ReadUInt16();if(tri[i]>=nv)throw new InvalidDataException("NLP5 index");}
                    var p=new Vector3[count][];var n=new Vector3[count][];
                    for(int f=0;f<count;f++)
                    {
                        p[f]=new Vector3[nv];n[f]=new Vector3[nv];
                        for(int i=0;i<nv;i++)p[f][i]=new Vector3(r.ReadInt16()*.0001f,r.ReadInt16()*.0001f,r.ReadInt16()*.0001f);
                        for(int i=0;i<nv;i++)n[f][i]=new Vector3(r.ReadSByte()/127f,r.ReadSByte()/127f,r.ReadSByte()/127f);
                    }
                    Clips[l]=new Mesh[count];var delta=new List<Vector3>(nv);var rest=new List<Vector3>(nv);
                    for(int f=0;f<count;f++)
                    {
                        int next=f==idle-1?0:f==count-1?idle:f+1;delta.Clear();rest.Clear();
                        for(int i=0;i<nv;i++){delta.Add(p[next][i]-p[f][i]);rest.Add(p[0][i]-p[f][i]);}
                        var m=new Mesh{name=label+" "+l+":"+f};m.vertices=p[f];m.normals=n[f];m.uv=uv;m.triangles=tri;
                        m.SetUVs(1,delta);m.SetUVs(2,rest);
                        // Conservative bound covers both interpolated poses and the idle blend.
                        m.bounds=new Bounds(new Vector3(0,.92f,.075f),new Vector3(1.05f,2.0f,1.48f));
                        m.UploadMeshData(true);Clips[l][f]=m;
                    }
                }
                if(gz.ReadByte()!=-1)throw new InvalidDataException("NLP5 trailing bytes");
            }
        }
        internal void Dispose()
        {
            if(!donor39)foreach(var levels in Clips)if(levels!=null)foreach(var m in levels)UnityEngine.Object.Destroy(m);
            UnityEngine.Object.Destroy(Skin);
        }
    }
}
