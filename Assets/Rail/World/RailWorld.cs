using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static RailSim.SceneryMesh;

namespace RailSim
{
    [DefaultExecutionOrder(500)]
    public sealed partial class RailWorld : MonoBehaviour
    {
        readonly List<(GameObject group, float centre, float range)> areas =
            new List<(GameObject, float, float)>();
        readonly List<(SignalOptics34 head, int at)> controlled =
            new List<(SignalOptics34,int)>();
        readonly List<Mesh> meshes = new List<Mesh>();
        readonly List<GameObject> localOnly=new List<GameObject>();
        readonly List<GameObject> legacyVegetation=new List<GameObject>();
        TextMesh forestBoard,forestHeading;
        Transform extensionRoot,buildParent;
        readonly HashSet<int> extraChunks=new HashSet<int>();
        GameObject oldPortal,westPortal;
        SceneryMesh extraBuilder;
        bool coast,meeting;
        Transform loopRoot;PointBlades lowPoints,highPoints;SignalOptics34 opposingHead,guardHead;
        SceneryMesh passingReserve;
        readonly List<GameObject> defaultCover=new List<GameObject>();
        sealed class FrogPair{public int d;public Transform parent;public GameObject normal,cut;}
        readonly List<FrogPair> frogs=new List<FrogPair>();
        int displayCode=-1, displaySeconds=-1;
        RailRoute route;
        Material corridor, lettering;
        SignalOptics34.Palette signalPalette;
        GrassVerge grass;
        VegRender flora;CoastDressing shore;TrackWorkers34 workers;JourneyId selectedJourney;
        bool surfaceReady;int surfaceProfile=-1;
        internal bool ReplacementForest=>flora!=null && flora.Ready;
        public void UpdateEnvironment(float metres,Vector3 eye,bool ultra,int pressure=0,float visualSeconds=0)
        {
            Move78(metres,eye,ultra,pressure,visualSeconds);
            // Submitted each rendered frame; quality never controls physics or signal clearance.
            if(surfaceReady)
            {
                int key=(ultra?3:0)+pressure;
                if(surfaceProfile!=key){
                    surfaceProfile=key;float range=(ultra?145:83)*(pressure==0?1:pressure==1?.84f:.67f);
                    corridor.SetVector("_SurfaceMaps29",new Vector4(1,ultra?.92f:.72f,range,1));
                }
            }
            UpdateBore65(eye);
            crossingVis?.Update(eye,ultra,pressure);pack37?.Update(eye,ultra,pressure);
            workers?.Present(metres,eye,selectedJourney,ultra,pressure,visualSeconds);
            shore?.Update(Focus39(metres),ultra,pressure,rear61);
            UpdateChizhik(eye,metres);
            double start57=NorthLine.Clock57;
            if(probe57!=1)grass.Update(rear61,Focus39(metres),eye,selectedJourney,ultra,pressure,active45?loaded45:null);
            double next57=NorthLine.Clock57;
            NorthLine.grass57=next57-start57;
            if(!driver74)PresentForest74(metres,eye,ultra,pressure);
        }
        float player74;
        Camera driver74;
        NorthLine controller74;
        internal void BindForest74(Camera driver,NorthLine controller){
            driver74=driver;controller74=controller;
        }
        void PresentForest74(float metres,Vector3 eye,bool ultra,int pressure){
            double start=NorthLine.Clock57;
            if(ReplacementForest&&probe57!=2)
                flora.Update(rear61,Focus39(metres),eye,selectedJourney,ultra,pressure,active45?loaded45:null,shedTrees72,driver74);
            NorthLine.trees57=NorthLine.Clock57-start;
        }
        // Keep only a rebuild recipe and the original transform for an evicted mesh.
        sealed class Strip61 {
            internal MeshFilter filter;
            internal bool coarse,wire,absent;
            internal Mesh spare;
            internal float centre;
            internal System.Action<SceneryMesh> build;
        }
        readonly List<Strip61> strips61=new List<Strip61>();
        SceneryMesh scratch61;
        // Keep only a handful of alternate LODs for camera reversals near a boundary.
        readonly Queue<Strip61> recent65=new Queue<Strip61>(6);
        internal int streamed65, rebuilt65, reused65, lastChunk65;
        internal double streamMs65;
        // The large network has hundreds of recipes, many inactive. Once a
        // full scan consumes no budget, remember how far the camera and tail
        // can move before *any* threshold might change. Never memoize a
        // partial scan, a mesh swap, or a stale visibility/route generation.
        bool stripsSettled;
        float stripFocus,stripTail,stripReserve,focusRoom,tailRoom;
        void Remember61(MeshRenderer r,int d,bool wire,System.Action<SceneryMesh> build,bool coarse=false){
            stripsSettled=false;
            strips61.Add(new Strip61{filter=r.GetComponent<MeshFilter>(),centre=d+50,wire=wire,build=build,coarse=coarse});
        }
        void Stream61(float focus){
            if(stripsSettled&&!float.IsNegativeInfinity(lastView)){
                float moved=Mathf.Abs(focus-stripFocus);
                float tail=Mathf.Abs(rear61.Tail-stripTail)+Mathf.Abs(rear61.Reserve-stripReserve);
                if((moved==0||moved+.02f<focusRoom)&&(tail==0||tail+.02f<tailRoom))return;
            }
            stripsSettled=false;
            stripFocus=focus;stripTail=rear61.Tail;stripReserve=rear61.Reserve;
            focusRoom=tailRoom=float.PositiveInfinity;
            int budget=streamed65==0?1:0;
            foreach(var strip in strips61){
                var filter=strip.filter;
                float back=rear61.Behind(strip.centre),dist=Mathf.Abs(strip.centre-focus);
                tailRoom=Mathf.Min(tailRoom,Mathf.Abs(back-550));
                if(back>550&&strip.absent)continue;
                if(back>550){
                    if(budget>0){
                        if(strip.spare)continue; // bounded by recent65, retain both levels together
                        var old61=filter.sharedMesh;strip.absent=true;budget--;filter.sharedMesh=null;meshes.Remove(old61);Destroy(old61);
                    }
                    continue;
                }
                if(strip.wire)focusRoom=Mathf.Min(focusRoom,Mathf.Abs(dist-(strip.coarse?240:320)));
                if(strip.absent)focusRoom=Mathf.Min(focusRoom,Mathf.Abs(dist-220));
                bool coarse=strip.wire&&dist>(strip.coarse?240:320);
                if(!strip.absent&&coarse==strip.coarse)continue;
                if(!strip.absent && strip.spare){
                    var current=filter.sharedMesh;
                    filter.sharedMesh=strip.spare;strip.spare=current;
                    strip.coarse=coarse;reused65++;continue;
                }
                // Restore missing foreground geometry immediately. A visible full-detail
                // mesh can wait for its downgrade while a new chunk is being prepared.
                if(budget<=0 && (dist>240 || !strip.absent&&coarse))continue;
                var old=filter.sharedMesh;
                if(old&&!filter.gameObject.activeInHierarchy)continue;
                if(!old&&dist>220&&!filter.gameObject.activeInHierarchy)continue;
                if(scratch61==null)scratch61=new SceneryMesh(meshes);
                budget--;
                scratch61.lowWire61=coarse;
                rebuilt65++;lastChunk65=(int)strip.centre-50;
                strip.build(scratch61);
                var fresh=scratch61.Take61(filter.name);
                filter.sharedMesh=fresh;strip.coarse=coarse;strip.absent=false;
                if(old){
                    if(recent65.Count==6){
                        var victim=recent65.Dequeue();
                        meshes.Remove(victim.spare);Destroy(victim.spare);victim.spare=null;
                    }
                    strip.spare=old;recent65.Enqueue(strip);
                }
            }
            stripsSettled=budget>0&&reused65==0;
        }
        readonly RearWindow61 rear61=new RearWindow61();
        internal bool VisibleTraffic61(float a,float b)=>Mathf.Min(rear61.Behind(a),rear61.Behind(b))<500;
        bool free61;
        internal void Follow61(float s,float length,bool reverse,bool outside){
            int before=rear61.Sign;
            rear61.Follow(s,length,reverse,outside);
            if(before!=rear61.Sign||free61!=outside){
                stripsSettled=false;
                lastCamera39=float.NegativeInfinity;
            }
            free61=outside;
        }
        bool shedTrees72;
        internal int Skipped78=>flora?.Skipped78??0;
        internal bool CanCompare81=>flora!=null&&flora.CanCompare81;
        int probe57;
        internal void Probe57(int effect){
            probe57=effect;grass?.Probe57(effect!=1);
            if(flora!=null)flora.Original81=effect==8;
            if(effect==2)flora?.Hide();
        }
        Texture2D grain;
        float lastView = float.NegativeInfinity;
        internal float CameraFocus39=float.NaN;float lastCamera39=float.NaN;int drawRev39=-1;
        float Focus39(float player)=>float.IsNaN(CameraFocus39)?player:CameraFocus39;
        bool lastUltra, lastRed;

