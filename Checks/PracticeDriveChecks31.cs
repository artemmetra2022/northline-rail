using System;

namespace RailSim
{
    public static class PracticeDriveChecks31
    {
        static int assertions;
        static void Require(bool ok,string detail)
        {
            assertions++;
            if(!ok)throw new InvalidOperationException("Practice 31: "+detail);
        }
        static void Advance(PracticeDrive31 drive,Func<bool> until,int ticks=50000)
        {
            while(!until()&&ticks-->0)drive.Step();
            Require(until(),"timeout at "+drive.Trip.Position+" ("+drive.Protection+")");
        }
        static void Go(Trip t) {t.SetBrake(0);t.SetPower(1);}
        static void RoundTrip(PracticeDrive31 drive)
        {
            PracticeDriveSnapshot31 original=drive.Snapshot();
            Require(PracticeDrive31.TryRestore(original,out PracticeDrive31 copy),"practice snapshot rejected");
            Require(copy.Trip.Snapshot().Equals(original.Trip) &&
                copy.Protection==original.Protection && copy.ProtectionCount==original.ProtectionCount,
                "practice snapshot did not preserve actual metrics/guard");
        }
        static void Serve(PracticeDrive31 drive,PlatformStop at)
        {
            Trip t=drive.Trip;
            Require(t.AtPlatform==at && t.CanOpenDoors,"not at correct platform");
            t.OpenDoors();
            Require(t.State==RunState.Boarding && t.Doors==DoorPhase.Opening,"doors not opened");
            Advance(drive,()=>t.Doors==DoorPhase.Exchange);
            RoundTrip(drive);
            Advance(drive,()=>t.CanCloseDoors);
            t.CloseDoors();
            Advance(drive,()=>t.DoorsLocked);
            RoundTrip(drive);
        }
        static void Stop(PracticeDrive31 d)
        {
            d.Trip.SetBrake(1);
            Advance(d,()=>d.Trip.Stopped || d.Trip.Finished);
            Require(d.Trip.Stopped&&!d.Trip.Finished,"manual brake reached an unexpected edge");
        }
        static void FreeClear()
        {
            var drive=new PracticeDrive31(JourneyId.Clear);
            Trip t=drive.Trip;
            // Snapshot near terminal at a controllable speed; actual 50 Hz crossing.
            var snap=drive.Snapshot();snap.Trip.Position=3034;snap.Trip.Speed=3;snap.Trip.Peak=11;snap.Trip.Power=.2f;
            Require(PracticeDrive31.TryRestore(snap,out drive),"near terminal restore");
            t=drive.Trip;
            Advance(drive,()=>drive.Protection==PracticeProtection31.ForwardBoundary);
            Require(t.Position>3035 && t.Speed>0 && t.Power==.2f && t.Brake==0 && !t.Finished &&
                !drive.CanReturnToMark,"terminal crossing clamped or teleported");
            RoundTrip(drive);Stop(drive);RoundTrip(drive);
            Require(drive.CanReturnToMark && drive.ProtectionCount==1,"manual stop after overrun");
            float elapsed=t.Elapsed,peak=t.Peak;
            Require(drive.ReturnToMark() && t.Position==3000 && t.Elapsed==elapsed && t.Peak==peak &&
                !t.Finished,"explicit return altered elapsed/peak or completed service");
            Serve(drive,PlatformStop.Ozyornaya);
            Require(t.State==RunState.Complete,"completion without terminal closure or missing terminal");
            RoundTrip(drive);

            drive=new PracticeDrive31(JourneyId.Clear);
            t=drive.Trip;t.ToggleDirection();Go(t);
            Advance(drive,()=>drive.Protection==PracticeProtection31.ReverseBoundary);
            Require(t.Position<Line.ReverseStop && t.Speed<0 && t.Power==1 && t.Brake==0 && !t.Finished,
                "reverse mark interrupted motion");
            Stop(drive);RoundTrip(drive);
            Require(drive.ReturnToMark() && t.Position==0 && !t.OriginServed,"returned origin faked service");
            Go(t);for(int i=0;i<100;i++)drive.Step();
            Require(t.Position>0 && drive.Protection==PracticeProtection31.None,"cannot continue from return");

            drive=new PracticeDrive31(JourneyId.Clear);t=drive.Trip;Go(t);
            Advance(drive,()=>t.Finished);
            Require(t.State==RunState.Overrun && t.Position>Trip.PracticeFrontEdge31(t.Journey) &&
                t.Speed>0 && t.Power==1 && t.Brake==0,"world boundary must end with truthful motion");
        }
        static void FreeCoast()
        {
            var drive=new PracticeDrive31(JourneyId.Coast705);
            Trip t=drive.Trip;
            Go(t);Advance(drive,()=>drive.Protection==PracticeProtection31.Intermediate);
            Require(t.Goal==PlatformStop.ForestHalt && !t.MidServed && !t.LakeServed &&
                t.Position>ServicePlan.Halt+35 && t.Speed>0 && t.Power==1 && t.Brake==0 && !t.Finished,
                "mid overrun clamped or falsely served");
            RoundTrip(drive);Stop(drive);
            Require(drive.ReturnToMark() && !t.MidServed,"return marked mid served");
            Serve(drive,PlatformStop.ForestHalt);
            Require(t.MidServed && t.MidDeparture>=t.MidArrival && t.Goal==PlatformStop.Ozyornaya,"mid not served");
            Go(t);Advance(drive,()=>drive.Protection==PracticeProtection31.Intermediate);
            Require(!t.LakeServed && t.Position>Line.Terminus+35 && drive.ProtectionCount==2 && t.Speed>0,"lake overrun");
            RoundTrip(drive);Stop(drive);
            Require(drive.ReturnToMark() && !t.LakeServed,"lake return falsely served");
            Serve(drive,PlatformStop.Ozyornaya);
            Require(t.LakeServed && t.Red && t.Goal==PlatformStop.Cape,"lake closure and signal missing");
            Go(t);Advance(drive,()=>drive.Protection==PracticeProtection31.Signal);
            Require(t.Red && t.Front>=t.WorkingSignal && t.Speed>0 && t.Power==1 && !drive.CanReturnToMark &&
                drive.ProtectionCount==3,"red crossing incorrectly stopped");
            RoundTrip(drive);
            t.EmergencyButton();Advance(drive,()=>t.Stopped || t.Finished);RoundTrip(drive);
            Require(t.Stopped&&!t.Finished&&t.Emergency&&t.Emergencies==1&&!drive.CanReturnToMark,"manual emergency not retained");
            t.EmergencyButton();
            Require(!t.Emergency&&drive.CanReturnToMark && drive.ReturnToMark() && t.Red,"red return or manual reset not explicit");
            int i=0;while(t.Red&&i++<=Trip.SignalTicks)drive.Step();
            Require(!t.Red && drive.Protection==PracticeProtection31.None && t.Stopped &&
                i>=Trip.SignalTicks-1 && i<=Trip.SignalTicks,"signal wait not genuine");
            RoundTrip(drive);
            var snap=drive.Snapshot();snap.Trip.Position=CapePlan.End+34;snap.Trip.Speed=3;snap.Trip.Peak=Math.Max(11,snap.Trip.Peak);
            snap.Trip.Brake=snap.Trip.Cylinder=0;snap.Trip.Power=.2f;
            Require(PracticeDrive31.TryRestore(snap,out drive),"near cape restore");t=drive.Trip;
            Advance(drive,()=>drive.Protection==PracticeProtection31.ForwardBoundary);Stop(drive);
            Require(t.Position>CapePlan.End+35 && !t.Finished && drive.ProtectionCount==4,"coast boundary");
            Require(drive.ReturnToMark() && t.LakeServed && t.MidServed,"cape return lost visited stations");
            Serve(drive,PlatformStop.Cape);
            Require(t.State==RunState.Complete,"coast terminal not completed");
        }
        static void Lesson()
        {
            var lesson=new PracticeLesson31();
            lesson.ObserveCamera(-1);
            Require(lesson.Stage==PracticeStage31.Camera,"invalid camera completed stage");
            lesson.ObserveCamera(6);
            Require(lesson.Stage==PracticeStage31.Doors,"real camera action did not advance");
            Trip t=lesson.Drive.Trip;
            t.OpenDoors();
            for(int i=0;i<Trip.OpeningTicks+Trip.BoardingTicks;i++)lesson.Step();
            Require(lesson.Stage==PracticeStage31.Doors && t.CanCloseDoors,"stage completed before door closure");
            t.CloseDoors();for(int i=0;i<Trip.ClosingTicks;i++)lesson.Step();
            Require(lesson.Stage==PracticeStage31.Traction && t.OriginServed,"doors stage failed");
            Go(t);
            int ticks=1000;
            while(lesson.Stage==PracticeStage31.Traction&&ticks-->0)lesson.Step();
            Require(lesson.Stage==PracticeStage31.Brake && t.Kmh>10,"traction objective not measured");
            Require(PracticeLesson31.TryRestore(lesson.Snapshot(),out PracticeLesson31 resumed) &&
                resumed.Stage==PracticeStage31.Brake,"lesson stage restore");
            lesson=resumed;t=lesson.Drive.Trip;t.SetBrake(1);
            ticks=1000;while(lesson.Stage==PracticeStage31.Brake&&ticks-->0)lesson.Step();
            Require(lesson.Stage==PracticeStage31.Signal && lesson.Drive.Trip!=t &&
                lesson.Drive.Trip.Red && lesson.Drive.Trip.Position==Line.SignalStop-120,
                "brake did not lead to independent signal exercise");
            t=lesson.Drive.Trip;
            for(int i=0;i<1000;i++)lesson.Step();
            Require(lesson.Stage==PracticeStage31.Signal && t.Red,"red cleared outside wait window");
            Go(t);
            ticks=4000;while(t.Front<t.WorkingSignal&&ticks-->0)lesson.Step();
            Require(lesson.Stage==PracticeStage31.Signal && t.Red && t.Speed>0 && lesson.Drive.ProtectionCount==1,
                "red run-through was accepted as an unaided exercise");
            Require(PracticeLesson31.TryRestore(lesson.Snapshot(),out resumed),"retry-needed signal save lost");
            lesson.Repeat();t=lesson.Drive.Trip;Go(t);ticks=2500;
            while(t.SignalDistance>92 && ticks-->0)lesson.Step();
            t.SetPower(0);t.SetBrake(1);ticks=2500;
            while(lesson.Stage==PracticeStage31.Signal&&ticks-->0)lesson.Step();
            Require(lesson.Stage==PracticeStage31.Complete && !t.Red && lesson.Drive.ProtectionCount==0,"voluntary signal stop not recognised");
            Require(lesson.SkippedMask==0 && PracticeLesson31.TryRestore(lesson.Snapshot(),out resumed),"completed lesson snapshot");
            float elapsed=t.Elapsed;lesson.Step();
            Require(t.Elapsed==elapsed,"completed lesson still moving");
            lesson.Repeat();
            Require(lesson.Stage==PracticeStage31.Camera && lesson.Drive.Trip.Position==0,"repeat complete");
            for(int i=0;i<5;i++)lesson.Skip();
            Require(lesson.Stage==PracticeStage31.Complete && lesson.SkippedMask==31 &&
                lesson.Drive.Trip.Red && PracticeLesson31.TryRestore(lesson.Snapshot(),out resumed),"explicit skips not tracked");
            PracticeLessonSnapshot31 bad=lesson.Snapshot();bad.SkippedMask=32;
            Require(!PracticeLesson31.TryRestore(bad,out resumed),"unsupported lesson skip mask accepted");
            lesson.Repeat();lesson.Skip();lesson.Skip();lesson.Skip();
            Require(lesson.Stage==PracticeStage31.Brake,"skip to brake");
            lesson.Repeat();lesson.Drive.Trip.SetBrake(1);
            for(int i=0;i<100;i++)lesson.Step();
            Require(lesson.Stage==PracticeStage31.Brake,"brake lesson falsely finished from rest");
        }
        public static void Run()
        {
            assertions=0;
            FreeClear();FreeCoast();Lesson();
            bool rejected=false;
            try{new PracticeDrive31(JourneyId.Meet707);}catch(ArgumentOutOfRangeException){rejected=true;}
            Require(rejected,"opposing consist allowed in practice");
            Console.WriteLine("PASS: "+assertions+" free drive and interactive lesson assertions.");
        }
    }
}
