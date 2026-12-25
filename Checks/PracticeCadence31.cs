using System;
using System.Collections.Generic;
using System.IO;

namespace RailSim
{
    // The driver issues actions on 50 Hz simulation ticks. Display frames only budget
    // fixed ticks, and pauses budget none. This tests the pure runtime and actual disk
    // codec/journal, not Unity's real display timing or physical touch latency.
    public static class PracticeCadence31
    {
        static int checks;
        static void C(bool ok,string why){checks++;if(!ok)throw new InvalidOperationException("Practice cadence: "+why);}
        struct Tick
        {
            public PracticeDriveSnapshot31 Drive;
            public PracticeStage31 Stage;
            public bool BrakeMotion;
            public int Skipped, Actions, Doors, Camera;
        }
        sealed class Scenario
        {
            public PracticeDrive31 Drive;
            public PracticeLesson31 Lesson;
            public int Actions, Doors, Camera, PhysicsTicks;
            public bool School=>Lesson!=null;
            public Trip Trip=>School?Lesson.Drive.Trip:Drive.Trip;
            public bool Done=>School?Lesson.Stage==PracticeStage31.Complete:Trip.Finished;
            public Scenario(JourneyId j,bool school){if(school)Lesson=new PracticeLesson31();else Drive=new PracticeDrive31(j);}
            public Tick Snapshot()
            {
                var d=new Tick{Drive=School?Lesson.Drive.Snapshot():Drive.Snapshot(),Actions=Actions,Doors=Doors,Camera=Camera};
                if(School){var s=Lesson.Snapshot();d.Stage=s.Stage;d.BrakeMotion=s.BrakeMotion;d.Skipped=s.SkippedMask;}
                return d;
            }
            public PracticeRecord31 Record()
            {
                var d=Snapshot();
                return new PracticeRecord31{Mode=School?PracticeMode31.Lesson:PracticeMode31.Free,
                    Base=new RunRecord{Trip=d.Drive.Trip,View=new ViewSnapshot{ViewIndex=Camera,FrameCap=60,WasPaused=true}},
                    Protection=d.Drive.Protection,GuardCount=d.Drive.ProtectionCount,
                    Stage=d.Stage,BrakeMotion=d.BrakeMotion,Skipped=d.Skipped};
            }
            public void Restore(PracticeRecord31 r)
            {
                var before=Snapshot();
                if(School)C(PracticeLesson31.TryRestore(r.Lesson,out Lesson),"school restore");
                else C(PracticeDrive31.TryRestore(r.Drive,out Drive),"free restore");
                C(Snapshot().Equals(before),"state changed at disk restore");
            }
            void Brake(float value){var t=Trip;float a=t.Brake,p=t.Power;t.SetBrake(value);if(a!=t.Brake||p!=t.Power)Actions++;}
            void Power(float value){var t=Trip;float p=t.Power;t.SetPower(value);if(p!=t.Power)Actions++;}
            void Open(){Trip.OpenDoors();C(Trip.Doors==DoorPhase.Opening,"open action rejected");Actions++;Doors++;}
            void Close(){Trip.CloseDoors();C(Trip.Doors==DoorPhase.Closing,"close action rejected");Actions++;Doors++;}
            public void Step()
            {
                Trip t=Trip;
                if(School)
                {
                    switch(Lesson.Stage)
                    {
                        case PracticeStage31.Camera:
                            if(PhysicsTicks>=25){Camera=2;Lesson.ObserveCamera(Camera);Actions++;}
                            break;
                        case PracticeStage31.Doors:
                            if(t.CanOpenDoors)Open();else if(t.CanCloseDoors)Close();
                            break;
                        case PracticeStage31.Traction: Brake(0);Power(1);break;
                        case PracticeStage31.Brake: Brake(1);break;
                        case PracticeStage31.Signal:
                            if(t.SignalDistance>92){Brake(0);Power(1);}
                            else Brake(1);
                            break;
                    }
                    Lesson.Step();
                }
                else
                {
                    // Real service at the origin and each required platform. Use the same
                    // approach controller validated for the scored geometry, but no score.
                    if(t.CanCloseDoors)Close();
                    else if(t.State==RunState.Driving)
                    {
                        if((!t.OriginServed && t.AtPlatform==PlatformStop.Sosnovaya && t.CanOpenDoors)||t.CanServeGoal)Open();
                        else if(PhysicsTicks%10==0)
                        {
                            t.NextTarget(out float range,out int limit);
                            double k=Math.Max(0,limit-3)/3.6;
                            double desired=Math.Min(Math.Sqrt(k*k+2*.58*Math.Max(0,range-2)),(t.Limit-3)/3.6);
                            float e=(float)desired-t.Speed;
                            Brake(desired==0?.8f:Math.Max(0f,-e*.75f));
                            Power(Math.Max(0f,e*.7f));
                        }
                    }
                    Drive.Step();
                }
                PhysicsTicks++;
            }
            public string Mark()
            {
                Trip t=Trip;var s=t.Snapshot();string stage=School?Lesson.Stage.ToString():"";
                if(t.State==RunState.Boarding)
                {
                    int n=t.Doors==DoorPhase.Exchange?s.DwellTicks:s.DoorTicks;
                    if(n==0||n==37||(t.Doors==DoorPhase.Exchange&&n==299)||(t.Doors==DoorPhase.Closing&&n==89))
                        return stage+"/"+s.ServiceStop+"/"+t.Doors+"/"+n;
                    return null;
                }
                if(s.HeldTicks==1||s.HeldTicks==173||s.HeldTicks==399)return stage+"/red/"+s.HeldTicks;
                if(School)
                {
                    if(Lesson.Stage==PracticeStage31.Signal)return stage+(t.Speed>0?(t.Brake>0?"/braking":"/moving"):"/stopped");
                    return stage;
                }
                int segment=(int)(t.Position/500);
                return t.Goal+"/"+segment+"/"+t.Red+"/"+t.OriginServed;
            }
        }
        struct Result
        {
            public List<Tick> Trace;
            public int Frames, Saves, Pauses;
            public int Steps=>Trace.Count;
        }