        public void Initialize(RailRoute alignment)
        {
            // Static scenery stays on the main alignment as the driver's path changes.
            route = new RailRoute{Terrain45=true};passingReserve=new SceneryMesh(meshes,1400);
            grain = Resources.Load<Texture2D>("SurfaceGrain");
            corridor = new Material(Resources.Load<Shader>("Corridor"));
            corridor.SetTexture("_Grain",grain);
            var gravel=Resources.Load<Texture2D>("Surfaces29/Ballast29");var floor=Resources.Load<Texture2D>("Surfaces29/Floor29");
            surfaceReady=gravel && floor;
            if(surfaceReady){corridor.SetTexture("_Ballast29",gravel);corridor.SetTexture("_Floor29",floor);corridor.SetVector("_SurfaceMaps29",new Vector4(1,.92f,145,1));}
            TrackFinish71.Bind(corridor);corridor.SetTexture("_Water39",Resources.Load<Texture2D>("Environment39/LakeWave39"));
            grass=new GrassVerge(route,transform,corridor);
            flora=new VegRender(route,transform,corridor);shore=new CoastDressing(meshes,corridor);workers=TrackWorkers34.TryCreate(route,transform);
            lettering = new Material(Resources.Load<Shader>("StationType"));
            UpdateFont(Art.Font);
            Font.textureRebuilt += UpdateFont;
            signalPalette = new SignalOptics34.Palette(corridor);

            var m = new SceneryMesh(meshes);
            var reserve=new SceneryMesh(meshes,1400);
            for (int d = -350; d < 3650; d += 100)
            {
                BuildChunk(m,reserve,d,false);
            }
            pack37=SosnovayaPack37.Open();grass.TwinPlatforms=pack37!=null;
            if(pack37!=null)NewStation37(m);else Station(m,0,"СОСНОВАЯ");
            Station(m,Line.Terminus,"ОЗЁРНАЯ");
            BackSignal39(m,GameBlock39.WestEnd);
            Signal(m,Line.Departure);
            Signal(m,Line.Distant);
            Signal(m,Line.Signal);
            Signal(m,Line.Exit);
            foreach (int d in new[] { 28,360,2220,2650 })
                Board(m,d,Line.Limit(d).ToString(),false);
            Board(m,Line.Terminus+Line.LocoLength/2,"ОП",true);
            var halt=LocalChild(Area(ServicePlan.HaltName,ServicePlan.Halt-84,108),"Local 703 halt");
            ForestHalt.Build(m,route);StationFittings.Build(m,route,PlatformStop.ForestHalt);m.Flush(halt,"Platform, timber shelters and station",corridor);
            foreach(int d in new[]{ForestHalt.NameA,ForestHalt.NameB})
                Label(halt,route.At(d),4.96f,3.14f,-.072f,"ЛЕСНАЯ ПОЛЯНА",.072f,Color.white);
            forestHeading=Label(halt,route.At(ForestHalt.BoardAt),5.15f,3.76f,-.109f,"№ 703  ·  ОЗЁРНАЯ",.052f,new Color(.83f,.93f,.87f));
            forestBoard=Label(halt,route.At(ForestHalt.BoardAt),5.15f,3.33f,-.109f,"ОТПР.  +"+ServicePlan.Clock(ServicePlan.MidDepartureDue),.049f,new Color(1f,.79f,.31f));
            Board(m,ServicePlan.Approach,"50",false,true);Board(m,ServicePlan.Release,"100",false,true);
            Board(m,ServicePlan.Halt+Line.LocoLength/2,"ОП",true,true);
            PutEnvironment39();ExtStation39(halt,ServicePlan.Halt-38,5.95f,260);
            crossingVis=CrossVisual38.Create(route,transform,corridor,meshes);SelectService(JourneyId.Clear);
            UpdateView(0,true,false);
        }

