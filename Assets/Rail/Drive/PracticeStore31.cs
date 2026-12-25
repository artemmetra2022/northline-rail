// Independent practice-only journal, deliberately reusing the checked immutable-revision algorithm
// without altering the shipped scored RunStore or its files. Format is NLP1 in a different root.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace RailSim
{
    internal struct PracticeSlot31
    {
        public SlotStatus Status;
        public long Epoch, HighWater, ReadSequence;
        public ushort Format;
        public PracticeRecord31 Record;
        public bool Usable => Status==SlotStatus.Active || Status==SlotStatus.Backup;
        public bool NeedsReplacementConsent => Status!=SlotStatus.Empty;
    }

    // One app-private directory, no remote sync. Immutable revision files become visible
    // by a same-directory rename; replacing a run is an atomic directory rename.
    // A closed generation is a barrier: loading never falls back into an older journey.
    internal sealed class PracticeStore31
    {
        readonly string root;
        readonly object gate=new object();
        readonly PracticeMode31 mode;
        internal PracticeStore31(string folder,PracticeMode31 kind){if(kind!=PracticeMode31.Lesson&&kind!=PracticeMode31.Free)throw new ArgumentException();root=folder;mode=kind;}
        static string Num(long n)=>n.ToString("D19",CultureInfo.InvariantCulture);
        string Dir(long e,string ext)=>Path.Combine(root,"run-"+Num(e)+ext);
        static string FileAt(string dir,long s)=>Path.Combine(dir,"state-"+Num(s)+".nlp");
        static bool Parse(string name,string prefix,string suffix,out long n)
        {
            n=0;if(!name.StartsWith(prefix,StringComparison.Ordinal)||!name.EndsWith(suffix,StringComparison.Ordinal)||
                name.Length!=prefix.Length+19+suffix.Length) return false;
            return long.TryParse(name.Substring(prefix.Length,19),NumberStyles.None,CultureInfo.InvariantCulture,out n) && n>0;
        }
        static bool IsIO(Exception e)=>e is IOException || e is UnauthorizedAccessException || e is System.Security.SecurityException ||
            e is NotSupportedException || e is ArgumentException;
        static void QuietDelete(string f){try{File.Delete(f);}catch(Exception e) when(IsIO(e)){}}
        long Latest(out bool closed)
        {
            long max=0;closed=false;
            if(File.Exists(root))throw new IOException("Not a checkpoint directory");
            if(!Directory.Exists(root))return 0;
            foreach(string d in Directory.EnumerateDirectories(root,"run-*"))
            {
                string name=Path.GetFileName(d);bool dead=Parse(name,"run-",".closed",out long e);
                if(!dead&&!Parse(name,"run-",".live",out e))continue;
                if(e>max || (dead&&e==max)){max=e;closed=dead;}
            }
            return max;
        }
        static List<long> Revisions(string dir)
        {
            var result=new List<long>();
            foreach(string f in Directory.EnumerateFiles(dir,"state-*.nlp"))
                if(Parse(Path.GetFileName(f),"state-",".nlp",out long s)) result.Add(s);
            result.Sort((a,b)=>b.CompareTo(a));return result;
        }
        static DecodeStatus ReadFile(string f,long epoch,long seq,out PracticeRecord31 data,out ushort version)
        {
            data=default;version=0;
            using(var src=new FileStream(f,FileMode.Open,FileAccess.Read,FileShare.Read))
            {
                if(src.Length>PracticeCodec31.MaxBytes)
                {
                    // Oversized content is never allocated. A matching future header protects
                    // a newer installation's format from accidental downgrade.
                    if(src.Length>=24)using(var h=new BinaryReader(src,System.Text.Encoding.UTF8,true))
                    {
                        if(h.ReadUInt32()==0x31504C4Eu)
                        {
                            version=h.ReadUInt16();h.ReadUInt16();
                            if(version>PracticeCodec31.Current && h.ReadInt64()==epoch && h.ReadInt64()==seq)return DecodeStatus.Newer;
                        }
                    }
                    return DecodeStatus.Invalid;
                }
                byte[] bytes=new byte[(int)src.Length];int n=0;
                while(n<bytes.Length){int k=src.Read(bytes,n,bytes.Length-n);if(k==0)return DecodeStatus.Invalid;n+=k;}
                return PracticeCodec31.Decode(bytes,epoch,seq,out data,out version);
            }
        }
        PracticeSlot31 ReadLocked()
        {
            long epoch=Latest(out bool closed);
            var result=new PracticeSlot31{Epoch=epoch,Status=SlotStatus.Empty};
            if(epoch==0||closed)return result;
            string dir=Dir(epoch,".live");
            if(File.Exists(Path.Combine(dir,"FINISHED")))return result;
            List<long> seqs=Revisions(dir);result.HighWater=seqs.Count==0?0:seqs[0];
            foreach(long s in seqs)
            {
                DecodeStatus status;PracticeRecord31 data;ushort version;
                try{status=ReadFile(FileAt(dir,s),epoch,s,out data,out version);}catch(FileNotFoundException){continue;}
                if(status==DecodeStatus.Newer || status==DecodeStatus.Older)
                { result.Status=SlotStatus.Incompatible;result.Format=version;return result; }
                if(status!=DecodeStatus.Good || data.Mode!=mode) continue;
                result.Status=s==result.HighWater?SlotStatus.Active:SlotStatus.Backup;
                result.ReadSequence=s;result.Record=data;result.Format=version;return result;
            }
            result.Status=SlotStatus.Damaged;return result;
        }
        internal PracticeSlot31 Read()
        {
            lock(gate)try{return ReadLocked();}catch(Exception e)when(IsIO(e)){return new PracticeSlot31{Status=SlotStatus.Unavailable};}
        }
        static void Durable(FileStream stream)
        {
            try{stream.Flush(true);}catch(NotSupportedException){stream.Flush();}
        }
        static void WriteRecord(string dir,long e,long s,PracticeRecord31 data)
        {
            byte[] b=PracticeCodec31.Encode(data,e,s);
            string tmp=Path.Combine(dir,"tmp-"+Guid.NewGuid().ToString("N")+".part");
            try
            {
                using(var fs=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)) {fs.Write(b,0,b.Length);Durable(fs);}
                if(ReadFile(tmp,e,s,out _,out _)!=DecodeStatus.Good)throw new IOException("Checkpoint verification failed");
                File.Move(tmp,FileAt(dir,s)); // destination is always new; no delete-before-rename gap
            }
            finally{QuietDelete(tmp);}
        }
        static void Trim(string d,long e)
        {
            try
            {
                int good=0;
                foreach(long s in Revisions(d))
                {
                    string f=FileAt(d,s);var c=ReadFile(f,e,s,out _,out _);
                    if(c==DecodeStatus.Good){if(++good<=2)continue;}
                    else if(c==DecodeStatus.Newer || c==DecodeStatus.Older)continue;
                    QuietDelete(f);
                }
            }catch(Exception x)when(IsIO(x)){} // a failed cleanup cannot invalidate the committed revision
        }

        static bool OwnedFile(string name)=>name=="FINISHED" || Parse(name,"state-",".nlp",out _) ||
            (name.StartsWith("tmp-",StringComparison.Ordinal) && name.EndsWith(".part",StringComparison.Ordinal) &&
             name.Length==4+32+5 && Guid.TryParseExact(name.Substring(4,32),"N",out _));
        static void CleanDir(string d)
        {
            try
            {
                // Never recursively delete an unfamiliar file/subdirectory.
                foreach(string f in Directory.EnumerateFiles(d)) if(OwnedFile(Path.GetFileName(f)))QuietDelete(f);
                Directory.Delete(d,false);
            }catch(Exception e)when(IsIO(e)){}
        }
        void TrimOld(long current)
        {
            try
            {
                foreach(string d in Directory.EnumerateDirectories(root))
                {
                    string n=Path.GetFileName(d);
                    if((Parse(n,"run-",".live",out long epoch)||Parse(n,"run-",".closed",out epoch)) && epoch<current)CleanDir(d);
                    else if(n.StartsWith("pending-",StringComparison.Ordinal) && n.Length==40 &&
                        Guid.TryParseExact(n.Substring(8),"N",out _) && Directory.GetLastWriteTimeUtc(d)<DateTime.UtcNow.AddDays(-1))CleanDir(d);
                }
            } catch(Exception e)when(IsIO(e)){}
        }
        internal WriteStatus Begin(long expectedEpoch,PracticeRecord31 initial,out PracticeSlot31 created)
        {
            created=default;if(initial.Mode!=mode||!initial.Valid)return WriteStatus.Invalid;
            lock(gate)
            {
                string pending=null;
                try
                {
                    Directory.CreateDirectory(root);
                    long latest=Latest(out _);
                    if(latest!=expectedEpoch || latest==long.MaxValue)return WriteStatus.Conflict;
                    long epoch=latest+1;
                    pending=Path.Combine(root,"pending-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(pending);
                    // Two independently checked records protect the first departure as well.
                    WriteRecord(pending,epoch,1,initial);WriteRecord(pending,epoch,2,initial);
                    Directory.Move(pending,Dir(epoch,".live"));pending=null;
                    created=new PracticeSlot31{Status=SlotStatus.Active,Epoch=epoch,HighWater=2,ReadSequence=2,Format=PracticeCodec31.Current,Record=initial};
                    TrimOld(epoch);return WriteStatus.Saved;
                }
                catch(Exception e)when(IsIO(e)){return WriteStatus.Unavailable;}
                finally{if(pending!=null)CleanDir(pending);}
            }
        }
        internal WriteStatus Save(long epoch,long seq,PracticeRecord31 data)
        {
            if(data.Mode!=mode||!data.Valid||epoch<=0||seq<=0)return WriteStatus.Invalid;
            lock(gate)try
            {
                var slot=ReadLocked();
                if(slot.Epoch!=epoch || slot.Status==SlotStatus.Empty || slot.Status==SlotStatus.Incompatible)return WriteStatus.Conflict;
                if(seq<=slot.HighWater)return WriteStatus.Stale;
                string d=Dir(epoch,".live");WriteRecord(d,epoch,seq,data);Trim(d,epoch);return WriteStatus.Saved;
            }catch(Exception e)when(IsIO(e)){return WriteStatus.Unavailable;}
        }
        internal WriteStatus Finish(long epoch)
        {
            if(epoch<=0)return WriteStatus.Invalid;
            lock(gate)try
            {
                long latest=Latest(out bool closed);if(latest!=epoch)return WriteStatus.Conflict;
                if(closed)return WriteStatus.Saved;
                if(ReadLocked().Status==SlotStatus.Incompatible)return WriteStatus.Conflict;
                string d=Dir(epoch,".live");
                try{Directory.Move(d,Dir(epoch,".closed"));}
                catch(Exception ex)when(IsIO(ex))
                {
                    // The marker is authoritative even when the OS disallows a directory rename.
                    using(var f=new FileStream(Path.Combine(d,"FINISHED"),FileMode.OpenOrCreate,FileAccess.Write,FileShare.None))Durable(f);
                }
                return WriteStatus.Saved;
            }catch(Exception e)when(IsIO(e)){return WriteStatus.Unavailable;}
        }
    }
}
