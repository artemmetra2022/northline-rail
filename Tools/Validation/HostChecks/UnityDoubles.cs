// Test adapters only. Unity presentation APIs do not execute in this .NET harness.
using System;
using System.IO;
using System.Collections.Generic;
namespace UnityEngine
{
    internal static class Time { public static float unscaledTime; public static double realtimeSinceStartupAsDouble; }
    internal static class Application { public static string persistentDataPath;public static int targetFrameRate;}
    internal static class Mathf
    {
        public static int RoundToInt(float x)=>(int)Math.Round(x);public static int Clamp(int x,int a,int b)=>Math.Min(b,Math.Max(a,x));public static int Max(int a,int b)=>Math.Max(a,b);public static float Abs(float x)=>Math.Abs(x);public static int CeilToInt(float x)=>(int)Math.Ceiling(x);
        public static float Max(float x,float y)=>Math.Max(x,y);public static float Lerp(float x,float y,float a)=>x+(y-x)*Clamp01(a); public static float Clamp01(float x)=>Math.Max(0,Math.Min(1,x)); public static float Round(float x)=>(float)Math.Round(x);
        public static float Min(float a,float b)=>Math.Min(a,b);
        public static float DeltaAngle(float current,float target){float d=(target-current)%360f;if(d>180)d-=360;if(d<=-180)d+=360;return d;}
    }
    internal static class PlayerPrefs {public static readonly Dictionary<string,int>D=new Dictionary<string,int>();
        public static void SetInt(string k,int v){D[k]=v;}public static void Save(){}
        public static int GetInt(string k,int def=0)=>D.TryGetValue(k,out int n)?n:def;}
}
namespace RailSim
{
    public enum ScreenMode { Menu,Running,Paused,Result }
    public sealed partial class NorthLine
    {
        enum View {Cab,Front,Chase,Panorama,Doors}
        // Presentation-double boundary for the actual EP20 model selector.
        internal bool ModernEp39=>UnityEngine.PlayerPrefs.GetInt("Northline.EP20.CabDesign.v1",0)==1;
        internal void NextEp39(){UnityEngine.PlayerPrefs.SetInt("Northline.EP20.CabDesign.v1",ModernEp39?0:1);UnityEngine.PlayerPrefs.Save();}
        sealed class MockUI {public int N,Cancels;public Action Changed;public void CancelCaptures(){Cancels++;}public void RefreshCabGuides(){}public void Rebuild(){N++;Changed?.Invoke();}}
        sealed class MockRail {public int HeldStarts,HeldReleases;public void ResetSound(){}public void DeskHornBegin33(){HeldStarts++;}public void DeskHornEnd33(bool c){HeldReleases++;}}
        sealed class MockSky {public void Apply(bool b,int pressure=0){}}
        sealed class MockWorld {public JourneyId Service;public void SelectService(JourneyId s){Service=s;}public float Position;public bool Red;public void UpdateView(float p,bool u,bool r){Position=p;Red=r;}}
        sealed class MockConsist {public float At,Travel;public DoorPhase Lights; public void Place(float p){At=p;}public void Place(float p,float f,JourneyId j){At=p;}public void SetDoors(float p){Travel=p;}public void SetDoorLights(DoorPhase d){Lights=d;}public void UpdateDetail(float p,bool q){}}
        sealed class MockEye {public float fieldOfView;public readonly Pose transform=new Pose();public class Pose{public float position;}}
        sealed class MockCab {public bool ProjectDeskTarget(int slot,MockEye eye,float scale,out CabControl kind,out DeskPatch30 patch){kind=CabControl.None;patch=default;return false;}public bool WipersEnabled;public void ToggleWipers(){WipersEnabled=!WipersEnabled;}public float WiperSweep;public void RestoreWipers(bool w,float f){WipersEnabled=w;WiperSweep=f;}}
        public Trip Run=new Trip(false);public ScreenMode Page=ScreenMode.Menu;public bool Ultra=true,Sound=true,CabFocus;public int FrameCap=60;
        View view;float yaw,pitch,previousPosition,previousDoor,previousOppArc,noticeUntil,previousPanto35=1f;
        readonly MockUI ui=new MockUI();readonly MockRail railAudio=new MockRail();readonly MockSky sky=new MockSky();readonly MockWorld world=new MockWorld();readonly MockConsist consist=new MockConsist();readonly MockEye eye=new MockEye();readonly MockCab cab=new MockCab();
        public void TogglePause(){Page=Page==ScreenMode.Running?ScreenMode.Paused:ScreenMode.Running;StopPerformance(Page==ScreenMode.Running);if(Page==ScreenMode.Paused){LeaveInstrumentView(true);SaveNow();}ui.Rebuild();}
        void Tell(string s) { }
        void PositionCamera(float p){eye.transform.position=p;}
        void SetView(View v){LeaveInstrumentView(false);view=v;CabFocus=false;yaw=pitch=0;eye.fieldOfView=v==View.Cab?60:48;}
        void ResetScene(View v){SetView(v);cab.RestoreWipers(false,0);previousPosition=previousDoor=0;ResetPerformance();noticeUntil=0;ui.Rebuild();}
        static int tests;
        static void Assert(bool b,string s){tests++;if(!b)throw new InvalidOperationException("Controller: "+s);}
        void SimulateMenu(){if(InPractice31)LeavePractice31();else BeforeMenu();Page=ScreenMode.Menu;Run=new Trip(false);ResetScene(View.Front);}
        static NorthLine Boot(string root){UnityEngine.Application.persistentDataPath=root;var n=new NorthLine();n.InitialWeather();n.InitialPerformance();n.InitialDesk();n.OpenStorage();n.OpenPracticeStorage31();n.SimulateMenu();return n;}
        static void Move(Trip t,int count){for(int i=0;i<count;i++)t.Step();}
        static void StartAndPause(string root)
        {
            var n=Boot(root);Assert(!n.CanResume&&!n.ShowResumePanel,"fresh slot");
            n.StartTrip(true);Assert(n.Page==ScreenMode.Running&&n.Run.Delayed&&n.liveEpoch==1,"new start");
            n.Run.SetPower(.72f);Move(n.Run,342);n.SetView(View.Cab);n.CabFocus=true;n.yaw=-28.5f;n.pitch=7.25f;
            n.cab.RestoreWipers(true,.625f);n.Ultra=false;n.Sound=false;n.FrameCap=120;n.Page=ScreenMode.Paused;n.SaveNow();
            var stopped=n.Run.Snapshot();n.SimulateMenu();
            var boot=Boot(root);Assert(boot.CanResume&&boot.ResumeTitle=="Ожидание сигнала","launch inspection");
            boot.StartTrip(false);Assert(boot.NewRunQuestion&&boot.Page==ScreenMode.Menu,"no confirmation");
            long epoch=boot.vault.Read().Epoch;boot.AnswerNew(false);Assert(boot.CanResume&&!boot.NewRunQuestion&&boot.vault.Read().Epoch==epoch,"cancel mutated slot");
            boot.ResumeTrip();Assert(boot.Page==ScreenMode.Paused && stopped.Equals(boot.Run.Snapshot()),"torn restore");
            Assert(boot.liveEpoch==epoch && boot.previousPosition==stopped.Position && boot.consist.At==stopped.Position &&
                boot.world.Position==stopped.Position && boot.world.Red==stopped.Red,"presentation restored at origin instead");
            Assert(boot.CabFocus && boot.yaw==-28.5f && boot.pitch==7.25f && boot.eye.fieldOfView==70 &&
                boot.cab.WipersEnabled && boot.cab.WiperSweep==.625f && boot.FrameCap==120 && !boot.Ultra && !boot.Sound,"instrument view/settings");
            boot.StartTrip(false);Assert(boot.NewRunQuestion&&boot.Run.Delayed,"pause restart overwrote run");boot.AnswerNew(false);
            boot.Page=ScreenMode.Running;UnityEngine.Time.unscaledTime+=18;boot.ProcessSaves();Assert(boot.worker!=null,"missing periodic write");
            Move(boot.Run,135);boot.Page=ScreenMode.Paused;boot.SaveNow();var newer=boot.Run.Snapshot();
            boot.worker.Wait();boot.ProcessSaves();
            Assert(boot.vault.Read().Record.Trip.Equals(newer),"async wrote over paused state");
            boot.Page=ScreenMode.Running;Move(boot.Run,79);var onQuit=boot.Run.Snapshot();boot.OnApplicationQuit();
            var after=Boot(root);UnityEngine.PlayerPrefs.D["TargetFps"]=30;UnityEngine.PlayerPrefs.D["Ultra"]=1;
            after.ResumeTrip();Assert(after.Run.Snapshot().Equals(onQuit)&&after.Page==ScreenMode.Paused,"quit snapshot");
            Assert(after.FrameCap==30&&after.Ultra&&!after.Sound,"newer explicit option lost");
            after.StartTrip(false);after.AnswerNew(true);Assert(!after.Run.Delayed&&after.Run.Position==0&&after.liveEpoch==epoch+1,"confirmed new");
            // Reach an actual failure state and retire exactly as FixedUpdate does.
            after.Run.SetPower(1);while(!after.Run.Finished)after.Run.Step();
            after.RetireCurrent();after.Page=ScreenMode.Result;after.OnApplicationQuit();
            var last=Boot(root);Assert(!last.CanResume&&last.slot.Status==SlotStatus.Empty,"result offered as active");
        }
        static void DoorsAndBackup(string root)
        {
            var n=Boot(root);n.StartTrip(false);n.Run.OpenDoors();Move(n.Run,31);n.view=View.Doors;n.yaw=21;n.pitch=5;n.Page=ScreenMode.Paused;n.SaveNow();
            var midway=n.Run.Snapshot();Move(n.Run,9);n.SaveNow();var target=n.vault.Read();
            string f=Path.Combine(root,"northline-journeys","run-"+target.Epoch.ToString("D19")+".live","state-"+target.HighWater.ToString("D19")+".nlr");
            File.WriteAllBytes(f,new byte[4]);var boot=Boot(root);Assert(boot.CanResume&&boot.ResumeSource=="РЕЗЕРВНАЯ КОПИЯ","backup badge");
            boot.ResumeTrip();Assert(boot.Run.Snapshot().Equals(midway)&&boot.view==View.Doors&&boot.previousDoor==boot.Run.DoorTravel &&
                boot.consist.Travel==boot.Run.DoorTravel&&boot.consist.Lights==DoorPhase.Opening,"door visuals not restored");
            Assert(boot.SaveMessage.Contains("резервной"),"recovery not disclosed");boot.Run.SetPower(1);Assert(boot.Run.Power==0,"interlock lost on restore");
        }
        static void LocalRestore(string root)
        {
            var n=Boot(root);n.StartTrip(JourneyId.Local703);Assert(n.Run.Local,"local selection");
            var data=n.Run.Snapshot();data.Position=ServicePlan.Halt;data.Elapsed=104;
            Assert(Trip.TryRestore(data,out n.Run),"mid fixture");n.Run.OpenDoors();Move(n.Run,145);
            n.view=View.Doors;n.Page=ScreenMode.Paused;n.SaveNow();var stopped=n.Run.Snapshot();n.SimulateMenu();
            var a=Boot(root);Assert(a.ResumeTitle==ServicePlan.Title(JourneyId.Local703),"slot route title");
            a.ResumeTrip();
            Assert(a.Run.Snapshot().Equals(stopped)&&a.world.Service==JourneyId.Local703&&a.Run.Goal==PlatformStop.ForestHalt&&a.Run.ServiceStop==PlatformStop.ForestHalt,"restored wrong world/platform");
            while(!a.Run.CanCloseDoors)a.Run.Step();a.Run.CloseDoors();Move(a.Run,Trip.ClosingTicks);
            Assert(a.Run.MidServed && a.Run.Goal==PlatformStop.Ozyornaya && a.Run.DoorsLocked,"mid stop repeated");
            a.SaveNow();a.SimulateMenu();var b=Boot(root);b.ResumeTrip();
            Assert(b.Run.MidServed && !b.Run.CanOpenDoors && b.world.Service==JourneyId.Local703,"served flag lost at menu");
        }
        static void Offline(string root)
        {
            Directory.CreateDirectory(root);string blocking=Path.Combine(root,"northline-journeys");File.WriteAllText(blocking,"untouched");
            var n=Boot(root);Assert(n.slot.Status==SlotStatus.Unavailable,"unreadable directory disguised as empty");n.StartTrip(false);
            Assert(n.OfflineQuestion && n.Page==ScreenMode.Menu,"offline consent");
            n.AnswerNew(false);Assert(n.Page==ScreenMode.Menu&&!n.NewRunQuestion,"cancel offline");
            n.StartTrip(false);n.AnswerNew(true);n.Run.SetPower(.5f);Move(n.Run,33);var expected=n.Run.Snapshot();n.Page=ScreenMode.Paused;n.SaveNow();n.SimulateMenu();
            Assert(n.CanResume && n.ResumeSource.Contains("В ПАМЯТИ")&&File.ReadAllText(blocking)=="untouched","offline misleading");
            n.ResumeTrip();Assert(n.Page==ScreenMode.Paused && n.Run.Snapshot().Equals(expected),"volatile resume");n.OnApplicationQuit();
            Assert(!Boot(root).CanResume && File.ReadAllText(blocking)=="untouched","offline overwrote unrelated data");
        }
        static void UseFocus(bool v,NorthLine n){n.unfocused=!v;if(!v && n.Page==ScreenMode.Running)n.TogglePause();}
        public static void Main()
        {
            string root=Path.Combine(Path.GetTempPath(),"NorthlineController-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);
            try {StartAndPause(Path.Combine(root,"a"));UnityEngine.PlayerPrefs.D.Clear();DoorsAndBackup(Path.Combine(root,"b"));Offline(Path.Combine(root,"c"));LocalRestore(Path.Combine(root,"d"));UseScreen(Path.Combine(root,"e"));WeatherScreen(Path.Combine(root,"f"));MeetScreen(Path.Combine(root,"g"));GraphicsScreen(Path.Combine(root,"h"));CabScreen30(Path.Combine(root,"i"));PracticeIntegration31(Path.Combine(root,"j"));PracticeUI31Proof(Path.Combine(root,"k"));
                 Console.WriteLine($"PASS: {tests} controller orchestration checks; real production persistence C# with Unity presentation/time/PlayerPrefs adapters.");}
            finally{Directory.Delete(root,true);}
        }
    }
}