        void WideLand68(SceneryMesh m,Transform parent,int d){
            // The outer strips are static and small. Retain them under the same
            // area switch so a reverse start cannot reveal gaps during LOD recovery.
            for(int zone=1;zone<=5;zone++){
                Countryside.Section(m,route,d,dressed:surfaceReady,replaceTrees:ReplacementForest,zone68:zone);
                m.Flush(parent,"Рельеф "+zone,corridor);
            }
        }

        void BuildChunk(SceneryMesh m,SceneryMesh reserve,int d,bool extra)
        {
                var part = Area("Line " + d, d+50, 50);
                if(d==-350){
                    m.Frame(route.At(-300));
                    Countryside.Portal(m);
                    westPortal=m.Flush(part,"Сосновая • граница линии",corridor).gameObject;
                }
                bool site=d<=ServicePlan.DeckEnd+3 && d+100>=ServicePlan.DeckStart-2;
                bool siding=d+100>=MeetPlan.LowJoin-16&&d<=MeetPlan.HighJoin+16;
                if(d>=Junction45.Toe)WideLand68(m,part,d);
                else {
                    Countryside.Section(m,route,d,site?reserve:null,d==3550?reserve:null,siding?passingReserve:null,surfaceReady,ReplacementForest);
                    if(passingReserve.HasGeometry)Cover(passingReserve.Flush(part,"Passing reserve trees",corridor).gameObject);
                    if(d==3550){oldPortal=reserve.Flush(part,"Legacy end portal",corridor).gameObject;}
                    if(reserve!=null && reserve.HasGeometry)legacyVegetation.Add(reserve.Flush(part,"Optional forest edge",corridor).gameObject);
                    var ground61=m.Flush(part,"Land and forest",corridor);
                    if(!site&&!siding&&d!=3550)Remember61(ground61,d,false,x=>Countryside.Section(x,route,d,dressed:surfaceReady,replaceTrees:ReplacementForest));
                }
                shore.Build(part,route,d);
                if(!extra || d<CapePlan.Exit)
                {
                    TrackWorks.Line(m,route,d);var normal=m.Flush(part,"Permanent way",corridor);
                    // Only the single road needs these masts. The active loop
                    // supplies shared gantries, while the main wire stays in place.
                    if(siding){
                        for(int pole=d;pole<d+100;pole+=50)
                            if(Catenary.LoopPost(pole))
                                Catenary.Support(m,route.At(pole),-3.45f,Catenary.Stagger(pole));
                        if(m.HasGeometry)Cover(m.Flush(part,"Single track supports",corridor).gameObject);
                    }
                    if(!PassingAlignment.HasFrog(d))Remember61(normal,d,true,x=>TrackWorks.Line(x,route,d));
                    if(PassingAlignment.HasFrog(d)){var pair=new FrogPair{d=d,parent=part,normal=normal.gameObject};frogs.Add(pair);if(meeting)SelectFrog(pair,true);}
                    TrackWorks.CloseDetails(m,route,d);TrackVerge29.Shoulder(m,route,d);
                }
                TrackVerge29.Section(m,route,d,site?reserve:null,siding?passingReserve:null);
                var detail = m.Flush(part,"Clips and grasses",corridor,false);
                if(reserve!=null && reserve.HasGeometry)legacyVegetation.Add(reserve.Flush(detail.transform,"Optional verge",corridor,false).gameObject);
                if(passingReserve.HasGeometry)Cover(passingReserve.Flush(detail.transform,"Passing reserve verge",corridor,false).gameObject);
                bool rail61=!extra||d<CapePlan.Exit;
                if(!site&&!siding)Remember61(detail,d,false,x=>{
                    if(rail61){TrackWorks.CloseDetails(x,route,d);TrackVerge29.Shoulder(x,route,d);}
                    TrackVerge29.Section(x,route,d,null,null);
                });
                areas.Add((detail.gameObject,d+50,-1));
        }
        void Cover(GameObject g){defaultCover.Add(g);g.SetActive(!meeting);}
        void SelectFrog(FrogPair p,bool active)
        {
            if(active && p.cut==null)
            {
                var m=new SceneryMesh(meshes);TrackWorks.Line(m,route,p.d,true);p.cut=m.Flush(p.parent,"Through way with cast crossing",corridor).gameObject;
            }
            p.normal.SetActive(!active);if(p.cut!=null)p.cut.SetActive(active);
        }
        void EnsureLoop()
        {
            if(loopRoot!=null)return;
            loopRoot=new GameObject("Passing loop 707").transform;loopRoot.SetParent(transform,false);
            var m=new SceneryMesh(meshes);buildParent=loopRoot;
            Wayside39(6,3511,3.60f,180);Wayside39(6,4251,3.60f,0); // between fully separated tracks
            for(int d=MeetPlan.LowJoin;d<MeetPlan.HighJoin;d+=100)
            {
                int end=Mathf.Min(d+100,MeetPlan.HighJoin);var section=Area("Siding "+d,(d+end)*.5f,(end-d)*.5f);
                PassingWay.Section(m,route,d,end);m.Flush(section,"Siding rail, ballast and overhead",corridor);
            }
            foreach(float f in new[]{PassingAlignment.LowFrog,PassingAlignment.HighFrog})
            {var patch=Area("Cast crossing "+(int)f,f,8);PassingWay.Crossing(m,route,f);m.Flush(patch,"47 mm flangeways and check rails",corridor);}
            var low=Area("West turnout",MeetPlan.LowJoin+17,30);lowPoints=new PointBlades(low,route,false,corridor,meshes);
            var high=Area("East turnout",MeetPlan.HighJoin-17,30);highPoints=new PointBlades(high,route,true,corridor,meshes);
            foreach(int d in new[]{MeetPlan.LowJoin+24,MeetPlan.HighJoin-24})
            {var g=Area("Point hut "+d,d,12);PassingWay.Cabinet(m,route,d);m.Flush(g,"Point machine cabinets",corridor);}
            foreach(int d in new[]{MeetPlan.LowParallel+19,MeetPlan.HighParallel-16})
            {
                var r=Area("БЕРЕГОВОЙ РАЗЪЕЗД "+d,d,0);var pos=route.At(d);m.Frame(pos);
                m.Box(11.9f,1.02f,0,.13f,3.55f,.13f,Paint(0x75837E,Steel));m.Box(11.9f,2.62f,0,4.2f,.81f,.15f,Paint(0x284959,Steel));
                m.Flush(r,"Dispatch identification",corridor);Label(r,pos,11.9f,2.64f,-.085f,"РЗД. БЕРЕГОВОЙ",.073f,Color.white);
            }
            var west=Area("Opposing exit 3550",3550,0);var op=PassingAlignment.West(route,MeetPlan.Arc(3550));
            opposingHead=SignalOptics34.Build(m,west,op,corridor,signalPalette,meshes,5.04f,4.15f,false,null,pack37);
            if(pack37!=null)SignalFoundation37.Install(meshes,west,corridor,route,3550,op,false);
            opposingHead.Set(Aspect.Stop);
            loopExit69=Protect69(m,route,MeetPlan.HighClear,false);
            guardHead=BackSignal39(m,MeetPlan.LowClear);
            loopExit69.Set(Aspect.Clear);guardHead.Set(Aspect.Clear);buildParent=null;
        }
        public void DispatchView(Trip trip)
        {
            foreach(var lamp in controlled){
                var a=GameBlock39.Legacy(trip,lamp.at,1,true);lamp.head.Animate39(a,GameBlock39.Blink(a,lamp.at),trip.Elapsed);
            }
            foreach(var lamp in returning39){
                var a=GameBlock39.Legacy(trip,lamp.at,-1,true);lamp.head.Animate39(a,GameBlock39.Blink(a,lamp.at),trip.Elapsed);
            }
            if(!meeting||loopRoot==null)return;var q=trip.Traffic;
            lowPoints.Set(1-q.WestThrow/(float)MeetPlan.ThrowTicks);highPoints.Set(q.EastThrow/(float)MeetPlan.ThrowTicks);
            opposingHead.Animate39(q.WestProved&&!q.Exited&&trip.OppCentre-Line.LocoLength*.5f>3550?Aspect.Clear:Aspect.Stop,false,trip.Elapsed);
        }
        void EnsureExtension()
        {
            if(extensionRoot!=null)return;
            extensionRoot=new GameObject("Coastal extension 705").transform;
            extensionRoot.SetParent(transform,false);
            extraBuilder=new SceneryMesh(meshes);var m=extraBuilder;buildParent=extensionRoot;
            var station=Area(CapePlan.Name,CapePlan.End-82,145);
            ExtStation39(station,CapePlan.End-77,7.37f,260);CapeTerminal.Build(m,route);StationFittings.Build(m,route,PlatformStop.Cape);m.Flush(station,"Maritime terminal, jetty and beacon",corridor);
            CapeTerminal.Buffer(m,route.At(CapePlan.End));
            capeBuffer45=m.Flush(station,"Cape stopping beam",corridor).gameObject;
            foreach(int z in new[]{-129,8})Label(station,route.At(CapePlan.End+z),5.6f,3.36f,-.126f,"СЕВЕРНЫЙ МЫС",.078f,Color.white);
            Label(station,route.At(CapePlan.End-74),8.06f,5.55f,-.63f,"СЕВЕРНЫЙ МЫС",.063f,Color.white);
            Board(m,CapePlan.Accel,"85",false);Board(m,CapePlan.Slow,"65",false);Board(m,CapePlan.Approach,"40",false);
            Board(m,CapePlan.End+Line.LocoLength/2,"ОП",true);
            BackSignal39(m,MeetPlan.LowClear);Signal(m,CapePlan.Distant);Signal(m,CapePlan.Signal);Signal(m,CapePlan.Exit);
            buildParent=null;
        }
        void AddExtra(int d)
        {
            if(!extraChunks.Add(d))return;
            streamed65++;lastChunk65=d;
            buildParent=extensionRoot;BuildChunk(extraBuilder,null,d,true);buildParent=null;
        }
        void StreamExtra(float metres,bool ultra)
        {
            if(!coast || extraChunks.Count>=(6050-3650)/100 || Mathf.Max(metres,Focus39(metres))<3650-(ultra?1460:895)*ViewSettings39.Scale-100)return;
            // Under a restored train and its tail there must be track immediately.
            // Further terrain is filled near-first, at most one new chunk per frame.
            int nearest=-1;float min=99999;float radius=(ultra?1460:895)*ViewSettings39.Scale;float cameraS=Focus39(metres);
            for(int d=3650;d<6050;d+=100)
            {
                if(rear61.Behind(d+50)>550||extraChunks.Contains(d))continue;
                if(d<=metres+20 && d+100>=metres-205){AddExtra(d);continue;}
                float dist=Mathf.Abs(d+50-cameraS);
                if(dist<min && dist<=radius){nearest=d;min=dist;}
            }
            if(nearest>=0)AddExtra(nearest);
        }

