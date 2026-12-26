using System.Collections.Generic;
using UnityEngine;
namespace RailSim
{
    // Instrumented boundary, not the production NorthLine MonoBehaviour.
    public enum ScreenMode { Menu,Running,Paused,Result }
    public sealed partial class NorthLine
    {
        internal DriverCab cab;internal Camera eye;public ScreenMode Page=ScreenMode.Running;public bool IsCab=true,CabFocus=false;
        public Trip Run=new Trip(false);
        public readonly List<string> Calls=new List<string>();
        public Vector2 PanSum;
        public void Look(Vector2 v){PanSum=new Vector2(PanSum.x+v.x,PanSum.y+v.y);}
        public void DeskDirection(){Run.ToggleDirection();Calls.Add("direction");}
        public void DeskEmergency(bool armed){if(!Run.Emergency||armed){Run.EmergencyButton();Calls.Add("emergency");}else Calls.Add("hold");}
        public void RequestOpen(){Run.OpenDoors();Calls.Add("open");}
        public void RequestClose(){Run.CloseDoors();Calls.Add("close");}
        public void Horn(){Calls.Add("horn");}
        public void ToggleWeatherWipers(){Calls.Add("wipe");}
        public void ToggleHeadlamps(){Calls.Add("head");}
        public void ToggleCabLamp(){Calls.Add("cab");}
        internal void DeskKeyAction33(CabControl key,bool held,bool wasEmergency)
        {
            switch(key)
            {
                case CabControl.Emergency:Calls.Add("emergency-dispatch");if(wasEmergency==Run.Emergency)DeskEmergency(held);break;
                case CabControl.Horn:Horn();break;
                case CabControl.Direction:DeskDirection();break;case CabControl.Pantograph:Run.SetPantograph(!Run.PantographRaisedCommand);Calls.Add("collector");break;
                case CabControl.DoorOpen:RequestOpen();break;
                case CabControl.DoorClose:RequestClose();break;
                case CabControl.Wipers:ToggleWeatherWipers();break;
                case CabControl.Headlamps:ToggleHeadlamps();break;
                case CabControl.CabLamp:ToggleCabLamp();break;
            }
        }
        internal void DeskHornBegin33(){Calls.Add("horn");Calls.Add("sustain");}
        internal void DeskHornEnd33(bool cancelled){Calls.Add(cancelled?"horn-cancel":"horn-release");}
    }
}
