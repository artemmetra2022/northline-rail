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
        string deskNotice33="";float deskNoticeUntil33;
        public string DeskNotice33=>Page==ScreenMode.Running&&IsCab&&Time.unscaledTime<deskNoticeUntil33?deskNotice33:"";
        void TellDesk33(string text){deskNotice33=text;deskNoticeUntil33=Time.unscaledTime+1.6f;}
        public void DeskDirection()
        {
            int before=Run.Direction;Run.ToggleDirection();
            if(before!=Run.Direction){TellDesk33(Run.LocalGear39>0?"Реверс: вперёд":"Реверс: назад");MarkCheckpointSoon();}
            else TellDesk33(!Run.DoorsLocked?"Для реверса заприте двери":!Run.Stopped?"Для реверса остановите поезд":
                    Run.Emergency?"Сначала сбросьте экстренное":"Сначала снимите тягу");
        }
        public void DeskEmergency(bool armed)
        {
            if(Run.State!=RunState.Driving){TellDesk33("Экстренное: поезд на обслуживании");return;}
            if(Run.Emergency){
                if(!Run.Stopped){TellDesk33("Экстренное включено. Дождитесь остановки");return;}
                if(!armed){TellDesk33("Для сброса удержите 0,6 с после остановки");return;}
            }
            Run.EmergencyButton();MarkCheckpointSoon();TellDesk33(Run.Emergency?"Экстренное торможение":"Экстренное сброшено");
        }
        internal void DeskKeyAction33(CabControl key,bool held,bool emergencyWasActive)
        {
            if(Page!=ScreenMode.Running||!IsCab)return;
            switch(key){
                case CabControl.Emergency:
                    if(Run.Emergency!=emergencyWasActive){TellDesk33("Состояние изменилось. Нажмите заново");return;}
                    DeskEmergency(held);break;
                case CabControl.Direction:DeskDirection();break;
                case CabControl.Pantograph:TogglePantograph35();break;
                case CabControl.Headlamps:ToggleHeadlamps();TellDesk33(Conditions.HeadOff?"Фары выключены":"Фары включены");break;
                case CabControl.CabLamp:ToggleCabLamp();TellDesk33(Conditions.CabOn?"Свет кабины включён":"Свет кабины выключен");break;
                case CabControl.Wipers:ToggleWeatherWipers();TellDesk33(WipersActive?"Щётки включены":"Щётки возвращаются на место");break;
                case CabControl.Horn:Horn();TellDesk33(Sound?"Гудок":"Гудок: звук выключен");break;
                case CabControl.DoorOpen:RequestOpen();break;
                case CabControl.DoorClose:RequestClose();break;
            }
        }
        public string CollectorButton35=>Run!=null&&Run.PantographRaisedCommand?"Опустить токоприёмник":"Поднять токоприёмник";
        public string CollectorHint35{
            get{
                if(Page!=ScreenMode.Running||Run==null)return "";
                switch(Run.PantographStatus){
                    case PantographPhase.Raising:return "Токоприёмник поднимается · ожидайте контакта";
                    case PantographPhase.Lowering:return "Токоприёмник опускается · тяга отключена";
                    case PantographPhase.Lowered:return Run.Power>0?"Нет контакта с проводом · тяговое усилие 0 %":"";
                    case PantographPhase.RaisedNoContact:return Run.Power>0?"Нет провода над полозом · тяговое усилие 0 %":"Токоприёмник поднят · контакта нет";
                    default:return "";
                }
            }
        }
        public void TogglePantograph35(){
            if(Page!=ScreenMode.Running||Run==null)return;
            bool up=!Run.PantographRaisedCommand;Run.SetPantograph(up);MarkCheckpointSoon();
            TellDesk33(up?"Токоприёмник: команда вверх":"Токоприёмник: команда вниз");
        }
        internal void DeskHornBegin33(){
            if(Page!=ScreenMode.Running||!IsCab)return;
            SignalWalker();if(Sound)railAudio.DeskHornBegin33();TellDesk33(Sound?"Гудок · удержание":"Гудок: звук выключен");
        }
        internal void DeskHornEnd33(bool cancel)=>railAudio.DeskHornEnd33(cancel);
        internal bool DeskTarget(int slot,float scale,out DeskPatch30 patch,out CabControl kind)
        {
            kind=CabControl.None;patch=default;
            return Page==ScreenMode.Running && CabFocus && IsCab && cab.ProjectDeskTarget(slot,eye,scale,out kind,out patch);
        }
    }
}