        Transform LocalChild(Transform parent,string name)
        {
            var o=new GameObject(name);o.transform.SetParent(parent,false);localOnly.Add(o);return o.transform;
        }
        public void SelectService(JourneyId service)
        {
            flora?.Restart72();lastView=float.NegativeInfinity;
            rear61.Reset();lastCamera39=float.NegativeInfinity;CameraFocus39=float.NaN;StationMessage37("СОСНОВАЯ  /  ПУТЬ I",false);selectedJourney=service;bool changed=coast!=CapePlan.Coastal(service) || meeting!=(service==JourneyId.Meet707);coast=CapePlan.Coastal(service);meeting=service==JourneyId.Meet707;
            if(coast)EnsureExtension();if(meeting)EnsureLoop();if(loopRoot!=null)loopRoot.gameObject.SetActive(meeting);
            foreach(var o in defaultCover)if(o.activeSelf==meeting)o.SetActive(!meeting);foreach(var p in frogs)SelectFrog(p,meeting);
            bool local=service==JourneyId.Local703 || coast;
            if(extensionRoot!=null)extensionRoot.gameObject.SetActive(coast);
            oldPortal.SetActive(!coast);
            if(forestHeading){forestHeading.text=meeting?"№ 707  ·  СЕВЕРНЫЙ МЫС":coast?"№ 705  ·  СЕВЕРНЫЙ МЫС":"№ 703  ·  ОЗЁРНАЯ";forestHeading.characterSize=coast?.0375f:.052f;}
            if(changed)lastView=float.NegativeInfinity;
            foreach(var o in localOnly)if(o.activeSelf!=local)o.SetActive(local);
            foreach(var o in legacyVegetation)if(o.activeSelf==local)o.SetActive(!local);
            displayCode=displaySeconds=-1;
        }
        string cachedGoal, cachedDeparture;
        string DepartureLabel(string goal)
        {
            if(cachedDeparture==null || cachedGoal!=goal){
                cachedGoal=goal;
                cachedDeparture="ПУТЬ I  /  "+goal;
            }
            return cachedDeparture;
        }
        public void PassengerBoard(Trip trip,float metres)
        {
            if(pack37!=null&&Mathf.Abs(metres)<330)StationMessage37(trip.DoorsLocked?(trip.OriginServed?"ПУТЬ I  /  ОТПРАВЛЕНИЕ":DepartureLabel(trip.GoalName)):"ПУТЬ I  /  ПОСАДКА",false);
            if(!trip.Local || !forestBoard || Mathf.Abs(metres-ServicePlan.Halt)>290)return;
            string dest39=trip.Return39?"ОБРАТНЫЙ / СОСНОВАЯ":meeting?"№ 707  ·  СЕВЕРНЫЙ МЫС":coast?"№ 705  ·  СЕВЕРНЫЙ МЫС":"№ 703  ·  ОЗЁРНАЯ";
            if(forestHeading&&forestHeading.text!=dest39)forestHeading.text=dest39;
            int c=trip.MidServed?4:trip.ServiceStop==PlatformStop.ForestHalt?
                trip.Doors==DoorPhase.Closing?3:trip.CanCloseDoors?2:1:0;
            int sec=c==1?Mathf.Max(0,Mathf.CeilToInt((trip.Return39?(int)(trip.Due*(1f-ServicePlan.Halt/(float)trip.EndMark))+12:ServicePlan.MidDepartureDue)-trip.Elapsed)):0;
            if(c==displayCode && sec==displaySeconds)return;
            displayCode=c;displaySeconds=sec;
            forestBoard.text=c==4?"РЕЙС ОТПРАВЛЕН":c==3?"ДВЕРИ ЗАКРЫВАЮТСЯ":c==2?"К ОТПРАВЛЕНИЮ":
                c==1?$"ПОСАДКА  ·  {sec} С":"ОТПР.  +"+ServicePlan.Clock(trip.Return39?(int)(trip.Due*(1f-ServicePlan.Halt/(float)trip.EndMark))+12:ServicePlan.MidDepartureDue);
        }

