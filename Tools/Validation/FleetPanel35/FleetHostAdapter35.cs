// Minimal headless event boundary; real FleetPanel35, TouchCanvas, FleetDrive35
// and FleetSave35 are compiled unchanged. No rendering, native input, cameras.
using System;
using UnityEngine;
namespace RailSim
{
    internal sealed class StockModel:UnityEngine.Object{}
    internal static class StockFixture{internal static StockModel Load(string dir,string key)=>throw new InvalidOperationException("Stock is not used by panel QA");}
    internal enum FleetPage35 { Depot, Confirm, Driving, Pause, Result }
    internal sealed class NorthLine
    {
        public bool ShowLiveFPS=true;public string LiveFpsText34=>"120 FPS";public int Wipers,Heads,Lights;
        public void ToggleLiveFPS34()=>ShowLiveFPS=!ShowLiveFPS;
        public void ToggleWeatherWipers()=>Wipers++;
        public void ToggleHeadlamps()=>Heads++;
        public void ToggleCabLamp()=>Lights++;
    }
    internal sealed class FleetHost35
    {
        internal FleetPage35 Page=FleetPage35.Depot;
        internal FleetDrive35 Run;
        internal NorthLine Owner=new NorthLine();
        internal bool Controls;internal bool FreightOK=true,PassengerOK=true;
        internal string Status="",ViewName="Состав";
        internal bool SaveProblem;
        internal bool IsFreight=>Run!=null&&Run.Kind==FleetJourney35.Freight;
        internal bool MeetingInView=>Run!=null&&Run.OpposingActive&&Math.Abs(Run.Position-Run.OpposingChain)<425;
        internal int LeaveCount,HornCount,LookCount,CameraCount,ReplaceCount,ChooseCount;
        internal FleetPanel35 Panel;
        readonly FleetSave35 disk;
        FleetJourney35 pending;internal FleetJourney35 Pending=>pending;internal bool HasShort(FleetJourney35 k)=>false;
        internal FleetHost35(string path){disk=new FleetSave35(path);}
        internal bool StationNear37=>Run!=null&&Math.Abs(Run.Position)<260;internal bool StationShuntReady37=>StationNear37&&Run.ShuntAvailable37;
        internal void ShowStation37(){ViewName="Станция";}internal void RequestStationShunt37(){if(Run.RequestShunt37()){ViewName="Станция";Panel.Refresh();}}
        internal bool HasSave(FleetJourney35 k)=>disk.TryLoad(k,out _);
        void Draw()=>Panel.Rebuild();
        void Begin(FleetDrive35 d){Run=d;Page=FleetPage35.Driving;Controls=false;SaveProblem=!disk.Save(d);Draw();}
        internal void Choose(FleetJourney35 k,bool resume)
        {
            ChooseCount++;
            if(Page!=FleetPage35.Depot||!(k==FleetJourney35.Freight?FreightOK:PassengerOK))return;
            if(resume){if(disk.TryLoad(k,out var d))Begin(d);return;}
            if(HasSave(k)){pending=k;Page=FleetPage35.Confirm;Draw();}
            else Begin(new FleetDrive35(k));
        }
        internal void Confirm(bool replace)
        {if(Page!=FleetPage35.Confirm)return;if(replace){ReplaceCount++;Begin(new FleetDrive35(pending));}else{Page=FleetPage35.Depot;Draw();}}
        internal void Leave(){if(Page==FleetPage35.Depot)LeaveCount++;}
        internal void ToDepot()
        {
            if(Run!=null&&!Run.Finished&&!disk.Save(Run)){SaveProblem=true;Page=FleetPage35.Pause;Draw();return;}
            Return();
        }
        void Return(){Run=null;Page=FleetPage35.Depot;Controls=false;Draw();}
        internal void ExplicitDiscard(){if(SaveProblem&&Page==FleetPage35.Pause)Return();}
        internal void Pause(){if(Page==FleetPage35.Driving){Page=FleetPage35.Pause;Controls=false;SaveProblem=!disk.Save(Run);Status=SaveProblem?"Нет записи":"Поездка сохранена.";}
             else if(Page==FleetPage35.Pause)Page=FleetPage35.Driving;Draw();}
        internal void ToggleControls(){if(Page==FleetPage35.Driving){Controls=!Controls;Draw();}}
        internal void Reverse(){Run.SetReverser(Run.Direction<0?1:-1);Panel.Refresh();}
        internal void Operate(){if(IsFreight)Run.SetLoaded(!Run.Loaded);else Run.ToggleDoor();Panel.Refresh();}
        internal void CameraNext(){CameraCount++;ViewName=CameraCount%2==0?"Состав":"Тамбур";Panel.Refresh();}
        internal void Horn()=>HornCount++;
        internal void Look(Vector2 d){if(Page==FleetPage35.Driving&&!Controls)LookCount++;}
        internal void Tick(){Run.Step(true,true);if(Run.Finished){Page=FleetPage35.Result;disk.TryClear(Run.Kind);Draw();}}
    }
}
