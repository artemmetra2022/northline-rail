using System;
using System.IO;
using System.Collections.Generic;

namespace RailSim
{
    internal static class Local703Checks
    {
        static int assertions;
        static void C(bool ok,string what){++assertions;if(!ok)throw new InvalidOperationException("№703: "+what);}
        static void Control(Trip t,int step,int delay)
        {
            if(t.CanCloseDoors){t.CloseDoors();return;}
            if(t.State!=RunState.Driving)return;
            if(t.CanServeGoal){t.OpenDoors();return;}
            if(t.Elapsed<delay || step%10!=0)return;
            t.NextTarget(out float range,out int limit);
            double k=Math.Max(0,limit-3)/3.6;
            double desired=Math.Min(Math.Sqrt(k*k+2*.58*Math.Max(0,range-2)),(t.Limit-3)/3.6);
            float e=(float)desired-t.Speed;
            t.SetBrake(desired==0?.8f:Math.Max(0f,-e*.75f));t.SetPower(Math.Max(0f,e*.7f));
        }
        static RunRecord Record(Trip t)=>new RunRecord{Trip=t.Snapshot(),UtcTicks=638000000000000000L,
            View=new ViewSnapshot{ViewIndex=4,Pitch=3,Yaw=-5,Ultra=true,FrameCap=120,WasPaused=true}};
        static string Mark(Trip t)
        {
            var s=t.Snapshot();
            if(s.State==RunState.Boarding)
            {
                string prefix=s.ServiceStop+"-"+s.Doors+"-";
                if(s.Doors==DoorPhase.Opening||s.Doors==DoorPhase.Closing)
                    return s.DoorTicks==0||s.DoorTicks==31||s.DoorTicks==((s.Doors==DoorPhase.Opening?Trip.OpeningTicks:Trip.ClosingTicks)-1)?prefix+s.DoorTicks:null;
                if(s.Doors==DoorPhase.Exchange)return s.DwellTicks==0||s.DwellTicks==170||s.DwellTicks==299?prefix+s.DwellTicks:null;
                if(s.Doors==DoorPhase.AwaitClose)return prefix+(t.DispatchWait>0?"early":"ready");
            }
            if(t.MidServed && Math.Abs(t.Position-ServicePlan.Halt)<1)return "leave-mid";
            if(t.CanServeGoal)return "open-"+t.Goal;
            if(t.Position>1180 && !t.MidServed)return "50-zone";
            if(t.Position>2200 && t.MidServed)return "second-section";
            if(t.Speed>5)return "running";
            return t.Elapsed==0?"start":null;
        }
        static int RunLocal(int startDelay,bool restore)
        {
            string folder=Path.Combine(Path.GetTempPath(),"Northline703-"+Guid.NewGuid().ToString("N"));
            var store=new RunStore(folder);
            try
            {
                var t=new Trip(JourneyId.Local703);var baseline=new Trip(JourneyId.Local703);
                var seen=new HashSet<string>();int holds=0, served=0,midCloses=0;bool waitLocked=false;long seq=2;
                C(store.Begin(0,Record(t),out var slot)==WriteStatus.Saved,"initial save");
                for(int step=0;step<24000 && !t.Finished;step++)
                {
                    if(restore)
                    {
                        string key=Mark(t);
                        if(key!=null && seen.Add(key))
                        {
                            C(store.Save(slot.Epoch,++seq,Record(t))==WriteStatus.Saved,"checkpoint");
                            var loaded=new RunStore(folder).Read();
                            C(loaded.Usable && loaded.Format==RunCodec.Current && loaded.Record.Trip.Journey==JourneyId.Local703,"route identity");
                            C(Trip.TryRestore(loaded.Record.Trip,out t),"reload "+key);
                            C(t.Snapshot().Equals(baseline.Snapshot()),"mismatch after reload "+key);
                        }
                    }
                    if(t.CanServeGoal && t.Goal==PlatformStop.ForestHalt) served++;
                    if(t.ServiceStop==PlatformStop.ForestHalt && t.CanCloseDoors) midCloses++;
                    if(t.DispatchWait>0)
                    {
                        ++holds;t.CloseDoors();C(t.Doors==DoorPhase.AwaitClose && !t.CanCloseDoors,"early departure");
                        waitLocked=true;
                    }
                    if(t.State==RunState.Boarding)
                    {
                        t.SetPower(1);t.ToggleDirection();C(t.Power==0 && t.Stopped && t.Brake==1 && t.Direction==1,"door interlock");
                    }
                    Control(t,step,startDelay);Control(baseline,step,startDelay);
                    t.Step();baseline.Step();
                    C(t.Snapshot().Equals(baseline.Snapshot()),"continuous/resumed divergence at "+step);
                    C(t.Kmh<=t.Limit+.001f,"limit change overspeed at "+t.Position);
                    C(t.State!=RunState.MissedIntermediate && t.SpeedingTime==0,"missed stop");
                }
                C(t.State==RunState.Complete && t.MidServed && served==1 && midCloses==1,"station not served exactly once");
                C(t.MidError<=Line.Tolerance && Math.Abs(t.Remaining)<=Line.Tolerance,"stop marker error");
                C(t.MidDeparture+.03f>=ServicePlan.MidDepartureDue && t.MidDeparture>=t.MidArrival+9.3f,"dispatch time");
                C(!restore || (seen.Contains("ForestHalt-Closing-89") && seen.Contains("leave-mid")&&seen.Contains("Ozyornaya-Closing-89")),"missing stage coverage");
                if(startDelay==0)C(waitLocked && holds>0,"timetable gate not exercised");
                Console.WriteLine($"PASS: №703 delay {startDelay}s, middle {t.MidArrival:F2}/{t.MidDeparture:F2}s, error {t.MidError:F2} m; final {t.Elapsed:F2}s, error {Math.Abs(t.Remaining):F2} m; score {t.Score}, {seen.Count} file restores, timetable hold {holds*Trip.StepSeconds:F2}s");
                return t.Score;
            }finally{if(Directory.Exists(folder))Directory.Delete(folder,true);}
        }