        Transform Area(string title, float centre, float extent)
        {
            var root = new GameObject(title);
            root.transform.SetParent(buildParent!=null?buildParent:transform,false);
            areas.Add((root,centre,extent));
            return root.transform;
        }

        public void UpdateView(float metres, bool ultra, bool redSignal)
        {
            player74=metres;
            Stream78(metres,ultra);
            double start65=Time.realtimeSinceStartupAsDouble;
            stationStage67=streamed65=rebuilt65=reused65=0;lastChunk65=-1;
            int priorCount=extraChunks.Count;StreamExtra(metres,ultra);Stream45(metres,ultra);StreamForest70(metres,ultra);
            bool initial = float.IsNegativeInfinity(lastView);
            if (initial || lastRed != redSignal)
            {
                foreach (var lights in controlled)
                {
                    lights.head.Set(SignalAspect34.Forward(lights.at,coast,redSignal));
                }
                lastRed = redSignal;
            }
            float cs=Focus39(metres);Stream61(cs);
            streamMs65=(Time.realtimeSinceStartupAsDouble-start65)*1000;
            if(priorCount==extraChunks.Count&&Mathf.Abs(lastView-metres)<10&&Mathf.Abs(lastCamera39-cs)<10&&drawRev39==ViewSettings39.Revision&&ultra==lastUltra)return;
            stripsSettled=false; // areas below may expose previously dormant recipes
            lastCamera39=cs;drawRev39=ViewSettings39.Revision;
            lastView = metres;
            lastUltra = ultra;
            foreach (var area in areas)
            {
                float radius = area.range < 0 ? (ultra ? 240 : 135)*Mathf.Min(2f, ViewSettings39.Scale) : area.range + (ultra ? 1300 : 730)*ViewSettings39.Scale;
                bool visible = Mathf.Abs(cs-area.centre)<=radius || Mathf.Abs(metres-area.centre)<=Mathf.Min(radius,210f+Mathf.Max(0,area.range));
                float back=rear61.Behind(area.centre);
                if(back>500+Mathf.Max(0,area.range)||area.range<0&&back>300)visible=false;
                if (area.group.activeSelf != visible) area.group.SetActive(visible);
            }
        }

