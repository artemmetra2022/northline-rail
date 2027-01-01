using UnityEngine;

namespace RailSim
{
    public enum ScreenMode { Menu, Running, Paused, Result }

    public sealed partial class NorthLine : MonoBehaviour
    {
        enum View { Cab, Front, Chase, Panorama, Doors, Platform39, Trackside39, Side39, Roof39, Passenger39, Free39, Loco39, Collector40 }

        public Trip Run { get; private set; }
        public ScreenMode Page { get; private set; }
        public bool Ultra { get; private set; }
        public bool Sound { get; private set; }
        public bool CabFocus { get; private set; }
        public bool DoorCamera => view == View.Doors;
        public bool IsCab => view == View.Cab;
        string notice = "";
        float noticeUntil;
        public string Notice => Time.unscaledTime < noticeUntil ? notice : "";
        public int FrameCap { get; private set; }
        RailRoute route;
        RailWorld world;
        PlatformPassengers crowd;WeatherEffects weatherFx;OpposingStock otherTrain;float previousOppArc;
        RollingStock consist;
        DriverCab cab;
        DriverUI ui;
        Daylight sky;
        RailAudio railAudio;
        Camera eye;
        View view;
        float yaw, pitch, previousPosition, previousDoor, previousPanto35=1f;

        internal string CameraName39=>Extended39?RailCamera39.Name((Lens39)((int)view-5)):"Камера";
        internal void ChangeRange39(){ViewSettings39.CycleRange();sky.Apply(Ultra,RenderPressure);if(enabled&&world&&Run!=null)world.UpdateView(Run.Position,Ultra,Run.Red);}
        internal bool PassengerView39=>view==View.Passenger39;
        internal bool Extended39=>(int)view>=5;
        internal bool Flying=>view==View.Free39;
        internal RailCamera39 Flight=>cinema39;
        internal void ReturnCamera(){ui.CancelCaptures();cinema39.Recenter();yaw=0;pitch=15;}
        readonly RailCamera39 cinema39=new RailCamera39();
        internal void Pair39(Vector2 pan,float spread){if(Extended39 && Page==ScreenMode.Running)cinema39.Pair((Lens39)((int)view-5),pan,spread,yaw,pitch);}
        void Start()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            Application.runInBackground=false;
#endif
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Input.multiTouchEnabled = true;
            Input.simulateMouseWithTouches = false;
            Time.fixedDeltaTime = Trip.StepSeconds;
            ViewSettings39.Load();InitialWeather();InitialPerformance();InitialDesk();
            Ultra = PlayerPrefs.GetInt("Ultra", 1) != 0;
            Sound = PlayerPrefs.GetInt("Sound", 1) != 0;
            FrameCap = RenderBudget.ValidRate(PlayerPrefs.GetInt("TargetFps",60));
            ApplyDisplay34();
            eye = new GameObject("Driver view").AddComponent<Camera>();
            eye.tag = "MainCamera";
            eye.gameObject.AddComponent<AudioListener>();
            sky = new GameObject("Afternoon").AddComponent<Daylight>();
            sky.Initialize(eye);
            route = new RailRoute();
            world = new GameObject("Сосновая — Озёрная").AddComponent<RailWorld>();
            world.Initialize(route);
            world.BindForest74(eye,this);
            consist = new GameObject("ЭП20 + 4").AddComponent<RollingStock>();
            consist.Initialize(route);otherTrain=new OpposingStock(transform,route,consist);
            crowd=new GameObject("Пассажиры платформ").AddComponent<PlatformPassengers>();crowd.Initialize(route,consist);world.StationCrowd37(crowd.FleetSkins35());
            cab = new GameObject("Кабина").AddComponent<DriverCab>();
            cab.Initialize();
            weatherFx=new WeatherEffects(transform,cab.transform,route,sky);
            railAudio = gameObject.AddComponent<RailAudio>();
            railAudio.Initialize();
            OpenStorage();OpenPracticeStorage31();
            Menu();
            PositionCamera(0);
            ui = gameObject.AddComponent<DriverUI>();
            ui.Initialize(this);
        }

