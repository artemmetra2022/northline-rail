using System;
using System.IO;
using UnityEngine;
namespace RailSim
{
    internal enum FleetPage35 { Depot, Confirm, Driving, Pause, Result }
    internal enum FleetView35 { Cab, RearCab, Train, Detail, Meet, Station, Platform39, Trackside39, Side39, Roof39, Passenger39, Free39, Loco39, Collector40 }

    /// Independent fixed-step routes. The old controller is suspended on its own menu and never sees these inputs.
    internal sealed partial class FleetHost35 : MonoBehaviour
    {
        internal FleetPage35 Page{get;private set;}
        internal FleetView35 View{get;private set;}
        internal FleetDrive35 Run{get;private set;}
        internal FleetJourney35 Pending{get;private set;}
        internal NorthLine Owner{get;private set;}
        internal bool Controls{get;private set;}
        internal bool PassengerView39=>View==FleetView35.Passenger39;
        internal bool Extended39=>(int)View>=6;
        internal bool Flying=>View==FleetView35.Free39;
        internal RailCamera39 Flight=>cinema39;
        internal void ReturnCamera(){ui.CancelCaptures();cinema39.Recenter();yaw=0;pitch=15;}
        readonly RailCamera39 cinema39=new RailCamera39();
        internal void Pair39(Vector2 pan,float spread){if(Extended39&&Page==FleetPage35.Driving)cinema39.Pair((Lens39)((int)View-6),pan,spread,yaw,pitch);}
        internal bool IsFreight=>Run!=null&&Run.Kind==FleetJourney35.Freight;
        internal string Status{get;private set;}="";
        internal bool DiskReady=>disk!=null;
        internal float ConsistLength{get;private set;}
        internal bool MeetingInView=>map79?Run?.Studio79 is StudioRun edited&&edited.Meeting79:TrafficCamera56(out _)||!opposingFault&&Run!=null&&Run.OpposingActive&&opposing!=null&&Mathf.Abs(Run.Position-Run.OpposingChain)<425f;
        internal bool FreightOK=>Vl85Rig35.Available&&FreightRig35.Available&&Vl85Cab38.Available;
        internal bool PassengerOK=>DoubleDeckRig35.Available;
        EdRig301 unit301;Vl10Rig58 ten58;
        FleetSave35 edDisk;
        internal FleetDrive35 EdSlot(Consist41 plan){
            if(disk==null)return null;
            return new FleetSave35(Application.persistentDataPath,plan).TryLoad(FleetJourney35.Passenger,out var saved)?saved:null;
        }
        internal void ResumeEd(Consist41 plan){var saved=EdSlot(plan);if(saved!=null)Begin(saved);}
        FleetSave35 disk;FleetPanel35 ui;RailWorld world;RollingStock old;DriverCab desk;RailRoute rail;Camera eye;RailAudio sound;
        FleetSpacing35 spacing;
        Vl85Rig35 stationMotor37;bool stationFault37;Func<float,TrackPose> stationPath37;
        internal bool StationNear37=>Run!=null&&(map79?
            Mathf.Abs(Run.Position-Run.Studio79.NearestDeck(Run.Position))<200:
            world.HasStation37&&Mathf.Abs(Run.Position)<260&&Run.Position<=Crossing38.Site+5f);
        internal bool StationShuntReady37=>!map79&&StationNear37&&!stationFault37&&Vl85Rig35.Available&&Run.ShuntAvailable37;
        internal void RequestStationShunt37(){
            if(Page!=FleetPage35.Driving||!StationShuntReady37)return;
            if(Run.RequestShunt37()){ResetPassengerLookR4();if(IsFreight){Focus38=false;ui.CancelCaptures();}Save(false);View=FleetView35.Station;yaw=pitch=0;ui.Refresh();}
        }
        internal void ShowStation37(){if(Page==FleetPage35.Driving&&StationNear37){ResetPassengerLookR4();if(IsFreight){Focus38=false;ui.CancelCaptures();}View=View==FleetView35.Station?FleetView35.Train:FleetView35.Station;yaw=pitch=0;ui.Refresh();}}
        void StationPresentation37(float s,Vector3 eyePos,bool ultra,float frame){
            if(!world.HasStation37)return;var r=Run;
            if(s>Crossing38.Site+5f||s< -460f){
                if(stationMotor37!=null){
                    stationMotor37.Dispose();stationMotor37=null;stationPath37=null;
                }
                return;
            }
            if(stationMotor37==null&&!stationFault37&&Vl85Rig35.Available)try{
                stationPath37=world.StationTrack37;stationMotor37=new Vl85Rig35(scene);stationMotor37.SetWireLimits(-300,100);
            }catch(Exception e)when(e is InvalidDataException||e is ArgumentException||e is IOException||e is InvalidOperationException){stationFault37=true;Debug.LogWarning("Станционный ВЛ85: "+e.Message);}
            if(stationMotor37!=null){if(!stationMotor37.Root.gameObject.activeSelf)stationMotor37.Root.gameObject.SetActive(true);
                float v=FleetDrive35.ShuntDistance37(r.ShuntTime37-(1-frame)*FleetDrive35.StepSeconds);
                stationMotor37.Present(stationPath37,19f-v,-v,eyePos,ultra,0,1);
                stationMotor37.Headlights(!Owner.Conditions.HeadOff,true);}
            string line=r.Built?"I  ·  "+r.Formation.Engine+"  ·  "+r.Formation.Service:IsFreight?"I  ·  801  ГРУЗОВОЙ":r.DoorsLocked?(r.Return39?"I  ·  709  СОСНОВАЯ":"I  ·  709  СЕВЕРНЫЙ МЫС"):"I  ·  709  ПОСАДКА";
            world.StationMessage37(line+"  /  "+(stationFault37?"II: НЕТ СОСТАВА":r.ShuntMessage37),stationMotor37!=null&&r.ShuntWhite37);
        }
        TrainWind freightWind;
        Transform scene,westRoot; FreightRig35[] cargo;DoubleDeckRig35[] coaches;Vl85Rig35 head,opposing;FleetBoarding35 boarding;FleetYard35 yard;
        Func<float,TrackPose> mainPath,westPath;
        
