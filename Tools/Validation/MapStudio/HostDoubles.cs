// Only the presentation edges and unrelated stock menu actions are faked.
// See proof.py for the production sources exercised, including TouchCanvas,
// StudioBridge, RollingStock, PlatformPassengers and procedural meshes.
using System;
using UnityEngine;
using UnityEngine.UI;

namespace RailSim
{
    internal sealed partial class FleetHost35:MonoBehaviour
    {
        internal FleetDrive35 Run;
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

// Actual GrassVerge mesh generation and rolling fields; ordinary terrain
// APIs are traps. Only Unity's serialized Verge prefab is represented by
// empty named children, so no tile silhouette or frustum is certified here.
namespace RailSim {
    partial class NorthLine {
        Action<int> mapProbe79;
        internal static double Clock57=>0;
        internal static double grass57,trees57,traffic57,world57;
    }
    static class VegPlan {
        public const int Start=-350,Chunk=100,CoastEnd=6050;
        public static int End(JourneyId j,bool network)=>throw new Exception("ordinary boundary");
        public static float East(float d)=>throw new Exception("ordinary branch");
        public static bool Clear(float d,float x,bool a,JourneyId j,bool grass,bool network)=>throw new Exception("ordinary exclusions");
    }
    static class Klyuchevoy78 {public static bool ClearLot(Vector3 p,float d,float x,bool b)=>throw new Exception("ordinary village");}
}
namespace UnityEngine {
    partial class Material {
        public Material(Material original){}
        public Texture2D GetTexture(string key)=>null;
    }
    partial struct Vector3 {public static Vector3 Max(Vector3 a,Vector3 b)=>new Vector3(Math.Max(a.x,b.x),Math.Max(a.y,b.y),Math.Max(a.z,b.z));}
    partial class Object {public static GameObject Instantiate(GameObject source,Transform parent,bool world){
        var copy=new GameObject("Tile");copy.transform.SetParent(parent,false);return copy;
    }}
    partial class GameObject {public GameObject():this("verge"){} public T[] GetComponentsInChildren<T>(bool inactive)=>Array.Empty<T>();}
    partial class Transform {public Transform Find(string name){
        var child=new GameObject(name).transform;
        child.SetParent(this,false);return child;
    }}
    partial class Camera {public bool isActiveAndEnabled,stereoEnabled;public static Camera main;public static int allCamerasCount;}
    partial class Shader {public static void SetGlobalVector(int id,Vector4 v){}}
    partial class Mesh {public void Clear(){submeshes.Clear();positions=Array.Empty<Vector3>();}}
    public struct Plane {}
    public static class GeometryUtility{
        public static void CalculateFrustumPlanes(Camera c,Plane[] p)=>throw new Exception();
        public static bool TestPlanesAABB(Plane[] p,Bounds b)=>throw new Exception();
    }
}
namespace RailSim {public sealed partial class RailWorld {internal static float Side37=>throw new Exception("ordinary yard");}}
namespace UnityEngine {internal static partial class Mathf {public static float Atan2(float a,float b)=>(float)Math.Atan2(a,b);}}