        public void Menu()
        {
            if(InPractice31)LeavePractice31();else BeforeMenu();
            if(SelectedSeason==Season.Auto)RefreshCalendar();
            FinishTest57();Page = ScreenMode.Menu;
            Run = new Trip(false);
            ResetScene(View.Front);
        }

        void ResetScene(View mode)
        {
            Rider.End();Walk.End();ClearWalker();eventRun=null;
            previousOppArc=Run.Meeting?Run.Traffic.Arc:0;previousPosition = previousDoor = 0;previousPanto35=Run.PantographTravel;atmosphere.Glass.Restore(null,0);
            notice = ""; noticeUntil = 0;
            consist.SetDoors(0);
            consist.SetDoorLights(DoorPhase.Locked);
            cab.ResetControlPanel();
            ResetPerformance();
            consist.Place(0,Run.PantographTravel,Run.Journey);
            if(Run.Meeting)otherTrain.Prepare();
            world.SelectService(Run.Journey);
            world.UpdateView(0, Ultra, Run.Red);
            railAudio.ResetSound();
            SetView(mode);
            if (ui) ui.Rebuild();
        }

        void SetView(View mode)
        {
            LeaveInstrumentView(false);cinema39.Reset();view = mode;
            assistant72=false;CabFocus=false;
            if (ui) ui.CancelCaptures();
            else cab.ClearDirectInput();
            yaw=0;pitch=Flying?15:0;
            bool driver = view == View.Cab;
            cab.gameObject.SetActive(driver);
            consist.ShowLoco(!driver);
            eye.nearClipPlane = driver ? .052f : .2f;
            eye.fieldOfView = Page == ScreenMode.Menu ? 38 : driver ? 60 : 48;
        }

        static readonly string[] BaseViews={"Кабина","Спереди","За поездом","Панорама","Двери"};
        bool assistant72;
        internal int CameraIndex => assistant72?13:(int)view;
        internal string CameraLabel(int n) => n==13?"Помощник":n<5?BaseViews[n]:RailCamera39.Name((Lens39)(n-5));
        internal bool CanUseCamera(int n) => n==13?!Rider.Active&&!Walk.Active:n<5 || RailCamera39.Available((Lens39)(n-5),true,Run.Position,Run.Local,Run.Coastal);
        internal void SelectCamera(int n)
        {
            if(Page!=ScreenMode.Running || !CanUseCamera(n))return;
            bool wasFlying=Flying;
            SetView(n==13?View.Cab:(View)n);
            assistant72=n==13;
            if(assistant72)Tell("Место помощника");
            if(wasFlying!=Flying)ui.Rebuild();
            if(Extended39)Tell(CameraLabel(n));
            ui.RefreshDrivingView();
            ObservePracticeCamera31();
        }
        public void CycleCamera()
        {
            int n=CameraIndex;
            do { n=(n+1)%14; } while(!CanUseCamera(n));
            SelectCamera(n);
        }
        public void ToggleDoorCamera() {bool flight=Flying;SetView(DoorCamera ? View.Cab : View.Doors);if(flight)ui.Rebuild();ui.RefreshDrivingView();ObservePracticeCamera31();}
        public void ToggleDeskView()
        {
            bool want = !CabFocus;
            SetView(View.Cab);
            CabFocus=want;
            if(want) {yaw=DeskYaw30; eye.fieldOfView=70;}
            ui.Rebuild();ObservePracticeCamera31();
        }
        void Tell(string text)
        {
            notice=text; noticeUntil=Time.unscaledTime+2.6f;
        }
        public void RequestOpen()
        {
            if(Run.CanOpenDoors) {Run.OpenDoors();noticeUntil=0;MarkCheckpointSoon();}
            else if(Run.State==RunState.Driving)
            {
                if(!Run.Stopped) Tell("Сначала полностью остановите поезд");
                else if(Run.Emergency) Tell("Сначала сбросьте экстренное торможение");
                else if(Run.Power>0) Tell("Снимите тягу перед открытием дверей");
                else Tell("Открытие только у метки платформы");
            }
        }
        public void RequestClose()
        {
            if(Run.CanCloseDoors) {Run.CloseDoors();noticeUntil=0;MarkCheckpointSoon();}
            else if(Run.DoorsLocked) Tell("Двери уже закрыты");
            else Tell(Run.DispatchWait>0?"Дождитесь времени отправления":"Дождитесь окончания обслуживания");
        }
        public void DoorCommand()
        {
            if(Run.DoorsLocked) RequestOpen();
            else RequestClose();
        }
        public void Look(Vector2 delta)
        {
            if (Page != ScreenMode.Running) return;
            if(Rider.Active){Rider.Look(delta);return;}
            if(Walk.Active){Walk.Pan(delta);return;}
            if(Flying){yaw=Mathf.DeltaAngle(0,yaw-ViewSettings39.X(delta.x)*.17f);pitch=Mathf.Clamp(pitch+ViewSettings39.Y(delta.y)*.15f,-89,89);return;}
            yaw -= ViewSettings39.X(delta.x) * (CabFocus ? .088f : .135f);
            pitch += ViewSettings39.Y(delta.y) * (CabFocus ? .080f : .105f);
            if (view == View.Cab) yaw = Mathf.Clamp(yaw, -108, 108);
            if (view == View.Doors) yaw = Mathf.Clamp(yaw,-54,54);
            pitch = Mathf.Clamp(pitch, view == View.Cab ? -30 : -10, 36);
        }

