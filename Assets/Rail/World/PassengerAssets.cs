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
            foreach(var levels in Clips)if(levels!=null)foreach(var m in levels)UnityEngine.Object.Destroy(m);
            UnityEngine.Object.Destroy(Skin);
        }
    }
}
