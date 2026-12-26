using System;

namespace RailSim
{
    // Stages describe game controls only, not operating instructions for a real railway.
    public enum PracticeStage31 : byte { Camera=0, Doors=1, Traction=2, Brake=3, Signal=4, Complete=5 }
    public struct PracticeLessonSnapshot31
    {
        public PracticeDriveSnapshot31 Drive;
        public PracticeStage31 Stage;
        public bool BrakeMotion;
        public int SkippedMask;
    }

    public sealed class PracticeLesson31
    {
        public PracticeDrive31 Drive { get; private set; }
        public PracticeStage31 Stage { get; private set; }
        public int SkippedMask { get; private set; }
        private bool brakeMotion;
        public bool BrakeMotionObserved=>brakeMotion;

        public PracticeLesson31() { Drive=new PracticeDrive31(JourneyId.Clear); }

        // Host reports an actually changed camera/focus, not periodic observations.
        public void ObserveCamera(int index)
        {
            if(index>=0 && index<=6 && Stage==PracticeStage31.Camera)Advance();
        }

        public void Step()
        {
            if(Stage==PracticeStage31.Complete)return;
            int before=Drive.ProtectionCount;
            Drive.Step();
            Trip t=Drive.Trip;
            switch(Stage)
            {
                case PracticeStage31.Doors:
                    if(t.OriginServed)Advance();
                    break;
                case PracticeStage31.Traction:
                    if(t.Speed>10f/3.6f && t.Direction==1 && t.Power>0)Advance();
                    break;
                case PracticeStage31.Brake:
                    if(Drive.ProtectionCount!=before || Drive.Protection!=PracticeProtection31.None || t.Finished)brakeMotion=false;
                    else
                    {
                        if(t.Kmh>10f)brakeMotion=true;
                        if(brakeMotion && t.Stopped && t.Brake>0 && t.State==RunState.Driving)Advance();
                    }
                    break;
                case PracticeStage31.Signal:
                    if(!t.Red && Drive.ProtectionCount==0)Advance(); // Passing red or a legacy automatic stop is never a successful exercise.
                    break;
            }
        }

        public void Skip()
        {
            if(Stage==PracticeStage31.Complete)return;
            SkippedMask|=1<<(int)Stage;
            Advance();
        }

        private void Advance()
        {
            if(Stage==PracticeStage31.Complete)return;
            Stage=(PracticeStage31)((int)Stage+1);
            brakeMotion=Stage==PracticeStage31.Brake && Drive.Trip.Kmh>10f;
            if(Stage==PracticeStage31.Signal)Drive=PracticeDrive31.NewSignalLesson();
        }

        // Repeating restarts the current demonstration, explicitly resetting train position.
        // Repeating the final screen starts the whole course.
        public void Repeat()
        {
            if(Stage==PracticeStage31.Complete)
            {
                Stage=PracticeStage31.Camera;
                SkippedMask=0;
            }
            brakeMotion=false;
            Drive=Stage==PracticeStage31.Signal?PracticeDrive31.NewSignalLesson():new PracticeDrive31(JourneyId.Clear);
        }

        public PracticeLessonSnapshot31 Snapshot() => new PracticeLessonSnapshot31
        {Drive=Drive.Snapshot(),Stage=Stage,BrakeMotion=brakeMotion,SkippedMask=SkippedMask};

        public static bool TryRestore(PracticeLessonSnapshot31 r,out PracticeLesson31 lesson)
        {
            lesson=null;
            if(r.Stage<PracticeStage31.Camera || r.Stage>PracticeStage31.Complete ||
               r.SkippedMask<0 || (r.SkippedMask & ~((1<<(int)r.Stage)-1))!=0 ||
               (r.BrakeMotion && r.Stage!=PracticeStage31.Brake))return false;
            if(!PracticeDrive31.TryRestore(r.Drive,out PracticeDrive31 drive))return false;
            if(drive.Trip.Journey!=(r.Stage>=PracticeStage31.Signal?JourneyId.SignalHold:JourneyId.Clear))return false;
            if(r.Stage==PracticeStage31.Signal && !drive.Trip.Red && drive.ProtectionCount==0)return false;
            if(r.Stage==PracticeStage31.Complete && drive.Trip.Red && (r.SkippedMask&(1<<(int)PracticeStage31.Signal))==0)return false;
            lesson=new PracticeLesson31{Drive=drive,Stage=r.Stage,SkippedMask=r.SkippedMask,brakeMotion=r.BrakeMotion};
            return true;
        }
    }
}