        internal readonly Passenger48 Rider=new Passenger48();
        readonly RideMotion48 motion48=new RideMotion48();
        internal bool CanRide48=>!InPractice31&&!Walk.Active&&!Run.Emergency;
        internal void Ride48(){
            if(Page!=ScreenMode.Paused||!CanRide48||Rider.Active)return;
            bool auto=Run.Observer39;
            Run.SetObserver39(true);
            if(!Run.Observer39)return;
            SetView(View.Passenger39);
            Rider.Start(auto,false,RollingStock.CoachCount);
            TogglePause();
        }
        internal void Return48(){
            if(!Rider.Active)return;
            Run.SetObserver39(Rider.WasAuto);Rider.End();
            SetView(View.Cab);
            if(Page==ScreenMode.Paused)TogglePause();else ui.Rebuild();
        }
        internal readonly Walk44 Walk=new Walk44();
        internal void ToggleWalk(){
            if(InPractice31||Page!=ScreenMode.Running&&Page!=ScreenMode.Paused)return;
            if(Walk.Active){Walk.End();SetView(View.Cab);}
            else{
                if(!Run.Stopped)return;
                Run.SetObserver39(false);Run.SetPower(0);Run.SetBrake(1);
                SetView(View.Front);
                Walk.Start(new FootPath44(Run.Position+RollingStock.LocoLength*.5f,Run.Position-MeetPlan.PlayerTail,
                    Run.Position+(Run.Return39?-8:8),Run.Local,Run.Coastal,false){Tram=world.HasStation37},Run.Return39);
            }
            if(Page==ScreenMode.Paused)TogglePause();else ui.Rebuild();
        }
        public void TogglePause()
        {
            if(PracticeQuestion31){AnswerPractice31(false);return;}
            if(NewRunQuestion){AnswerNew(false);return;}
            if (Page == ScreenMode.Running) { LeaveInstrumentView(true);StopPerformance();Page = ScreenMode.Paused; railAudio.ResetSound(); }
            else if (Page == ScreenMode.Paused) { Page = ScreenMode.Running; StopPerformance(true); }
            else return;
            previousPosition=Run.Position;
            previousDoor=Run.DoorTravel;previousPanto35=Run.PantographTravel;
            consist.Place(previousPosition,Run.PantographTravel,Run.Journey);
            if (Page==ScreenMode.Paused) {consist.SetDoors(previousDoor);SaveNow();}
            ui.Rebuild();
        }