        void Station(SceneryMesh m, int stop, string title)
        {
            var root = Area(title,stop-83,106);
            PassengerStation.Build(m,route.At(stop),stop != 0);
            StationFittings.Build(m,route,stop==0?PlatformStop.Sosnovaya:PlatformStop.Ozyornaya);
            m.Flush(root,title,corridor);
            for (int d = -126; d <= 14; d += 70)
                Label(root,route.At(stop+d),5.4f,3.46f,-.09f,title,.091f,Color.white);
        }

        void Board(SceneryMesh m, int d, string text, bool stopping, bool local=false)
        {
            var root = Area(text,d,0);
            if(local)root=LocalChild(root,"Local route marker");
            if(stopping){PlaceSign39(root,9,d,4.35f,180,true);return;}
            var pose = route.At(d);
            m.Frame(pose);
            m.Box(2.93f,.74f,0,.1f,3.14f,.1f,Paint(0x73767B,Steel));
            m.Box(2.93f,2.4f,0,1.02f,.87f,.11f,Paint(stopping ? 0xECEADE : 0x2B333A));
            m.Box(2.93f,2.4f,-.059f,.92f,.77f,.02f,Paint(stopping ? 0x153768 : 0xFCDA43));
            m.Flush(root,"Marker",corridor);
            Label(root,pose,2.93f,2.4f,-.083f,text,.065f,stopping ? Color.white : Color.black);
        }

