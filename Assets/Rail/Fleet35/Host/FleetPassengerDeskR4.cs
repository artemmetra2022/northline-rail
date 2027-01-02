using System;
using UnityEngine;
namespace RailSim {
    // All commands go to the actual six-car duty, never to the suspended Trip in NorthLine.
    internal sealed partial class FleetHost35 : DriverCab.IDeskR4 {
        internal bool FocusR4{get;private set;}
        internal bool ZoomR4{get;private set;}
        internal bool GuideR4=>Owner.DeskGuide;
        internal bool CabR4=>!IsFreight&&View==FleetView35.Cab;
        internal bool DoorCamR4=>!IsFreight&&View==FleetView35.Detail;
        internal bool Driving709=>Page==FleetPage35.Driving&&Run!=null&&!IsFreight;
        float priorYawR4,priorPitchR4;
        bool FacingR4=>Driving709&&CabR4;
        internal bool CanReverseR4=>Run!=null&&Run.Stopped&&Run.Power==0&&!Run.Emergency&&Run.DoorsLocked;
        internal PantographPhase CollectorR4=>!Run.PantographACommand?(Run.PantographATravel<=0?PantographPhase.Lowered:PantographPhase.Lowering):
            Run.PantographATravel<1?PantographPhase.Raising:Run.ContactA?PantographPhase.RaisedContact:PantographPhase.RaisedNoContact;
        float DriverCab.IDeskR4.Power=>Run.Power; float DriverCab.IDeskR4.Brake=>Run.Brake;
        bool DriverCab.IDeskR4.Emergency=>Run.Emergency; bool DriverCab.IDeskR4.Stopped=>Run.Stopped;
        void DriverCab.IDeskR4.Lever(bool power,float value){if(!FacingR4)return;if(power)Run.SetPower(value);else Run.SetBrake(value);}
        void DriverCab.IDeskR4.Look(Vector2 delta)=>Look(delta);
        void DriverCab.IDeskR4.BeginHorn(){if(FacingR4){Owner.SignalWalker();if(Owner.Sound)sound.DeskHornBegin33();}}
        void DriverCab.IDeskR4.EndHorn(bool cancelled){if(sound)sound.DeskHornEnd33(cancelled);}
        void DriverCab.IDeskR4.Key(CabControl k,bool held,bool wasEmergency){
            if(!FacingR4)return;
            switch(k){
                case CabControl.Emergency:if(Run.Emergency==wasEmergency&&(!wasEmergency||held&&Run.Stopped))Run.ToggleEmergency();break;
                case CabControl.Direction:if(CanReverseR4)Reverse();break;
                case CabControl.DoorOpen:if(Run.DoorsLocked)Run.ToggleDoor();break;
                case CabControl.DoorClose:if(Run.Doors==FleetDoor35.Open)Run.ToggleDoor();break;
                case CabControl.Horn:Horn();break;
                case CabControl.Whistle:if(Run.Ed){if(Owner.Sound)unit301.Signal(true);}else CabWhistle39();break;
                case CabControl.Pantograph:Run.TogglePantographA();break;
                case CabControl.Headlamps:Owner.ToggleHeadlamps();break;
                case CabControl.CabLamp:Owner.ToggleCabLamp();break;
                case CabControl.Wipers:Owner.ToggleWeatherWipers();break;
            }ui.Refresh();
        }
        internal bool Pointer709(int id,Vector2 p,TouchPhase phase,float scale)=>FacingR4&&(Run.Ed?unit301.Pointer(this,eye,id,p,phase):desk&&desk.DirectR4(this,eye,id,p,phase,scale));
        internal void ClearPointer709(){unit301?.Cancel();if(desk)desk.ClearDirectInput();}
        void ResetPassengerLookR4(){if(Run!=null&&!IsFreight){ui.CancelCaptures();FocusR4=ZoomR4=false;}}
        internal void FocusPassengerR4(){if(!Driving709)return;bool want=!FocusR4||!CabR4;ui.CancelCaptures();assistant72=false;View=FleetView35.Cab;FocusR4=want;ZoomR4=false;yaw=want&&!Run.Ed?NorthLine.DeskYaw30:0;pitch=0;PositionCam(Run.Position);ui.Rebuild();}
        internal void CenterR4(){if(!Driving709)return;ui.CancelCaptures();ZoomR4=false;yaw=FocusR4&&!Run.Ed?NorthLine.DeskYaw30:0;pitch=0;PositionCam(Run.Position);ui.Refresh();}
        internal void InstrumentsR4(){if(!FacingR4||!FocusR4)return;ui.CancelCaptures();if(ZoomR4){yaw=priorYawR4;pitch=priorPitchR4;}else{priorYawR4=yaw;priorPitchR4=pitch;yaw=-7;pitch=0;}ZoomR4=!ZoomR4;PositionCam(Run.Position);ui.Refresh();}
        internal void ToggleGuideR4(){if(!FacingR4||!FocusR4)return;Owner.FleetToggleGuideR4();ui.Rebuild();}
        internal void DoorCameraR4(){if(!Driving709)return;ResetPassengerLookR4();View=DoorCamR4?FleetView35.Cab:FleetView35.Detail;yaw=pitch=0;PositionCam(Run.Position);ui.Rebuild();}
        internal bool Target709(int i,float scale,out DeskPatch30 patch,out CabControl kind){
            patch=default;kind=CabControl.None;return FacingR4&&!Run.Ed&&FocusR4&&desk.ProjectDeskTarget(i,eye,scale,out kind,out patch);
        }
        // Do NOT mix a station braking target or a future speed limit with the distance to the next signal.
        internal void NextTargetR4(out float distance,out int limit){
            if(Run.Studio79!=null){Run.Studio79.Advisory(Run,out distance,out limit);return;}
            float s=Run.Position,goal=Run.Target;limit=0;
            if(Run.Return39&&Run.Direction<=0){
                // First approaching downward limit or station in the active cab direction.
                // Keep the new cab station-distance readout distinct from this old cab restriction display.
                for(int i=CapePlan.Mark.Length-1;i>0;i--)if(CapePlan.Mark[i]<s&&CapePlan.Mark[i]>goal&&CapePlan.Speed[i-1]<CapePlan.Speed[i]){
                    distance=s-CapePlan.Mark[i];limit=CapePlan.Speed[i-1];return;}
                distance=Mathf.Max(0,s-goal);return;
            }
            if(Run.Reverse){
                if(s>=goal-FleetDrive35.StopTolerance){distance=Mathf.Max(0,s-goal);return;}
                for(int i=CapePlan.Mark.Length-1;i>0;i--)if(s>CapePlan.Mark[i]&&CapePlan.Speed[i-1]<CapePlan.Speed[i]){
                    distance=s-CapePlan.Mark[i];limit=CapePlan.Speed[i-1];return;}
                distance=Mathf.Max(0,s-Line.ReverseStop);return;
            }
            for(int i=1;i<CapePlan.Mark.Length;i++)if(CapePlan.Mark[i]>s&&CapePlan.Mark[i]<goal&&CapePlan.Speed[i]<CapePlan.Speed[i-1]){
                distance=CapePlan.Mark[i]-s;limit=CapePlan.Speed[i];return;}
            distance=Mathf.Max(0,goal-s);
        }
        internal Aspect NextSignalR4(out float range){
            if(Run.Studio79!=null)return Run.Studio79.Signal(Run,out range);
            float front=Run.Front,tail=Run.Tail;int d=Run.CabSign39;float nose=d>0?front:tail;int m=GameBlock39.Next(nose,d,true);
            if(ForestSignals72.Next(Run,out range,out var extended))return extended;
            if(d>0&&nose<MeetPlan.HighClear&&(m==int.MinValue||m>MeetPlan.HighClear)){
                range=MeetPlan.HighClear-nose;return RailWorld.LoopAspect69(Run);
            }
            if(Run.Network&&d<0&&nose>RailWorld.BranchReturn69){
                range=nose-RailWorld.BranchReturn69;return RailWorld.JunctionAspect69(Run,true);
            }
            if(Run.Network&&d>0){
                if(nose>=CapePlan.Exit&&nose<RailWorld.ForkApproach69){
                    range=RailWorld.ForkApproach69-nose;return RailWorld.JunctionAspect69(Run,false);
                }
                if(m==CapePlan.Exit){range=m-nose;return CorridorTraffic56.AspectFor(Run.CorridorTraffic,m,d,RailWorld.JunctionAspect69(Run,false));}
                if(m==int.MinValue){range=Mathf.Max(0,Run.LineEnd+60-nose);return Aspect.Stop;}
            }
            range=m==int.MinValue?0:(m-nose)*d;return m==int.MinValue?Aspect.Stop:CorridorTraffic56.AspectFor(Run.CorridorTraffic,m,d,GameBlock39.Head(m,d,true,Aspect.Clear,tail,front,false,false,0,0));}
    }
    public sealed partial class NorthLine {
        internal void FleetToggleGuideR4(){DeskGuide=!DeskGuide;PlayerPrefs.SetInt(GuidePrefKey,DeskGuide?1:0);PlayerPrefs.Save();}
    }
    public sealed partial class RailWorld {
        internal Aspect FleetNextR4(float lead,float tail,out float range){
            int mark=int.MaxValue;
            foreach(var x in controlled)if(x.at>=lead&&x.at<mark)mark=x.at;
            range=mark==int.MaxValue?0:Mathf.Max(0,mark-lead);
            return mark==int.MaxValue?Aspect.Stop:FleetProfile36.ForwardAspect(mark,lead,tail);
        }
    }
}
