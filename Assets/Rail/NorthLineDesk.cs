using UnityEngine;
namespace RailSim
{
    public sealed partial class NorthLine
    {
        const string GuidePrefKey="Northline.CabTargetGuide.v1";
        public bool DeskGuide{get;private set;}
        internal const float DeskPitch30=27f,DeskYaw30=-5f;
        internal const float DeskEyeX30=-.02f,DeskEyeY30=.10f,DeskEyeZ30=-.20f;
        // A temporary magnifying view, not a new game camera/save format.
        // Leave it to return to the exact previous desk yaw/pitch.
        public bool InstrumentView{get;private set;}
        float priorDeskYaw,priorDeskPitch;
        internal float SavedYaw30=>InstrumentView?priorDeskYaw:yaw;
        internal float SavedPitch30=>InstrumentView?priorDeskPitch:pitch;
        public void ToggleInstrumentView()
        {
            if(Page!=ScreenMode.Running || !CabFocus || !IsCab)return;
            if(InstrumentView)LeaveInstrumentView(true);
            else{priorDeskYaw=yaw;priorDeskPitch=pitch;InstrumentView=true;yaw=-7;pitch=0;eye.fieldOfView=52;}
            ui.CancelCaptures();PositionCamera(Run.Position);ui.RefreshCabGuides();ObservePracticeCamera31();
        }
        void LeaveInstrumentView(bool restoreLook)
        {
            if(!InstrumentView)return;InstrumentView=false;
            if(restoreLook){yaw=priorDeskYaw;pitch=priorDeskPitch;}
            eye.fieldOfView=70;
        }
        void InitialDesk()=>DeskGuide=PlayerPrefs.GetInt(GuidePrefKey,0)!=0;
        public void ToggleDeskGuide()
        {
            if(Page!=ScreenMode.Running || !CabFocus || !IsCab)return;
            DeskGuide=!DeskGuide;PlayerPrefs.SetInt(GuidePrefKey,DeskGuide?1:0);PlayerPrefs.Save();
            ui.Rebuild();
        }
        public void CenterView()
        {
            if(Page!=ScreenMode.Running)return;
            LeaveInstrumentView(false);yaw=CabFocus?DeskYaw30:0;pitch=0;
            ui.CancelCaptures(); // release any older lever/swipe, never move its handle
            PositionCamera(Run.Position);ui.RefreshCabGuides();
        }
        public void DeskDirection()
        {
            int before=Run.Direction;Run.ToggleDirection();
            if(before==Run.Direction)Tell(!Run.DoorsLocked?"Дождитесь запирания дверей":!Run.Stopped?"Для реверса остановите поезд":
                    Run.Emergency?"Сначала сбросьте экстренное":"Сначала снимите тягу");
        }
        public void DeskEmergency(bool armed)
        {
            if(!armed){Tell("ЭКСТР.: удержите 0,6 с и отпустите");return;}
            Run.EmergencyButton();MarkCheckpointSoon();
        }
        internal bool DeskTarget(int slot,float scale,out DeskPatch30 patch,out CabControl kind)
        {
            kind=CabControl.None;patch=default;
            return Page==ScreenMode.Running && CabFocus && IsCab && cab.ProjectDeskTarget(slot,eye,scale,out kind,out patch);
        }
    }
}
