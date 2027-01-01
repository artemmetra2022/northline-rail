using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace RailSim {
    internal static class SignalAspect34 {internal static int Forward(int at,bool coast,bool red)=>0;}
    internal partial class RailWorld {
        class Light {internal void Set(int n){}}
        readonly List<(GameObject group,float centre,float range)> areas=new List<(GameObject,float,float)>();
        readonly List<(Light head,int at)> controlled=new List<(Light,int)>();
        readonly List<Mesh> meshes=new List<Mesh>();
        readonly HashSet<int> extraChunks=new HashSet<int>();
        bool lastRed,lastUltra,coast=true;
        float lastView=float.NegativeInfinity,lastCamera39=float.NaN,player74,focus;
        int stationStage67,drawRev39;
        float Focus39(float player)=>focus;
        static void Destroy(UnityEngine.Object o)=>UnityEngine.Object.Destroy(o);
        void StreamExtra(float s,bool ultra){}
        void Stream78(float s,bool ultra){}
        void Stream45(float s,bool ultra){}
        void StreamForest70(float s,bool ultra){}
        static void Recipe(SceneryMesh m)=>m.Triangle(Vector3.zero,Vector3.one,Vector3.right,default);
        void Init(){
            for(int d=-350;d<10850;d+=100)for(int j=0;j<3;j++){
                var node=new GameObject("strip");
                areas.Add((node,d+50,j==2?-1:50));
                var mesh=new Mesh();meshes.Add(mesh);
                node.AddComponent<MeshFilter>().sharedMesh=mesh;
                Remember61(node.AddComponent<MeshRenderer>(),d,j==1,Recipe);
            }
        }
        internal static void Replay(){
            var world=new RailWorld();world.Init();
            for(int i=0;i<500;i++)world.Frame(i,5400,5400,false,false);
            var begin=Stopwatch.GetTimestamp();
            Meter.reads=0;
            ulong hash=1;
            const int n=30000;
            for(int i=0;i<n;i++){
                float s=i<13200?5400+i/6f:i<26400?7600-(i-13200)/6f:7050;
                float camera=i<26400?s:s+((i-26400)%200-100)*10;
                world.Frame(i,s,camera,i>=13200&&i<26400,i>=26400);
                if(Meter.check){
                    foreach(var item in world.strips61){
                        uint q=(item.coarse?1u:0)|(item.absent?2u:0)|(item.spare?4u:0)|
                            (item.filter.peek?8u:0)|(item.filter.gameObject.activeSelf?16u:0);
                        hash=(hash^q)*1099511628211;
                    }
                    hash=(hash^(uint)world.rebuilt65^(uint)(world.reused65<<8))*1099511628211;
                }
            }
            double us=(Stopwatch.GetTimestamp()-begin)*(1e6/Stopwatch.Frequency)/n;
            Console.WriteLine(Meter.check?$"strip {hash:X}":$"strip n={n} sharedMeshReads={Meter.reads} meanUs={us:F3}");
        }
        void Frame(int i,float s,float camera,bool reverse,bool open){
            focus=camera;
            Follow61(s,186.95f,reverse,open);
            UpdateView(s,i<28000,false);
        }
    }
}