        void OnApplicationFocus(bool focused)
        {
            Focus64(focused);
            if (!focused && Page==ScreenMode.Running && ui) TogglePause();
        }

        void OnApplicationPause(bool paused)
        {
            Suspend64(paused);
            if (!paused || !ui) return;
            if (Page==ScreenMode.Running) TogglePause();
            else if (Page==ScreenMode.Paused) SaveNow();
        }

        public void ToggleQuality()
        {
            Ultra = !Ultra;
            ResetPerformance();
            if(enabled && Run!=null)world.UpdateView(Run.Position, Ultra, Run.Red);
            PlayerPrefs.SetInt("Ultra", Ultra ? 1 : 0);
            PlayerPrefs.Save();
            if(Page==ScreenMode.Paused)SaveNow();
        }

        public void CycleFrameCap()
        {
            FrameCap = RenderBudget.NextRate(FrameCap);ResetPerformance();
            ApplyDisplay34();
            PlayerPrefs.SetInt("TargetFps",FrameCap);
            PlayerPrefs.Save();
            if(Page==ScreenMode.Paused)SaveNow();
        }

        public void ToggleSound()
        {
            Sound = !Sound;
            PlayerPrefs.SetInt("Sound", Sound ? 1 : 0);
            PlayerPrefs.Save();
            if(Page==ScreenMode.Paused)SaveNow();
        }

        public void Horn()
        {
            if(Page==ScreenMode.Running)SignalWalker();
            if (Sound) railAudio.Horn();
        }

        void Update()
        {
            if(Background64)return;
            ProcessSaves();TickPracticeSaves31();
            PollPerformance();ui.RefreshDisplay34();
            ui.ReadInput();
            if (Input.GetKeyDown(KeyCode.Escape) && !ui.TryCloseGraphics() && !ui.TryCloseEnvironment() && !ui.TryCloseDispatch() && !ui.TryClosePractice31() && !ui.TryCloseJourneyMenu()) TogglePause();
            if (Page != ScreenMode.Running) return;
            if(Rider.Active){if(Input.GetKeyDown(KeyCode.X))Return48();return;}
            if(Input.GetKeyDown(KeyCode.X)){ToggleWalk();return;}
            if(Walk.Active){ui.WalkValues(Walk);return;}
            if(Input.GetKeyDown(KeyCode.M)&&Run.Meeting){ui.OpenDispatch();return;}
            if(Input.GetKeyDown(KeyCode.F4))SelectCamera(Flying?0:(int)View.Free39);
            else if (Input.GetKeyDown(KeyCode.C)) CycleCamera();
            if (Input.GetKeyDown(KeyCode.H)) Horn();
            if (Input.GetKeyDown(KeyCode.R)) Run.ToggleDirection();
            if (Input.GetKeyDown(KeyCode.Space)) Run.EmergencyButton();
            if (Input.GetKeyDown(KeyCode.Return)) DoorCommand();
            if(Input.GetKeyDown(KeyCode.P))TogglePantograph35();
            if(Input.GetKeyDown(KeyCode.L))ToggleHeadlamps();
            if(Input.GetKeyDown(KeyCode.I))ToggleCabLamp();
            if(Input.GetKeyDown(KeyCode.G))ToggleWeatherWipers();
            if (Input.GetKeyDown(KeyCode.B)) ToggleDeskView();
            if(Input.GetKeyDown(KeyCode.Home)){if(Flying)ReturnCamera();else CenterView();}
            if (Input.GetKeyDown(KeyCode.V)) ToggleDoorCamera();
            if(Flying){cinema39.MouseLook(ref yaw,ref pitch);ui.UpdateReadouts();return;}
            if(!Rider.Ready()||!Walk.KeysReady()||!cinema39.DrivingKeysReady()){ui.UpdateReadouts();return;}
            if (Input.GetKey(KeyCode.W)) Run.SetPower(Run.Power + Time.deltaTime);
            if (Input.GetKey(KeyCode.S)) Run.SetPower(Run.Power - Time.deltaTime);
            if (Input.GetKey(KeyCode.D)) Run.SetBrake(Run.Brake + Time.deltaTime);
            if (Input.GetKey(KeyCode.A)) Run.SetBrake(Run.Brake - Time.deltaTime);
            ui.UpdateReadouts();
        }

