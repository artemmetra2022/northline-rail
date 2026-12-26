using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
namespace RailSim{
    // Standalone acceptance of the real world entry point, geometry adapters only.
    internal static class EnvironmentProof39 {
        static int checkedVerts, clearance, phases;static float narrow=float.MaxValue;
        static void Q(bool t,string reason){if(!t)throw new System.Exception(reason);}
        static float Planar(Vector3 a,Vector3 b){float dx=a.x-b.x,dz=a.z-b.z;return (float)Math.Sqrt(dx*dx+dz*dz);}
        static float chain(Transform t,RailRoute align){
            float d=0,dist=float.MaxValue;for(int s=-325;s<5552;s++){var v=align.At(s).Position;float e=Planar(v,t.position);if(e<dist){dist=e;d=s;}}return d;
        }
        public static int Main(string[] args){
            string root=Path.GetFullPath(args[0]);Resources.Directory=Path.Combine(root,"Assets/Rail/World/Resources");
            var r=new RailRoute();var w=new GameObject("Environment route").AddComponent<RailWorld>();w.Initialize(r);w.SelectService(JourneyId.Meet707);w.UpdateView(0,true,false);
            var props=MeetSceneChecks.Tree(w.transform).Where(t=>t.gameObject.name.StartsWith("Путевой знак: ")||t.gameObject.name=="Огнетушитель").ToArray();
            Q(props.Length==20,"missing places "+props.Length);Q(props.Count(t=>t.gameObject.name=="Огнетушитель")==4,"station count");
            Q(props.Where(t=>t.gameObject.name.StartsWith("Путевой знак:")).Select(t=>t.gameObject.name).Distinct().Count()==10,"missing user sign variant");
            var footprint=new List<(Vector3 center,float radius)>();
            var ends=new HashSet<int>();int red=0;
            foreach(var t in props){
                var g=t.GetComponent<LODGroup>();Q(g.lods.Length==2&&g.lods[0].screenRelativeTransitionHeight>g.lods[1].screenRelativeTransitionHeight,"LOD");
                var f=t.children[0].GetComponent<MeshFilter>();var f2=t.children[1].GetComponent<MeshFilter>();Q(f.sharedMesh.name==f2.sharedMesh.name,"crossed LOD resources");
                Q(!MeetSceneChecks.Tree(t).Any(v=>v.GetComponent<BoxCollider>()!=null||v.GetComponent<MeshCollider>()!=null),"unexpected collider");
                var d=chain(t,r);var basis=r.At(d);float side=Vector3.Dot(t.position-basis.Position,basis.Rotation*Vector3.right);
                if(f.sharedMesh.name=="signal_ostanovki"){Q(side < -7.3f && d>85&&d<99,"red board on running line");red++;}
                if(f.sharedMesh.name=="ostanovka_pervogo_vagona")ends.Add((int)d);
                if(f.sharedMesh.name=="pereezd_krest"){Q(Math.Abs(d-175)>4&&Math.Abs(d-175)<8&&Math.Abs(side)>13,"road clearance");Q(Vector3.Dot(t.rotation*Vector3.forward,basis.Rotation*Vector3.right)*(side>0?1:-1)>.90f,"road approach orientation");}
                float radius=0;
                foreach(var v in f.sharedMesh.positions){
                    var q=t.TransformPoint(v);radius=Math.Max(radius,Planar(q,t.position));var x=Vector3.Dot(q-basis.Position,basis.Rotation*Vector3.right);
                    Q(Math.Abs(x)>1.86f,"vehicle envelope");if(d>=-294&&d<=94)Q(Math.Abs(x+4.64f)>1.86f,"second-track clearance");
                    if(d>=MeetPlan.LowParallel&&d<=MeetPlan.HighParallel)Q(Math.Abs(x-MeetPlan.Spacing)>1.86f,"passing line clearance");
                    checkedVerts++;
                }
                footprint.Add((t.position,radius));
            }
            Q(red==1,"stop boards");Q(new[]{11,1511,3011,5411}.All(x=>ends.Any(v=>Math.Abs(x-v)<=1)),"stop positions");
            foreach(var st in new[]{PlatformStop.Sosnovaya,PlatformStop.ForestHalt,PlatformStop.Ozyornaya,PlatformStop.Cape})
              foreach(float jitter in new[]{-7.9f,-3.3f,0f,3.8f,7.9f}){
                var t=new Trip(JourneyId.Coast705);var save=t.Snapshot();save.Position=CapePlan.MarkOf(st)+jitter;save.Elapsed=440;
                if(st==PlatformStop.Cape||st==PlatformStop.Ozyornaya){save.MidServed=true;save.MidArrival=105;save.MidDeparture=129.02f;}
                if(st==PlatformStop.Cape){save.LakeServed=true;save.LakeArrival=244;save.LakeDeparture=262.02f;}
                Q(Trip.TryRestore(save,out t),"crowd save");t.OpenDoors();
                for(int k=0;k<470;k++){
                    for(int i=0;i<PassengerFlow.Slots;i++){
                        var a=PassengerFlow.Sample(t,st,i,t.Position,0f);if(!a.Active||a.X<1.90f)continue;var at=r.At(a.S);var q=at.Position+at.Rotation*new Vector3(a.X,a.Y,0);
                        foreach(var p in footprint){float gap=Planar(q,p.center)-p.radius;narrow=Math.Min(narrow,gap);Q(gap>.56f,"walk route prop conflict "+gap);clearance++;}
                    }if(t.CanCloseDoors)t.CloseDoors();t.Step();
                }
              }
            var go=new GameObject("Passengers");var pool=go.AddComponent<PlatformPassengers>();var stock=new GameObject("Train").AddComponent<RollingStock>();stock.Initialize(r);pool.Initialize(r,stock);
            var skins=(PassengerAssets[])typeof(PlatformPassengers).GetField("assets",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(pool);foreach(var skin in skins){Q(skin.TriangleCount(0)<=1800&&skin.TriangleCount(1)<=370,"SKU budget");
                for(int k=0;k<64;k++)for(int l=0;l<2;l++)foreach(var gait in new[]{0f,.19f,.42f,.81f,1f}){
                    var b=new MaterialPropertyBlock();skin.Pose39(b,k/64f,true,gait,l);var p=b.vectors39["_Anim39"];Q(!float.IsNaN(p.z)&&Math.Abs(p.z)<.11f&&p.y==1&&Math.Abs(p.x-k/64f)<.00001f,"sole offset");phases++;}
            }
            Q(skins.Length==20,"20 actor designs");pool.OnDestroy();
            Console.WriteLine($"PASS: {props.Length} instantiated station/line props; all ten original sign types and four extinguishers; {checkedVerts} actual transformed vertices clear main, siding and passing tracks; {clearance} real boarding-path/prop comparisons, conservative min gap {narrow:F3}m; {phases} material/sole updates; 20 actual skins in existing boarding entry point.");
            return 0;
        }
    }
}