        static Trip Fixture(float p,bool served=false)
        {
            var t=new Trip(JourneyId.Local703);var s=t.Snapshot();s.Position=p;s.Elapsed=180;
            s.MidServed=served;if(served){s.MidArrival=110;s.MidDeparture=129.02f;}
            C(Trip.TryRestore(s,out t),"fixture");return t;
        }
        internal static void Run()
        {
            assertions=0;
            int onTime=RunLocal(0,true), late=RunLocal(60,false);C(onTime>late,"schedule penalty absent");
            foreach(float p in new[]{1491.99f,1492f,1500f,1508f,1508.01f})
            {
                var t=Fixture(p);bool ok=Math.Abs(p-ServicePlan.Halt)<=Line.Tolerance;
                C(t.CanServeGoal==ok,"intermediate tolerance");t.OpenDoors();
                C((t.ServiceStop==PlatformStop.ForestHalt)==ok,"middle permission");
                var exp=new Trip(false);var old=exp.Snapshot();old.Position=p;Trip.TryRestore(old,out exp);C(exp.AtPlatform==PlatformStop.None,"legacy gained stop");
            }
            var fail=new Trip(JourneyId.Local703);fail.SetPower(1);
            for(int i=0;i<10000&&!fail.Finished;i++)fail.Step();
            C(fail.State==RunState.MissedIntermediate && fail.Score==0 && !Trip.ValidSnapshot(fail.Snapshot()),"pass-through accepted");
            var passed=Fixture(1500,true);C(!passed.CanOpenDoors && passed.Goal==PlatformStop.Ozyornaya,"intermediate repeated");
            var backing=Fixture(1516);backing.ToggleDirection();backing.NextTarget(out float d,out int limit);C(d==16&&limit==0,"reverse recovery target");
            foreach(float p in new[]{1179.99f,1180f,1500f,1609.99f,1610f,2219.99f,2220f})
            {var t=Fixture(p,p>1535);int expected=p>=1180&&p<1610?50:Line.Limit(p);C(t.Limit==expected,"route limits "+p);}
            bool blocked=false;try{RunCodec.Encode(Record(new Trip(JourneyId.Local703)),1,2,2);}catch(ArgumentException){blocked=true;}
            C(blocked,"local saved without ID into v2");
            var cross=Fixture(1500,true).Snapshot();cross.Journey=JourneyId.Clear;C(!Trip.ValidSnapshot(cross),"cross-route data accepted");
            var bogus=Fixture(1500,true).Snapshot();bogus.MidDeparture=40;C(!Trip.ValidSnapshot(bogus),"invalid timetable");
            C(ServicePlan.RecordKey(JourneyId.Local703)!="BestDelay"&&ServicePlan.RecordKey(JourneyId.Local703)!="BestClear","record collision");
            Console.WriteLine($"PASS: {assertions} local route assertions");
        }
    }
}