        void FixedUpdate()
        {
            if (Background64 || Page != ScreenMode.Running) return;
            previousOppArc=Run.Meeting?Run.Traffic.Arc:0;previousPosition = Run.Position;
            previousDoor = Run.DoorTravel;previousPanto35=Run.PantographTravel;
            var beforeDoors=Run.Doors;bool beforeRed=Run.Red;
            if(PracticeMode!=PracticeMode31.Lesson)
                StepWalker(Run,Run.CabSign39,Run.Return39?Run.Position-MeetPlan.PlayerTail:Run.Front,
                    Run.Coastal,Run.Observer39);
            Run.Climate=CurrentClimate;
            if(PracticeMode!=PracticeMode31.Lesson)CheckKlub();
            if(InPractice31){StepPractice31();return;}
            Run.Step();
            if (!Run.Finished)
            {
                if(Run.Doors!=beforeDoors || Run.Red!=beforeRed)MarkCheckpointSoon();
                return;
            }

            ClearWalker();
            Rider.End();Walk.End();RetireCurrent();
            FinishTest57();Page = ScreenMode.Result;
            if (Run.State == RunState.Complete && !Run.Assisted39 && !Run.Return39)
            {
                string key = ServicePlan.RecordKey(Run.Journey);
                PlayerPrefs.SetInt(key, Mathf.Max(Run.Score, PlayerPrefs.GetInt(key)));
                PlayerPrefs.Save();
            }
            ui.Rebuild();
        }

