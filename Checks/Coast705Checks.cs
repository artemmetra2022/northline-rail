using System;
using System.IO;
using System.Collections.Generic;
namespace RailSim
{
    internal static class Coast705Checks
    {
        static int assertions;
        static void Check(bool good,string why){assertions++;if(!good)throw new InvalidOperationException("№705: "+why);}
        static RunRecord Capture(Trip t)=>new RunRecord{Trip=t.Snapshot(),View=new ViewSnapshot{ViewIndex=4,Pitch=4,Yaw=-10,Ultra=true,FrameCap=60,WasPaused=true}};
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
        static string Mark(Trip t)
        {
            var s=t.Snapshot();
            if(t.State==RunState.Boarding)
            {
                string k=s.ServiceStop+"-"+s.Doors+"-";
                if(s.Doors==DoorPhase.Opening||s.Doors==DoorPhase.Closing)
                    return s.DoorTicks==0 || s.DoorTicks==1 || s.DoorTicks==37 || s.DoorTicks==(s.Doors==DoorPhase.Closing?89:79)?k+s.DoorTicks:null;
                if(s.Doors==DoorPhase.Exchange)return s.DwellTicks==0||s.DwellTicks==90||s.DwellTicks==299?k+s.DwellTicks:null;
                return k+(t.DispatchWait>0?"early":"ready");
            }
            if(t.CanServeGoal)return "served-"+t.Goal;
            if(s.HeldTicks==1||s.HeldTicks==173||s.HeldTicks==399)return "red-"+s.HeldTicks;
            if(s.LakeServed && !t.Red && t.Position<CapePlan.Signal)return "green";
            int seg=0;foreach(int m in CapePlan.Mark)if(t.Position>=m)seg++;
            return t.Reversing?"reverse":"run-"+seg+"-"+t.Goal+"-"+t.Red;
        }
        static int RunTrip(int delay,bool restores)
        {
            var path=Path.Combine(Path.GetTempPath(),"Northline705-"+Guid.NewGuid().ToString("N"));
            try
            {
                var store=new RunStore(path);var t=new Trip(JourneyId.Coast705);var continuous=new Trip(JourneyId.Coast705);
                var keys=new HashSet<string>();var calls=new List<PlatformStop>();int lakeHolds=0,forestHolds=0,redTicks=0;bool sawClear=false;
                Check(store.Begin(0,Capture(t),out var slot)==WriteStatus.Saved,"begin");long seq=2;
                for(int step=0;step<40000&&!t.Finished;step++)
                {
                    if(restores)
                    {
                        string k=Mark(t);if(k!=null && keys.Add(k))
                        {
                            Check(store.Save(slot.Epoch,++seq,Capture(t))==WriteStatus.Saved,"save "+k);
                            var read=new RunStore(path).Read();
                            Check(read.Usable && read.Format==RunCodec.Current && read.Record.Trip.Journey==JourneyId.Coast705,"load identity "+k);
                            Check(Trip.TryRestore(read.Record.Trip,out t) && t.Snapshot().Equals(continuous.Snapshot()),"restore "+k);
                        }
                    }
                    if(t.CanServeGoal)calls.Add(t.Goal);
                    if(t.WaitingForSignal)redTicks++;
                    if(t.LakeServed && !t.Red && t.Front<CapePlan.Signal)sawClear=true;
                    if(t.DispatchWait>0)
                    {if(t.ServiceStop==PlatformStop.ForestHalt)forestHolds++;else lakeHolds++;t.CloseDoors();Check(t.Doors==DoorPhase.AwaitClose,"early release");}
                    if(t.State==RunState.Boarding){t.SetPower(1);t.ToggleDirection();Check(t.Power==0 && t.Stopped && t.Direction==1,"door lock");}
                    Control(t,step,delay);Control(continuous,step,delay);
                    t.Step();continuous.Step();
                    Check(t.Snapshot().Equals(continuous.Snapshot()),"step divergence");
                    Check(t.SpeedingTime==0,"overspeed at "+t.Position);
                }
                Check(t.State==RunState.Complete,"did not finish: "+t.State+" at "+t.Position+" t="+t.Elapsed+" kph="+t.Kmh);
                Check(string.Join(",",calls)=="ForestHalt,Ozyornaya,Cape","wrong stop sequence");
                Check(t.MidServed && t.LakeServed && t.LakeDeparture+.03>=CapePlan.LakeDeparture && t.LakeDeparture>=t.LakeArrival+9.3f,"lake service incomplete");
                Check(redTicks==399 && sawClear,"signal did not turn green");
                Check(t.Position>5300 && Math.Abs(t.Remaining)<=Line.Tolerance && t.EndMark==5400 && t.Stopped,"terminus");
                if(restores)Check(keys.Contains("red-399") && keys.Contains("green") && keys.Contains("Ozyornaya-Closing-89") && keys.Contains("Cape-Closing-89") && keys.Contains("ForestHalt-Exchange-299"),"missing stages");
                if(delay==0)Check(forestHolds>0 && lakeHolds>0,"timetable not exercised");
                Console.WriteLine($"PASS: №705 delay {delay}s, Forest {t.MidArrival:F2}/{t.MidDeparture:F2}, Lake {t.LakeArrival:F2}/{t.LakeDeparture:F2}; 8 s red hold; Cape {t.Elapsed:F2}s, {Math.Abs(t.Remaining):F2} m from mark, score {t.Score}; {keys.Count} exact disk restores.");
                return t.Score;
            }finally{if(Directory.Exists(path))Directory.Delete(path,true);}
        }
        static Trip At(float p,bool mid,bool lake,bool red=false)
        {
            var s=new Trip(JourneyId.Coast705).Snapshot();s.Elapsed=370;s.Position=p;s.MidServed=mid;s.LakeServed=lake;s.Red=red;
            if(mid){s.MidArrival=114;s.MidDeparture=129.02f;}if(lake){s.LakeArrival=244;s.LakeDeparture=262.02f;}
            Check(Trip.TryRestore(s,out var t),"invalid fixture "+p);return t;
        }
        internal static void Run()
        {
            assertions=0;Check(RunTrip(0,true)>RunTrip(85,false),"late scores unchanged");
            foreach(var pair in new[]{(1499f,false,false),(2999f,true,false),(5399f,true,true)})
            {
                var t=At(pair.Item1,pair.Item2,pair.Item3);Check(t.CanServeGoal,"station window");t.OpenDoors();Check(!t.DoorsLocked,"open");
            }
            foreach(var pair in new[]{(1515f,false,false),(3025f,true,false),(5425f,true,true)})
            {
                var t=At(pair.Item1,pair.Item2,pair.Item3);t.ToggleDirection();t.NextTarget(out float d,out int limit);
                Check(limit==0 && d==pair.Item1-CapePlan.MarkOf(t.Goal),"reverse recovery");
            }
            foreach(var pair in new[]{(1534f,false,false),(3034f,true,false),(5434f,true,true),(4003f,true,true)})
            {
                var t=At(pair.Item1,pair.Item2,pair.Item3,pair.Item1==4003f);t.SetPower(1);
                for(int i=0;i<2000&&!t.Finished;i++)t.Step();
                var expect=pair.Item1==5434f?RunState.Overrun:pair.Item1==4003f?RunState.SignalPassed:RunState.MissedIntermediate;
                Check(t.State==expect && !Trip.ValidSnapshot(t.Snapshot()),"missed guard "+pair.Item1);
            }
            var invalid=At(3000,true,false).Snapshot();invalid.LakeServed=true;Check(!Trip.ValidSnapshot(invalid),"invalid history");invalid=At(3000,true,false).Snapshot();
            invalid.Red=true;Check(!Trip.ValidSnapshot(invalid),"red before departure");
            bool blocked=false;try{RunCodec.Encode(Capture(new Trip(JourneyId.Coast705)),1,2,3);}catch(ArgumentException){blocked=true;}
            Check(blocked,"coast ID encoded to v3");
            var set=new HashSet<string>();foreach(JourneyId j in Enum.GetValues(typeof(JourneyId)))Check(set.Add(ServicePlan.RecordKey(j)),"record collision");
            Console.WriteLine($"PASS: {assertions} coastal route assertions.");
        }
    }
}
