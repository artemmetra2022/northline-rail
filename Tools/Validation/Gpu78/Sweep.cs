// Actual RailWorld streaming decisions, tracks, terrain lattice, lining, meadow and station model geometry.
// Exclude unrelated scenery, station dressing, cab, moving objects and lighting.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
namespace RailSim {
    internal static class ForestData70 {internal static bool Available=>true;}
    internal static class SignalAspect34 {internal static int Forward(int at,bool coast,bool red)=>0;}
    internal static class CapeTerminal {internal const int Start=5200,End=5450;}
    public sealed partial class RailWorld {
        class Light {internal void Set(int n){}}
        readonly List<(GameObject group,float centre,float range)> areas=new();
        readonly List<(Light head,int at)> controlled=new();
        readonly List<Mesh> meshes=new();
        readonly HashSet<int> extraChunks=new();
        bool lastRed,lastUltra,coast=true;
        float lastView=float.NegativeInfinity,lastCamera39=float.NaN,player74,focus;
        int stationStage67,drawRev39,extension70;
        float Focus39(float player)=>focus;
        static void Destroy(UnityEngine.Object o)=>UnityEngine.Object.Destroy(o);
        void StreamExtra(float s,bool ultra){}
        void Stream78(float s,bool ultra){}
        void StreamForest70(float s,bool ultra){}
        Transform transform=new GameObject("world").transform,buildParent,forest70;
        RailRoute route=new RailRoute{Terrain45=true};
        GameObject stoneBuffer70;
        SceneryMesh extraBuilder;
        Material corridor=new Material();
        object fork69,grove69,spur69;
        const int ForkApproach69=5614, BranchReturn69=5878;
        object Protect69(params object[] o)=>new object();
        const bool surfaceReady=true,ReplacementForest=true;
        void FitBoard39(params object[] data){}
        object Label(params object[] data)=>null;
        class Station {internal bool ready;internal GameObject root;}
        Station[] stations67={new Station(),new Station()};
        void PrepareStation67(bool spur,bool immediate){
            var st=stations67[spur?1:0];
            if(st.ready)return;
            var key=spur?"Kamenka45":"Grove45";
            var pose=spur?spur45.At(Junction45.Kamenka-80):grove45.At(Junction45.GroveCentre);
            var data=Decode67(Resources.Load<TextAsset>(key).bytes,key);
            var mesh=new Mesh{vertices=data.points,triangles=data.triangles};
            mesh.RecalculateBounds();
            var b=mesh.bounds;
            var box=new Bounds(pose.Position+pose.Rotation*b.center,Vector3.zero);
            for(int i=0;i<8;i++){
                var e=b.extents;
                box.Encapsulate(pose.Position+pose.Rotation*(b.center+new Vector3((i&1)==0?e.x:-e.x,(i&2)==0?e.y:-e.y,(i&4)==0?e.z:-e.z)));
            }
            mesh.bounds=box;
            st.root=new GameObject(key,typeof(MeshFilter),typeof(MeshRenderer));
            st.root.transform.SetParent(network45,false);
            st.root.SetActive(false);
            st.root.GetComponent<MeshFilter>().sharedMesh=mesh;
            st.root.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;
            st.ready=true;
        }
        static readonly Plane[] planes=new Plane[6];
        static void Frustum(Vector3 eye,Quaternion pose,float fov,float aspect){
            var f=pose*Vector3.forward;var r=pose*Vector3.right;var up=pose*Vector3.up;
            float y=Mathf.Tan(fov*Mathf.Deg2Rad*.5f),x=y*aspect;
            for(int i=0;i<6;i++){
                var n=i==0?f:i==1?-f:(f*(i<4?x:y)+(i<4?r:up)*(i%2==0?1:-1)).normalized;
                planes[i]=new Plane{normal=n,d=-Vector3.Dot(n,eye)+(i==1?1430:0)};
            }
        }
        // Ermak62.Present62 -> Vl10Rig58.Pose -> Seat, stationary, no look input.
        static TrackPose Seat(RailRoute line,int s,bool reverse){
            int dir=reverse?-1:1;
            float centre=s+dir*8.67f;
            var a=line.At(centre-4.26f);var b=line.At(centre+4.26f);
            var rot=Quaternion.LookRotation((b.Position-a.Position)*dir,a.Rotation*Vector3.up+b.Rotation*Vector3.up);
            return new TrackPose((a.Position+b.Position)*.5f+rot*new Vector3(.815f,3.33f,6.86f),rot*Quaternion.Euler(9,0,0));
        }
        void Go(int s,bool spur,bool reverse,bool outside,bool show){
            var line=spur?spur45:grove45;
            var frame=line.At(s);
            var rot=frame.Rotation*Quaternion.Euler(0,reverse?180:0,0);
            var seat=Seat(line,s,reverse);
            var eye=seat.Position;var view=seat.Rotation;
            float fov=64;
            if(outside){
                var center=frame.Position+Vector3.up*2;
                var angle=rot*Quaternion.Euler(-17,55,0);
                eye=center+angle*Vector3.forward*36;
                view=Quaternion.LookRotation(center-eye);fov=49;
            }
            Frustum(eye,view,fov,20f/9);
            focus=s;
            Follow61(s,186.95f,reverse,outside);
            UpdateView(s,true,false);
            UpdateBore65(eye);
            grass.Update(rear61,s,eye,JourneyId.Meet707,true,0,loaded45);
            if(!show)return;
            int active=0,passed=0,models=0,all=0,field=0,batches=0,bore=0,fringe=0;
            foreach(var r in MeshRenderer.all){
                if(!r.enabled||!r.gameObject.activeInHierarchy)continue;
                var m=r.GetComponent<MeshFilter>().peek;
                if(!m||m.triangles==null)continue;
                string key=r.gameObject.name;
                if(key.StartsWith("Рельеф"))continue;
                bool other=key=="Главный путь"&&spur||key=="Ветка на Каменку"&&!spur;
                if(other)active++;
                if(!GeometryUtility.TestPlanesAABB(planes,m.bounds))continue;
                if(other)passed++;
                if(key==(spur?"Grove45":"Kamenka45"))models++;
                int n=m.triangles.Length/3;
                if(key=="Meadow strip"||key=="Outer meadow"){field+=n;batches++;}
                else if(key.StartsWith("Свод"))bore+=n;
                else if(key=="Трава у насыпи")fringe+=n;
                else all+=n;
            }
            Console.WriteLine($"{(spur?'K':'G')}{(reverse?'-':'+')}{(outside?'E':'C')} {s} {active} {passed} {models} {all} {bore} {fringe} {field} {batches}");
        }
        GrassVerge grass;
        static void Main(string[] args){
            Resources.Directory=args[0];Meter.check=true;
            var w=new RailWorld();
            w.extraBuilder=new SceneryMesh(w.meshes);
            w.grass=new GrassVerge(w.route,w.transform,w.corridor){TwinPlatforms=true};
            w.SelectNetwork45(true,true);
#if TIMBER81
            if(args.Length>1){w.Test81(args[1]);return;}
#endif
            w.Forest();
#if WINDOW78
            w.Fallback();
#endif
#if VILLAGE78
            w.Site();
#endif
            Console.WriteLine("view metres otherActive otherInFrustum otherModel railEtcTris boreTris vergeTris meadowTris meadowDraws");
            foreach(bool spur in new[]{true,false})
            foreach(bool outside in new[]{false,true})
            foreach(bool reverse in new[]{false,true}){
                w.SelectNetwork45(true,spur);
                int end=spur?7600:7100;
                for(int i=0;i<=end-5400;i+=5){
                    int s=reverse?end-i:5400+i;
                    for(int warm=0;warm<(i==0?200:3);warm++)w.Go(s,spur,reverse,outside,false);
                    w.Go(s,spur,reverse,outside,true);
                }
            }
        }
    }
}