        partial void SourceMix39(float metres,ref bool handled);
        void LateUpdate()
        {
            if(Background64)return;
            float t = (Time.time - Time.fixedTime) / Time.fixedDeltaTime;
            float metres = Page == ScreenMode.Running ? Mathf.Lerp(previousPosition, Run.Position, t) : Run.Position;
            if(Rider.Active)Rider.Step(Page==ScreenMode.Running);
            world.Follow61(metres,RollingStock.TrainLength,Run.Return39,!IsCab||Walk.Active||Rider.Active||Mathf.Abs(yaw)>70||Page==ScreenMode.Result);
            world.CameraFocus39=Rider.Active?consist.CoachCentre48(metres,Rider.Path.Car+1)+Rider.Path.Z:Walk.Active?Walk.Path.S:Extended39?cinema39.StreamChain(metres,(Lens39)((int)view-5)):metres;
            if (Page == ScreenMode.Running || Page == ScreenMode.Result || Page==ScreenMode.Paused)
            {
                double start57=Clock57;
                if(Page!=ScreenMode.Paused)consist.Place(metres,Page==ScreenMode.Running?Mathf.Lerp(previousPanto35,Run.PantographTravel,t):Run.PantographTravel,Run.Journey);
                double track57=Clock57;stock57=track57-start57;
                world.UpdateView(metres, Ultra, Run.Red);
                world57=Clock57-track57;
            }
            consist.GrassWind.Present(Page==ScreenMode.Running ? Run.Kmh : 0f);
            // Snap the fully locked pose before traction can be restored.
            consist.SetDoors(Page==ScreenMode.Running && !Run.DoorsLocked ? Mathf.Lerp(previousDoor,Run.DoorTravel,t) : Run.DoorTravel);
            consist.SetDoorLights(Run.Doors);
            float oldSweep=cab.WiperSweep;
            float sceneDt=Page==ScreenMode.Running?Time.deltaTime:0;
            cab.AdvancePanel(Run,sceneDt);
            // Paused service stays still. Menu/paused lighting can preview a newly selected preset.
            float previewDt=Mathf.Min(.25f,Time.unscaledDeltaTime); // no visual leap after returning from OS suspension
            atmosphere.Step(previewDt,Page==ScreenMode.Menu?previewDt:sceneDt,oldSweep,cab.WipersEnabled);
            world.StationTime37(Run.Elapsed,eye.transform.position,Ultra);world.PassengerBoard(Run,metres);world.DispatchView(Run);world.RoadState38(Run.VisibleCrossing38);
            PositionCamera(metres);
            bool lens69=IsCab&&!Walk.Active&&!Rider.Active&&Page==ScreenMode.Running;
            if(assistant72&&IsCab&&!Walk.Active&&!Rider.Active)
                eye.transform.position=cab.transform.TransformPoint(new Vector3(cab.NewCab39?-1.46f:-1.48f,0,0));
            if(lens69)eye.fieldOfView=InstrumentView?52:CabFocus?70:60;
            ui.CabLens69(eye,lens69?cab.transform:null,cab,null,false);
            if(Rider.Active&&Page==ScreenMode.Running)ui.PassengerValues48(Rider,Run.Kmh,Run.GoalName);
            if(view==View.Cab||Rider.Active)
                motion48.Apply(eye,route,Rider.Active?world.CameraFocus39:metres,Run.Speed,Run.Return39,CabFocus,Page==ScreenMode.Running,false,false,Run.Meeting,Rider.Active);
            world.UpdateEnvironment(metres,eye.transform.position,Ultra,RenderPressure,Page==ScreenMode.Running?Time.unscaledDeltaTime:0);
            if(!Flying&&!Walk.Active&&!Rider.Active)ui.UpdateCabGuides();
            var conditions=atmosphere.Choice;var frame=atmosphere.Frame;
            sky.SeasonLight(ActiveSeason,CurrentClimate,previewDt);
            sky.Weather(frame,conditions,metres);cab.SetLighting(conditions.CabOn,!conditions.HeadOff);consist.WeatherLights(!conditions.HeadOff,frame.Wet,Run.Return39);
            double ai57=Clock57;
            otherTrain.Present(Run,Run.Meeting?(Page==ScreenMode.Running?Mathf.Lerp(previousOppArc,Run.Traffic.Arc,t):Run.Traffic.Arc):0,eye.transform.position,Ultra,RenderPressure);
            traffic57=Clock57-ai57;
            weatherFx.Present(atmosphere,Run,metres,eye.transform.position,Ultra,view==View.Cab && Page!=ScreenMode.Menu,Time.unscaledTime,RenderPressure,consist.CoachBody(0));
            float doors=Page==ScreenMode.Running && !Run.DoorsLocked?Mathf.Lerp(previousDoor,Run.DoorTravel,t):Run.DoorTravel;
            crowd.Present(Run,metres,doors,Page==ScreenMode.Running?Mathf.Clamp01(t):0f,eye.transform.position,Ultra,Page==ScreenMode.Running || Page==ScreenMode.Menu?Time.unscaledDeltaTime:0,RenderPressure);
            double detail57=Clock57;
            consist.UpdateDetail(eye.transform.position, Ultra,RenderPressure);
            stock57+=Clock57-detail57;
            var fx=StartArcs40(Page==ScreenMode.Running);
            if(fx!=null){fx.Passenger(consist,Run.Speed,Run.PantographTravel,Run.PantographInContact&&Run.PantographRaisedCommand);fx.End();}
            bool mixed39=false;SourceMix39(metres,ref mixed39);if(!mixed39)railAudio.Mix(Run, Sound && Page == ScreenMode.Running, view == View.Cab);
        }

