// Only the presentation edges and unrelated stock menu actions are faked.
// See proof.py for the production sources exercised, including TouchCanvas,
// StudioBridge, RollingStock, PlatformPassengers and procedural meshes.
using System;
using UnityEngine;
using UnityEngine.UI;

namespace RailSim
{
    internal sealed class FakeFleetRun {public bool Ed;}
    internal sealed class FleetHost35:MonoBehaviour
    {
        internal FakeFleetRun Run;
        public int FocusPoint69(Vector2 p,out Vector3 hit,out bool low){hit=default;low=false;return -1;}
        public bool VentTap58(Vector2 p)=>false;
    }
    internal sealed class SideVent72:MonoBehaviour {public int OpenMask;public float Rear,Front;public static bool Tap(Transform t,Ray r,out bool a)=>a=false;}
    internal sealed class DriverCab:MonoBehaviour
    {
        public int FocusPoint69(Camera c,Vector2 p,float scale,out Vector3 hit,out bool low){hit=default;low=false;return -1;}
        public void ToggleWipers()=>WipersEnabled=!WipersEnabled;
        public bool NewCab39;public void Weather39(float dt,float rain,bool snow,bool high)=>throw new NotSupportedException();
        public bool WipersEnabled; public float WiperSweep;
        public float LastSpeed;
        public void SetInstruments(float kmh,params object[] rest){LastSpeed=kmh;}
        public void SetLighting(bool a,bool b){}
        public void DrawPanelR4(params object[] args){}
        public void ResetControlPanel(){}
        public void AdvanceFleetWipers35(float t){}
    }
    internal class TrainWind:MonoBehaviour {public void Present(float speed){}}
    internal sealed class SosnovayaPack37
    {
        public Material[] lensOn,lensOff;
        public MeshRenderer[] Place(Transform t,TrackPose p,bool enabled)=>throw new NotSupportedException();
    }
    internal static class PassingAlignment { public static bool FrogCell(int s)=>false; }
    public sealed partial class RailWorld
    {
        readonly Material corridor=new Material();
        readonly Material lettering=new Material();
        readonly SignalOptics34.Palette signalPalette=new SignalOptics34.Palette(new Material());
    }
    internal class RailAudio
    {
        public void Select60(bool a){}
        public void FleetSilence35(){}
        public static object Listener39(params object[] args)=>null;
        public bool Play39(params object[] args)=>true;
        public void FleetMix35(params object[] args){}
    }
    internal class TrainSound39
    {
        public bool LiveA;
        public float Power;
        public static TrainSound39 From(Trip t)=>new TrainSound39();
    }
    internal class Daylight { public float Mist=.18f,AutumnWeight; }
    internal static class SnowAdapter78 {
        internal static T GetComponentInChildren<T>(this Transform t) where T:Component,new(){
            var direct=t.GetComponent<T>();if(direct)return direct;
            foreach(var c in t.children){var nested=c.GetComponentInChildren<T>();if(nested)return nested;}
            return null;
        }
    }
    public sealed partial class RailRoute { internal TrackPose[] Table78=>poses; }
    internal class Effects
    {
        public void Apply(params object[] a){}
        public void SeasonLight(params object[] a){}
        public void Weather(params object[] a){}
        public double Frame(double d)=>0;
    }
    public abstract partial class DriveCanvas
    {
        protected bool graphicsPanel,weatherPanel,practiceHub31;
        protected void LateUpdate(){}
        protected void OpenGraphics(){}
        protected void OpenEnvironment(){}
    }
    public sealed partial class DriverUI
    {
        WeatherKind practiceSky31; DayPart practiceHour31;
        Text sound,frameCap;
        JourneyId choice;
        public void Initialize(NorthLine host){game=host;Setup();}
        protected override void Draw(RectTransform page)=>Menu(page);
        protected override void Pan(Vector2 d){}
        void RefreshSaveText(){}
        void OpenJourneyPicker(){}
    }
    public enum ScreenMode {Menu,Paused}
    public sealed partial class NorthLine:MonoBehaviour
    {
        public ScreenMode Page;
        internal DriverUI ui;
        internal RailWorld world;
        internal PlatformPassengers crowd;
        internal readonly RailRoute route=new RailRoute();
        internal RollingStock consist;
        internal bool ShowResumePanel;
        internal bool CanResume=>ShowResumePanel;
        internal string ResumeTitle=>"Прежняя линия";
        internal string ResumeDetails=>"Резерв";
        internal string ResumeSource=>"Есть файл";
        internal bool ModernEp39=>false;
        internal int FrameCap=60;
        internal void OpenFleet35()=>throw new InvalidOperationException("Editor button opened depot");
        internal void ResumeTrip(){}
        internal void StartTrip(JourneyId j){}
        internal void StartTrip39(JourneyId j,bool observer){}
        internal void CycleFrameCap(){}
        internal void ToggleSound(){}
        internal static string SeasonName(Season s)=>"Лето";
        internal bool Ultra=true,Sound,ShowLiveFPS;
        internal string LiveFpsText34=>"60";
        internal DriverCab cab;
        internal Camera eye;
        internal readonly Trip Run=new Trip(false);
        readonly RailAudio railAudio=new RailAudio();
        readonly Effects sky=new Effects(),motion48=new Effects(),meter=new Effects();
        readonly LoadGovernor governor=new LoadGovernor();
        internal readonly Atmosphere atmosphere=new Atmosphere();
        internal WeatherEffects weatherFx;
        internal Season ActiveSeason=>Season.Summer;
        internal WeatherChoice Conditions=>default;
        internal RailClimate CurrentClimate=>default;
        internal int RenderPressure=>0;
        internal bool Background64;
        internal void Horn(){}
        internal void ToggleWeatherWipers(){cab.WipersEnabled=!cab.WipersEnabled;}
        internal void Energy61(bool drive){}
        internal void Suspend64(bool paused){Background64=paused;}
        internal void Focus64(bool focus){Background64=!focus;}
        void FleetLegacyMenuVisible35(bool on)
        {
            ui.CancelCaptures();ui.transform.children[0].gameObject.SetActive(on);
        }
        void StopPerformance(bool clear=false){}
        void CheckCadence59(double d){}
        void SampleLive34(double d){}
        void Measure57(double dt,float s){}
        void StopArcs40(){}
        enum View {Front}
        void SetView(View v){}
        void PositionCamera(float s){}
        internal MapStudio Active=>studio;
        internal void Setup()
        {
            eye=new GameObject("eye").AddComponent<Camera>();
            cab=new GameObject("cab").AddComponent<DriverCab>();
            world=new GameObject("world").AddComponent<RailWorld>();
            consist=new GameObject("stock").AddComponent<RollingStock>();consist.Initialize(route);
            crowd=new GameObject("crowd").AddComponent<PlatformPassengers>();crowd.Initialize(route,consist);
            weatherFx=new WeatherEffects(transform,cab.transform,route,new Daylight());
            atmosphere.Set(new WeatherChoice{Sky=WeatherKind.Rain},true);
            ui=gameObject.AddComponent<DriverUI>();ui.Initialize(this);
        }
    }
}