        TextMesh Label(Transform root, TrackPose pose, float x, float y, float z, string title, float size, Color ink)
        {
            var label = new GameObject(title);
            label.transform.SetParent(root,false);
            label.transform.SetPositionAndRotation(pose.Position + pose.Rotation * new Vector3(x,y,z),pose.Rotation);
            var type = label.AddComponent<TextMesh>();
            type.font = Art.Font;
            type.anchor = TextAnchor.MiddleCenter;
            type.fontSize = 64;
            type.characterSize = size;
            type.color = ink;
            type.text = title;
            var renderer = label.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = lettering;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return type;
        }

        string boardHeading39,boardStatus39;bool boardDirty39=true;int boardSettle39;
        static void FitBoard39(TextMesh text,float maxWidth,float maxHeight){
            if(!text)return;
            var rr=text.GetComponent<MeshRenderer>();if(!rr)return;
            text.transform.localScale=Vector3.one;
            // Bounds are in local space, independent of track bearing, camera angle and DPI.
            var bounds=rr.localBounds;float width=bounds.size.x+2*Mathf.Abs(bounds.center.x);
            float height=bounds.size.y+2*Mathf.Abs(bounds.center.y);
            float fit=Mathf.Min(1f,Mathf.Min(maxWidth/Mathf.Max(.001f,width),maxHeight/Mathf.Max(.001f,height)));
            text.transform.localScale=Vector3.one*fit;
        }
        void OnEnable(){stripsSettled=false;flora?.Restart72();}
        void OnApplicationPause(bool paused){if(!paused)flora?.Restart72();}
        void OnApplicationFocus(bool focused){if(focused)flora?.Restart72();}
        void LateUpdate(){
            // Run once, after both controllers have positioned the actual lens.
            // Independent of gallery exit, missing Run, audio, grass and traffic.
            if(driver74&&controller74&&driver74.isActiveAndEnabled&&!controller74.Background64){
                PresentForest74(player74,driver74.transform.position,controller74.Ultra,controller74.RenderPressure);
            }
            if(!forestBoard||!forestHeading)return;if(!forestBoard.gameObject.activeInHierarchy||!forestHeading.gameObject.activeInHierarchy){boardDirty39=true;return;}
            if(boardDirty39||boardHeading39!=forestHeading.text||boardStatus39!=forestBoard.text)boardSettle39=3;
            if(boardSettle39<=0)return;boardSettle39--;
            boardDirty39=false;boardHeading39=forestHeading.text;boardStatus39=forestBoard.text;
            FitBoard39(forestHeading,4.40f,.38f);FitBoard39(forestBoard,4.40f,.36f);
        }
        void UpdateFont(Font font)
        {
            if (font == Art.Font){lettering.mainTexture = font.material.mainTexture;boardDirty39=true;}
        }

