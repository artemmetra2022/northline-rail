using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace RailSim
{
    // One renderer per existing 100-m land chunk; three prebuilt indexed meshes, shared lit corridor material.
    internal sealed class CoastDressing
    {
        internal readonly struct Rock
        {
            internal readonly int Model;
            internal readonly float D,X,Width,Height,Yaw,Shade;
            internal readonly Vector3 Base;
            internal Rock(int model,float d,float x,float width,float height,float yaw,float shade,Vector3 position)
            {Model=model;D=d;X=x;Width=width;Height=height;Yaw=yaw;Shade=shade;Base=position;}
        }
        sealed class Scan{internal Vector3[] Points,Normals;internal Color32[] Colours;internal int[] Indices;}
        sealed class Batch{internal int Start,Level=-1;internal Mesh[] Lod;internal MeshFilter Filter;internal MeshRenderer Renderer;}
        readonly List<Mesh> owned;readonly Material material;
        readonly List<Batch> batches=new List<Batch>();
        Scan[][] scan;bool haveMode,lastUltra;int lastPressure;
        static readonly string[] Names={"boulder_01","rock_07","coast_rocks_05"};
        internal CoastDressing(List<Mesh> ownedMeshes,Material corridor){owned=ownedMeshes;material=corridor;}
        static float Unit(System.Random r)=>(float)r.NextDouble();
        static float Range(System.Random r,float lo,float hi)=>Mathf.Lerp(lo,hi,Unit(r));
        static bool ShoreInterval(float d)=>(d>2292&&d<2742)||(d>4810&&d<5205)||(d>5470&&d<5940);
        // Locate wet/dry intersection on the actual triangulated terrain.
        internal static bool FindShore(RailRoute route,float d,out float edge)
        {
            edge=0;if(!ShoreInterval(d))return false;
            float prior=Countryside.Surface(route,12,d).y-Countryside.Waterline(route,12,d).y;
            for(float x=13;x<=116;x+=1)
            {
                float v=Countryside.Surface(route,x,d).y-Countryside.Waterline(route,x,d).y;
                if(prior>=0&&v<0){edge=x-1+prior/(prior-v);return true;}
                prior=v;
            }
            return false;
        }
        internal static List<Rock> Plan(RailRoute route,int start)
        {
            var result=new List<Rock>(32);
            if(start+100<2292||start>5940||(start>2742&&start+100<4810))return result;
            var rng=new System.Random(unchecked(start*923+29107));
            void Place(int model,float d,float x,float width,float height,float yaw,bool shore)
            {
                float radius=width*.72f;
                if(!ShoreInterval(d-radius)||!ShoreInterval(d+radius)||d<start+radius||d>start+100-radius)return;
                x=Mathf.Max(x,13.4f+radius);
                if(x+radius>115||(!shore&&x>62))return;
                Vector3 p=Countryside.Surface(route,x,d);float y=p.y;float r=width*.24f;
                float low=Mathf.Min(Mathf.Min(Countryside.Surface(route,x-r,d).y,Countryside.Surface(route,x+r,d).y),
                    Mathf.Min(Countryside.Surface(route,x,d-r).y,Countryside.Surface(route,x,d+r).y));
                p.y=Mathf.Max(low,y-height*.24f)-Mathf.Min(.2f,height*.09f);
                result.Add(new Rock(model,d,x,width,height,yaw,Range(rng,.83f,1.15f),p));
            }
            // Broken shelves and irregular high blocks; clear inter-cluster gaps show original waterline.
            for(int j=0;j<3;j++)
            {
                float d=start+12+j*32+Range(rng,-4,4);
                if(!FindShore(route,d,out float edge))continue;
                float phase=Range(rng,-30,30);float width=Range(rng,5.6f,9.3f);
                Place(2,d,edge+Range(rng,-1,2.1f),width,width*Range(rng,.8f,1.20f),phase,true);
                float bd=d+Range(rng,-6,6),br=Range(rng,3.8f,6.1f);
                Place(0,bd,edge+Range(rng,-4,1.8f),br,br*Range(rng,.85f,1.35f),Range(rng,-180,180),true);
                for(int n=0;n<3;n++)
                {
                    float cd=d+Range(rng,-9,9),cx=edge+Range(rng,-3.6f,7.2f),size=Range(rng,.9f,3.3f);
                    Place(n==0?0:1,cd,cx,size,size*Range(rng,.62f,1.15f),Range(rng,-180,180),true);
                }
                if(j!=1){float size=Range(rng,1.8f,3.2f);Place(1,d+Range(rng,-6,6),edge-Range(rng,3,7),size,size*.7f,Range(rng,-180,180),false);}
            }
            // Sparse offshore skerries anchored to the bottom, not suspended at nominal sea level.
            float od=start+50+Range(rng,-9,9);
            if(FindShore(route,od,out float oe)&&Unit(rng)>.38f)
            {
                float ow=Range(rng,5.5f,8.5f);
                Place(0,od,oe+Range(rng,13,22),ow,ow*Range(rng,.86f,1.15f),Range(rng,-160,160),true);
            }
            return result;
        }
        void Load()
        {
            if(scan!=null)return;scan=new Scan[Names.Length][];
            for(int model=0;model<Names.Length;model++)
            {
                var asset=Resources.Load<TextAsset>("Shore29/"+Names[model]);
                if(asset==null)throw new InvalidDataException("Shore scan missing: "+Names[model]);
                using(var reader=new BinaryReader(new MemoryStream(asset.bytes,false)))
                {
                    if(reader.ReadUInt32()!=0x31524853)throw new InvalidDataException("Invalid shoreline mesh header");
                    scan[model]=new Scan[3];
                    for(int lod=0;lod<3;lod++)
                    {
                        int nv=reader.ReadInt32(),ni=reader.ReadInt32();
                        if(nv<3||nv>10000||ni<3||ni>60000||ni%3!=0)throw new InvalidDataException("Invalid shoreline mesh size");
                        Scan s=new Scan{Points=new Vector3[nv],Normals=new Vector3[nv],Colours=new Color32[nv],Indices=new int[ni]};
                        for(int i=0;i<nv;i++)
                        {
                            s.Points[i]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                            s.Normals[i]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                            s.Colours[i]=new Color32(reader.ReadByte(),reader.ReadByte(),reader.ReadByte(),reader.ReadByte());
                        }
                        for(int i=0;i<ni;i++){int index=reader.ReadInt32();if(index<0||index>=nv)throw new InvalidDataException("Invalid shoreline mesh index");s.Indices[i]=index;}
                        scan[model][lod]=s;
                    }
                    if(reader.BaseStream.Position!=reader.BaseStream.Length)throw new InvalidDataException("Unexpected shoreline mesh data");
                }
            }
        }
        Mesh Combine(List<Rock> rocks,RailRoute route,int start,int lod)
        {
            int nv=0,ni=0;
            foreach(var r in rocks){var s=scan[r.Model][lod];nv+=s.Points.Length;ni+=s.Indices.Length;}
            var verts=new List<Vector3>(nv);var normals=new List<Vector3>(nv);var colours=new List<Color32>(nv);var indices=new List<int>(ni);
            foreach(var r in rocks)
            {
                var s=scan[r.Model][lod];int offset=verts.Count;
                var forward=route.At(r.D).Rotation*Vector3.forward;forward.y=0;forward=forward.normalized;
                var right=Vector3.Cross(Vector3.up,forward);
                float rad=r.Yaw*Mathf.PI/180,cs=Mathf.Cos(rad),sn=Mathf.Sin(rad);
                var a=right*cs-forward*sn;var b=right*sn+forward*cs;
                float water=Countryside.Waterline(route,r.X,r.D).y;
                for(int i=0;i<s.Points.Length;i++)
                {
                    Vector3 p=s.Points[i],n=s.Normals[i];
                    var world=r.Base+a*(p.x*r.Width)+b*(p.z*r.Width)+Vector3.up*(p.y*r.Height);
                    verts.Add(world);
                    normals.Add((a*(n.x/r.Width)+b*(n.z/r.Width)+Vector3.up*(n.y/r.Height)).normalized);
                    var c=s.Colours[i];
                    float wet=Mathf.Lerp(.70f,1,Mathf.Clamp01((world.y-water+.03f)/.85f));
                    float shade=r.Shade*wet;
                    colours.Add(new Color32((byte)Mathf.Clamp(c.r*shade,0,255),(byte)Mathf.Clamp(c.g*shade,0,255),(byte)Mathf.Clamp(c.b*shade,0,255),50));
                }
                foreach(int i in s.Indices)indices.Add(offset+i);
            }
            var mesh=new Mesh{name="Shore "+start+" LOD"+lod};
            if(nv>65535)mesh.indexFormat=IndexFormat.UInt32;
            mesh.SetVertices(verts);mesh.SetNormals(normals);mesh.SetColors(colours);mesh.SetTriangles(indices,0);mesh.UploadMeshData(true);
            owned.Add(mesh);return mesh;
        }
        internal void Build(Transform parent,RailRoute route,int start)
        {
            var rocks=Plan(route,start);if(rocks.Count==0)return;
            Load();var g=new GameObject("Scanned tide shelves and glacial boulders",typeof(MeshFilter),typeof(MeshRenderer));
            g.transform.SetParent(parent,false);
            var batch=new Batch{Start=start,Lod=new Mesh[3],Filter=g.GetComponent<MeshFilter>(),Renderer=g.GetComponent<MeshRenderer>()};
            for(int i=0;i<3;i++)batch.Lod[i]=Combine(rocks,route,start,i);
            batch.Renderer.sharedMaterial=material;Set(batch,2);batches.Add(batch);
        }
        static void Set(Batch batch,int level)
        {
            if(batch.Level==level)return;
            batch.Level=level;batch.Filter.sharedMesh=batch.Lod[level];batch.Renderer.shadowCastingMode=level==0?ShadowCastingMode.On:ShadowCastingMode.Off;
        }
        internal static int Level(float distance,bool ultra,int pressure,int current=-1)
        {
            float near=ultra?165:100,mid=ultra?500:300;
            if(pressure>=1){near*=.76f;mid*=.82f;}if(pressure>=2){near*=.55f;mid*=.65f;}
            float a=near,b=mid;
            if(current==0)a+=12;else if(current>=1)a-=12;
            if(current<=1&&current>=0)b+=24;else if(current==2)b-=24;
            return distance<=a?0:distance<=b?1:2;
        }
        float checkedAt, nextCheck;
        int checkedCount;
        internal void Update(float metres,bool ultra,int pressure=0,RearWindow61 rear=null)
        {
            bool changed=!haveMode||lastUltra!=ultra||lastPressure!=pressure;
            float now=Time.unscaledTime;
            if(!changed && checkedCount==batches.Count && Mathf.Abs(metres-checkedAt)<3f && now<nextCheck)return;
            checkedAt=metres;checkedCount=batches.Count;nextCheck=now+.1f;
            foreach(var batch in batches)if(rear==null||rear.Behind(batch.Start+50)<550)Set(batch,Level(Mathf.Abs(metres-(batch.Start+50)),ultra,pressure,changed?-1:batch.Level));
            haveMode=true;lastUltra=ultra;lastPressure=pressure;
        }
        internal void Dispose(){batches.Clear();scan=null;}
    }
}
