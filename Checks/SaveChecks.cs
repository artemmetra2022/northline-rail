using System;
using System.IO;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace RailSim
{
    internal static class SaveChecks
    {
        static int count, cuts;
        static void Check(bool yes,string msg){++count;if(!yes)throw new InvalidOperationException("Checkpoint: "+msg);}
        static RunRecord Capture(Trip t) => new RunRecord{
            Trip=t.Snapshot(),UtcTicks=638000000000000000L,
            View=new ViewSnapshot{ViewIndex=0, FrameCap=120, CabFocus=true, Ultra=true, Sound=false,
                Yaw=-14.25f,Pitch=4.75f,Wipers=false,Sweep=.372f,WasPaused=true}};
        static void Control(Trip t,int step)
        {
            if(t.CanCloseDoors){t.CloseDoors();return;}
            if(t.State!=RunState.Driving)return;
            if(t.CanBoard || (t.Elapsed==0 && t.Dwell==0 && t.CanOpenDoors)){t.OpenDoors();return;}
            if(step%10!=0)return;
            t.NextTarget(out float range,out int target);
            double k=Math.Max(0,target-3)/3.6;
            double desired=Math.Min(Math.Sqrt(k*k+2*.58*Math.Max(0,range-2)),(t.Limit-3)/3.6);
            float error=(float)desired-t.Speed;
            t.SetBrake(desired==0?.8f:Math.Max(0f,-error*.75f));t.SetPower(Math.Max(0f,error*.7f));
        }
        static string Milestone(Trip t)
        {
            var s=t.Snapshot();
            if(s.State==RunState.Boarding)
            {
                string key=s.ServiceStop+"-"+s.Doors+"-";
                if(s.Doors==DoorPhase.Opening || s.Doors==DoorPhase.Closing)
                {
                    if(s.DoorTicks==0 || s.DoorTicks==1 || s.DoorTicks==37 ||
                       s.DoorTicks==(s.Doors==DoorPhase.Opening?Trip.OpeningTicks:Trip.ClosingTicks)-1)return key+s.DoorTicks;
                }
                if(s.Doors==DoorPhase.Exchange && (s.DwellTicks==0||s.DwellTicks==153||s.DwellTicks==Trip.BoardingTicks-1))
                    return key+s.DwellTicks;
                if(s.Doors==DoorPhase.AwaitClose)return key;
                return null;
            }
            if(t.Held(s.HeldTicks))return "red-"+s.HeldTicks;
            if(t.Delayed && !t.Red && t.Front<Line.Signal)return "just-green";
            if(t.CanBoard)return "stopped-at-destination";
            if(t.Position>2800 && t.Cylinder>.1f)return "service-braking";
            if(t.Position>450 && t.Kmh>65)return "cruise";
            return t.Elapsed==0?"departure":null;
        }
        static bool Held(this Trip t,int ticks)=>t.Red && (ticks==1||ticks==200||ticks==399);
        static void Replay(bool delay)
        {
            var baseline=new Trip(delay);var interrupted=new Trip(delay);var done=new HashSet<string>();
            for(int step=0;step<22000 && !baseline.Finished;step++)
            {
                string milestone=Milestone(interrupted);
                if(milestone!=null && done.Add(milestone))
                {
                    var r=Capture(interrupted);byte[] bytes=RunCodec.Encode(r,7,step+1);
                    Check(RunCodec.Decode(bytes,7,step+1,out var got,out var version)==DecodeStatus.Good && version==RunCodec.Current,"round trip");
                    Check(got.View.Equals(r.View)&&got.UtcTicks==r.UtcTicks,"presentation lost");
                    Check(Trip.TryRestore(got.Trip,out interrupted),"reject valid");
                    ++cuts;
                }
                Control(baseline,step);Control(interrupted,step);baseline.Step();interrupted.Step();
                Check(baseline.Snapshot().Equals(interrupted.Snapshot()),"diverged at step "+step);
            }
            Check(baseline.Finished && baseline.State==RunState.Complete && baseline.Score==interrupted.Score,"end-to-end score");
            Check(done.Contains("cruise") && done.Contains("service-braking") && done.Contains("Ozyornaya-Closing-89") &&
                done.Contains("Sosnovaya-AwaitClose-") && (!delay||done.Contains("red-399")),"missing critical stage");
            Check(!Trip.TryRestore(baseline.Snapshot(),out _),"finished accepted as active");
            Console.WriteLine($"PASS: {(delay?"signal":"clear")} replay, {done.Count} exact reloads, {baseline.Elapsed:F2} s, final score {baseline.Score}");
        }
        static void EdgeTrips()
        {
            foreach(bool reverse in new[]{true,false})
            {
                var t=new Trip(false);if(reverse)t.ToggleDirection();t.SetPower(.72f);
                for(int k=0;k<100;k++)t.Step();
                if(!reverse)t.EmergencyButton();
                for(int k=0;k<9;k++)t.Step();
                Check(Trip.TryRestore(t.Snapshot(),out var clone),"emergency/reverse capture");
                for(int k=0;k<100;k++){t.Step();clone.Step();Check(t.Snapshot().Equals(clone.Snapshot()),"restored emergency/reverse drift");}
            }
        }
        static void Reseal(byte[] v)
        {
            uint crc=0xffffffff;
            for(int i=0;i<v.Length-4;i++){crc^=v[i];for(int j=0;j<8;j++)crc=(crc&1)!=0?(crc>>1)^0xedb88320u:crc>>1;}
            crc=~crc;for(int i=0;i<4;i++)v[v.Length-4+i]=(byte)(crc>>(i*8));
        }
        static void CodecCases()
        {
            var data=Capture(new Trip(false));byte[] original=RunCodec.Encode(data,3,7);
            for(int n=0;n<original.Length;n++){var shortFile=new byte[n];Array.Copy(original,shortFile,n);
                Check(RunCodec.Decode(shortFile,3,7,out _,out _)!=DecodeStatus.Good,"truncation "+n);}
            for(int b=0;b<original.Length;b++)for(int bit=0;bit<8;bit++){byte[] f=(byte[])original.Clone();f[b]^=(byte)(1<<bit);
                Check(RunCodec.Decode(f,3,7,out _,out _)!=DecodeStatus.Good,"bit error silently accepted");}
            Check(RunCodec.Decode(original,4,7,out _,out _)!=DecodeStatus.Good &&
                  RunCodec.Decode(original,3,6,out _,out _)!=DecodeStatus.Good,"wrong session/sequence");
            var outOfRange=data;outOfRange.Trip.Speed=float.NaN;Check(!outOfRange.Valid,"NaN");
            outOfRange=data;outOfRange.Trip.Position=float.PositiveInfinity;Check(!outOfRange.Valid,"infinite position");
            outOfRange=data;outOfRange.Trip.State=RunState.Boarding;Check(!outOfRange.Valid,"bad door state");
            outOfRange=data;outOfRange.Trip.Red=true;Check(!outOfRange.Valid,"red in clear scenario");
            outOfRange=data;outOfRange.Trip.Direction=0;Check(!outOfRange.Valid,"invalid reverser");
            outOfRange=data;outOfRange.Trip.Power=.2f;outOfRange.Trip.Brake=.1f;Check(!outOfRange.Valid,"power plus brake");
            outOfRange=data;outOfRange.View.FrameCap=119;Check(!outOfRange.Valid,"invalid settings");
            // Structurally well-formed file with genuine CRC and invalid numeric state.
            byte[] nan=(byte[])original.Clone();Array.Copy(BitConverter.GetBytes(float.NaN),0,nan,33,4);Reseal(nan);
            Check(RunCodec.Decode(nan,3,7,out _,out _)==DecodeStatus.Invalid,"CRC does not replace semantic validation");
            byte[] trailing=new byte[original.Length+1];Array.Copy(original,trailing,original.Length-4);Reseal(trailing);
            Check(RunCodec.Decode(trailing,3,7,out _,out _)==DecodeStatus.Invalid,"trailing payload");
            byte[] badDirection=(byte[])original.Clone();badDirection[41]=0;Reseal(badDirection);
            Check(RunCodec.Decode(badDirection,3,7,out _,out _)==DecodeStatus.Invalid,"invalid binary reverser");
            var v1=RunCodec.Encode(data,3,7,1);
            Check(RunCodec.Decode(v1,3,7,out var migrated,out ushort version)==DecodeStatus.Good && version==1,"v1");
            Check(migrated.Trip.Equals(data.Trip) && migrated.View.FrameCap==120 && !migrated.View.CabFocus &&
                migrated.View.Sweep==0 && migrated.View.WasPaused,"legacy defaults");
            foreach(bool delayed in new[]{false,true})
            {
                var oldData=Capture(new Trip(delayed));var oldBytes=RunCodec.Encode(oldData,3,7,2);
                Check(RunCodec.Decode(oldBytes,3,7,out var v2,out version)==DecodeStatus.Good && version==2 && oldData.Trip.Equals(v2.Trip) &&
                    v2.Trip.Journey==(delayed?JourneyId.SignalHold:JourneyId.Clear) && oldData.View.Equals(v2.View),"0.2.2 route migration");
            }
            byte[] upgraded=RunCodec.Encode(migrated,3,8);Check(RunCodec.Decode(upgraded,3,8,out _,out version)==DecodeStatus.Good&&version==RunCodec.Current,"upgrade");
            foreach(byte ver in new byte[]{0,(byte)(RunCodec.Current+1)})
            {
                var f=(byte[])original.Clone();f[4]=ver;Reseal(f);
                Check(RunCodec.Decode(f,3,7,out _,out _)==(ver==0?DecodeStatus.Older:DecodeStatus.Newer),"unknown version");
            }
        }
        static void Files()
        {
            string root=Path.Combine(Path.GetTempPath(),"NorthlineStoreTest-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            string d(long e)=>Path.Combine(root,"run-"+e.ToString("D19")+".live");
            string f(long e,long s)=>Path.Combine(d(e),"state-"+s.ToString("D19")+".nlr");
            try
            {
                var store=new RunStore(root);var data=Capture(new Trip(true));
                Check(store.Read().Status==SlotStatus.Empty,"fresh install");
                Check(store.Begin(0,data,out var start)==WriteStatus.Saved && start.HighWater==2,"begin");
                long e=start.Epoch;Check(store.Begin(0,data,out _)==WriteStatus.Conflict,"stale replacement");
                var v3=data;v3.View.FrameCap=30;
                Check(store.Save(e,3,v3)==WriteStatus.Saved && store.Save(e,4,data)==WriteStatus.Saved,"append");
                Check(Directory.GetFiles(d(e),"*.nlr").Length==2,"retention");
                File.WriteAllBytes(f(e,4),new byte[]{1,2,3});
                var rec=new RunStore(root).Read();Check(rec.Status==SlotStatus.Backup && rec.HighWater==4 && rec.ReadSequence==3 && rec.Record.View.FrameCap==30,"recover backup");
                File.WriteAllText(Path.Combine(d(e),"tmp-dead.part"),"incomplete");Directory.CreateDirectory(Path.Combine(root,"pending-abandoned"));
                Check(store.Read().ReadSequence==3,"pending visible");
                Check(store.Save(e,5,data)==WriteStatus.Saved && !File.Exists(f(e,4)),"repair corrupt head");
                Check(store.Save(e,4,data)==WriteStatus.Stale && store.Read().ReadSequence==5,"stale writer");
                var tmpBlock=f(e,6);Directory.CreateDirectory(tmpBlock);
                Check(store.Save(e,6,data)==WriteStatus.Unavailable && store.Read().ReadSequence==5,"failed append harmed primary");
                Directory.Delete(tmpBlock);
                string block=d(e+1);File.WriteAllText(block,"cannot commit");
                Check(store.Begin(e,data,out _)==WriteStatus.Unavailable && store.Read().Epoch==e && store.Read().Usable,"non-atomic new journey");
                File.Delete(block);
                var vv=RunCodec.Encode(data,e,6);vv[4]=(byte)(RunCodec.Current+1);Reseal(vv);File.WriteAllBytes(f(e,6),vv);
                Check(store.Read().Status==SlotStatus.Incompatible && store.Save(e,7,data)==WriteStatus.Conflict,"future downgrade");
                Check(store.Finish(e)==WriteStatus.Conflict,"future checkpoint retired");
                using(var big=new FileStream(f(e,6),FileMode.Open,FileAccess.Write)){big.SetLength(RunCodec.MaxBytes+1024);}
                Check(store.Read().Status==SlotStatus.Incompatible,"oversize future format");
                File.Delete(f(e,6));File.WriteAllBytes(f(e,6),RunCodec.Encode(data,e,6,1));var old=store.Read();
                Check(old.Format==1 && old.Usable && !old.Record.View.CabFocus,"disk migration");
                Check(store.Save(e,7,old.Record)==WriteStatus.Saved && store.Read().Format==RunCodec.Current,"disk migration persisted");
                // Finish competes with an intentionally delayed worker. It must not recreate a save.
                using(var go=new ManualResetEventSlim(false))
                {
                    var late=Task.Run(()=>{go.Wait();return store.Save(e,8,data);});
                    Check(store.Finish(e)==WriteStatus.Saved,"retire");go.Set();
                    Check(late.Result==WriteStatus.Conflict && new RunStore(root).Read().Status==SlotStatus.Empty,"finished run resurrected");
                }
                Check(store.Begin(e,v3,out var second)==WriteStatus.Saved && second.Epoch==e+1,"next epoch");
                Directory.CreateDirectory(d(e));File.WriteAllBytes(f(e,1),RunCodec.Encode(data,e,1));
                File.WriteAllBytes(f(e+1,1),new byte[]{0});File.WriteAllBytes(f(e+1,2),new byte[]{0});
                var damaged=store.Read();Check(damaged.Status==SlotStatus.Damaged && damaged.Epoch==e+1,"cross-run fallback");
                Check(store.Save(e,99,data)==WriteStatus.Conflict && store.Finish(e)==WriteStatus.Conflict,"stale epoch altered new");
                // A failed directory rename uses an independent FINISHED marker.
                File.WriteAllText(Path.Combine(root,"run-"+(e+1).ToString("D19")+".closed"),"block rename");
                Check(store.Finish(e+1)==WriteStatus.Saved && File.Exists(Path.Combine(d(e+1),"FINISHED")) && store.Read().Status==SlotStatus.Empty,"marker fallback");
                Check(!store.Read().Usable,"completed checkpoint exposed");
            }
            finally{Directory.Delete(root,true);}
        }
        internal static void Run()
        {
            count=cuts=0;Replay(false);Replay(true);EdgeTrips();CodecCases();Files();
            Console.WriteLine($"PASS: {count} checkpoint assertions, {cuts} critical-stage reloads; real filesystem transactions.");
        }
    }
}
