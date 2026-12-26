using System;
using System.IO;
using System.Security.Cryptography;

namespace RailSim
{
    internal static class PantographChecks35
    {
        static int tests;
        static void C(bool good,string why){++tests;if(!good)throw new InvalidOperationException("Pantograph: "+why);}
        static RunRecord Record(Trip t) => new RunRecord{Trip=t.Snapshot(),View=new ViewSnapshot{FrameCap=60}};
        static void Advance(Trip t,int n){for(int i=0;i<n;++i)t.Step();}
        static Trip At(Trip source,float position,float speed)
        {
            var r=source.Snapshot();r.Position=position;r.Speed=speed;r.Peak=Math.Max(r.Peak,Math.Abs(speed)*3.6f);
            C(Trip.TryRestore(r,out var t),"position fixture");return t;
        }
        static void Roundtrip(Trip t)
        {
            byte[] b=RunCodec.Encode(Record(t),42,123);
            C(RunCodec.Decode(b,42,123,out var r,out ushort v)==DecodeStatus.Good&&v==RunCodec.Current,"new wire format");
            C(Trip.TryRestore(r.Trip,out var resumed)&&resumed.Snapshot().Equals(t.Snapshot()),"phase restore");
            for(int i=0;i<101;++i){t.Step();resumed.Step();C(resumed.Snapshot().Equals(t.Snapshot()),"tick continuation "+i);}
        }
        static void Reseal(byte[] data)
        {
            uint crc=0xFFFFFFFFu;
            for(int i=0;i<data.Length-4;++i){crc^=data[i];for(int j=0;j<8;++j)crc=(crc>>1)^((crc&1)!=0?0xEDB88320u:0u);}
            Array.Copy(BitConverter.GetBytes(~crc),0,data,data.Length-4,4);
        }
        static void Journal()
        {
            string root=Path.Combine(Path.GetTempPath(),"northline-pantograph-"+Guid.NewGuid().ToString("N"));
            try
            {
                var store=new RunStore(Path.Combine(root,"ranked"));
                var t=new Trip(false);t.OpenDoors();t.SetPantograph(false);Advance(t,43);
                C(t.Doors==DoorPhase.Opening&&t.Snapshot().PantographDownTicks==43,"pantograph frozen during boarding");
                var record=Record(t);
                C(store.Begin(0,record,out var slot)==WriteStatus.Saved,"ranked disk begin");
                C(new RunStore(Path.Combine(root,"ranked")).Read().Record.Trip.Equals(t.Snapshot()),"ranked disk opening/lowering");
                Advance(t,57);C(!t.PantographInContact&&t.PantographStatus==PantographPhase.Lowered,"lowered during exchange");
                C(store.Save(slot.Epoch,3,Record(t))==WriteStatus.Saved,"disk lowered checkpoint");
                t.SetPantograph(true);Advance(t,27);
                C(store.Save(slot.Epoch,4,Record(t))==WriteStatus.Saved,"disk raising checkpoint");
                var r=new RunStore(Path.Combine(root,"ranked")).Read();
                C(r.Usable&&r.Record.Trip.Equals(t.Snapshot())&&Trip.TryRestore(r.Record.Trip,out _),"disk raising phase");
                var bad=RunCodec.Encode(Record(t),3,5);bad[bad.Length-6]=101;Reseal(bad);
                C(RunCodec.Decode(bad,3,5,out _,out _)==DecodeStatus.Invalid,"invalid ticks in resealed v8");
                bad=RunCodec.Encode(Record(t),3,5);bad[bad.Length-5]=2;Reseal(bad);
                C(RunCodec.Decode(bad,3,5,out _,out _)==DecodeStatus.Invalid,"invalid command in resealed v8");
                var drive=new PracticeDrive31(JourneyId.Clear);drive.Trip.SetPantograph(false);for(int i=0;i<37;++i)drive.Step();
                var practice=new PracticeStore31(Path.Combine(root,"free"),PracticeMode31.Free);
                var p=new PracticeRecord31{Mode=PracticeMode31.Free,Base=Record(drive.Trip),Protection=drive.Protection,GuardCount=drive.ProtectionCount};
                C(practice.Begin(0,p,out var practiceSlot)==WriteStatus.Saved,"practice disk begin");
                drive.Trip.SetPantograph(true);for(int i=0;i<9;++i)drive.Step();p.Base=Record(drive.Trip);
                C(practice.Save(practiceSlot.Epoch,3,p)==WriteStatus.Saved,"practice disk direction changed");
                var resumed=new PracticeStore31(Path.Combine(root,"free"),PracticeMode31.Free).Read();
                C(resumed.Usable&&resumed.Record.Base.Trip.Equals(drive.Trip.Snapshot()),"practice disk exact phase");
            }
            finally{if(Directory.Exists(root))Directory.Delete(root,true);}
        }
        static void Legacy()
        {
            const string ranked="TkxSUwcAAAAqAAAAAAAAAHwAAAAAAAAAAAAAAAAAAAAAdpMvQEuRDUABAACAPwAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAS7geQAAAAABT0v5AAAAAAAAAAAAAAAA8AAAAAAAAAAQAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAgB2NtEAAAAAAAAAAAAAAAAAAAAAAAADMhH0t";
            C(RunCodec.Decode(Convert.FromBase64String(ranked),42,124,out var r,out var v)==DecodeStatus.Good&&v==7,"candidate v7 golden");
            C(Trip.TryRestore(r.Trip,out var t)&&t.PantographRaisedCommand&&t.PantographTravel==1&&t.PantographInContact,"legacy defaults");
            C(Convert.ToBase64String(RunCodec.Encode(r,42,124,7))==ranked,"old wire exact");
            const string practice="TkxQMQIAAAAqAAAAAAAAAHsAAAAAAAAAAgAAAAAAAAAAAAAAqABOTFJTBwAAACoAAAAAAAAAewAAAAAAAAAAAAAAAAAAAABZ8oY/jWNbPwHNzMw+AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAACdcB1AAAAAADJzRUAAAAAAAAAAAAAAADwAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAANwr/AjyORlv";
            C(PracticeCodec31.Decode(Convert.FromBase64String(practice),42,123,out var p,out v)==DecodeStatus.Good&&v==2&&PracticeDrive31.TryRestore(p.Drive,out var _),"candidate NLP v2 golden");
            C(p.Base.Trip.PantographDownTicks==0&&!p.Base.Trip.PantographLowerRequested,"practice legacy defaults");
            C(PracticeCodec31.Decode(PracticeCodec31.Encode(p,42,123),42,123,out _,out v)==DecodeStatus.Good&&v==3,"old practice migration");
        }
        static void DefaultTrace()
        {
            // Generated by candidate before any pantograph changes, using the old v7 writer.
            string[] hashes={"69B0C13C2D0B51BA37573F988E5BE4EB341C86934CF93E0D658B3D684330A594","2FA077EB95883C15212EE908A4F5328EE723119BCAB413DA5294F8E91C61C370","3583FC1616732049C8B863A2F1B6A2F71A66DB7D427F98233B7A9FF9F94C908B","38877D1FDAD83F748BB714BD9FD30B03F1AEBE03B9ED91F5585479A462009177","D21B2244373216ED7C5EED82835146C6A9F0347885109A7B3D92B6F943D8119C"};
            int[] lengths={9294,11348,12700,23572,24282};
            for(int j=0;j<5;++j)
            {
                var t=new Trip((JourneyId)j);using(var body=new MemoryStream())using(var sha=SHA256.Create())
                {
                    int step;
                    for(step=0;step<50000&&!t.Finished;++step)
                    {
                        if(t.CanCloseDoors)t.CloseDoors();
                        else if(t.State==RunState.Driving)
                        {
                            if(t.CanServeGoal)t.OpenDoors();
                            else if(step%10==0)
                            {
                                t.NextTarget(out float range,out int limit);double k=Math.Max(0,limit-3)/3.6;
                                double v=Math.Min(Math.Sqrt(k*k+2*.58*Math.Max(0,range-2)),(t.Limit-3)/3.6);float e=(float)v-t.Speed;
                                t.SetBrake(v==0?.8f:Math.Max(0f,-e*.75f));t.SetPower(Math.Max(0f,e*.7f));
                            }
                        }
                        t.Step();
                        C(t.PantographInContact,"raised contact missing on normal route "+j);
                        if(!t.Finished){var b=RunCodec.Encode(Record(t),42,step+1,7);body.Write(b,0,b.Length);}
                    }
                    C(t.State==RunState.Complete&&t.Score==99&&step==lengths[j],"normal journey or score changed "+j);
                    body.Position=0;C(BitConverter.ToString(sha.ComputeHash(body)).Replace("-","")==hashes[j],"v7 physical trace changed "+j);
                }
            }
        }
        internal static void Run()
        {
            tests=0;Legacy();Journal();
            var t=new Trip(JourneyId.Clear);t.SetPower(1);
            C(t.PantographTravel==1&&t.TractionPower==1&&t.PantographStatus==PantographPhase.RaisedContact,"initial normal contact");
            t.SetPantograph(false);
            C(t.TractionPower==0&&t.PantographStatus==PantographPhase.Lowering,"loss of drive on lower command");
            Advance(t,37);C(t.Stopped&&t.Position==0&&t.Power==1&&t.Brake==0&&t.Cylinder==0,"no hidden brake, no traction from rest");
            C(t.Snapshot().PantographDownTicks==37,"finite travel");
            Roundtrip(t);C(t.PantographStatus==PantographPhase.Lowered&&!t.PantographInContact&&t.Stopped,"fully lowered");
            t.SetPantograph(true);Advance(t,28);
            C(t.PantographStatus==PantographPhase.Raising&&t.Stopped&&!t.PantographInContact&&t.Snapshot().PantographDownTicks==72,"raising without traction");
            Roundtrip(t);C(t.PantographStatus==PantographPhase.RaisedContact&&t.Speed>0,"traction restored");
            t.SetPantograph(false);Advance(t,30);t.SetPantograph(true);Advance(t,12);
            C(t.Snapshot().PantographDownTicks==18,"mid-stroke reversal not continuous");
            var invalid=t.Snapshot();invalid.PantographDownTicks=101;
            C(!Trip.ValidSnapshot(invalid),"invalid travel ticks accepted");
            bool threw=false;try{RunCodec.Encode(Record(t),1,1,7);}catch(ArgumentException){threw=true;}C(threw,"old wire silently lost phase");
            foreach(float speed in new[]{3f,-3f})
            {
                var coast=At(new Trip(false),0,speed);var lower=At(new Trip(false),0,speed);
                lower.SetPower(1);lower.SetPantograph(false);
                for(int i=0;i<100;++i){coast.Step();lower.Step();C(lower.Speed==coast.Speed&&lower.Position==coast.Position&&lower.Brake==coast.Brake&&lower.Cylinder==coast.Cylinder,"coasting force mismatch "+speed);}
                lower.SetBrake(.7f);float start=Math.Abs(lower.Speed);Advance(lower,110);
                C(Math.Abs(lower.Speed)<start&&lower.Cylinder>0&&!lower.Emergency,"manual service brake ineffective");
            }
            var gap=new Trip(JourneyId.Coast705).Snapshot();gap.Position=5500;gap.Power=1;
            C(Trip.TryRestore(gap,out var unwired,true)&&unwired.PantographTravel==1&&!unwired.PantographInContact&&
                unwired.PantographStatus==PantographPhase.RaisedNoContact&&unwired.TractionPower==0,"raised without a wire");
            for(int i=0;i<50;++i)unwired.PracticeStep31(PracticeProtection31.Intermediate);
            C(unwired.Stopped&&unwired.Position==5500&&unwired.Brake==0,"traction outside physical wire");
            t=new Trip(false);t.ToggleDirection();t.SetPantograph(false);t.SetPower(1);Advance(t,150);
            C(t.Direction==-1&&t.Stopped&&t.TractionPower==0,"reverse drive without current");
            t.SetPantograph(true);Advance(t,170);C(t.Speed<0,"reverse traction not restored");
            t.SetPantograph(false);float moving=t.Speed;t.EmergencyButton();t.Step();
            C(t.Emergency&&t.Brake==1&&t.Cylinder>0&&t.Cylinder<1&&t.Speed>moving,"manual emergency ineffective");
            Advance(t,500);C(t.Stopped&&t.Emergencies==1,"emergency did not stop");
            t=At(new Trip(true),Line.Signal-Line.LocoLength*.5f-.02f,1f);t.SetPantograph(false);t.SetPower(1);Advance(t,5);
            C(t.State==RunState.SignalPassed&&t.Brake==0&&!t.Emergency,"signal crossing hidden by automatic stop");
            var d=new PracticeDrive31(JourneyId.Clear);t=d.Trip;t.SetPantograph(false);t.SetPower(1);
            for(int i=0;i<43;++i)d.Step();
            C(t.Stopped&&t.Snapshot().PantographDownTicks==43,"practice bypassed contact");
            var p=new PracticeRecord31{Mode=PracticeMode31.Free,Base=Record(t),Protection=d.Protection,GuardCount=d.ProtectionCount};
            byte[] b2=PracticeCodec31.Encode(p,3,7);
            C(PracticeCodec31.Decode(b2,3,7,out var p2,out var v2)==DecodeStatus.Good&&v2==3&&p2.Drive.Trip.Equals(p.Drive.Trip),"practice new exact phase");
            C(PracticeDrive31.TryRestore(p2.Drive,out var replay),"practice resumed");
            for(int i=0;i<120;++i){d.Step();replay.Step();C(d.Snapshot().Trip.Equals(replay.Snapshot().Trip),"practice resumed tick");}
            t.SetPantograph(true);for(int i=0;i<150;++i)d.Step();C(t.Speed>0,"practice drive did not recover");
            DefaultTrace();
            Console.WriteLine($"PASS: {tests} pantograph assertions; all five full normal journeys and every active v7-byte trace unchanged, finite contact transition, reverse coast, manual brakes, signal violation, exact ranked/NLP phase restoration.");
        }
    }
}
