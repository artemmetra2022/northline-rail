using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using UnityEngine;

namespace RailSim {
    internal sealed class Bench {
        readonly RailRoute terrain=new RailRoute{Terrain45=true},road=new RailRoute{Branch45=true};
        readonly RearWindow61 rear=new RearWindow61();
        readonly HashSet<int> loaded=new HashSet<int>();
        readonly GrassVerge grass;
        readonly VegRender forest;
        readonly FreightRig35[] wagons=new FreightRig35[24];
        readonly Func<float,TrackPose> track;
        readonly Transform root=new GameObject("scenery").transform;
        Bench(){
            for(int i=5450;i<Junction45.LandEnd;i+=100)loaded.Add(i);
            grass=new GrassVerge(terrain,root,new Material()){TwinPlatforms=true};
            forest=new VegRender(terrain,root,new Material());
            if(!forest.Ready)throw new Exception("missing flora");
            track=road.At;
            for(int i=0;i<wagons.Length;i++)wagons[i]=new FreightRig35(root,"Gondola");
        }
        static object Get(object obj,string field)=>obj.GetType().GetField(field,BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance).GetValue(obj);
        long binFaces,binCalls;
        readonly Plane[] planes=new Plane[6];
        ulong Bin(Mesh m){
            if(m.faceCount!=0&&GeometryUtility.TestPlanesAABB(planes,m.bounds)){binFaces+=m.faceCount;binCalls++;}
            return m.signature;
        }
        void Check(float s){
            GeometryUtility.CalculateFrustumPlanes(Camera.main,planes);
            if(forest.VisibleStands==0)throw new Exception("forest vanished at "+s);
            if((!SystemInfo.supportsInstancing||Graphics.fail)&&Meter.near!=0)throw new Exception("LOD hole: no fallback");
            ulong fields=0,trees=0,train=0;int cards=0;
            foreach(object f in (Array)Get(grass,"fields"))if(f!=null&&(bool)Get(f,"active")){
                fields+=Bin((Mesh)Get(f,"mesh"))+Bin((Mesh)Get(f,"outer"));
            }
            foreach(DictionaryEntry pair in (IDictionary)Get(forest,"cache")){
                var r=(MeshRenderer)Get(pair.Value,"cards");
                if(!r||!r.enabled)continue;
                if(!r.sharedMaterial||!r.sharedMaterial.mainTexture||!r.gameObject.activeInHierarchy)throw new Exception("lost card binding");
                trees+=((Mesh)Get(pair.Value,"mesh")).signature;cards++;
            }
            foreach(var w in wagons){
                train=Meter.Add(train,w.Body.position);
                train=Meter.Add(train,w.Body.rotation*Vector3.forward);
                train=Meter.Add(train,(int)Get(w,"detail"));
                foreach(Transform b in (Transform[])Get(w,"bogie"))train=Meter.Add(train,b.position);
                foreach(Transform a in (Transform[])Get(w,"axles"))train=Meter.Add(train,a.localRotation*Vector3.forward);
            }
            if(cards!=forest.VisibleStands)throw new Exception("retained mismatch");
            Console.WriteLine($"{Time.frameCount} {s:F1} {fields:X} {cards} {trees:X} {Meter.submitted} {Meter.draws:X} {Meter.near} {train:X}");
        }
        static long Now()=>Stopwatch.GetTimestamp();
        static double Us(long ticks)=>ticks*(1000000.0/Stopwatch.Frequency);
        static void Report(string key,long[] times){
            Array.Sort(times);
            int n=times.Length;
            long total=0;foreach(long t in times)total+=t;
            Console.WriteLine($"{key} us: mean {Us(total)/n:F2}, p50 {Us(times[n/2]):F2}, p95 {Us(times[n*95/100]):F2}, p99 {Us(times[n*99/100]):F2}, p99.9 {Us(times[n*999/1000]):F2}, max {Us(times[n-1]):F2}");
        }
        void Run(string name,int frames,float from,float to,bool open=false,bool measure=true,int pressure=0,bool ultra=true,bool network=true){
            var total=new long[frames];var meadow=new long[frames];var trees=new long[frames];var train=new long[frames];
            long poses=0,calls=0,instances=0,stands=0,uploaded=0,vertices=0,maxUpload=0,active=0;
            long start=GC.GetAllocatedBytesForCurrentThread();
            for(int i=0;i<frames;i++){
                Time.frameCount++;Time.unscaledTime+=Time.unscaledDeltaTime;
                float s=Mathf.Lerp(from,to,(float)i/frames);
                rear.Follow(s,186.95f,to<from,open);
                var pose=road.At(s);var eye=pose.Position+pose.Rotation*new Vector3(.8f,3.55f,9f);
                Camera.main.pos=eye;
                Camera.main.forward=pose.Rotation*(open?Quaternion.Euler(0,Time.frameCount%360,0)*Vector3.forward:to<from?Vector3.back:Vector3.forward);
                Meter.bytes=Meter.vertices=Meter.poses=0;Meter.draws=0;Meter.submitted=0;
                var t0=Now();
                grass.Update(rear,s,eye,JourneyId.Meet707,ultra,pressure,network?loaded:null);
                var t1=Now();
                forest.Update(rear,s,eye,JourneyId.Meet707,ultra,pressure,network?loaded:null,false,Camera.main);
                var t2=Now();
                // One 12-car moving formation and two 6-car staged cuts. Eye keeps moving.
                for(int j=0;j<wagons.Length;j++){
                    float a=j<12?s-21-j*13.42f:j<18?6690-(j-12)*13.42f:7490-(j-18)*13.42f;
                    wagons[j].Present(track,a,a,eye,ultra,j%5==0);
                }
                var t3=Now();
                total[i]=t3-t0;meadow[i]=t1-t0;trees[i]=t2-t1;train[i]=t3-t2;
                calls+=forest.DrawCalls;instances+=forest.Instances;stands+=forest.VisibleStands;
                poses+=Meter.poses;uploaded+=Meter.bytes;vertices+=Meter.vertices;
                maxUpload=Math.Max(maxUpload,Meter.bytes);
                if(Meter.bytes>0)active++;
                if(Meter.check&&(i%21==0||i==frames-1))Check(s);
            }
            long alloc=GC.GetAllocatedBytesForCurrentThread()-start;
            if(!measure||Meter.check)return;
            Console.WriteLine($"{name} n={frames} allocated={alloc} vertices={vertices} submittedBytes={uploaded} peakBytes={maxUpload} uploadFrames={active} instances={instances} calls={calls} stands={stands} setPose={poses}");
            Report("total",total);Report("grass",meadow);Report("flora",trees);Report("train",train);
        }
        static void Land(){
            // Real shared lattice, five zones, both the legacy and atlas path.
            var meshes=new List<Mesh>();
            var m=new SceneryMesh(meshes);
            ulong hash=1;
            var terrain=new RailRoute{Terrain45=true};
            long bytes=GC.GetAllocatedBytesForCurrentThread(),start=Now();
            var routes=new RailRoute[6];
            for(int i=0;i<routes.Length;i++)
                routes[i]=new RailRoute{Yard45=i==3,Terrain45=i==5,Branch45=i==1};
            long end=Now();bytes=GC.GetAllocatedBytesForCurrentThread()-bytes;
            var timer=new long[52];
            for(int i=0;i<timer.Length;i++){
                int d=5650+i*100;
                long begin=Now();
                for(int zone=1;zone<=5;zone++){
                    Countryside.Section(m,terrain,d,dressed:true,replaceTrees:true,zone68:zone);
                    hash=hash*31+m.Take61("terrain").signature;
                }
                timer[i]=Now()-begin;
            }
            if(Meter.check){
                foreach(int d in new[]{-350,1250,2350,2450,3150,3950,4850,5450,5850,6950,7550}){
                    Countryside.Section(m,terrain,d,dressed:true,replaceTrees:false);
                    hash=hash*31+m.Take61("legacy").signature;
                }
                foreach(var line in routes)for(int s=-550;s<10600;s+=7){
                    var pose=line.At(s+.25f);
                    hash=Meter.Add(hash,pose.Position);
                    hash=Meter.Add(hash,pose.Rotation*Vector3.forward);
                }
                Console.WriteLine($"land {hash:X}");
            }else{
                Console.WriteLine($"routes n=6 allocated={bytes} totalUs={Us(end-start):F2}");
                Report("land",timer);
            }
            GC.KeepAlive(routes);
        }
        void Mobile(){
            // Real public parts, all three LODs, coal and the baked wheel
            // transition. The host can inspect transforms and enables, not
            // the combined native mesh or any private models.
            var alignment=new RailRoute{Branch45=true};
            ulong h=1;
            foreach(string name in new[]{"Gondola-12-7023-02","Box-11-270","Hopper-19-4109-01","TCL-1","TCL-4"}){
                using var car=new FreightRig35(root,name);
                var proxy=(GameObject)Get(car,"distantGear");
                var body=car.Body;
                var bogies=(Transform[])Get(car,"bogie");
                var axles=(Transform[])Get(car,"axles");
                var coal=(Transform)Get(car,"coal");
                for(int i=0;i<100;i++){
                    alignment.Branch45=i%20<12;
                    float centre=6910+i/20;
                    int phase=i%10;
                    float distance=phase==0?2000:phase<=3?300:phase<=6?77:10;
                    var eye=alignment.At(centre).Position+Vector3.up*distance;
                    car.Present(alignment.At,centre,centre+i/9,eye,i%2==1,i%5*.25f);
                    bool visible=body.parent.gameObject.activeSelf;
                    if(visible!=(phase!=0))throw new Exception("visibility "+name);
                    h=Meter.Add(h,body.position);
                    h=Meter.Add(h,body.rotation*Vector3.forward);
                    if(!visible)continue;
                    bool baked=(int)Get(car,"detail")==2;
                    if(baked!=proxy.activeSelf||baked!=(phase<=3))throw new Exception("wheel LOD "+name);
                    foreach(var b in bogies){
                        if(baked==b.gameObject.activeSelf)throw new Exception("bogie proxy "+name);
                        h=Meter.Add(h,b.position);h=Meter.Add(h,b.rotation*Vector3.forward);
                    }
                    foreach(var axle in axles)h=Meter.Add(h,axle.localRotation*Vector3.forward);
                    if(coal){
                        if(coal.gameObject.activeSelf!=(i%5!=0))throw new Exception("load transition");
                        h=Meter.Add(h,coal.localPosition);h=Meter.Add(h,coal.localScale);
                    }
                }
            }
            Console.WriteLine($"mobile {h:X}");
        }
        static void Main(string[] args){
            Resources.Directory=args[0];Meter.check=args[1]=="checks";
            var b=new Bench();
            b.Run("warmup",300,5400,5400,false,false);
            Land();
            RailWorld.Replay();
            if(Meter.check){
                b.Run("fork",2500,5400,7600);
                b.forest.Restart72();
                b.Run("return",2500,7600,5400);
                Camera.allCamerasCount=2;
                b.Run("road",800,2980,5280,true);
                Camera.allCamerasCount=1;
                b.Run("shore",800,0,3140,true,true,0,false,false);
                b.Run("extended",1000,7740,10240,true);
                for(int i=0;i<5;i++){
                    ViewSettings39.CycleRange();
                    b.Run("camera",150,6850,6940,true,true,i%3);
                    b.Run("reverse",150,6940,6770,false,true,0,i%2==0);
                }
                // Recreate a lost card mesh and reload missing bindings.
                foreach(DictionaryEntry pair in (IDictionary)Get(b.forest,"cache")){
                    var mesh=(Mesh)Get(pair.Value,"mesh");
                    if(mesh)UnityEngine.Object.Destroy(mesh);
                }
                b.Run("lost-card",24,6770,6780);
                var art=(VegAsset)Get(b.forest,"assets");
                UnityEngine.Object.Destroy(art.Cards);
                b.Run("lost-material",48,6780,6870);
                b.forest.Hide();
                b.forest.Restart72();
                b.Run("resume",64,6870,6880);
                // Same chainage on a different arm must realign parked wagons.
                b.road.Branch45=false;b.Run("west",48,6950,6950);
                b.road.Branch45=true;b.Run("east",48,6950,6950);
                SystemInfo.supportsInstancing=false;
                b.Run("fallback",130,7260,7480,true);
                SystemInfo.supportsInstancing=true;Graphics.fail=true;
                b.Run("reject",100,7480,7481);
                Graphics.fail=false;b.Run("re-enable",160,7481,7500);
                Console.WriteLine($"bins faces {b.binFaces} calls {b.binCalls}");
                if(Meter.near<=0)throw new Exception("did not recover");
                b.Mobile();
                return;
            }
            b.Run("cape-kamenka",13200,5400,7600);
            b.forest.Restart72();
            b.Run("reverse",13200,7600,5400);
            b.forest.Restart72();b.Run("repeat",13200,5400,7600);
            b.forest.Restart72();b.Run("back-2",13200,7600,5400);
            b.forest.Restart72();b.Run("out-3",13200,5400,7600);
            b.forest.Restart72();b.Run("back-3",13200,7600,5400);
            b.Run("free",2400,6400,7175,true);
            b.Run("paused-camera",240,6700,6700,false,false);
            b.Run("stationary",6000,6700,6700);
            b.Run("sort-area",6000,3180,5180);
        }
    }
}
