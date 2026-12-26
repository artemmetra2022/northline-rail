using System;
using System.IO;
using System.Linq;
namespace RailSim
{
    internal static class PracticeStoreChecks31
    {
        static int tests;static void C(bool good,string why){tests++;if(!good)throw new InvalidOperationException("Practice store: "+why);}
        static PracticeRecord31 Free(JourneyId j,int n=0)
        {
            var drive=new PracticeDrive31(j);var t=drive.Trip;t.SetBrake(0);t.SetPower(.4f);for(int i=0;i<n;i++)drive.Step();
            var env=new Atmosphere();env.Set(new WeatherChoice{Sky=WeatherKind.Rain,Hour=DayPart.Night},true);
            env.Step(8,8,0,false);var v=new ViewSnapshot{ViewIndex=0,FrameCap=120,Ultra=true,CabFocus=true,Yaw=-5,Weather=env.Snapshot()};
            return new PracticeRecord31{Mode=PracticeMode31.Free,Base=new RunRecord{Trip=t.Snapshot(),View=v},Protection=drive.Protection,GuardCount=drive.ProtectionCount};
        }
        static byte[] Crc(byte[] v){uint crc=0xFFFFFFFFu;for(int i=0;i<v.Length-4;i++){crc^=v[i];for(int j=0;j<8;j++)crc=(crc>>1)^((crc&1)!=0?0xEDB88320u:0u);}
            Array.Copy(BitConverter.GetBytes(~crc),0,v,v.Length-4,4);return v;}
        // Golden NLP1 bytes emitted by unmodified 0.3.3 practice simulation and codec.
        static void Legacy()
        {
            string[] old={
                "TkxQMQEAAAABAAAAAAAAAAIAAAAAAAAAAgMBAAAAAAAAAAAAqABOTFJTBwAAAAEAAAAAAAAAAgAAAAAAAAAAAAAAAAAAAAAAsD1FAAAAAAEAAAAAAACAPwAAgD8AAAAAAAAAAAAAAAAAAAAAAAAAAADwT71C2/WMQlLkO0MAAAAAAAAAAAAAADwAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAACIhBcQZ1J3e", // ForwardBoundary
                "TkxQMQEAAAABAAAAAAAAAAIAAAAAAAAAAgQBAAAAAAAAAAAAqABOTFJTBwAAAAEAAAAAAAAAAgAAAAAAAAAAAAAAAAAAAAAAAFDCAAAAAP8AAAAAAACAPwAAgD8AAAAAAAAAAAAAAAAAAAAAAAAAAAD1Hi1BAAAAABSeCkIAAAAAAAAAAAAAADwAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAJ9Qi3jW717J", // ReverseBoundary
                "TkxQMQEAAAABAAAAAAAAAAIAAAAAAAAAAgIBAAAAAAAAAAAAqABOTFJTBwAAAAEAAAAAAAAAAgAAAAAAAAAAAAAAAAAAAAAA4L9EAAAAAAEAAAAAAACAPwAAgD8AAAAAAAAAAAAAAAAAAAAAAAAAAAAgpXxCPewbQif9F0MAAAAAAAAAAAAAADwAAAAAAAAAAwAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAKY7pyK2aEtT", // Intermediate
                "TkxQMQEAAAABAAAAAAAAAAIAAAAAAAAAAQEBAAAABAAPAAAAqABOTFJTBwAAAAEAAAAAAAAAAgAAAAAAAAAAAAAAAAAAAAAAYO9EAAAAAAEAAAAAAACAPwAAgD8AAAAAAAEBAQAAAAAAAAAAAAAAAADSZopBAAAAAKIgUkIAAAAAAAAAAAAAADwAAAAAAAAAAQAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAMiZJwXRikp3", // Signal
            };
            for(int i=0;i<old.Length;i++)
            {
                C(PracticeCodec31.Decode(Convert.FromBase64String(old[i]),1,2,out var d,out ushort v)==DecodeStatus.Good&&v==1,"0.3.3 active guard read "+i);
                C(PracticeDrive31.TryRestore(d.Drive,out var drive),"0.3.3 active guard restore "+i);
                var t=drive.Trip;
                C(t.Stopped&&t.Brake==1&&drive.ProtectionCount==1&&t.Position==d.Base.Trip.Position,"legacy physics not retained");
                if(i==3)
                {
                    C(PracticeLesson31.TryRestore(d.Lesson,out var lesson),"legacy school read");
                    for(int j=0;j<Trip.SignalTicks+10;j++)lesson.Step();
                    C(!lesson.Drive.Trip.Red&&lesson.Stage==PracticeStage31.Signal,"old automatic stop falsely credited or permanently red");
                    lesson.Repeat();C(lesson.Drive.Trip.Red&&lesson.Drive.ProtectionCount==0,"legacy school retry blocked");
                }
                else C(drive.CanReturnToMark,"legacy explicit return lost");
                t.SetBrake(0);t.SetPower(1);
                for(int j=0;j<400;j++)drive.Step();
                C(t.Speed!=0&&t.Power==1&&t.Brake==0&&!t.Finished,"old clamp reactivated after manual release");
                var newSnap=drive.Snapshot();d.Base.Trip=newSnap.Trip;d.Protection=newSnap.Protection;d.GuardCount=newSnap.ProtectionCount;
                byte[] next=PracticeCodec31.Encode(d,1,3);
                C(PracticeCodec31.Decode(next,1,3,out var read,out v)==DecodeStatus.Good&&v==PracticeCodec31.Current&&read.Base.Trip.Equals(newSnap.Trip),"new violation checkpoint not resumable");
                C(!newSnap.Trip.Equals(default(TripSnapshot))&& !d.Base.Valid,"practice-only invalid ranked state accepted");
            }
        }
        internal static void Run()
        {
            tests=0;Legacy();string root=Path.Combine(Path.GetTempPath(),"northline-practice-proof-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);
            try{
                var a=new PracticeStore31(Path.Combine(root,"excursion"),PracticeMode31.Free);
                var b=new PracticeStore31(Path.Combine(root,"school"),PracticeMode31.Lesson);
                var ranked=new RunStore(Path.Combine(root,"ranked"));var first=Free(JourneyId.Clear);var second=Free(JourneyId.Coast705,125);
                C(a.Read().Status==SlotStatus.Empty&&b.Read().Status==SlotStatus.Empty,"new slots");
                C(ranked.Begin(0,first.Base,out var scored)==WriteStatus.Saved,"original slot fixture");
                C(a.Begin(0,first,out var slot)==WriteStatus.Saved&&slot.HighWater==2,"begin");C(b.Begin(0,first,out _)==WriteStatus.Invalid,"foreign mode accepted");
                C(a.Save(slot.Epoch,3,second)==WriteStatus.Saved,"new revision");C(a.Save(slot.Epoch,2,first)==WriteStatus.Stale,"late write accepted");
                string dir=Directory.GetDirectories(Path.Combine(root,"excursion"),"*.live").Single();var files=Directory.GetFiles(dir,"*.nlp").OrderBy(x=>x).ToArray();
                C(files.Length==2,"retention cap");var actual=File.ReadAllBytes(files[1]);C(actual.Length<=PracticeCodec31.MaxBytes,"bounded wire format");
                for(int n=0;n<actual.Length;n++){
                    var bad=(byte[])actual.Clone();bad[n]^=0x19;C(PracticeCodec31.Decode(bad,slot.Epoch,3,out _,out _)!=DecodeStatus.Good,"unchecked mutation "+n);}
                File.WriteAllBytes(files[1],new byte[]{12,37});var recovered=a.Read();
                C(recovered.Status==SlotStatus.Backup&&recovered.Epoch==slot.Epoch&&recovered.Record.Base.Trip.Equals(first.Base.Trip),"bad revision did not recover");
                var f=(byte[])actual.Clone();f[4]=(byte)(PracticeCodec31.Current+1);Crc(f);File.WriteAllBytes(files[1],f);C(a.Read().Status==SlotStatus.Incompatible,"future version overwritten or hidden");
                C(a.Save(slot.Epoch,4,second)==WriteStatus.Conflict,"downgrade overwrote future data");File.WriteAllBytes(files[1],actual);
                C(a.Begin(0,first,out _)==WriteStatus.Conflict,"stale replace consent valid");
                C(a.Finish(slot.Epoch)==WriteStatus.Saved&&a.Read().Status==SlotStatus.Empty,"retirement did not close active run");
                C(a.Save(slot.Epoch,9,second)==WriteStatus.Conflict,"old worker resurrected retired practice");
                C(a.Begin(slot.Epoch,second,out var next)==WriteStatus.Saved&&next.Epoch==slot.Epoch+1&&a.Read().Record.Base.Trip.Equals(second.Base.Trip),"new generation invalid");
                var active=Directory.GetDirectories(Path.Combine(root,"excursion"),"*.live").Single();
                foreach(var path in Directory.GetFiles(active,"*.nlp"))File.WriteAllBytes(path,new byte[]{3});
                C(a.Read().Status==SlotStatus.Damaged,"damaged generation silently loaded old run");
                C(ranked.Read().Epoch==scored.Epoch&&ranked.Read().Record.Trip.Equals(scored.Record.Trip)&&b.Read().Status==SlotStatus.Empty,"independent directories interfered");
                var lesson=new PracticeLesson31();lesson.Skip();var x=lesson.Snapshot();var doc=new PracticeRecord31{Mode=PracticeMode31.Lesson,Base=first.Base,Stage=x.Stage,Skipped=x.SkippedMask};
                doc.Base.Trip=x.Drive.Trip;C(doc.Valid&&b.Begin(0,doc,out var school)==WriteStatus.Saved&&b.Read().Record.Skipped==1,"lesson checkpoint not stored");
                var invalid=doc;invalid.Stage=PracticeStage31.Complete;C(!invalid.Valid,"Complete allowed as active");invalid=doc;invalid.GuardCount=-1;C(!invalid.Valid,"negative guard count");
                invalid=doc;invalid.Skipped=32;C(!invalid.Valid,"impossible lesson mask");invalid=first;invalid.BrakeMotion=true;C(!invalid.Valid,"free with tutorial state");
                string file=Path.Combine(root,"not-a-folder");File.WriteAllText(file,"untouched");var unavailable=new PracticeStore31(file,PracticeMode31.Free);
                C(unavailable.Read().Status==SlotStatus.Unavailable&&unavailable.Begin(0,first,out _)==WriteStatus.Unavailable&&File.ReadAllText(file)=="untouched","bad disk or ownership");
                Console.WriteLine($"PASS: {tests} independent practice journal assertions: exact nested current NLRS, CRC mutations, bounded reads, future format, backup, atomic generations, retirement and stale worker; scored save guarded.");
            }finally{Directory.Delete(root,true);}
        }
    }
}