        void PositionCamera(float metres)
        {
            if(Rider.Active){Rider.Place(eye,consist.CoachBody(Rider.Path.Car+1));return;}
            if(Walk.Active){Walk.Place(eye,route,Page==ScreenMode.Running);return;}
            TrackPose pose = route.At(metres);
            if (Page == ScreenMode.Menu)
            {
                Vector3 position = new Vector3(RailCamera39.MenuX(Time.time), 3.8f, 24);
                eye.transform.position = position;
                eye.transform.LookAt(new Vector3(8.7f, 2.45f, 5));
                return;
            }
            if (view == View.Cab)
            {
                if(Run.Return39)pose=new TrackPose(pose.Position,pose.Rotation*Quaternion.Euler(0,180,0));
                var offset = new Vector3(.75f,3.59f,9.35f);
                var position = pose.Position + pose.Rotation * offset;
                cab.transform.SetPositionAndRotation(position, pose.Rotation);
                Vector3 head = CabFocus ? position+pose.Rotation*(InstrumentView?new Vector3(-.09f,.025f,-.075f):new Vector3(DeskEyeX30,DeskEyeY30,DeskEyeZ30)) : position;
                eye.transform.SetPositionAndRotation(head, pose.Rotation * Quaternion.Euler((InstrumentView?23f:CabFocus?DeskPitch30:8f) + pitch, yaw, 0));
                Run.NextTarget(out float targetRange,out int targetLimit);
                cab.SetInstruments(Run.Kmh, Run.Power, Run.Brake, Run.LocalGear39, Run.Limit,
                    Run.Emergency, Run.ToGoal, Run.NextAspect, Run.Cylinder,Run.Doors,atmosphere.Frame.Darkness>.48f,targetRange,targetLimit);
                return;
            }

            if(Extended39){
                if(view==View.Platform39&&!RailCamera39.Available(Lens39.Platform,true,metres,Run.Local,Run.Coastal))SetView(View.Trackside39);
                cinema39.Place((Lens39)((int)view-5),eye,route,metres,Run.Reversing,Run.EndMark,Run.Local,Run.Coastal,RollingStock.LocoLength,consist.FirstCoach,false,yaw,pitch,Page==ScreenMode.Running,
                    consist.CoachBody(0),PantographGeometry35.StripZ);return;
            }
            if (view == View.Doors)
            {
                Transform frame=consist.FirstCoach;
                Vector3 centreDoor=frame.TransformPoint(new Vector3(1.38f,2.03f,11.95f));
                float a=(22f+yaw)*Mathf.Deg2Rad, e=(9f+pitch)*Mathf.Deg2Rad;
                Vector3 offsetDoor=new Vector3(Mathf.Cos(a)*Mathf.Cos(e),Mathf.Sin(e),Mathf.Sin(a)*Mathf.Cos(e))*4.2f;
                Vector3 cameraDoor=centreDoor+frame.rotation*offsetDoor;
                eye.transform.SetPositionAndRotation(cameraDoor,Quaternion.LookRotation(centreDoor-cameraDoor,frame.up));
                return;
            }
            bool back = view == View.Chase;
            bool far = view == View.Panorama;
            float behind = back ? RollingStock.TrainLength - 14 : far ? 46 : 2;
            var target = route.At(metres - behind);
            Vector3 centre = target.Position + Vector3.up * 2.15f;
            float elevation = (far ? 29 : 14) + pitch;
            float bearing = (back ? 21 : far ? 110 : 146) + yaw;
            Quaternion angle = target.Rotation * Quaternion.Euler(elevation, bearing, 0);
            eye.transform.SetPositionAndRotation(centre - angle * Vector3.forward * (far ? 85 : 24), angle);
        }

        void OnDestroy()
        {
            arcs?.Dispose();EndStorm40();
            screenRequest34.Dispose();otherTrain?.Dispose();weatherFx?.Dispose();
            Art.Dispose();
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
        }
    }
}
