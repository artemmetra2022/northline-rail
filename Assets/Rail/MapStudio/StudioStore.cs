using System;
using System.IO;
using System.Text;

namespace RailSim
{
    // Alternating generations in a directory of our own. No path is derived
    // from a user's title, no RunStore/PracticeStore/PlayerPrefs keys are used.
    internal sealed class StudioStore
    {
        internal const int Slots=6;
        const int Capacity=4096, Magic=0x50414D4E; // NMAP
        const byte Version=2;
        static readonly UTF8Encoding Strict=new UTF8Encoding(false,true);
        readonly string directory;
        internal StudioStore(string root)
        {
            if (!string.IsNullOrEmpty(root)) directory=Path.Combine(root,"NorthLineMaps");
        }
        internal sealed class Entry
        {
            internal StudioLine Line;
            internal bool Fault, Future, Corrupt, Backup;
            internal long Generation;
            internal bool Occupied=>Line!=null || Fault || Future || Corrupt;
            internal string Status=>Fault?"Нет доступа к файлу":Future?"Нужна новая версия игры":
                Corrupt?"Повреждены данные":Backup?"Из резервной копии":Line!=null?"":"Свободно";
        }

        string FileAt(int slot,int part)=>Path.Combine(directory,"map"+slot+"-"+part+".nmap");
        static uint Check(byte[] bytes,int count)
        {
            // Damage detector, not authentication.
            uint crc=0xFFFFFFFFu;
            for (int i=0;i<count;i++)
            {
                crc^=bytes[i];
                for(int bit=0;bit<8;bit++) crc=(crc>>1)^((crc&1)!=0?0xEDB88320u:0);
            }
            return ~crc;
        }

        internal static byte[] Encode(StudioLine line,long generation)
        {
            if (generation<=0 || line.Problem()!=null) throw new InvalidDataException();
            using var buffer=new MemoryStream();
            using var w=new BinaryWriter(buffer,Strict);
            byte schema=line.Sections.Exists(x=>x.Facing!=1||x.Passing)?Version:(byte)1;
            w.Write(Magic); w.Write(schema); w.Write(generation);
            w.Write(line.Title); w.Write(line.Origin); w.Write(line.Count);
            foreach (var s in line.Sections)
            {
                w.Write(s.Metres); w.Write(s.Turn); w.Write(s.Rise); w.Write(s.Speed);
                w.Write(s.Station); w.Write((int)s.Signal); w.Write(s.Post);
                w.Write((int)s.Land); w.Write((int)s.Object); w.Write(s.Site); w.Write(s.Side);
                if(schema>=2){ w.Write((sbyte)s.Facing); w.Write(s.Passing); }
            }
            w.Flush();
            w.Write(Check(buffer.GetBuffer(),(int)buffer.Length)); w.Flush();
            return buffer.ToArray();
        }

        static string ReadName(BinaryReader reader)
        {
            // BinaryWriter's 7-bit byte length always fits one byte here.
            // Never reserve memory based on a possibly corrupted prefix.
            int count=reader.ReadByte();
            if (count>StudioLine.MaxTitle*3) throw new InvalidDataException();
            byte[] data=reader.ReadBytes(count);
            if (data.Length!=count) throw new EndOfStreamException();
            return Strict.GetString(data);
        }

        internal static Entry Decode(byte[] bytes)
        {
            var broken=new Entry{Corrupt=true};
            try
            {
                if (bytes==null || bytes.Length<9 || bytes.Length>Capacity) return broken;
                using var buffer=new MemoryStream(bytes,false);
                using var r=new BinaryReader(buffer,Strict);
                if (r.ReadInt32()!=Magic) return broken;
                byte version=r.ReadByte();
                if (version>Version) return new Entry{Future=true};
                if (version<1) return broken;
                buffer.Position=bytes.Length-4;
                if (r.ReadUInt32()!=Check(bytes,bytes.Length-4)) return broken;
                buffer.Position=5;
                long generation=r.ReadInt64();
                if (generation<=0 || generation==long.MaxValue) return broken;
                var line=new StudioLine{Title=ReadName(r),Origin=ReadName(r)};
                int count=r.ReadInt32();
                if (count<1 || count>StudioLine.MaxSections) return broken;
                for (int i=0;i<count;i++)
                {
                    line.Sections.Add(new StudioSection{
                        Metres=r.ReadInt32(), Turn=r.ReadInt32(), Rise=r.ReadInt32(), Speed=r.ReadInt32(),
                        Station=ReadName(r), Signal=(StudioSignal)r.ReadInt32(), Post=r.ReadInt32(),
                        Land=(StudioLand)r.ReadInt32(), Object=(StudioObject)r.ReadInt32(),
                        Site=r.ReadInt32(), Side=r.ReadInt32(),
                        Facing=version>=2?r.ReadSByte():1, Passing=version>=2&&r.ReadBoolean()
                    });
                }
                if (buffer.Position!=bytes.Length-4 || line.Problem()!=null) return broken;
                return new Entry{Generation=generation,Line=line};
            }
            catch(Exception e) when (e is IOException || e is FormatException || e is ArgumentException ||
                                      e is InvalidDataException) { return broken; }
        }

