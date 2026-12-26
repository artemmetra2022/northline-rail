using System;
using UnityEngine;
namespace RailSim
{
    public sealed partial class NorthLine
    {
        static void CabScreen30(string root)
        {
            PlayerPrefs.D.Clear();var n=Boot(root);var h=new DriverUI();n.ui.Changed=h.Rebuild;h.Initialize(n);
            h.Tap("№707 разъезд");h.Tap("Начать рейс");Assert(h.Sees("Центр") && !h.Sees("Метки"),"guide not restricted to desk");
            h.Tap("Пульт");Assert(n.CabFocus&&h.Sees("Метки")&&!n.DeskGuide,"unexpected HUD behaviour");
            h.Tap("Метки");Assert(n.DeskGuide&&h.Sees("сброс ЭКСТР."),"guide could not be enabled without pausing");
            n.yaw=-47;n.pitch=21;n.Run.SetPower(.4f);var old=n.Run.Snapshot();int cancels=n.ui.Cancels;h.Tap("Центр");
            Assert(n.CabFocus&&n.view==View.Cab&&n.yaw==DeskYaw30&&n.pitch==0&&n.ui.Cancels==cancels+1&&n.Run.Snapshot().Equals(old),"centre changed inputs, camera mode or train");
            n.yaw=-21;n.pitch=7;h.Tap("Приборы");h.UpdateCabGuides();
            Assert(n.InstrumentView && n.eye.fieldOfView==52 && n.SavedYaw30==-21 && n.SavedPitch30==7 && h.Sees("Весь пульт"),"inspect lens or autosave polluted");
            n.yaw=-32;n.pitch=-8;h.Tap("Весь пульт");h.UpdateCabGuides();
            Assert(!n.InstrumentView&&n.eye.fieldOfView==70&&n.yaw==-21&&n.pitch==7,"inspection changed preferred working angle");
            h.Tap("Приборы");h.Tap("Центр");h.UpdateCabGuides();
            Assert(!n.InstrumentView&&n.yaw==DeskYaw30&&n.pitch==0&&n.eye.fieldOfView==70,"centre did not exit temporary lens");
            n.DeskDirection();Assert(n.Run.Direction==old.Direction,"reverser allowed under demand");
            n.Run.SetPower(0);n.DeskDirection();Assert(n.Run.Direction==-old.Direction,"reverser did not work at standstill");
            n.DeskEmergency(false);Assert(n.Run.Emergency&&n.Run.Brake==1,"short confirmed key failed to stop");
            n.DeskEmergency(false);Assert(n.Run.Emergency,"short touch incorrectly reset emergency");
            n.DeskEmergency(true);Assert(!n.Run.Emergency,"stopped reset unavailable");
            n.yaw=-11.5f;n.pitch=6.25f;var saved=n.Run.Snapshot();h.Tap("Приборы");n.TogglePause();Assert(!n.InstrumentView,"magnifier remained active below pause");h.Tap("В меню");
            var b=Boot(root);var q=new DriverUI();b.ui.Changed=q.Rebuild;q.Initialize(b);Assert(b.DeskGuide,"explicit guide preference lost");
            q.Tap("Продолжить рейс");Assert(b.CabFocus&&b.yaw==-11.5f&&b.pitch==6.25f&&saved.Equals(b.Run.Snapshot()),"resume discarded cab look/controls");
            q.Tap("Продолжить");q.Tap("Обзор");Assert(!b.CabFocus&&!q.Sees("Метки")&&q.Sees("Гудок")&&q.Sees("Экстренный"),"legacy HUD actions not restored");
            // Exercise the actual physical command dispatcher and its real Trip,
            // weather persistence and wiper API; audio endpoint and camera stay marked adapters.
            foreach(var focus in new[]{false,true}){
                b.CabFocus=focus;b.Run=new Trip(false);b.Run.SetBrake(0);
                bool beforeHead=b.Conditions.HeadOff,beforeCab=b.Conditions.CabOn,beforeWipe=b.WipersActive;
                b.DeskKeyAction33(CabControl.Headlamps,false,false);Assert(b.Conditions.HeadOff!=beforeHead&&b.DeskNotice33.Contains("Фары"),"physical headlamps");
                b.DeskKeyAction33(CabControl.CabLamp,false,false);Assert(b.Conditions.CabOn!=beforeCab&&b.DeskNotice33.Contains("кабины"),"physical cab lamp");
                b.DeskKeyAction33(CabControl.Wipers,false,false);Assert(b.WipersActive!=beforeWipe&&b.DeskNotice33.Contains("Щётки"),"physical wipers");
                int dir=b.Run.Direction;b.DeskKeyAction33(CabControl.Direction,false,false);Assert(b.Run.Direction==-dir,"physical direction");
                b.Run.SetPower(.7f);b.DeskKeyAction33(CabControl.Direction,false,false);Assert(b.Run.Direction==-dir,"reverser bypassed power interlock");
                b.DeskKeyAction33(CabControl.Emergency,false,false);Assert(b.Run.Emergency&&b.Run.Brake==1,"physical emergency");
                b.DeskKeyAction33(CabControl.Emergency,true,false);Assert(b.Run.Emergency,"old press reset new emergency");
                b.DeskKeyAction33(CabControl.Emergency,false,true);Assert(b.Run.Emergency,"short emergency reset");
                b.DeskKeyAction33(CabControl.Emergency,true,true);Assert(!b.Run.Emergency,"physical stopped deliberate reset");
                b.Sound=true;int one=b.oneShotHornCalls33,st=b.railAudio.HeldStarts,sp=b.railAudio.HeldReleases;
                b.DeskKeyAction33(CabControl.Horn,false,false);b.DeskHornBegin33();b.DeskHornEnd33(false);
                Assert(b.oneShotHornCalls33==one+1&&b.railAudio.HeldStarts==st+1&&b.railAudio.HeldReleases==sp+1,"one-shot/sustain endpoints");
                b.Sound=false;b.DeskHornBegin33();Assert(b.railAudio.HeldStarts==st+1&&b.DeskNotice33.Contains("выключен"),"muted horn started");
            }
            b.CabFocus=false;Console.WriteLine("PASS: actual desk command dispatcher in forward and focused cab: six controls, actual trip/weather/wipers, interlocks, muted horn and remembered emergency intent.");
            b.yaw=43;b.pitch=-9;q.Tap("Центр");Assert(b.yaw==0&&b.pitch==0&&b.view==View.Cab,"forward centre");
            b.Run=new Trip(JourneyId.Clear);b.Run.SetBrake(0);b.Run.SetPower(.8f);b.CabFocus=true;
            Assert(b.Run.PantographInContact,"default contact");
            b.DeskKeyAction33(CabControl.Pantograph,false,false);Assert(!b.Run.PantographRaisedCommand&&b.Run.TractionPower==0,"physical key did not cut tractive effort");
            Move(b.Run,37);var mid=b.Run.Snapshot();Assert(b.Run.PantographTravel>0 && b.Run.PantographTravel<1,"partial lowering missing");
            b.TogglePause();q.Tap("В меню");var rs=Boot(root);var rui=new DriverUI();rs.ui.Changed=rui.Rebuild;rui.Initialize(rs);
            rui.Tap("Продолжить рейс");Assert(rs.Run.Snapshot().Equals(mid)&&rs.previousPanto35==rs.Run.PantographTravel,"disk resume lost roof pose");
            rui.Tap("Продолжить");Move(rs.Run,100);Assert(rs.Run.PantographTravel==0&&rs.Run.TractionPower==0&&rs.CollectorHint35.Contains("0 %"),"lowered status or feedback");
            rui.Tap("Камера");rui.RefreshDrivingView();Assert(!rs.IsCab&&rui.Sees("Поднять токоприёмник"),"exterior roof action hidden");
            rui.Tap("Поднять токоприёмник");Move(rs.Run,110);Time.unscaledTime+=1;rui.UpdateReadouts();
            Assert(rs.Run.PantographInContact&&rs.Run.TractionPower>0&&rui.Sees("Опустить токоприёмник"),"restored contact or reflected exterior state");
            Console.WriteLine("PASS: physical 3D pantograph command → partial real disk pause/menu/reboot → external HUD raise; active traction cutoff, visible fault and recontact.");
        }
    }
}
