using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
namespace RailSim
{
    internal static class PassengerGeometryChecks
    {
        static void Q(bool ok,string s){if(!ok)throw new InvalidOperationException("People geometry: "+s);}
        static Mesh Station(RailRoute r,PlatformStop p)
        {
            var a=new List<Mesh>();var m=new SceneryMesh(a);PassengerStation.Build(m,r.At(CapePlan.MarkOf(p)),p!=PlatformStop.Sosnovaya);
            m.Flush(new Transform(),"Original platform",new Material());return a[0];
        }
        static Trip At(PlatformStop p,float delta)
        {
            var t=new Trip(JourneyId.Coast705);var s=t.Snapshot();s.Position=CapePlan.MarkOf(p)+delta;s.Elapsed=440;
            if(p==PlatformStop.Ozyornaya || p==PlatformStop.Cape){s.MidServed=true;s.MidArrival=105;s.MidDeparture=129.02f;}
            if(p==PlatformStop.Cape){s.LakeServed=true;s.LakeArrival=244;s.LakeDeparture=262.02f;}
            Q(Trip.TryRestore(s,out t),"fixture");return t;
        }
        static int shapeChecks,nearTests;
        static bool Axis(Vector3 ax,Vector3 a,Vector3 b,Vector3 c,Vector3 p,Vector3 q,Vector3 r)
        {
            if(ax.sqrMagnitude<1e-14f)return false;
            float a0=Vector3.Dot(ax,a),a1=Vector3.Dot(ax,b),a2=Vector3.Dot(ax,c),b0=Vector3.Dot(ax,p),b1=Vector3.Dot(ax,q),b2=Vector3.Dot(ax,r);
            return Math.Max(a0,Math.Max(a1,a2))<Math.Min(b0,Math.Min(b1,b2))-.000001f ||
                Math.Max(b0,Math.Max(b1,b2))<Math.Min(a0,Math.Min(a1,a2))-.000001f;
        }
        static bool Disjoint(Vector3 a,Vector3 b,Vector3 c,Vector3 p,Vector3 q,Vector3 r)
        {
            if(Axis(Vector3.right,a,b,c,p,q,r)||Axis(Vector3.up,a,b,c,p,q,r)||Axis(Vector3.forward,a,b,c,p,q,r))return true;
            Vector3[] e={b-a,c-b,a-c},g={q-p,r-q,p-r};var n=Vector3.Cross(e[0],e[1]);var m=Vector3.Cross(g[0],g[1]);
            if(Axis(n,a,b,c,p,q,r)||Axis(m,a,b,c,p,q,r))return true;
            foreach(var x in e){if(Axis(Vector3.Cross(n,x),a,b,c,p,q,r))return true;foreach(var y in g)if(Axis(Vector3.Cross(x,y),a,b,c,p,q,r))return true;}
            foreach(var y in g)if(Axis(Vector3.Cross(m,y),a,b,c,p,q,r))return true;return false;
        }
        static void Actual(PassengerPose q,TrackPose basis,float time,PassengerAssets avatar,Mesh station,List<int> near)
        {
            shapeChecks++;int count=q.Walk>0?avatar.Walk[0]:avatar.Idle[0];float phase=q.Walk>0?q.Walk/1.26f:time/5f;
            float step=(phase-(float)Math.Floor(phase))*count;int k=Math.Min((int)step,count-1);float sub=step-k,gait=q.Walk>0?q.Strength:1f;
            var mesh=avatar.Clips[0][q.Walk>0?k+avatar.Idle[0]:k];var pose=basis.Rotation*Quaternion.Euler(0,q.Yaw,0);
            var position=basis.Position+basis.Rotation*new Vector3(q.X,q.Y,0);
            var x=pose*Vector3.right;var y=pose*Vector3.up;var z=pose*Vector3.forward;float inv=1/q.Scale;
            Vector3 Local(Vector3 v){v-=position;return new Vector3(Vector3.Dot(v,x)*inv,Vector3.Dot(v,y)*inv,Vector3.Dot(v,z)*inv);}
            var state=new Vector3[mesh.positions.Length];for(int i=0;i<state.Length;i++)state[i]=mesh.positions[i]+mesh.delta[i]*(sub*gait)+mesh.rest[i]*(1-gait);
            foreach(int k0 in near)
            {
                var a=Local(station.positions[station.triangles[k0]]);var b=Local(station.positions[station.triangles[k0+1]]);var c=Local(station.positions[station.triangles[k0+2]]);
                if(Math.Min(a.x,Math.Min(b.x,c.x))>.305f || Math.Max(a.x,Math.Max(b.x,c.x))<-.305f ||
                   Math.Min(a.z,Math.Min(b.z,c.z))>.59f || Math.Max(a.z,Math.Max(b.z,c.z))<-.43f ||
                   Math.Min(a.y,Math.Min(b.y,c.y))>1.75f || Math.Max(a.y,Math.Max(b.y,c.y))<0)continue;
                for(int j=0;j<mesh.triangles.Length;j+=3)
                {nearTests++;Q(Disjoint(a,b,c,state[mesh.triangles[j]],state[mesh.triangles[j+1]],state[mesh.triangles[j+2]]),"actual person intersects station prop "+q.S);}
            }
        }
        static void Props(RailRoute rail,Mesh mesh,PlatformStop p,ref float nearest,ref int samples,PassengerAssets[] library)
        {
            var vert=mesh.positions;var tr=mesh.triangles;var plane=rail.At(CapePlan.MarkOf(p));var right=plane.Rotation*Vector3.right;var up=plane.Rotation*Vector3.up;
            // Keep above-deck obstructions in the part of the platform people actually use.
            var list=new List<int>();for(int i=0;i<tr.Length;i+=3)
            {
                var a=vert[tr[i]]-plane.Position;var b=vert[tr[i+1]]-plane.Position;var c=vert[tr[i+2]]-plane.Position;
                float ax=Vector3.Dot(a,right),bx=Vector3.Dot(b,right),cx=Vector3.Dot(c,right);
                float ay=Vector3.Dot(a,up),by=Vector3.Dot(b,up),cy=Vector3.Dot(c,up);
                if(Math.Min(ax,Math.Min(bx,cx))<4.75f && Math.Max(ax,Math.Max(bx,cx))>1.82f &&
                   Math.Max(ay,Math.Max(by,cy))>1.38f && Math.Min(ay,Math.Min(by,cy))<3.12f)list.Add(i);
            }
            foreach(float err in new[]{-8f,0f,8f})
            {
                var t=At(p,err);t.OpenDoors();for(int k=0;k<475;k++)
                {
                    if(k%8==0)for(int slot=0;slot<8;slot++)
                    {
                        var q=PassengerFlow.Sample(t,p,slot,t.Position);if(q.X<1.99f)continue;
                        var r=rail.At(q.S);var candidates=new HashSet<int>();foreach(float h in new[]{.37f,1.02f,1.53f})
                        {
                            var v=r.Position+r.Rotation*new Vector3(q.X,q.Y+h,0);
                            foreach(int i in list){float dd=HaltChecks.DistanceSquared(v,vert[tr[i]],vert[tr[i+1]],vert[tr[i+2]]);nearest=Math.Min(nearest,dd);if(dd<.73f*.73f)candidates.Add(i);}
                            samples++;
                        }
                        if(candidates.Count>0)Actual(q,r,k*.02f+slot*.81f,library[q.Look],mesh,candidates.ToList());
                    }
                    if(t.CanCloseDoors)t.CloseDoors();t.Step();
                }
            }
        }
        static void Export(string path,PlatformPassengers pool,RollingStock stock,Transform[] actors,Transform[] plates,RailRoute route)
        {
            using(var f=new BinaryWriter(File.Create(path)))
            {
                var t=At(PlatformStop.ForestHalt,.4f);stock.Place(t.Position);
                var eye=route.At(ServicePlan.Halt-39.7f).Position+new Vector3(6,3,-4);
                void V(Vector3 v){f.Write(v.x);f.Write(v.y);f.Write(v.z);}
                void WriteMesh(string tex,Mesh m,Transform obj,Transform parent,Vector3 scale,float blend,float gait)
                {
                    f.Write(tex);f.Write(m.positions.Length);f.Write(m.triangles.Length);
                    for(int i=0;i<m.positions.Length;i++)
                    {
                        Vector3 v=m.positions[i];if(m.delta!=null)v+=m.delta[i]*(blend*gait)+m.rest[i]*(1-gait);
                        v=new Vector3(v.x*scale.x,v.y*scale.y,v.z*scale.z);Vector3 n=m.normals.Length==m.positions.Length?m.normals[i]:Vector3.up;
                        if(parent==null){v=obj.position+obj.rotation*v;n=obj.rotation*n;}
                        else{v=parent.position+parent.rotation*(obj.localPosition+v);n=parent.rotation*n;}
                        V(v);V(n);var uv=m.uv!=null?m.uv[i]:new Vector2(0,0);f.Write(uv.x);f.Write(uv.y);
                    }
                    foreach(int j in m.triangles)f.Write(j);
                }
                f.Write(3);int step=0;
                foreach(int end in new[]{0,120,380})
                {
                    if(end==120)t.OpenDoors();while(step<end){t.Step();step++;}
                    pool.Present(t,t.Position,t.DoorTravel,0,eye,true);
                    f.Write(t.Position);f.Write(t.DoorTravel);f.Write(step);f.Write(actors.Count(x=>x.gameObject.activeSelf)+plates.Count(x=>x.gameObject.activeSelf));
                    foreach(var o in actors)
                    {
                        if(!o.gameObject.activeSelf)continue;var rend=o.gameObject.GetComponent<MeshRenderer>();var b=rend.block;
                        WriteMesh(rend.sharedMaterial.name.StartsWith("Passenger ",StringComparison.Ordinal)?rend.sharedMaterial.name.Substring(10):rend.sharedMaterial.name,o.gameObject.GetComponent<MeshFilter>().sharedMesh,o,null,o.localScale,
                            b.values[Shader.PropertyToID("_Blend")],b.values[Shader.PropertyToID("_Gait")]);
                    }
                    foreach(var p in plates)if(p.gameObject.activeSelf)WriteMesh("Plate",p.gameObject.GetComponent<MeshFilter>().sharedMesh,p,p.parent,p.localScale,0,1);
                }
            }
        }
        internal static void Run(RailRoute route,Mesh forest,Mesh cape,string project,string dump=null)
        {
            Resources.Directory=Path.Combine(project,"Assets/Rail/World/Resources");
            var lib=new[]{new PassengerAssets("Walker",new Shader()),new PassengerAssets("Hiker",new Shader()),new PassengerAssets("Senior",new Shader())};
            float nearest=99;int sampled=0;foreach(var stop in new[]{PlatformStop.Sosnovaya,PlatformStop.ForestHalt,PlatformStop.Ozyornaya,PlatformStop.Cape})
                Props(route,stop==PlatformStop.ForestHalt?forest:stop==PlatformStop.Cape?cape:Station(route,stop),stop,ref nearest,ref sampled,lib);
            foreach(var av in lib)av.Dispose();
            nearest=(float)Math.Sqrt(nearest);Q(nearest>.36f,"station furniture intersects route "+nearest);
            var go=new GameObject("passenger test");var pool=go.AddComponent<PlatformPassengers>();var stock=new GameObject("actual stock").AddComponent<RollingStock>();stock.Initialize(route);pool.Initialize(route,stock);
            Q(go.transform.children.Count==9 && Enumerable.Range(1,4).Select(stock.CoachBody).All(b=>b.children.Count(o=>o.gameObject.name.StartsWith("Boarding plate "))==2),"pool size");
            var actors=go.transform.children.Where(o=>o.gameObject.name!="Passenger contact shadows").ToArray();
            var contacts=go.transform.children.Single(o=>o.gameObject.name=="Passenger contact shadows");Q(contacts.gameObject.GetComponent<MeshFilter>().sharedMesh.triangles.Length==192,"contact budget");var plates=Enumerable.Range(1,4).Select(stock.CoachBody).SelectMany(b=>b.children).Where(o=>o.gameObject.name.StartsWith("Boarding plate ")).ToArray();
            var unique=new HashSet<Mesh>();var phases39=new HashSet<int>();int seen=0,maxNear=0,maxFar=0;
            foreach(string name in new[]{"Walker","Hiker","Senior"})
            {
                var a=new PassengerAssets(name,new Shader());Q(a.TriangleCount(0)<=1800 && a.TriangleCount(1)<=370,"LOD budget");Q(a.Clips[0].Length==22&&a.Clips[1].Length==6,"baked clip count");
                for(int l=0;l<2;l++)foreach(var m in a.Clips[l])
                {
                    Q(m.positions.Length==m.uv.Length && m.rest.Length==m.positions.Length && m.delta.Length==m.positions.Length,"missing interpolation channel");
                    foreach(var v in m.positions)Q(v.y>=-.0002f && v.y<1.75f && Math.Abs(v.x)<.31f && Math.Abs(v.z)<.60f,"avatar outside certified envelope");
                    seen+=m.positions.Length;
                }
                a.Dispose();
            }
            var t=At(PlatformStop.ForestHalt,0);stock.Place(t.Position);var eye=route.At(ServicePlan.Halt-57).Position+new Vector3(3,3,0);
            pool.Present(t,t.Position,0,0,eye,true);Q(actors.All(o=>o.gameObject.activeSelf)&&plates.All(o=>!o.gameObject.activeSelf),"waiting pool or bridges");
            t.OpenDoors();for(int k=0;k<580;k++)
            {
                if(t.CanCloseDoors)t.CloseDoors();t.Step();
                pool.Present(t,t.Position,t.DoorTravel,0,eye,true);
                int budget=0;foreach(var o in actors)if(o.gameObject.activeSelf){var m=o.gameObject.GetComponent<MeshFilter>().sharedMesh;budget+=m.triangles.Length/3;unique.Add(m);var rr=o.gameObject.GetComponent<MeshRenderer>();Q(rr.block.vectors39.ContainsKey("_Anim39"),"missing donor animation");var qp=rr.block.vectors39["_Anim39"];if(qp.y>.5f)phases39.Add((int)(qp.x*64));}
                maxNear=Math.Max(maxNear,budget);
                bool on=t.State==RunState.Boarding&&PassengerFlow.Plate(t.DoorTravel)>.002f;Q(plates.All(o=>o.gameObject.activeSelf==on),"bridge not gated");
                if(t.Doors==DoorPhase.Exchange)
                {
                    Q(plates.All(o=>Math.Abs(o.localScale.x-1)<.00001f),"exchange before full deployment");
                    var plate=plates[0];var top=plate.gameObject.GetComponent<MeshFilter>().sharedMesh.vertices;
                    Q(plate.localPosition.x+top[2].x>ServicePlan.InnerEdge+.02f && Math.Abs(plate.localPosition.y+top[2].y-PassengerFlow.Deck)<.004f,"bridge ends in air");
                }
            }
            Q(unique.Count>=6&&phases39.Count>=16&&maxNear<14400,"no real animated meshes or overbudget");
            pool.Present(t,t.Position,t.DoorTravel,0,eye+new Vector3(61,0,0),true);
            foreach(var o in actors)if(o.gameObject.activeSelf)maxFar+=o.gameObject.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3;
            Q(maxFar>0 && maxFar<=2960,"far detail");pool.Present(t,t.Position,t.DoorTravel,0,eye+new Vector3(220,0,0),false);
            Q(actors.All(o=>!o.gameObject.activeSelf)&&!contacts.gameObject.activeSelf,"distant crowd not culled");
            pool.Present(t,950,0,0,eye,true);Q(actors.All(o=>!o.gameObject.activeSelf),"pool recycled inside view");
            if(dump!=null)Export(dump,pool,stock,actors,plates,route);
            StockFixture.CheckLighting(stock,route);pool.OnDestroy();Console.WriteLine($"PASS: true production passenger renderer and bridges: 8 fixed people/8 plates; {seen} licensed character pose vertices; measured scene {maxNear}/{maxFar} near/far triangles; {sampled} station-clearance probes, nearest obstruction {nearest:F3} m; distance cutoff and bridge endpoints; {shapeChecks} near-prop deformed meshes checked, {nearTests} post-broad-phase triangle pairs.");
        }
    }
}
