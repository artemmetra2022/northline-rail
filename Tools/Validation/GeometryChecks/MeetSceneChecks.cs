using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
namespace RailSim
{
    internal static class MeetSceneChecks
    {
        internal static IEnumerable<Transform> Tree(Transform n){yield return n;foreach(var c in n.children)foreach(var x in Tree(c))yield return x;}
        static void Q(bool good,string why){if(!good)throw new InvalidOperationException("Meet scene: "+why);}
        internal static Vector3 Point(RailRoute r,float s,float x,float y){var p=r.At(s);return p.Position+p.Rotation*new Vector3(x,y,0);}
        static void Pilot(Trip t,int step,int delay)
        {
            if(t.CanCloseDoors){t.CloseDoors();return;}if(t.State!=RunState.Driving)return;
            if(t.CanServeGoal){t.OpenDoors();return;}if(t.Elapsed<delay || step%10!=0)return;
            t.NextTarget(out float range,out int limit);double k=Math.Max(0,limit-3)/3.6;
            double v=Math.Min(Math.Sqrt(k*k+2*.58*Math.Max(0,range-2)),(t.Limit-3)/3.6);float e=(float)v-t.Speed;
            t.SetBrake(v==0?.8f:Math.Max(0,-e*.75f));t.SetPower(Math.Max(0,e*.7f));
        }
        struct CarBox {public Vector3 c,f,r;public float w,l;}
        static CarBox Box(RailRoute rail,float centre,int id,bool other)
        {
            float b=id==0?6.765f:9.5f,behind=id==0?0:11+27.1f*(id-.5f);
            var p=other?PassingAlignment.West(rail,centre+behind-b):rail.At(centre-behind+b);
            var q=other?PassingAlignment.West(rail,centre+behind+b):rail.At(centre-behind-b);
            var f=p.Position-q.Position;f.y=0;f=f.normalized;
            return new CarBox{c=(p.Position+q.Position)*.5f,f=f,r=Vector3.Cross(Vector3.up,f).normalized,w=id==0?1.98f:1.55f,l=id==0?11.31f:13.57f};
        }
        static float Gap(CarBox a,CarBox b,Vector3 axis)
        {
            float radius= Math.Abs(Vector3.Dot(axis,a.r))*a.w+Math.Abs(Vector3.Dot(axis,a.f))*a.l+
                Math.Abs(Vector3.Dot(axis,b.r))*b.w+Math.Abs(Vector3.Dot(axis,b.f))*b.l;
            return Math.Abs(Vector3.Dot(axis,a.c-b.c))-radius;
        }
        static Dictionary<string,Trip> Sim(RailRoute rail,out float closest,out int overlaps)
        {
            var stages=new Dictionary<string,Trip>();closest=999;overlaps=0;
            foreach(int delay in new[]{0,160})
            {
                var t=new Trip(JourneyId.Meet707);for(int step=0;step<50000&&!t.Finished;step++)
                {
                    if(delay==0 && t.Traffic.WaitTicks>=173 && !stages.ContainsKey("hold")){Trip.TryRestore(t.Snapshot(),out var k);stages.Add("hold",k);}
                    if(delay==0 && t.Traffic.EastClear && t.Traffic.EastThrow==29&&!stages.ContainsKey("points"))
                    {Trip.TryRestore(t.Snapshot(),out var k);stages.Add("points",k);}
                    string phase=delay==0?"passing":"late";
                    if(t.Traffic.Began&&Math.Abs(t.Position-t.OppCentre)<.5f&&!stages.ContainsKey(phase))
                    {Trip.TryRestore(t.Snapshot(),out var k);stages.Add(phase,k);}
                    if(t.Traffic.Began&&Math.Abs(t.Position-t.OppCentre)<212)
                    {
                        for(int i=0;i<5;i++){var a=Box(rail,t.Position,i,false);for(int j=0;j<=2;j++)
                        {
                            var b=Box(rail,t.Traffic.Arc,j,true);var gap=Math.Max(Math.Max(Gap(a,b,a.r),Gap(a,b,b.r)),Math.Max(Gap(a,b,a.f),Gap(a,b,b.f)));
                            Q(gap>2.65f,"swept stock envelopes meet: "+gap);
                            if(Gap(a,b,a.f)<=0&&Gap(a,b,b.f)<=0){overlaps++;closest=Math.Min(closest,gap);}
                        }}
                    }
                    Pilot(t,step,delay);t.Step();
                }
            }
            Q(stages.Count==4&&stages["late"].Traffic.Holding&&stages["points"].Red&& !stages["passing"].Red,"phase capture");
            Q(overlaps>600&&closest>2.9f,"insufficient OBB clearance");return stages;
        }
        static bool Lens(Transform root,int d,int n)
        {
            var parent=Tree(root).Single(t=>t.gameObject.name=="Signal "+d);
            var lenses=Tree(parent).Where(t=>t.gameObject.name=="Lens").ToArray();return lenses[lenses.Length==4&&n==1?2:n].GetComponent<MeshRenderer>().enabled;
        }
        static void CheckCouplers(Transform root)
        {
            var train=Tree(root).Single(t=>t.gameObject.name=="Встречный №706");
            var bodies=Tree(train).Where(t=>t.gameObject.name=="Traffic body pose").ToArray();
            Q(bodies.Length==3,"wrong consist length");
            for(int j=0;j<2;j++)
            {
                var link=Tree(train).Single(t=>t.gameObject.name=="Coupling "+j);
                var a=bodies[j].TransformPoint(new Vector3(0,1.04f,j==0?-10.89f:-13.03f));
                var b=bodies[j+1].TransformPoint(new Vector3(0,1.04f,13.03f));
                Q((link.TransformPoint(Vector3.back*.5f)-a).magnitude<.0018f && (link.TransformPoint(Vector3.forward*.5f)-b).magnitude<.0018f,"floating articulated connector");
                Q((a-b).magnitude>.49f&&(a-b).magnitude<1.17f,"overextended coupler "+(a-b).magnitude);
            }
        }
        internal static void Run(RailWorld world,GameObject scene,RailRoute rail,string dump)
        {
            var stage=Sim(rail,out var separation,out var overlaps);var parent=new GameObject("Test stock root");var user=new GameObject("Test player consist").AddComponent<RollingStock>();user.Initialize(rail);
            var traffic=new OpposingStock(parent.transform,rail,user);var old=new Trip(JourneyId.Coast705);
            traffic.Present(old,0,Vector3.zero,true);Q(parent.transform.children.Count==0,"legacy created traffic");
            Q(!Tree(scene.transform).Any(t=>t.gameObject.name=="Passing loop 707"),"legacy built siding");
            world.SelectService(JourneyId.Meet707);var loop=Tree(scene.transform).Single(t=>t.gameObject.name=="Passing loop 707");var low=Tree(loop).Single(t=>t.gameObject.name=="West movable tongues");
            var high=Tree(loop).Single(t=>t.gameObject.name=="East movable tongues");var lm=low.GetComponent<MeshFilter>().sharedMesh;var hm=high.GetComponent<MeshFilter>().sharedMesh;
            var lowerInitial=lm.positions.ToArray();var higherInitial=hm.positions.ToArray();
            using(var file=dump==null?null:new BinaryWriter(File.Create(dump)))
            {
                if(file!=null){file.Write(0x374D444E);file.Write(4);}
                foreach(string tag in new[]{"hold","points","passing","late"})
                {
                    var t=stage[tag];float s=t.Position;for(int i=0;i<32;i++)world.UpdateView(s,true,t.Red);world.DispatchView(t);for(int settle=0;settle<5;settle++)t.Step();world.DispatchView(t);s=t.Position;
                    var eye=tag=="hold"?Point(rail,s+9,1,3.8f):tag=="points"?Point(rail,t.OppCentre+55,-4,8):Point(rail,s+18,-4,4);
                    user.Place(s);user.UpdateDetail(eye,true);traffic.Present(t,t.Traffic.Arc,eye,true);CheckCouplers(parent.transform);
                    bool ai=t.Traffic.Began&&!t.Traffic.Exited;float aiLo=t.OppCentre-Line.LocoLength*.5f,aiHi=t.OppTail,plLo=t.Position-MeetPlan.PlayerTail,plHi=t.Front;
                    bool east=t.Red||plHi>=CapePlan.Signal&&plLo<=CapePlan.Exit||ai&&aiHi>=MeetPlan.HighParallel&&aiLo<=CapePlan.Exit;
                    bool west=t.WestGuard||plHi>=Line.Exit&&plLo<=MeetPlan.LowClear||ai&&aiHi>=Line.Exit&&aiLo<=MeetPlan.LowParallel;
                    Q(Lens(scene.transform,CapePlan.Signal,east?1:0)&&!Lens(scene.transform,CapePlan.Signal,east?0:1),"wrong main block aspect "+tag);
                    var sec=Tree(scene.transform).Single(k=>k.gameObject.name=="Opposing exit 3550");var sig=Tree(sec).Where(k=>k.gameObject.name=="Lens").ToArray();
                    var reverse=Tree(scene.transform).Single(k=>k.gameObject.name=="Обратный сигнал "+MeetPlan.LowClear);
                    Q(Tree(reverse).Where(k=>k.gameObject.name=="Lens").Select(k=>k.GetComponent<MeshRenderer>()).Single(k=>k.sharedMaterial.name=="Signal optic Stop").enabled==west,"reverse guard failure");
                    Q(sig[0].GetComponent<MeshRenderer>().enabled==(t.Traffic.WestProved&&!t.Traffic.Exited&&aiLo>3550),"wrong opposing aspect");
                    float l=0,h=0;for(int i=0;i<lm.positions.Length;i++)l=Math.Max(l,(lm.positions[i]-lowerInitial[i]).magnitude);
                    for(int i=0;i<hm.positions.Length;i++)h=Math.Max(h,(hm.positions[i]-higherInitial[i]).magnitude);
                    Q(Math.Abs(l-.089f*t.Traffic.WestThrow/60)<.004f&&Math.Abs(h-.089f*t.Traffic.EastThrow/60)<.004f,"point movement and authority disagree");
                    if(file!=null)MeetSceneDump.Write(file,tag,scene.transform,parent.transform,user.transform,rail,t,eye);
                }
            }
            // Inspect the actual selected source models and renderer set at close,
            // intermediate, distant and completely culled distances.
            var test=stage["passing"];var head=PassingAlignment.West(rail,test.Traffic.Arc);
            foreach(var decision in new[]{(5f,true,"Mid"),(5f,false,"Far"),(92f,true,"Far"),(295f,true,"Proxy")})
            {
                traffic.Present(test,test.Traffic.Arc,head.Position+Vector3.right*decision.Item1,decision.Item2);
                var car=Tree(parent.transform).Single(t=>t.gameObject.name=="№706 ЭП20");var p=Tree(car).Single(t=>t.gameObject.name=="Merged distant vehicle");
                if(decision.Item3=="Proxy")Q(p.gameObject.activeInHierarchy&&p.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3<=7500,"proxy not selected");
                else{var near=Tree(car).Single(t=>t.gameObject.name=="Body");Q(near.gameObject.activeInHierarchy&&near.GetComponent<MeshFilter>().sharedMesh.sourceKey.EndsWith(decision.Item3),"wrong detailed stock "+decision);}
            }
            traffic.Present(test,test.Traffic.Arc,head.Position+Vector3.right*1600,true);Q(!parent.transform.children[0].gameObject.activeSelf,"out of range train drawn");
            foreach(var id in new[]{JourneyId.Clear,JourneyId.SignalHold,JourneyId.Local703,JourneyId.Coast705})
            {
                world.SelectService(id);world.UpdateView(4020,true,false);traffic.Present(new Trip(id),0,Vector3.zero,true);
                Q(!loop.gameObject.activeInHierarchy&&Tree(scene.transform).Where(t=>t.gameObject.name.StartsWith("Passing reserve ")).All(t=>t.gameObject.activeSelf),"legacy foliage/siding did not return");
                Q(Tree(scene.transform).Where(t=>t.gameObject.name=="Through way with cast crossing").All(t=>!t.gameObject.activeSelf),"legacy frog replacement stayed visible");
            }
            traffic.Dispose();Console.WriteLine($"PASS: actual 3-car opposing assembly, 2 articulated couplers at 4 dispatch phases; separate Mid/Far/proxy/cull selections, proven main + opposing aspects, both movable point pairs and four legacy world switches. {overlaps} overlapping longitudinal OBB pairs checked, minimum lateral body margin {separation:F3} m.");
        }
    }
}