        float prevS,prevDoor,prevA,prevB,prevOpp,prevOppDist,yaw,pitch,nextSave,displayAt;
        bool active,hasF,hasP,savingIssue,opposingFault;
        bool oldF,oldP;
        internal bool HasShort(FleetJourney35 k)=>k==FleetJourney35.Freight?oldF:oldP;
        internal bool HasSave(FleetJourney35 k)=>k==FleetJourney35.Freight?hasF:hasP;
        internal void Bind(NorthLine owner,RailRoute route,RailWorld scenery,RollingStock stock,DriverCab cab,Camera cam,RailAudio audio,bool editorRide=false)
        {Owner=owner;rail=route;world=scenery;old=stock;desk=cab;eye=cam;sound=audio;mainPath=rail.At;sidingPath=s=>PassingAlignment.At(rail,s);westPath=s=>PassingAlignment.West(rail,-s);
         map79=editorRide;
         if(!map79)try{var dir=Application.persistentDataPath;if(!string.IsNullOrEmpty(dir)){
             disk=new FleetSave35(Path.Combine(dir,"northline-fleet-038"));
             disk.ImportPrevious37(Path.Combine(dir,"northline-fleet-037"));
             disk.ImportPrevious36(Path.Combine(dir,"northline-fleet-036"));
             var oldDir=Path.Combine(dir,"northline-fleet-035");
             oldF=FleetSave35.ShortSlotExists(oldDir,FleetJourney35.Freight);oldP=FleetSave35.ShortSlotExists(oldDir,FleetJourney35.Passenger);
         }}
         catch(Exception e)when(e is IOException||e is UnauthorizedAccessException||e is ArgumentException||e is NotSupportedException){disk=null;}
         ui=gameObject.AddComponent<FleetPanel35>();ui.Bind(this);}
        void ReadSlots(){hasF=disk!=null&&disk.TryLoad(FleetJourney35.Freight,out _);hasP=disk!=null&&disk.TryLoad(FleetJourney35.Passenger,out _);}
        internal void OpenHub(){gameObject.SetActive(true);active=true;Page=FleetPage35.Depot;Status="";Controls=false;ReadSlots();ui.Rebuild();}
        internal bool PreparingMap79=>map79&&Run==null;
        bool wantObserver39;
        internal void Choose(FleetJourney35 k,bool resume)=>Choose39(k,resume,false);
        internal void Choose39(FleetJourney35 k,bool resume,bool observer){
            if(Page!=FleetPage35.Depot)return;
            if(k==FleetJourney35.Freight?!FreightOK:!PassengerOK){Status="Модель не входит в эту частную комплектацию.";ui.Rebuild();return;}
            if(resume){if(disk!=null&&disk.TryLoad(k,out var data)){Begin(data);return;}
                Status="Точка продолжения не найдена или повреждена.";ReadSlots();ui.Rebuild();return;}
            wantObserver39=observer;if(HasSave(k)||HasShort(k)){Pending=k;Page=FleetPage35.Confirm;ui.Rebuild();return;}
            var fresh=new FleetDrive35(k);fresh.SetObserver39(wantObserver39);Begin(fresh);
        }
        internal void Confirm(bool replace){
            if(Page!=FleetPage35.Confirm)return;if(!replace){Page=FleetPage35.Depot;ui.Rebuild();return;}
            // Replace only after visuals and the simulation really started; a failed asset does not erase the old run.
            var fresh=new FleetDrive35(Pending);fresh.SetObserver39(wantObserver39);Begin(fresh);
        }
        ChizhikController recoveryTram;
        internal void StartRecovery()
        {
            if(Page!=FleetPage35.Depot)return;
            if(!FreightOK || !Resources.Load<GameObject>("Chizhik018"))
            {Status="Нет модели ВЛ85 или Чижика";ui.Rebuild();return;}
            Begin(FleetDrive35.Recovery());
        }
        void PlaceRecovery(float s)
        {
            float at=spacing.Centre(Run.Coupled?s:FleetDrive35.Pickup,0);
            var centre=rail.At(at);
            recoveryTram.transform.SetPositionAndRotation(centre.Position,centre.Rotation);
            float Bend(float distance)=>Mathf.DeltaAngle(centre.Rotation.eulerAngles.y,rail.At(at+distance).Rotation.eulerAngles.y);
            recoveryTram.SetArticulation(Bend(10),Bend(-10));
            recoveryTram.SetManualSpeed(Page==FleetPage35.Driving&&Run.Coupled?Run.Speed*3.6f:0);
        }
        internal void RestartPaused()
        {
            if((Page!=FleetPage35.Pause && Page!=FleetPage35.Result) || Run==null)return;
            if(map79){RestartMap79();return;}
            if(Run.Sort78!=null){Begin(FleetDrive35.Marshall78());return;}
            if(Run.Yard77!=null){Begin(FleetDrive35.Yelovaya77());return;}
            var fresh=Run.Network?FleetDrive35.RouteRun(Run.Formation,Run.Origin45,Run.Diverging,Run.Return39,Run.Observer39,Run.ExtensionStops):Run.FreeTem?FleetDrive35.FreeRide(Run.FreeStart):Run.Built?FleetDrive35.FromConsist(Run.Formation):Run.Diesel?FleetDrive35.TemJob(Run.Duty,Run.TowVL):Run.Rescue?FleetDrive35.Recovery():Run.OneOff?FleetDrive35.Mission(Run.Duty):new FleetDrive35(IsFreight?FleetJourney35.Freight:FleetJourney35.Passenger);
            if(Run.FromShed)fresh.StartInShed();
            if(Run.Network)fresh.Schedule76(Run.Roster76);
            if(Run.FullShift76)fresh.BeginShift76();
            if(Run.Cold62)fresh.Prepare62();
            Begin(fresh);
        }
        void Begin(FleetDrive35 fresh){
            cinema39.Reset();ClearVisuals();Run=fresh;if(!map79)Run.EnableCorridorTraffic();Status="";Controls=false;savingIssue=false;opposingFault=false;stationFault37=false;
            try{
                scene=new GameObject("Служебное депо • активный рейс").transform;scene.SetParent(transform,false);
                if(map79)rail.WireEnd45=Run.WireEnd;
                else {world.SelectService(JourneyId.Meet707); Align45();world.UpdateView(Run.Position,Owner.Ultra,false);}
                old.FleetCoachBodies35(false);old.gameObject.SetActive(!IsFreight&&!Run.Ed);
                edDisk=Run.Ed&&!Run.Network&&disk!=null?new FleetSave35(Application.persistentDataPath,Run.Formation):null;desk.gameObject.SetActive(false);
                if(IsFreight){
                    if(Run.Diesel)tem=new TemRig42(scene);
                    else if(Run.Twin58)ten58=new Vl10Rig58(scene,Run);
                    else {head=new Vl85Rig35(scene);head.SetWireLimits(Run.FromShed?PantographGeometry35.ShedWire:PantographGeometry35.MinWire,Run.WireEnd);head.SetWireRoute(rail,false);}
                    if(Run.Built)Build41();
                    else if(Run.Rescue)
                    {
                        world.TramOnDuty=true;
                        recoveryTram=Instantiate(Resources.Load<GameObject>("Chizhik018"),scene,false).GetComponent<ChizhikController>();
                        recoveryTram.SetPantographs(false,false);
                        recoveryTram.SetLights(true,false,true);
                        recoveryTram.SetIndicators(true,true);
                        spacing=new FleetSpacing35(Run.LeadLength,34.2f);
                        ConsistLength=spacing.Length;
                        cargo=Array.Empty<FreightRig35>();
                    }
                    else
                    {
                        BuildFreight40();
                    }
                }else if(Run.Built)Build41();
                else{
                    coaches=new DoubleDeckRig35[FleetProfile36.CoachCount];var pitch=new float[coaches.Length];
                    for(int i=0;i<coaches.Length;i++){coaches[i]=new DoubleDeckRig35(scene);pitch[i]=coaches[i].Length;}
                    spacing=FleetSpacing35.Passenger(RollingStock.LocoLength,pitch);ConsistLength=spacing.Length;
                    boarding=new FleetBoarding35(scene,rail,coaches,Owner.FleetSkins35(),spacing);
                }
                Page=FleetPage35.Driving;Rear38=Run.Network?IsFreight&&Run.Return39:Run.FreeTem?Run.Reverse:Run.RearDuty38;Focus38=false;View=Rear38?FleetView35.RearCab:FleetView35.Cab;FocusR4=ZoomR4=false;yaw=pitch=0;SnapPrevious();sound.ResetSound();Owner.FleetBoundary35();
                if(Run.Sorting77||Run.Sort78!=null){Rear38=false;View=FleetView35.Train;}
                if(Run.Rescue||Run.PickingUp)View=FleetView35.Detail;
                if(Run.Duty==Duty40.Storm)Owner.BeginStorm40();
                if(Run.Built&&!Run.FreeTem&&!Run.Ed&&!Run.Network)View=FleetView35.Train;
                if(Run.FromShed)shedExit=world.OpenShed(scene,rail);
                if(!map79){PrepareTraffic56();PrepareWest();}
                if(Run.Network)feel76=new CabFeel76(scene,Run);
                // Finish the UI transition before saving. LateUpdate owns the first
                // camera placement and audio mix, just as on subsequent frames.
                ui.Rebuild();
                if(Owner.Sound&&!Owner.Background64)AudioListener.pause=false;
                Save(false);nextSave=Run.Elapsed+25;
            }catch(Exception e)when(e is InvalidDataException||e is IOException||e is ArgumentException||e is InvalidOperationException){
                Debug.LogWarning("Fleet035: "+e.Message);ClearVisuals();ReturnDepot("Данные состава не прошли проверку. Старая поездка сохранена.");
            }
        }
        bool Save(bool visible){
            if(map79){if(visible)Status="Карта редактора · без записи рейса";return true;}
            if(Run!=null && (Run.Network||Run.OneOff&&!Run.Ed)){if(visible)Status=Run.Network?"Разовый рейс без сохранения":Run.FreeTem?"Свободная поездка без сохранения":Run.Built?"Схема сохранена. Прогресс рейса не записывается.":"Разовое задание без сохранения";return true;}
            if(Run==null||Run.Finished)return false;var slot=Run.Ed?edDisk:disk;bool ok=slot!=null&&slot.Save(Run);
            savingIssue=!ok;if(visible||!ok)Status=ok?"Поездка сохранена.":"Не удалось записать поездку. Эта сессия доступна в памяти.";
            return ok;
        }
        internal readonly Passenger48 Rider=new Passenger48();
        readonly RideMotion48 motion48=new RideMotion48();
        internal bool CanRide48=>Saloon41&&(Run.Ed||coaches!=null&&coaches.Length>0)&&!Walk.Active&&!Run.Emergency&&(!Run.OneOff||Run.Built);
        internal void Ride48(){
            if(Page!=FleetPage35.Pause||!CanRide48||Rider.Active)return;
            bool auto=Run.Observer39;
            Run.SetObserver39(true);
            if(!Run.Observer39)return;
            if(Run.Ed)Rider.Start(auto,false,Run.Formation.Code.Length,null,true);
            else Rider.Start(auto,true,coaches.Length,Run.Built?coachSlots41:null);
            Page=FleetPage35.Driving;Controls=false;Owner.FleetBoundary35();
            SelectCamera((int)FleetView35.Passenger39);
        }
        internal void Return48(){
            if(!Rider.Active)return;
            Run.SetObserver39(Rider.WasAuto);Rider.End();
            Page=FleetPage35.Driving;Owner.FleetBoundary35();SelectCamera(0);
        }
        internal readonly Walk44 Walk=new Walk44();
        internal void ToggleWalk(){
            if(Run?.Sort78!=null)return;
            if(Run!=null&&Run.Yard77!=null&&(Run.Sorting77||Run.Front>FirYard77.First))return;
            if(Page!=FleetPage35.Driving&&Page!=FleetPage35.Pause)return;
            if(!Walk.Active&&!Run.Stopped)return;
            bool boarding=Walk.Active;
            if(boarding)Walk.End();
            else{
                Run.SetObserver39(false);Run.SetPower(0);Run.SetBrake(1);
                float s=Run.Position,door=Run.Ed?(unit301.Rear?spacing.Centre(s,Run.Formation.Count-1)-7.23f:s+7.23f):s+(Run.Diesel?-5:(Rear38?-1:1)*(spacing.LeadLength*.5f-3));
                var path=new FootPath44(spacing.LeadEnd(s),Tail40(s),door,true,true,Run.OnSiding,Run.LineEnd,Run.Yard45);
                path.Studio79=Run.Studio79;
                path.Tram=!map79&&world.HasStation37&&!Run.Rescue;
                if(Run.Rescue&&!Run.Coupled)path.Park(spacing.LastEnd(FleetDrive35.Pickup)-.5f,FleetDrive35.Pickup-spacing.LeadLength*.5f+.5f);
                if(Run.Duty==Duty40.Assist&&Run.PickingUp)path.Park(spacing.LastEnd(Run.PickupMark)-.5f,Run.PickupMark-spacing.LeadLength*.5f+.5f);
                if(Run.Duty==Duty40.Shunt&&Run.PickingUp){
                    float edge=Run.JobTarget-spacing.LeadLength*.5f-FleetProfile36.Span(Run.WagonCount40);
                    path.Park(Run.JobTarget-spacing.LeadLength*.5f-FleetProfile36.Span(Run.WagonCount40+3)-.5f,edge+.5f,Run.OnSiding?MeetPlan.Spacing:0);
                }
                Walk.Start(path,Run.Ed?unit301.Rear:Rear38);
            }
            Page=FleetPage35.Driving;Controls=false;Owner.FleetBoundary35();
            SelectCamera(boarding?0:(int)FleetView35.Train);
        }
        internal void Pause(){
            if(Page==FleetPage35.Driving){
                Page=FleetPage35.Pause;if(link77)link77.Stop();feel76?.Silence();Controls=false;SnapPrevious();Save(true);sound.ResetSound();Owner.FleetBoundary35();ui.Rebuild();
            }else if(Page==FleetPage35.Pause){Page=FleetPage35.Driving;Status=savingIssue?Status:"";SnapPrevious();Owner.FleetBoundary35();ui.Rebuild();}
        }
        internal void ToDepot(string note=""){
            if(Page==FleetPage35.Driving||Page==FleetPage35.Pause){if(!Save(false)&&Run!=null&&!Run.Finished){Status="Сохранение не удалось. Можно продолжить или выйти без записи.";Page=FleetPage35.Pause;ui.Rebuild();return;}}
            ReturnDepot(note);
        }
        internal void ExplicitDiscard(){if(Page==FleetPage35.Pause&&savingIssue)ReturnDepot("Незаписанный прогресс оставлен.");}
        internal bool SaveProblem=>savingIssue;
        void ReturnDepot(string note){
            if(map79){ReturnMap79(note);return;}
            ClearVisuals();Run=null;Page=FleetPage35.Depot;Status=note;Controls=false;
            old.gameObject.SetActive(true);old.FleetCoachBodies35(true);old.ShowLoco(true);old.SetDoors(0);old.Place(0,1,JourneyId.Clear);
            desk.gameObject.SetActive(false);world.SelectService(JourneyId.Clear);world.UpdateView(0,Owner.Ultra,false);sound.FleetSilence35();Owner.FleetDepotCamera35();ReadSlots();ui.Rebuild();
        }
        internal void Leave(){
            if(Page!=FleetPage35.Depot)return;active=false;ClearVisuals();gameObject.SetActive(false);Owner.LeaveFleet35();
        }
        void SnapPrevious(){if(Run==null)return;SnapshotTraffic56();prevS=Run.Position;prevDoor=Run.DoorTravel;prevA=Run.PantographATravel;prevB=Run.PantographBTravel;prevOpp=Run.OpposingChain;prevOppDist=Run.OpposingDistance;}
        void Update(){
            if(!active||Owner.Background64)return;Owner.Energy61(Page==FleetPage35.Driving);ui.ReadInput();if(!active)return;
            if(ui.InGallery)ui.GalleryInput();
            if(Page==FleetPage35.Pause)ui.RefreshDisplay34();
            if(Input.GetKeyDown(KeyCode.Escape)){if(ui.ClosePausePanel())return;
                switch(Page){case FleetPage35.Depot:Leave();return;case FleetPage35.Confirm:Confirm(false);return;case FleetPage35.Result:ToDepot();return;default:if(Controls){ToggleControls();return;}Pause();return;}
            }
            if(Page!=FleetPage35.Driving)return;
            if(Run.ShiftBusy76||Run.Sorting77||Run.Sort78!=null){
                Owner.FleetDisplay35(true);
                if(Time.unscaledTime>=displayAt){ui.Refresh();displayAt=Time.unscaledTime+.095f;}
                return;
            }
            if(Rider.Active){Owner.FleetDisplay35(true);if(Input.GetKeyDown(KeyCode.X))Return48();return;}
            if(Input.GetKeyDown(KeyCode.X)){ToggleWalk();return;}
            if(Walk.Active){Owner.FleetDisplay35(true);ui.WalkValues(Walk);return;}
            if(Input.GetKeyDown(KeyCode.F4))SelectCamera(Flying?0:(int)FleetView35.Free39);
            else if(Input.GetKeyDown(KeyCode.C))CameraNext();
            if(Flying){
                if(Input.GetKeyDown(KeyCode.Home))ReturnCamera();
                cinema39.MouseLook(ref yaw,ref pitch);
            }else if(Rider.Ready()&&Walk.KeysReady()&&cinema39.DrivingKeysReady()){
                if(Input.GetKey(KeyCode.W))Run.SetPower(Run.Power+Time.deltaTime);if(Input.GetKey(KeyCode.S))Run.SetPower(Run.Power-Time.deltaTime);
                if(Run.Ed||Run.Chs||Run.Ermak){
                    if(Input.GetKeyDown(KeyCode.D))Run.EdValve(Run.EdStep+1);
                    if(Input.GetKeyDown(KeyCode.A))Run.EdValve(Run.EdStep-1);
                }else {
                if(Input.GetKey(KeyCode.D))Run.SetBrake(Run.Brake+Time.deltaTime);if(Input.GetKey(KeyCode.A))Run.SetBrake(Run.Brake-Time.deltaTime);
                }
            }
            if(Input.GetKeyDown(KeyCode.R))Reverse();if(Input.GetKeyDown(KeyCode.Space))Run.ToggleEmergency();
            if(Input.GetKeyDown(KeyCode.Return))Operate();if(Input.GetKeyDown(KeyCode.H))Horn();if(Input.GetKeyDown(KeyCode.P))KeyPower42();
            if(Input.GetKeyDown(KeyCode.B))ToggleControls();
            if(Run.Ed){
                if(Input.GetKeyDown(KeyCode.F))Owner.ToggleHeadlamps();
                if(Input.GetKeyDown(KeyCode.J))Owner.ToggleWeatherWipers();
                if(Input.GetKeyDown(KeyCode.L))Owner.ToggleCabLamp();
                if(Input.GetKeyDown(KeyCode.V)&&Run.Stopped&&Run.Power==0){unit301.Switch(Run);SelectCamera(0);}
            }
            if(IsFreight){if(Input.GetKeyDown(KeyCode.O)&&!Run.Diesel)Run.TogglePantographB();if(Input.GetKeyDown(KeyCode.V))CabSwitch38();if(Input.GetKeyDown(KeyCode.F))Key38(VlKey38.Light);if(Input.GetKeyDown(KeyCode.J))Key38(VlKey38.Wiper);if(Input.GetKeyDown(KeyCode.L))Key38(VlKey38.Dome);}
            Owner.FleetDisplay35(true);
            if(Time.unscaledTime>=displayAt){ui.Refresh();displayAt=Time.unscaledTime+.095f;}
        }
        void FixedUpdate(){
            if(!active||Owner.Background64||Page!=FleetPage35.Driving||Run==null)return;
            SnapPrevious();if(head!=null)head.EastSiding=Run.OnSiding;
            bool a=Run.Twin58?Run.Vl10Contact(false,Run.Position,Run.PantographATravel).InContact:!Run.Ed&&!Run.Diesel&&(IsFreight?head.FeedContact(false,DrivePath,Run.Position,Run.PantographATravel):map79?Run.Studio79.Contact(Run.Position,Run.PantographATravel,6.765f,PantographGeometry35.StripZ).InContact:PantographGeometry35.ContactAt(JourneyId.Meet707,Run.Position,Run.PantographATravel,Run.WireEnd,Run.Diverging).InContact);
            bool b=Run.Twin58?Run.Vl10Contact(true,Run.Position,Run.PantographBTravel).InContact:head!=null&&head.FeedContact(true,DrivePath,Run.Position,Run.PantographBTravel);
            if(helper!=null)Run.SetHelperContact(helper.FeedContact(false,mainPath,Run.Position-head.Length,Run.PantographATravel) ||
                helper.FeedContact(true,mainPath,Run.Position-head.Length,Run.PantographBTravel));
            float nose=Run.Return39?Run.Tail:Run.Front;
            if(!map79&&Run.Sort78==null&&!Run.Sorting77&&!Run.Rescue&&(!Run.CustomJob||Run.Duty==Duty40.Double))Owner.StepWalker(Run,Run.FreeTem?Run.Direction:Run.CabSign39,Run.FreeTem&&Run.Reverse?Run.Tail:nose,true,Run.Observer39);
            Run.Climate=Owner.CurrentClimate;
            bool card76=Run.ShiftBusy76;
            if(!card76&&!Run.Sorting77&&Run.Sort78==null)CheckKlub();
            var prior=Run.Phase;bool load=Run.Loaded;var door=Run.Doors;
            bool wasYard=Run.Yard45;
            Run.Step(a,b);
            motion48.Capture79(Run);
            if(wasYard!=Run.Yard45)Align45();
            if(Run.Finished){Owner.FinishTest57();Rider.End();Walk.End();Owner.ClearWalker();Page=FleetPage35.Result;Controls=false;if((Run.Ed&&!Run.Network&&edDisk!=null&&!edDisk.TryClear(Run.Kind))||(!Run.OneOff&&disk!=null&&!disk.TryClear(Run.Kind)))Status="Финиш засчитан; прежняя точка на диске могла сохраниться.";
                SnapPrevious();Owner.FleetBoundary35();ui.Rebuild();return;}
            if(card76!=Run.ShiftBusy76){
                if(Run.ShiftBusy76){Controls=false;Rider.End();Walk.End();Owner.ClearWalker();}
                ui.Rebuild();
            }
            if(prior!=Run.Phase||load!=Run.Loaded||door!=Run.Doors||Run.Elapsed>=nextSave){Save(false);nextSave=Run.Elapsed+25;}
        }
        internal void Operate(){if(Page!=FleetPage35.Driving)return;if(Run.Rescue){bool coupled=Run.Coupled;Run.TowAction();if(!coupled&&Run.Coupled)View=FleetView35.Train;}
            else if(Run.CustomJob){
                int before=Run.Stage40;Run.JobAction();
                if(before!=Run.Stage40 && (Run.Duty==Duty40.Shunt||Run.Duty==Duty40.Assist)){
                    View=Run.PickingUp?FleetView35.Detail:FleetView35.Train;yaw=pitch=0;
                }
            }else if(Run.PassengerService)Run.ToggleDoor();
            else if(Run.Built)SelectCamera((int)(View==FleetView35.Train?FleetView35.Cab:FleetView35.Train));
            else Run.SetLoaded(!Run.Loaded);
            ui.Refresh();}
        internal void Reverse(){if(Page!=FleetPage35.Driving||Run.Ed&&!CanReverseR4)return;if(IsFreight){Key38(VlKey38.Reverse);return;}Run.SetReverser(Run.Ed?(Run.Direction==1?0:Run.Direction==0?-1:1):Run.Direction<0?1:-1);ui.Refresh();}
        internal void Horn(){if(Page==FleetPage35.Driving){Owner.SignalWalker();if(Owner.Sound){if(Run.Chs)ten58.SignalChs(false);else if(Run.Ed)unit301.Signal(false);else sound.Horn();}}}
        internal void ToggleControls(){if(Page!=FleetPage35.Driving)return;if(!IsFreight){FocusPassengerR4();return;}Desk38();}
        bool assistant72;
        internal int CameraIndex => assistant72&&(CabR4||IsCab38)?1:View==FleetView35.RearCab?0:(int)View;
        internal string CameraLabel(int n)
        {
            if(n>=6)return RailCamera39.Name((Lens39)(n-6));
            switch((FleetView35)n)
            {
                case FleetView35.RearCab:return "Помощник";
                case FleetView35.Cab:return Rear38||Run.Return39||Run.Ed&&unit301.Rear?"Кабина II":"Кабина I";
                case FleetView35.Train:return "Состав";
                case FleetView35.Detail:return Detail40;
                case FleetView35.Meet:return "Разъезд";
                case FleetView35.Station:return "Станция";
                default:return null;
            }
        }
        internal bool CanUseCamera(int n)
        {
            if(n==(int)FleetView35.Collector40&&Run.Diesel)return false;
            if(map79&&n==(int)FleetView35.Platform39)return Mathf.Abs(Run.Position-Run.Studio79.NearestDeck(Run.Position))<=240;
            if(n>=6)return RailCamera39.Available((Lens39)(n-6),Saloon41,Run.Position,true,true,Run.LineEnd);
            if(n==(int)FleetView35.Meet)return MeetingInView;
            if(n==(int)FleetView35.Station)return StationNear37;
            return n!=1||(!Walk.Active&&!Rider.Active);
        }
        internal void CameraNext()
        {
            if(Page!=FleetPage35.Driving)return;
            int n=CameraIndex;
            do { n=(n+1)%14; } while(n==(int)FleetView35.Station || !CanUseCamera(n));
            SelectCamera(n);
        }
        internal void SelectCamera(int n)
        {
            if(Page!=FleetPage35.Driving || !CanUseCamera(n))return;
            ui.CancelCaptures();
            if(IsFreight)Focus38=false;else ResetPassengerLookR4();
            // Menu slot 1 is an eye position, not a physical change of cab.
            assistant72=n==1;
            if(assistant72)n=0;
            View=n==0&&IsFreight&&Rear38?FleetView35.RearCab:(FleetView35)n;
            yaw=0;pitch=Flying?15:0;
            cinema39.Reset();
            Present(1);
            ui.Rebuild();
        }
        internal void Look(Vector2 delta){
            if(Page!=FleetPage35.Driving||Controls)return;
            if(Rider.Active){Rider.Look(delta);return;}
            if(Walk.Active){Walk.Pan(delta);return;}
            if(Flying){yaw=Mathf.DeltaAngle(0,yaw-ViewSettings39.X(delta.x)*.17f);pitch=Mathf.Clamp(pitch+ViewSettings39.Y(delta.y)*.15f,-89,89);return;}
            if(!IsFreight&&View==FleetView35.Cab){yaw=Mathf.Clamp(yaw-ViewSettings39.X(delta.x)*(FocusR4?.088f:.135f),-108,108);pitch=Mathf.Clamp(pitch+ViewSettings39.Y(delta.y)*(FocusR4?.080f:.105f),-30,36);return;}
            yaw-=ViewSettings39.X(delta.x)*.11f;pitch+=ViewSettings39.Y(delta.y)*.095f;bool cabin=View==FleetView35.Cab||View==FleetView35.RearCab;
            yaw=cabin?Mathf.Clamp(yaw,-108,108):Mathf.Repeat(yaw+180,360)-180;pitch=Mathf.Clamp(pitch,cabin?-30:-10,38);
        }
        partial void SourceMix39(float s,bool cabin,ref bool handled);
        void LateUpdate(){
            if(active&&!Owner.Background64&&ui.InGallery)GalleryFrame();
            if(!active||Owner.Background64||Run==null||!(Page==FleetPage35.Driving||Page==FleetPage35.Pause||Page==FleetPage35.Result))return;
            float t=Page==FleetPage35.Driving?Mathf.Clamp01((Time.time-Time.fixedTime)/Time.fixedDeltaTime):1;
            try{Present(t);}
            finally{
                // A failed scenery update must not leave the depot mute latched.
                var r=Run;
                float s=Mathf.Lerp(prevS,r.Position,t);
                bool cabin=View==FleetView35.Cab||View==FleetView35.RearCab;
                bool mixed39=false;
                SourceMix39(s,cabin,ref mixed39);
                if(!mixed39)sound.FleetMix35(r.Kmh,s,r.EffectiveTraction,r.BrakeCylinder,r.TractionAvailable,
                    Page==FleetPage35.Driving&&Owner.Sound,cabin);
            }
        }
        internal string ViewName=>CameraIndex==1?"Помощник":Extended39?RailCamera39.Name((Lens39)((int)View-6)):View==FleetView35.Cab?(Run!=null&&(Run.Return39||Run.Ed&&unit301.Rear)?"Кабина II":"Кабина I"):View==FleetView35.RearCab?"Кабина II":View==FleetView35.Station?"Станция":View==FleetView35.Train?"Состав":View==FleetView35.Meet?"Разъезд":Detail40;
        void PrepareWest()
        {
            if(Run.OpposingActive && opposing==null && Vl85Rig35.Available){
                try{westRoot=new GameObject("Встречный ВЛ85 • боковой путь").transform;westRoot.SetParent(scene,false);opposing=new Vl85Rig35(westRoot);opposing.SetWireRoute(rail,true);westRoot.gameObject.SetActive(false);}
                catch(Exception e)when(e is InvalidDataException||e is IOException||e is ArgumentException||e is InvalidOperationException){
                    // An optional traffic packet must not end a valid passenger duty or retry every frame.
                    Debug.LogWarning("Fleet035 optional passing stock: "+e.Message);opposingFault=true;opposing?.Dispose();opposing=null;
                    if(westRoot){westRoot.gameObject.SetActive(false);Destroy(westRoot.gameObject);westRoot=null;}
                    if(View==FleetView35.Meet){View=FleetView35.Train;yaw=pitch=0;}
                }
            }
        }
        CabFeel76 feel76;
        RailWorld.ShedExit shedExit;
        void Present(float t){
            shedExit?.Show(Run);
            var r=Run;float s=Mathf.Lerp(prevS,r.Position,t),door=Mathf.Lerp(prevDoor,r.DoorTravel,t),a=Mathf.Lerp(prevA,r.PantographATravel,t),b=Mathf.Lerp(prevB,r.PantographBTravel,t);
            double begin57=NorthLine.Clock57;
            bool ultra=Owner.Ultra&&Owner.RenderPressure<2;var pos=eye.transform.position;
            bool cabin=View==FleetView35.Cab||View==FleetView35.RearCab;
            if(IsFreight){
                if(r.Diesel)tem.Snow69(cabin&&Owner.CabSnow39&&Owner.CabPrecip39>.018f);
                if(r.Sort78!=null)Present78(s,pos,ultra);
                else if(r.Diesel)tem.Present(DrivePath,s,r,pos,cabin,!Owner.Conditions.HeadOff,Owner.Conditions.CabOn,Page==FleetPage35.Driving,Owner.Sound);
                else if(r.Twin58)ten58.Present(DrivePath,s,pos,cabin&&!Walk.Active&&!Rider.Active,Rear38,!Owner.Conditions.HeadOff,Owner.Conditions.CabOn,
                    Owner.WipersActive,Page==FleetPage35.Driving?Mathf.Min(.1f,Time.unscaledDeltaTime):0,Owner.CabPrecip39,Owner.CabSnow39,a,b);
                else {head.EastSiding=r.OnSiding;head.Present(DrivePath,s,s,pos,ultra,a,b);head.Headlights(!Owner.Conditions.HeadOff,r.RearDuty38);head.ShowCab38(cabin,View==FleetView35.RearCab,ultra,r,Owner.Conditions.CabOn,!Owner.Conditions.HeadOff,Owner.WipersActive,cabin?NextSignalR4(out _):default(Aspect),Page==FleetPage35.Driving?Mathf.Min(.25f,Time.unscaledDeltaTime):0,Owner.CabPrecip39,Owner.CabSnow39,Safety);}
                if(r.Twin58&&!r.Ermak&&cabin&&!Walk.Active&&!Rider.Active){
                    var indication=r.FromShed&&r.Front<FleetDrive35.ShedCentre+27
                        ?(r.GateLocked?Aspect.Stop:Aspect.Clear):NextSignalR4(out _);
                    ten58.Repeat(Rear38,indication);
                }
                if(r.Chs)ten58.RollChs(Owner.Sound&&Page==FleetPage35.Driving,cabin);
                if(r.Rescue)PlaceRecovery(s);
                if(!r.Built)PresentFreight40(s,pos,ultra,a,b);
            }else if(r.Ed){
                unit301.TickCab(this,Page==FleetPage35.Driving?Mathf.Min(.1f,Time.unscaledDeltaTime):0);
                unit301.Present(rail,s,r,door,pos,ultra,cabin&&!Walk.Active&&!Rider.Active,Owner.Conditions.CabOn,!Owner.Conditions.HeadOff,Safety,Page==FleetPage35.Driving&&Owner.Sound);
            }else{
                old.Place(s,a,JourneyId.Meet707);old.ShowLoco(!cabin);old.UpdateDetail(pos,Owner.Ultra,Owner.RenderPressure);
                if(!r.Built)for(int i=0;i<coaches.Length;i++)coaches[i].Present(mainPath,spacing.Centre(s,i),s,pos,ultra,door,true);
            }
            if(r.Yard77!=null)Present77(s,pos,ultra);
            else if(r.Built&&!r.Ed&&r.Sort78==null)Present41(s,pos,ultra,door);
            double ai57=NorthLine.Clock57;NorthLine.stock57=ai57-begin57;
            if(View==FleetView35.Station&&!StationNear37){View=FleetView35.Train;yaw=pitch=0;}
            if(View==FleetView35.Meet&&!MeetingInView){View=FleetView35.Train;yaw=pitch=0;}
            bool westNeeded=!opposingFault&&r.OpposingActive&&opposing!=null&&Mathf.Abs(s-r.OpposingChain)<(ultra?850:470);
            if(westNeeded&&opposing!=null){
                if(!westRoot.gameObject.activeSelf)westRoot.gameObject.SetActive(true);
                float ch=Mathf.Lerp(prevOpp,r.OpposingChain,t);opposing.Present(westPath,-MeetPlan.Arc(ch),Mathf.Lerp(prevOppDist,r.OpposingDistance,t),pos,ultra,1,0);opposing.Headlights(true,false);
            }else if(westRoot&&westRoot.gameObject.activeSelf)westRoot.gameObject.SetActive(false);

            double path57=NorthLine.Clock57;NorthLine.traffic57=path57-ai57;
            if(Rider.Active)Rider.Step(Page==FleetPage35.Driving);
            if(!map79)world.Follow61(s,ConsistLength,r.Return39,!cabin||Walk.Active||Rider.Active||Mathf.Abs(yaw)>70||Rear38&&!r.Return39);
            world.CameraFocus39=r.Sort78!=null?Focus78(s):Rider.Active?(r.Ed?(Rider.Path.Car==0?s:s-r.Formation.Offset(Rider.Path.Car-1)):spacing.Centre(s,Rider.Path.Slot))+Rider.Path.Z:Walk.Active?Walk.Path.S:r.Sorting77&&r.Yard77.Camera==1?r.Front:Extended39?cinema39.StreamChain(s,(Lens39)((int)View-6)):s;
            if(!map79)world.UpdateView(s,Owner.Ultra,false);
            NorthLine.world57=NorthLine.Clock57-path57;
            bool doorOpen=!r.DoorsLocked;
            bool transfer=r.Built&&r.Formation.Hauled>0&&r.Formation.Wagons==0;
            float lead=spacing.LeadEnd(s),tail=Tail40(s);
            if(!map79)world.FleetSigns35(!r.PassengerService,lead,tail,!r.PassengerService?"ПРОХОД БЕЗ ОСТАНОВКИ":r.Ed?(doorOpen?"ПОСАДКА • ЭД4М":"ЭД4М • №6201"):doorOpen?"ПОСАДКА • ДВУХЭТАЖНЫЙ":"ДВУХЭТАЖНЫЙ • ПО РАСПИСАНИЮ",r.Return39,transfer,r.Network?r.Terminus45:null);
            if(!map79){world.FleetSignals39(r,r.Sort78==null?lead:-800,r.Sort78==null?tail:-850);world.RoadState38(r.VisibleCrossing38,r.Duty==Duty40.Crossing?r.RoadClear01:-1);}
            PositionCam(s);
            Transform frame69=null;
            if(cabin&&!Walk.Active&&!Rider.Active&&Page==FleetPage35.Driving){
                frame69=r.Ed?unit301.FreeLensFrame69:r.Twin58?ten58.Body(Rear38):r.Diesel?tem.Body:IsFreight?head.CabTransform38:desk.transform;
            }
            if(assistant72&&frame69){
                Vector3 seat=r.Ed?new Vector3(-.735f,1.565f,-.51f):
                    r.Chs?new Vector3(-.80f,3.726f,8.183f):
                    r.Ermak?new Vector3(-.815f,3.33f,6.86f):
                    r.VL10?new Vector3(-.825f,3.675f,6.15f):
                    r.Diesel?(Rear38?new Vector3(1.26f,3.105f,-4.99f):new Vector3(-1.26f,3.105f,-5.28f)):
                    IsFreight?new Vector3(-.80f,1.47f,-.15f):
                    new Vector3(desk.NewCab39?-1.46f:-1.48f,0,0);
                eye.transform.position=frame69.TransformPoint(seat);
            }
            ui.CabLens69(eye,frame69,IsFreight?null:desk,this,r.Diesel&&Rear38);
            if(Rider.Active&&Page==FleetPage35.Driving)ui.PassengerValues48(Rider,r.Kmh,r.TargetName);
            if(frame69)motion48.Coupling79(eye,rail,s,t,Focus38||FocusR4,r.Yard77!=null);
            else motion48.Rest79();
            if(Rider.Active)
                motion48.Apply(eye,rail,world.CameraFocus39,r.Speed,Rear38||r.Return39,false,
                    Page==FleetPage35.Driving,r.Network,r.Network&&!r.Diverging,true,true);
            if(Page==FleetPage35.Driving)
                feel76?.Mix(r,r.Ed&&cabin&&!Walk.Active&&!Rider.Active?unit301.CabRoom76:frame69,ten58,r.Ed?r.EdRearCab:Rear38,s,Owner.Sound);
            else feel76?.Silence();
            pos=eye.transform.position;
            double visuals67=NorthLine.Clock57;
            if(!map79)CameraVisuals67(pos,ultra,t,s);
            NorthLine.traffic57+=NorthLine.Clock57-visuals67;
            if(!map79){StationPresentation37(s,pos,ultra,t);world.StationTime37(r.Elapsed,pos,ultra);}
            float windSpeed = Page==FleetPage35.Driving ? r.Kmh : 0f;
            if (IsFreight)
            {
                Transform nose=r.Twin58?ten58.Body(r.RearDuty38):r.Diesel?tem.Body:r.RearDuty38?head.RearBody:head.Body;
                if (!freightWind) freightWind = nose.gameObject.AddComponent<TrainWind>();
                freightWind.Present(windSpeed,nose);
            }
            else if(r.Ed){
                if(!freightWind)freightWind=unit301.Head.gameObject.AddComponent<TrainWind>();
                freightWind.Present(windSpeed,unit301.Head);
            }else old.GrassWind.Present(windSpeed);
            if(map79)Owner.PresentMap79((StudioRun)r.Studio79,world.CameraFocus39,pos,ultra,t);
            else world.UpdateEnvironment(s,pos,Owner.Ultra,Owner.RenderPressure,Page==FleetPage35.Driving?Time.unscaledDeltaTime:0);
            boarding?.Present(r,s,door,pos,ultra);yard?.Present(r,pos,Owner.Ultra);
            Owner.FleetWeather35(s,pos,cabin&&!IsFreight&&!r.Ed,Page==FleetPage35.Driving,r.Elapsed);
            var fx=Owner.StartArcs40(Page==FleetPage35.Driving);
            if(fx!=null){
                if(r.Ed)unit301.Arcs(fx);
                else if(r.Twin58)ten58.Arcs(fx);
                else if(head!=null)fx.Loco(0,head,r.Speed,a,b,r.PantographACommand,r.PantographBCommand);
                else if(!r.Diesel&&!r.Ed)fx.Passenger(old,r.Speed,a,r.PantographACommand);
                if(helper!=null)fx.Loco(2,helper,r.Speed,a,b,r.PantographACommand,r.PantographBCommand);
                if(westNeeded&&opposing!=null)fx.Loco(4,opposing,r.OpposingSpeed,1,0,true,false);
                fx.End();
            }

        }
        void PositionCam(float s){
            if(Walk.Active){
                Walk.Path.YardEngine=stationMotor37!=null?Run.ShuntCentre37:float.NaN;
                Walk.Place(eye,rail,Page==FleetPage35.Driving);return;
            }
            var r=Run;
            if(r.Sort78!=null){SortCam78(s);return;}
            if(r.Sorting77&&r.Yard77.Camera!=2){Inspect77(s);return;}
            var pose=rail.At(s);
            if(!IsFreight&&r.Return39&&View==FleetView35.Cab)pose=new TrackPose(pose.Position,pose.Rotation*Quaternion.Euler(0,180,0));
            bool cabin=View==FleetView35.Cab||View==FleetView35.RearCab;eye.nearClipPlane=cabin?.045f:.12f;eye.fieldOfView=cabin?62:49;
            if(desk.gameObject.activeSelf!=(cabin&&!IsFreight&&!r.Ed))desk.gameObject.SetActive(cabin&&!IsFreight&&!r.Ed);
            if(Rider.Active){if(r.Ed)Rider.Place(eye,unit301.Coach(Rider.Path.Car),unit301.Coach(Rider.Path.Adjacent));else Rider.Place(eye,coaches[Rider.Path.Car].Body);return;}
            if(r.Ed&&unit301.Camera(eye,View,FocusR4,ZoomR4,yaw,pitch))return;
            if(cabin){
                if(r.Twin58){ten58.Seat(eye,Rear38,Focus38,yaw,pitch);return;}
                if(r.Diesel){tem.Seat(eye,Rear38,Focus38,yaw,pitch);return;}
                if(IsFreight){var p=head.CabTransform38;if(!p)return;eye.nearClipPlane=.037f;eye.fieldOfView=Focus38?68f:61f;
                    eye.transform.SetPositionAndRotation(p.TransformPoint(Focus38?Vl85Cab38.DeskEye:Vl85Cab38.Seated),p.rotation*Quaternion.Euler((Focus38?27f:7f)+pitch,yaw,0));return;}
                Vector3 p0=pose.Position+pose.Rotation*new Vector3(.75f,3.59f,9.35f);
                desk.transform.SetPositionAndRotation(p0,pose.Rotation);
                Vector3 seat=FocusR4?p0+pose.Rotation*(ZoomR4?new Vector3(-.09f,.025f,-.075f):new Vector3(NorthLine.DeskEyeX30,NorthLine.DeskEyeY30,NorthLine.DeskEyeZ30)):p0;
                eye.fieldOfView=ZoomR4?52:FocusR4?70:60;eye.nearClipPlane=.052f;
                eye.transform.SetPositionAndRotation(seat,pose.Rotation*Quaternion.Euler((ZoomR4?23f:FocusR4?NorthLine.DeskPitch30:8f)+pitch,yaw,0));
                var phase=r.Doors==FleetDoor35.Locked?DoorPhase.Locked:r.Doors==FleetDoor35.Opening?DoorPhase.Opening:r.Doors==FleetDoor35.Closing?DoorPhase.Closing:DoorPhase.Exchange;
                Aspect next=NextSignalR4(out _);NextTargetR4(out float distanceToTarget,out int targetLimit);
                desk.SetInstruments(r.Kmh,r.Power,r.Brake,r.Direction*r.CabSign39,(int)r.MaxKmh,r.Emergency,r.DistanceToTarget*r.CabSign39,next,r.BrakeCylinder,phase,Owner.FleetDarkR4,distanceToTarget,targetLimit,r);
                desk.DrawPanelR4(r.DoorsLocked,CanReverseR4,r.Direction*r.CabSign39,r.Emergency,r.Stopped,CollectorR4,r.DoorCommandAvailable&&r.DoorsLocked,r.DoorCommandAvailable&&r.Doors==FleetDoor35.Open);return;
            }
            bool depotBore=r.FromShed&&s>=Tunnel49.DepotIn-35&&
                (View==FleetView35.Train?Tail40(s):s)<=Tunnel49.DepotOut+35;
            if(!Flying&&View!=FleetView35.Passenger39&&View!=FleetView35.Roof39&&
                (depotBore||(rail.Branch45&&s>=Tunnel49.Start-35&&(View==FleetView35.Train?Tail40(s):s)<=Tunnel49.End+35))){
                // Wide orbit cameras would end up inside rock. Follow from the
                // service walkway, looking down the flank of the moving train.
                float sign=r.Return39?-1:1;
                var side=rail.At(s-sign*9);
                var point49=side.Position+side.Rotation*new Vector3(3.41f,2.52f,0);
                eye.nearClipPlane=.055f;eye.fieldOfView=67;
                eye.transform.SetPositionAndRotation(point49,side.Rotation*Quaternion.Euler(
                    Mathf.Clamp(pitch,-55,55),(r.Return39?180:0)-sign*9+yaw,0));return;
            }
            if(Extended39){
                if(View==FleetView35.Platform39&&(map79?Mathf.Abs(s-r.Studio79.NearestDeck(s))>240:!RailCamera39.Available(Lens39.Platform,Saloon41,s,true,true,r.LineEnd))){View=FleetView35.Trackside39;cinema39.Reset();}
                bool rearShoe=IsFreight&&!r.PantographACommand&&r.PantographBCommand;
                cinema39.Place((Lens39)((int)View-6),eye,rail,s,r.Reverse,r.LineEnd,true,true,spacing.LeadLength,r.Ed?unit301.Motor:Saloon41?coaches[0].Body:null,Saloon41,yaw,pitch,Page==FleetPage35.Driving,
                    r.Ed?unit301.Head:r.Twin58?ten58.Body(rearShoe):r.Diesel?tem.Body:!IsFreight?old.CoachBody(0):rearShoe?head.RearBody:head.Body,
                    r.Chs?3.75f:r.Ermak?4.22f:r.Twin58?Vl10Rig58.Shoe:!IsFreight?PantographGeometry35.StripZ:rearShoe?-Vl85Rig35.ShoeZ:Vl85Rig35.ShoeZ,r.Studio79?.NearestDeck(s)??-1);return;
            }
            Vector3 center;Quaternion rot;float range,az,el;
            if(View==FleetView35.Station){var pt=rail.At(map79?r.Studio79.NearestDeck(s)-64:r.ShuntRequested37?r.ShuntCentre37:20);
                center=pt.Position+pt.Rotation*new Vector3(r.ShuntRequested37?-3.2f:-2,3.8f,0);rot=pt.Rotation;range=r.ShuntRequested37?37:56;az=59;el=23;}
            else if(View==FleetView35.Detail&&r.Built&&!Saloon41){
                Transform unit=HauledBody41??(cargo.Length>0?cargo[0].Body:r.Twin58?ten58.Body(false):r.Diesel?tem.Body:IsFreight?head.Body:old.CoachBody(0));
                center=unit.TransformPoint(new Vector3(0,2.4f,0));rot=unit.rotation;range=18;az=70;el=18;
            }
            else if(View==FleetView35.Detail&&r.Ed){center=unit301.Motor.TransformPoint(new Vector3(1.7f,2.3f,Ed301.Door(false,1)));rot=unit301.Motor.rotation;range=5;az=74;el=12;}
            else if(View==FleetView35.Detail&&Saloon41){var c=coaches[0];center=c.Body.TransformPoint(c.ThresholdLocal+Vector3.up*1.1f);rot=c.Body.rotation;range=4.8f;az=75;el=13;}
            else if(View==FleetView35.Detail&&r.Rescue){
                var q=rail.At(spacing.Centre(r.Coupled?s:FleetDrive35.Pickup,0)+(r.Coupled?0:17));
                center=q.Position+Vector3.up*1.6f;rot=q.Rotation;range=r.Coupled?28:15;az=82;el=19;
            }
            else if(View==FleetView35.Detail&&r.CustomJob){
                bool road=r.Duty==Duty40.Crossing,dual=r.Duty==Duty40.Double;
                float approach=r.PickingUp?Mathf.Clamp((s-r.JobTarget)*.5f,0,15):0;
                float focus=r.Duty==Duty40.Assist?s-r.LeadLength*.5f:Tail40(s);
                var q=DrivePath(road?Crossing38.Site:dual?s-r.LeadLength:focus-approach);
                center=q.Position+Vector3.up*(dual?3:1.55f);rot=q.Rotation;
                range=road?24:dual?39:12+approach;az=road?47:dual?58:46;el=road?25:dual?17:20;
            }
            else if(View==FleetView35.Detail){var c=cargo[1];center=c.Body.TransformPoint(new Vector3(0,2.1f,0));rot=c.Body.rotation;range=14.5f;az=62;el=22;}
            else if(View==FleetView35.Meet&&map79){
                var p=((StudioRun)r.Studio79).OpposingPose79();
                center=p.Position+p.Rotation*new Vector3(0,2.8f,0);rot=p.Rotation;range=36;az=60;el=14;
            }
            else if(View==FleetView35.Meet&&TrafficCamera56(out var trafficPose)){
                center=trafficPose.Position+trafficPose.Rotation*Vector3.up*2.8f;rot=trafficPose.Rotation;range=36;az=60;el=14;
            }
            else if(View==FleetView35.Meet&&opposing!=null){var p=opposing.Body;center=p.position+p.rotation*new Vector3(0,2.8f,0);rot=p.rotation;range=36;az=60;el=14;}
            else{float len=spacing.LeadEnd(s)-Tail40(s);var q=DrivePath(spacing.LeadEnd(s)-len*.5f);center=q.Position+q.Rotation*Vector3.up*2;rot=q.Rotation;range=Mathf.Max(28,len*.76f);az=55;el=17;}
            var angle=rot*Quaternion.Euler(-(el+pitch),az+yaw,0);var point=center+angle*Vector3.forward*range;
            eye.transform.SetPositionAndRotation(point,Quaternion.LookRotation(center-point,rot*Vector3.up));
        }
        internal void ObserverToggle39(){
            if(Page!=FleetPage35.Pause||Run.OneOff&&!Run.Network&&!Run.Ed)return;Run.SetObserver39(!Run.Observer39);Save(true);ui.Rebuild();
        }
        internal void Turn39(){
            if(Page!=FleetPage35.Result||Run==null||!Run.Turn39())return;
            assistant72=false;Rear38=IsFreight&&Run.RearDuty38;View=Rear38?FleetView35.RearCab:FleetView35.Cab;
            Focus38=FocusR4=ZoomR4=false;Controls=false;yaw=pitch=0;Page=FleetPage35.Driving;
            SnapPrevious();sound.ResetSound();Owner.FleetBoundary35();Present(1);Save(false);nextSave=Run.Elapsed+25;ui.Rebuild();
        }
        void ClearVisuals(){
            Clear78();Clear77();
            feel76?.Silence();feel76=null;
            shedExit?.Dispose();shedExit=null;
            CloseGallery();
            if(rail!=null){rail.Branch45=rail.Yard45=false;rail.WireEnd45=PantographGeometry35.CoastWireEnd;}
            if(world&&!map79)world.SelectNetwork45(false,false);
            assistant72=false;Rider.End();Walk.End();
            ClearTraffic56();
            ten58?.Dispose();ten58=null;unit301?.Dispose();unit301=null;edDisk=null;
            tem?.ReleaseSnow69();tem=null;towed42?.Dispose();towed42=null;ClearBuilt41();helper?.Dispose();helper=null;
            if(Owner){Owner.FinishTest57();Owner.EndStorm40();Owner.StopArcs40();}
            if(world&&Run!=null&&Run.Duty==Duty40.Crossing)world.RoadState38(default);
            recoveryTram=null;if(world)world.TramOnDuty=false;
            if(Owner)Owner.ClearWalker();
            stationMotor37?.Dispose();stationMotor37=null;boarding?.Dispose();boarding=null;yard?.Dispose();yard=null;
            if(cargo!=null){foreach(var c in cargo)c?.Dispose();cargo=null;}
            if(coaches!=null){foreach(var c in coaches)c?.Dispose();coaches=null;}
            head?.Dispose();head=null;opposing?.Dispose();opposing=null;westRoot=null;
            freightWind=null;
            if(scene){scene.gameObject.SetActive(false);Destroy(scene.gameObject);scene=null;}
        }
        void OnApplicationPause(bool p){
            if(!active||Owner==null)return;
            Owner.Suspend64(p);
            if(p&&Page==FleetPage35.Driving)Pause();
        }
        void OnApplicationFocus(bool focused){
            if(!active||Owner==null)return;
            Owner.Focus64(focused);
            if(!focused&&Page==FleetPage35.Driving)Pause();
        }
        void OnApplicationQuit(){if(active&&Run!=null&&!Run.Finished)Save(false);}
        void OnDestroy(){if(map79&&!active)return;if(active&&Run!=null&&!Run.Finished)Save(false);ClearVisuals();}
    }
}