        static bool DiskError(Exception e)=>e is IOException || e is UnauthorizedAccessException ||
            e is NotSupportedException || e is ArgumentException || e is System.Security.SecurityException;
        Entry Read(int slot,int part)
        {
            try
            {
                using var f=new FileStream(FileAt(slot,part),FileMode.Open,FileAccess.Read,FileShare.Read);
                if (f.Length<9 || f.Length>Capacity) return new Entry{Corrupt=true};
                using var r=new BinaryReader(f);
                return Decode(r.ReadBytes((int)f.Length));
            }
            catch (FileNotFoundException) { return new Entry(); }
            catch (DirectoryNotFoundException) { return new Entry(); }
            catch (Exception e) when (DiskError(e)) { return new Entry{Fault=true}; }
        }
        static Entry Newest(Entry a,Entry b)
        {
            if (a.Fault || a.Future) return a;
            if (b.Fault || b.Future) return b;
            if (b.Generation>a.Generation) (a,b)=(b,a);
            if (a.Line==null) return b.Corrupt?b:a;
            a.Backup=b.Corrupt || b.Line==null;
            return a;
        }
        internal Entry Load(int slot)
        {
            if (slot<0 || slot>Slots || directory==null) return new Entry{Fault=true};
            return Newest(Read(slot,0),Read(slot,1));
        }

        bool Commit(int slot,int part,byte[] data,long generation)
        {
            string target=FileAt(slot,part), temp=target+".tmp";
            using (var f=new FileStream(temp,FileMode.Create,FileAccess.Write,FileShare.None))
            {
                f.Write(data,0,data.Length);
                f.Flush(true);
            }
            // Only the older generation can be removed. A crash here still
            // leaves the latest good copy in the other file.
            File.Delete(target);
            File.Move(temp,target);
            return Read(slot,part).Generation==generation;
        }

        internal string Save(int slot,StudioLine line)
        {
            if (slot<0 || slot>Slots || directory==null) return "Нет доступа к папке карт.";
            string problem=line.Problem();
            if (problem!=null) return problem;
            try
            {
                Directory.CreateDirectory(directory);
                var a=Read(slot,0); var b=Read(slot,1);
                var before=Newest(a,b);
                if (before.Fault || before.Future) return before.Status+". Выберите другой слот.";
                long next=before.Generation+1;
                if (next>=long.MaxValue-1) return "Сохраните в другом слоте.";
                int part=a.Generation<=b.Generation?0:1;
                if (!Commit(slot,part,Encode(line,next),next)) return "Проверка записи не пройдена.";
                // Start with two valid copies even on a brand new slot.
                if (before.Generation==0 && !Commit(slot,1-part,Encode(line,next+1),next+1))
                    return "Не создана резервная копия. Повторите запись.";
                return null;
            }
            catch (Exception e) when (DiskError(e))
            {
                return "Не удалось записать карту. Проверьте свободное место.";
            }
        }

        internal string Erase(int slot)
        {
            var entry=Load(slot);
            if (entry.Fault || entry.Future) return entry.Status;
            try
            {
                for (int i=0;i<2;i++)
                {
                    File.Delete(FileAt(slot,i)+".tmp");
                    File.Delete(FileAt(slot,i));
                }
                return Load(slot).Occupied?"Не удалось удалить карту.":null;
            }
            catch(Exception e) when (DiskError(e)) { return "Не удалось удалить карту."; }
        }
    }
}