        readonly List<(SignalOptics34 head,int at)> returning39=new List<(SignalOptics34,int)>();
        SignalOptics34 BackSignal39(SceneryMesh m,int at){
            foreach(var b in returning39)if(b.at==at)return b.head;
            var root=Area("Обратный сигнал "+at,at,0);var p=route.At(at);
            var west=new TrackPose(p.Position,p.Rotation*Quaternion.Euler(0,180,0));
            var h=SignalOptics34.Build(m,root,west,corridor,signalPalette,meshes,5.45f,4.25f,false,null,pack37);
            if(pack37!=null)SignalFoundation37.Install(meshes,root,corridor,route,at,west,false);
            h.Set(at==GameBlock39.WestEnd?Aspect.Stop:Aspect.Clear);returning39.Add((h,at));return h;
        }
        internal const int ForkApproach69=Junction45.Toe-36,BranchReturn69=Junction45.Toe+228;
        internal static Aspect JunctionAspect69(FleetDrive35 r,bool reverse){
            if(CorridorTraffic56.JunctionReserved(r.CorridorTraffic)||reverse!=r.Return39)return Aspect.Stop;
            return r.Diverging?Aspect.Caution:Aspect.Clear;
        }
        internal static Aspect LoopAspect69(FleetDrive35 r){
            if(r.CorridorTraffic==null)return Aspect.Clear;
            float ahead=CorridorTraffic56.Limit(r.CorridorTraffic,r.Tail,MeetPlan.HighClear,1);
            return ahead<1?Aspect.Stop:ahead<600?Aspect.Caution:Aspect.Clear;
        }
        SignalOptics34 loopExit69,fork69,grove69,spur69;
        SignalOptics34 Protect69(SceneryMesh m,RailRoute path,int at,bool reverse){
            var root=Area("Маршрутный "+at,at,0);
            var p=path.At(at);
            if(reverse)p=new TrackPose(p.Position,p.Rotation*Quaternion.Euler(0,180,0));
            var h=SignalOptics34.Build(m,root,p,corridor,signalPalette,meshes,5.45f,4.25f,false,null,pack37);
            if(pack37!=null)SignalFoundation37.Install(meshes,root,corridor,path,at,p,false);
            h.Set(Aspect.Stop);
            return h;
        }
        internal void FleetSignals39(FleetDrive35 r,float front,float tail){
            KamenkaLights80(r);
            ForestLights72(r);
            var traffic=r.CorridorTraffic;
            if(meeting&&loopRoot!=null){
                highPoints.Set(r.OnSiding?0:traffic!=null?1-CorridorTraffic56.SidingPoints(traffic,false):1);
                lowPoints.Set(traffic!=null?CorridorTraffic56.SidingPoints(traffic,true):1);
            }
            float clock=r.Elapsed;foreach(var lamp in controlled){
                var a=r.Network&&lamp.at==CapePlan.Exit?(front>=CapePlan.Exit?Aspect.Stop:JunctionAspect69(r,false)):GameBlock39.Head(lamp.at,1,true,Aspect.Clear,tail,front,true,false,0,0);
                a=CorridorTraffic56.AspectFor(traffic,lamp.at,1,a);
                lamp.head.Animate39(a,GameBlock39.Blink(a,lamp.at),clock);
            }
            foreach(var lamp in returning39){
                var a=GameBlock39.Head(lamp.at,-1,true,Aspect.Clear,tail,front,true,false,0,0);
                a=CorridorTraffic56.AspectFor(traffic,lamp.at,-1,a);
                if(lamp.at==MeetPlan.LowClear&&traffic!=null&&CorridorTraffic56.Limit(traffic,MeetPlan.LowClear,front,-1)<1)
                    a=Aspect.Stop;
                lamp.head.Animate39(a,GameBlock39.Blink(a,lamp.at),clock);
            }
            if(meeting&&loopRoot!=null){
                loopExit69.Animate39(front>=MeetPlan.HighClear?Aspect.Stop:LoopAspect69(r),false,clock);
            }
            if(r.Network&&fork69!=null){
                fork69.Animate39(front>=ForkApproach69?Aspect.Stop:JunctionAspect69(r,false),false,clock);
                var reverse=tail>BranchReturn69?JunctionAspect69(r,true):Aspect.Stop;
                grove69.Animate39(r.Diverging?Aspect.Stop:reverse,false,clock);
                spur69.Animate39(r.Diverging?reverse:Aspect.Stop,false,clock);
            }
            if(meeting&&loopRoot!=null)opposingHead.Animate39(traffic!=null?CorridorTraffic56.SidingExit(traffic,r.Return39):r.OpposingStarted&&r.OpposingChain-FleetProfile36.FreightLead*.5f>3550?Aspect.Clear:Aspect.Stop,false,clock);
        }
        void Signal(SceneryMesh m, int d)
        {
            var root=Area("Signal "+d,d,0);
            bool distant=d==Line.Distant||d==CapePlan.Distant||d==CapePlan.Exit;
            Aspect? fixedAspect=null;
            var head=SignalOptics34.Build(m,root,route.At(d),corridor,signalPalette,meshes,5.45f,4.25f,distant,fixedAspect,pack37);
            if(pack37!=null)SignalFoundation37.Install(meshes,root,corridor,route,d,route.At(d),false);
            head.Set(SignalAspect34.Forward(d,coast,false));
            controlled.Add((head,d));if(d!=CapePlan.Exit)BackSignal39(m,d);
        }

        CrossVisual38 crossingVis;internal void RoadState38(Crossing38 r,float cleared=-1){crossingVis?.Present(r,cleared);}
        void OnDestroy()
        {
            if(pedestrians37!=null)foreach(var a in pedestrians37)a.Dispose();pack37?.Dispose();workers?.Dispose();
            grass?.Dispose();crossingVis?.Dispose();flora?.Dispose();shore?.Dispose();
            Font.textureRebuilt -= UpdateFont;
            foreach (Mesh mesh in meshes)
                Destroy(mesh);
            foreach(var mat in stock70)Destroy(mat);
            Destroy(corridor);
            Destroy(lettering);
            signalPalette?.Dispose();
        }
    }
}
