// Headless edge of the editor menu and stock driving HUD. Keep real
// TouchCanvas gestures, fleet steps, map signals and world meshes.
// These adapters do NOT verify 3D cab hits, audio, Android or Unity.
using System;
using UnityEngine;
using UnityEngine.UI;
namespace RailSim {
    public sealed partial class NorthLine {
        internal FleetHost35 fleet35;
        internal void FleetBoundary35(){}
        internal void ToggleLiveFPS34()=>ShowLiveFPS=!ShowLiveFPS;
        internal string PerformanceSummary=>"fixture";
        internal bool WipersActive=>cab.WipersEnabled;
        internal void ToggleHeadlamps(){}
        internal void ToggleCabLamp(){}
    }
    internal sealed partial class FleetPanel35 {
        protected override void Pan(Vector2 d){}
        protected override void Draw(RectTransform page){
            if(host.Page==FleetPage35.Driving){Driving(page);Refresh();}
            else if(host.Page==FleetPage35.Pause) {
                if(confirmRestart||confirmDiscard)ConfirmPauseAction(page);else Pause(page);
            }else if(host.Page==FleetPage35.Result)Result(page);
        }
        internal void EndRouteSelection45(){}
        bool routes45;
        bool ClosePausePanel(){confirmRestart=confirmDiscard=false;Rebuild();return true;}
        void WalkKey(RectTransform p,bool stopped,Edge79 walk,Action toggle){}

        void BuildCabGuide(RectTransform p){}
        void UpdateCabGuides(){}
        internal void Refresh(){
            if(host.Page!=FleetPage35.Driving)return;
            if(host.IsFreight)Refresh80138();else Refresh709R4();
        }
    }
    public abstract partial class DriveCanvas {
        internal static bool KlubOn=true;
        void ToggleKlub()=>KlubOn=!KlubOn;
        void OpenPauseCamera(){}
    }
    internal static class ForestData70 {internal static bool Available=>true;}
    internal sealed class Edge79:MonoBehaviour {
        internal bool Active;
        internal void ResetSound(){}
        internal void Silence(){}
        internal void Stop(){}
    }
    internal sealed partial class FleetHost35 {
        internal NorthLine Owner;
        internal FleetPanel35 ui;
        internal FleetView35 View;
        internal FleetPage35 Page;
        RailRoute rail;RollingStock old;bool active;
        float yaw,pitch;
        bool ShedEnabled=>false;
        internal bool CanBuild(Consist41 plan)=>plan.Fits;
        internal bool CanRide48=>Run.PassengerService;
        internal string Status="";
        internal readonly Edge79 Walk=new Edge79(),Rider=new Edge79();
        Edge79 feel76,link77,sound=new Edge79();
        bool savingIssue,Controls;
        FleetSave35 edDisk,disk;
        internal void Return48(){}
        internal void Ride48(){}
        internal void ToggleWalk(){}
        internal void Switch45(){}
        internal void Turn39(){}
        void SnapPrevious(){}
        void ReturnDepot(string note){if(!map79)throw new Exception("ordinary save");ReturnMap79(note);}
        internal bool IsFreight=>Run.Kind==FleetJourney35.Freight;
        internal bool Extended39,StationNear37,StationShuntReady37,Focus38,FocusR4,Rear38;
        internal bool IsCab38=>IsFreight&&View==FleetView35.Cab;
        internal bool CabR4=>!IsFreight&&View==FleetView35.Cab;
        internal bool DoorCamR4=>View==FleetView35.Detail;
        internal bool CanReverseR4=>Run.Stopped&&Run.Power==0;
        internal int LocalGear38=>Run.Direction;
        internal int LocalMotion38=>Math.Sign(Run.Speed);
        internal int CameraIndex=>(int)View;
        internal string CabHint38=>"";internal string ViewName=>View.ToString();
        internal string CameraLabel(int n)=>n.ToString();
        internal bool CanUseCamera(int n)=>true;
        internal void CameraNext()=>SelectCamera(CabR4||IsCab38?2:0);
        internal void ShowStation37()=>throw new Exception();
        internal void RequestStationShunt37()=>throw new Exception();
        internal void DoorCameraR4()=>SelectCamera(DoorCamR4?0:3);
        internal void SelectCamera(int n){View=(FleetView35)n;ui.Refresh();}
        internal void SetLocalGear38(int n)=>Run.SetReverser(n);
        internal void KeyPower42(){if(Run.Diesel)Run.SwitchEngine();else Run.TogglePantographA();}
        internal void CabSwitch38()=>Rear38=!Rear38;
        internal void Desk38()=>Focus38=!Focus38;
        internal void FocusPassengerR4()=>FocusR4=!FocusR4;
        internal void Horn(){}
        internal void Key38(VlKey38 key,bool hold=false){
            switch(key){
                case VlKey38.Emergency:Run.ToggleEmergency();break;
                case VlKey38.Reverse:Run.SetReverser(-Run.Direction);break;
                case VlKey38.PantoB:Run.TogglePantographB();break;
                case VlKey38.Wiper:Owner.ToggleWeatherWipers();break;
            }
            ui.Refresh();
        }
        internal void AppPause79(bool paused)=>OnApplicationPause(paused);
        internal void CheckSignal79()=>CheckKlub();
        internal static bool CanBuild79(Consist41 plan)=>plan.Fits;
        internal void Bind(NorthLine host,RailRoute path,RailWorld scenery,RollingStock stock,DriverCab cab,Camera cam,RailAudio audio,bool editor){
            map79=editor;Owner=host;rail=path;old=stock;ui=gameObject.AddComponent<FleetPanel35>();ui.Bind(this);
        }
        internal void Begin(FleetDrive35 fresh){
            Run=fresh;Page=FleetPage35.Driving;View=FleetView35.Cab;
            ui.Rebuild();
        }
        internal void ClearVisuals(){}
        internal void Tick(){
            if(Page!=FleetPage35.Driving)return;
            CheckKlub();
            Run.Step(true,true);
            if(Run.Finished){Page=FleetPage35.Result;ui.Rebuild();}
        }
        internal void Frame(){
            var session=(StudioRun)Run.Studio79;
            Owner.PresentMap79(session,Run.Position,rail.At(Run.Position).Position,true,1);
            ui.Refresh();
        }
    }
}

namespace UnityEngine.Rendering {public enum ReflectionProbeUsage {Off,Simple}}
namespace UnityEngine {internal static partial class Mathf {public static float Round(float v)=>(float)Math.Round(v);}}
