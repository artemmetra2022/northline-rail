using System;
using System.IO;
using System.Security.Cryptography;

namespace RailSim
{
    // Independent two-generation journal for private Fleet35 services. Never
    // touches legacy ranked/free/school slots. A committed clear is a tombstone.
    public sealed class FleetSave35
    {
        const uint Magic=0x35464C4E; // NLF5
        const int Version=2, MaxBytes=512;
        readonly string directory;
        readonly Consist41 unit;
        internal FleetSave35(string folder,Consist41 ed):this(Path.Combine(folder,ed.Code)){
            if(!ed.Ed)throw new ArgumentException(nameof(ed));
            unit=ed;
        }
        readonly object gate=new object();
        sealed class Record { internal long Generation; internal byte[] Payload; internal FleetDrive35 Drive; internal bool Tombstone; internal string Path; }
        public FleetSave35(string directory)
        {
            if(string.IsNullOrWhiteSpace(directory))throw new ArgumentException("Save folder",nameof(directory));
            this.directory=Path.GetFullPath(directory);
        }
        // Old format: inspect only authenticated headers. Do not deserialize short consists into the new physics and never write their directory.
        internal static bool ShortSlotExists(string folder,FleetJourney35 kind){
            long best=0;bool live=false;
            foreach(string ext in new[]{".a",".b"})try{
                string file=Path.Combine(folder,(kind==FleetJourney35.Freight?"north-fleet35-freight":"north-fleet35-passenger")+ext);
                var info=new FileInfo(file);if(!info.Exists||info.Length<54||info.Length>MaxBytes)continue;
                byte[] raw=File.ReadAllBytes(file);var digest=Hash(raw,raw.Length-32);int diff=0;for(int j=0;j<32;j++)diff|=digest[j]^raw[raw.Length-32+j];
                if(diff!=0)continue;
                using(var read=new BinaryReader(new MemoryStream(raw,0,raw.Length-32,false))){
                    if(read.ReadUInt32()!=Magic||read.ReadInt32()!=1||read.ReadByte()!=(byte)kind)continue;
                    long gen=read.ReadInt64();byte tomb=read.ReadByte();int n=read.ReadInt32();
                    if(gen<=0||tomb>1||n<0||n>250||read.BaseStream.Length-read.BaseStream.Position!=n||(tomb==1)!=(n==0))continue;
                    if(gen>best || gen==best && tomb==1){best=gen;live=tomb==0;}
                }
            }catch(IOException){}catch(UnauthorizedAccessException){}catch(ArgumentException){}
            return live;
        }
        static bool ValidKind(FleetJourney35 kind)=>kind==FleetJourney35.Freight||kind==FleetJourney35.Passenger;
        string PathFor(FleetJourney35 kind,int slot)=>Path.Combine(directory,(kind==FleetJourney35.Freight?"north-fleet36-freight":"north-fleet36-passenger")+(slot==0?".a":".b"));
        static byte[] Hash(byte[] bytes,int count)
        {using(var sha=SHA256.Create())return sha.ComputeHash(bytes,0,count);}
        Record Read(FleetJourney35 kind,int slot)
        {
            string path=PathFor(kind,slot);
            try {
                if(!File.Exists(path))return null;
                long length=new FileInfo(path).Length;if(length<53||length>MaxBytes)return null;
                var raw=File.ReadAllBytes(path);if(raw.Length!=length)return null;
                var digest=Hash(raw,raw.Length-32);int diff=0;
                for(int i=0;i<32;i++)diff|=digest[i]^raw[raw.Length-32+i];
                if(diff!=0)return null;
                using(var read=new BinaryReader(new MemoryStream(raw,0,raw.Length-32,false)))
                {
                    if(read.ReadUInt32()!=Magic||read.ReadInt32()!=Version||read.ReadByte()!=(byte)kind)return null;
                    long gen=read.ReadInt64();byte tomb=read.ReadByte();int n=read.ReadInt32();
                    if(gen<=0||tomb>1||n<0||n>250||read.BaseStream.Length-read.BaseStream.Position!=n||tomb==1&&n!=0||tomb==0&&n==0)return null;
                    var record=new Record{Generation=gen,Tombstone=tomb==1,Path=path};
                    if(!record.Tombstone){
                        record.Payload=read.ReadBytes(n);
                        if(!FleetDrive35.Restore(record.Payload,kind,out record.Drive,unit))return null;
                    }
                    return record;
                }
            }catch(IOException){return null;}catch(UnauthorizedAccessException){return null;}catch(ArgumentException){return null;}
        }
        Record Latest(FleetJourney35 kind)
        {
            var a=Read(kind,0);var b=Read(kind,1);
            // Equal generations are impossible with this synchronized writer;
            // deterministically keep A if both exist, with clear taking precedence.
            if(a==null)return b;
            if(b==null)return a;
            if(a.Generation==b.Generation)return b.Tombstone?b:a;
            return a.Generation>b.Generation?a:b;
        }
        // A genuine old long-consist run is copied once, never moved. A tombstone or damaged new-generation file is never silently replaced from a stale slot.
        // Preserve the 0.3.7 directory byte-for-byte; new records (independent brake/section) live separately.
        internal void ImportPrevious37(string source){
            var prev=new FleetSave35(source);
            if(string.Equals(prev.directory,directory,StringComparison.Ordinal))return;
            foreach(var k in new[]{FleetJourney35.Freight,FleetJourney35.Passenger})lock(gate){
                if(File.Exists(PathFor(k,0))||File.Exists(PathFor(k,1)))continue;
                if(!File.Exists(prev.PathFor(k,0))&&!File.Exists(prev.PathFor(k,1)))continue;
                var r=prev.Latest(k);if(r!=null&&!r.Tombstone&&!r.Drive.Finished)Save(r.Drive);else TryClear(k);
            }
        }
        internal void ImportPrevious36(string source){
            var previous=new FleetSave35(source);
            if(string.Equals(previous.directory,directory,StringComparison.Ordinal))return;
            foreach(var k in new[]{FleetJourney35.Freight,FleetJourney35.Passenger})lock(gate){
                if(File.Exists(PathFor(k,0))||File.Exists(PathFor(k,1)))continue;
                if(previous.TryLoad(k,out var old)&&!old.Finished&&!old.ShuntRequested37)Save(old);
            }
        }
        public bool TryLoad(FleetJourney35 kind,out FleetDrive35 drive)
        {
            drive=null;if(!ValidKind(kind))return false;
            lock(gate){var r=Latest(kind);if(r==null||r.Tombstone)return false;drive=r.Drive;return drive!=null;}
        }
        public bool Save(FleetDrive35 drive)
        {
            if(drive==null||drive.Network||drive.Formation?.Code!=unit?.Code||drive.OneOff&&unit==null)return false;
            byte[] payload=drive.Capture();
            if(!FleetDrive35.Restore(payload,drive.Kind,out _,unit))return false;
            return Write(drive.Kind,payload,false);
        }
        public bool TryClear(FleetJourney35 kind)=>ValidKind(kind)&&Write(kind,Array.Empty<byte>(),true);
        static bool SamePayload(byte[] a,byte[] b)
        {
            if(a==null || a.Length!=b.Length)return false;
            for(int i=0;i<a.Length;i++)if(a[i]!=b[i])return false;
            return true;
        }
        bool Write(FleetJourney35 kind,byte[] payload,bool tomb)
        {
            lock(gate)
            {
                string temporary=null;
                try {
                    Directory.CreateDirectory(directory);
                    var current=Latest(kind);
                    // Never rotate an unchanged snapshot over the previous recovery point.
                    // Repair a missing or damaged second generation as before.
                    if(!tomb && current!=null && !current.Tombstone && SamePayload(current.Payload,payload)){
                        var backup=Read(kind,current.Path==PathFor(kind,0)?1:0);
                        if(backup!=null && !backup.Tombstone && backup.Generation<current.Generation)return true;
                    }
                    long gen=current==null?1:checked(current.Generation+1);
                    string target=PathFor(kind,current!=null&&current.Path==PathFor(kind,0)?1:0);
                    byte[] data;
                    using(var stream=new MemoryStream())using(var w=new BinaryWriter(stream))
                    {
                        w.Write(Magic);w.Write(Version);w.Write((byte)kind);w.Write(gen);w.Write((byte)(tomb?1:0));w.Write(payload.Length);w.Write(payload);w.Flush();
                        data=stream.ToArray();
                    }
                    var digest=Hash(data,data.Length);
                    temporary=target+".tmp-"+Guid.NewGuid().ToString("N");
                    using(var f=new FileStream(temporary,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                    {f.Write(data,0,data.Length);f.Write(digest,0,digest.Length);f.Flush(true);}
                    // 'target' is never the latest valid record. Remove only the
                    // older/noncanonical slot and rename the flushed temporary on
                    // the same filesystem. A crash leaves the previous complete
                    // generation available. No assumption of File.Replace on Android.
                    if(File.Exists(target))File.Delete(target);
                    File.Move(temporary,target);
                    temporary=null;
                    var verified=Latest(kind);
                    return verified!=null&&verified.Generation==gen&&verified.Tombstone==tomb;
                }catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}catch(ArgumentException){return false;}catch(OverflowException){return false;}
                finally {if(temporary!=null){try{File.Delete(temporary);}catch(IOException){}catch(UnauthorizedAccessException){}}}
            }
        }
    }
}