        static Result RunOne(JourneyId j,bool school,int fps,bool restore,List<Tick> baseline)
        {
            var run=new Scenario(j,school);
            var result=new Result{Trace=new List<Tick>()};
            var marks=new HashSet<string>();
            string folder=Path.Combine(Path.GetTempPath(),"NorthlineCadence31-"+Guid.NewGuid().ToString("N"));
            var store=new PracticeStore31(folder,school?PracticeMode31.Lesson:PracticeMode31.Free);
            try
            {
                long epoch=0,seq=2;
                if(restore)
                {
                    C(store.Begin(0,run.Record(),out var slot)==WriteStatus.Saved,"begin");
                    epoch=slot.Epoch;
                }
                // Integer 1/600 second units (50 Hz tick=12). Jitter is 6.7–55 ms
                // render interval and includes frames with zero/one/multiple physics ticks.
                int[] jitter={4,17,8,33,11,6,28,10,15,5,24,9,20};
                int budget=0,frame=0;
                while(!run.Done && run.PhysicsTicks<50000)
                {
                    int delta=fps==0?jitter[frame%jitter.Length]:600/fps;
                    budget+=delta;frame++;
                    while(budget>=12 && !run.Done && run.PhysicsTicks<50000)
                    {
                        budget-=12;
                        string mark=run.Mark();
                        if(mark!=null && marks.Add(mark))
                        {
                            if(restore)
                            {
                                C(store.Save(epoch,++seq,run.Record())==WriteStatus.Saved,"save "+mark);
                                var read=new PracticeStore31(folder,school?PracticeMode31.Lesson:PracticeMode31.Free).Read();
                                C(read.Usable && read.ReadSequence==seq && read.Record.Base.View.ViewIndex==run.Camera,"read "+mark);
                                run.Restore(read.Record);
                                result.Saves++;
                            }
                            // A real pause budgets no physics even across a long wall-clock
                            // interval; verify the model and action counters don't advance.
                            if(marks.Count%3==0)
                            {
                                Tick before=run.Snapshot();
                                int pausedFrames=0;
                                for(int ms=0;ms<1800;ms+=16){pausedFrames++;C(run.Snapshot().Equals(before),"paused state changed");}
                                frame+=pausedFrames;
                                result.Pauses++;
                            }
                        }
                        run.Step();
                        var tick=run.Snapshot();
                        if(baseline!=null)
                        {
                            int i=result.Trace.Count;
                            C(i<baseline.Count && tick.Equals(baseline[i]),"divergence at physics tick "+i+" @ "+fps+" for "+(school?"lesson":j.ToString()));
                        }
                        result.Trace.Add(tick);
                    }
                }
                result.Frames=frame;
                C(run.Done && run.PhysicsTicks<50000,"full no-skip run timed out: "+run.Trip.Position);
                if(baseline!=null)C(baseline.Count==result.Steps,"different tick count");
                var last=run.Snapshot();
                C(last.Drive.ProtectionCount==0 && run.Trip.Stopped,"unexpected protection or moving at finish");
                if(school)
                {
                    C(last.Stage==PracticeStage31.Complete && last.Skipped==0 && last.Camera==2 && last.Doors==2 && !run.Trip.Red,"incomplete lesson");
                    C(marks.Contains("Camera")&&marks.Contains("Traction")&&marks.Contains("Brake")&&marks.Contains("Signal/red/399"),"missing lesson checkpoints");
                }
                else
                {
                    C(run.Trip.State==RunState.Complete && run.Trip.OriginServed && Math.Abs(run.Trip.Remaining)<=Line.Tolerance &&
                        last.Doors==(j==JourneyId.Coast705?8:4),"incomplete free route");
                    if(j==JourneyId.Coast705)C(run.Trip.MidServed && run.Trip.LakeServed && marks.Contains("/red/399"),"missing coast intermediate or signal");
                }
                if(restore)
                {
                    C(result.Saves==marks.Count && result.Saves>=8,"missing disk operations");
                    C(store.Finish(epoch)==WriteStatus.Saved && store.Read().Status==SlotStatus.Empty,"complete slot not retired");
                }
                Console.WriteLine($"PASS: {(school?"school":j.ToString())} {(fps==0?"jitter":fps+"Hz")}: {result.Steps} physics ticks, {result.Frames} display+pause frames, {last.Actions} control changes, {last.Doors} door actions, {result.Saves} exact disk restores, {result.Pauses} pauses; final position {run.Trip.Position:F3} m / {run.Trip.Elapsed:F3} s / peak {run.Trip.Peak:F3} km/h.");
                return result;
            }
            finally{if(Directory.Exists(folder))Directory.Delete(folder,true);}
        }

        public static void Run()
        {
            checks=0;
            foreach(var scenario in new[]{(JourneyId.Clear,false),(JourneyId.Coast705,false),(JourneyId.Clear,true)})
            {
                var reference=RunOne(scenario.Item1,scenario.Item2,50,false,null).Trace;
                // Compare every post-step snapshot and every operation count, not merely
                // rounded terminal values; include real disk restores at each cadence.
                foreach(int fps in new[]{30,50,60,120,0})RunOne(scenario.Item1,scenario.Item2,fps,true,reference);
            }
            Console.WriteLine($"PASS: {checks} practice cadence / pause / checkpoint assertions.");
        }
    }
}
