using System;
using System.IO;
namespace RailSim
{
    // Do not repurpose the existing five JourneyIds or write practice into their NLRS slot.
    public enum PracticeMode31 : byte { None=0,Lesson=1,Free=2 }
    internal struct PracticeRecord31
    {
        public PracticeMode31 Mode;public RunRecord Base;
        public PracticeProtection31 Protection;public int GuardCount;
        public PracticeStage31 Stage;public bool BrakeMotion;public int Skipped;
        public PracticeDriveSnapshot31 Drive=>new PracticeDriveSnapshot31{Trip=Base.Trip,Protection=Protection,ProtectionCount=GuardCount};
        public PracticeLessonSnapshot31 Lesson=>new PracticeLessonSnapshot31{Drive=Drive,Stage=Stage,BrakeMotion=BrakeMotion,SkippedMask=Skipped};
        public bool Valid
        {
            get {
                if(!Base.IsValid(true)||Base.Trip.State!=RunState.Driving&&Base.Trip.State!=RunState.Boarding||GuardCount<0)return false;
                if(Mode==PracticeMode31.Free)return Stage==PracticeStage31.Camera&&!BrakeMotion&&Skipped==0&&
                    (Base.Trip.Journey==JourneyId.Clear||Base.Trip.Journey==JourneyId.Coast705)&&PracticeDrive31.TryRestore(Drive,out _);
                return Mode==PracticeMode31.Lesson && Stage!=PracticeStage31.Complete && PracticeLesson31.TryRestore(Lesson,out _);
            }
        }
    }
    internal static class PracticeCodec31
    {
        internal const ushort Current=3;internal const int MaxBytes=RunCodec.MaxBytes+56;
        const uint Magic=0x31504C4Eu;
        static uint Check(byte[] b,int n){uint crc=0xFFFFFFFFu;for(int i=0;i<n;i++){crc^=b[i];for(int j=0;j<8;j++)crc=(crc>>1)^((crc&1)!=0?0xEDB88320u:0u);}return ~crc;}
        internal static byte[] Encode(PracticeRecord31 data,long e,long s)
        {
            if(!data.Valid||e<=0||s<=0)throw new ArgumentException("Invalid practice record");
            byte[] run=RunCodec.Encode(data.Base,e,s,practice:true);using(var ms=new MemoryStream())using(var w=new BinaryWriter(ms))
            {w.Write(Magic);w.Write(Current);w.Write((ushort)0);w.Write(e);w.Write(s);w.Write((byte)data.Mode);w.Write((byte)data.Protection);
             w.Write(data.GuardCount);w.Write((byte)data.Stage);w.Write((byte)(data.BrakeMotion?1:0));w.Write(data.Skipped);w.Write((ushort)run.Length);w.Write(run);w.Flush();
             byte[] body=ms.ToArray();w.Write(Check(body,body.Length));w.Flush();return ms.ToArray();}
        }
        internal static DecodeStatus Decode(byte[] b,long e,long s,out PracticeRecord31 value,out ushort version)
        {
            value=default;version=0;if(b==null||b.Length<43||b.Length>MaxBytes)return DecodeStatus.Invalid;
            try{using(var ms=new MemoryStream(b,false))using(var r=new BinaryReader(ms)){
                if(r.ReadUInt32()!=Magic)return DecodeStatus.Invalid;version=r.ReadUInt16();ushort flags=r.ReadUInt16();
                if(r.ReadInt64()!=e||r.ReadInt64()!=s||e<=0||s<=0)return DecodeStatus.Invalid;
                ms.Position=b.Length-4;if(r.ReadUInt32()!=Check(b,b.Length-4))return DecodeStatus.Invalid;
                if(version>Current)return DecodeStatus.Newer;if(version<1)return DecodeStatus.Older;if(flags!=0)return DecodeStatus.Invalid;
                ms.Position=24;var d=new PracticeRecord31{Mode=(PracticeMode31)r.ReadByte(),Protection=(PracticeProtection31)r.ReadByte(),GuardCount=r.ReadInt32(),Stage=(PracticeStage31)r.ReadByte()};
                byte f=r.ReadByte();if(f>1)return DecodeStatus.Invalid;d.BrakeMotion=f!=0;d.Skipped=r.ReadInt32();int n=r.ReadUInt16();
                if(n>RunCodec.MaxBytes||ms.Position+n!=b.Length-4)return DecodeStatus.Invalid;
                var status=RunCodec.Decode(r.ReadBytes(n),e,s,out d.Base,out ushort runVersion,practice:version>=2);if(status!=DecodeStatus.Good)return status;
                if((version<3 && runVersion>=8)||(version==3 && runVersion<8))return DecodeStatus.Invalid;
                if(version==1)
                {
                    var t=d.Base.Trip;
                    if(t.Position<Line.ReverseStop || (t.Red && t.Position>(CapePlan.Coastal(t.Journey)?CapePlan.Signal:Line.Signal)-25))return DecodeStatus.Invalid;
                    if(d.Protection!=PracticeProtection31.None &&
                       (t.State!=RunState.Driving || t.Speed!=0 ||
                        (d.Protection==PracticeProtection31.Signal && (!t.Red || t.Position!=(CapePlan.Coastal(t.Journey)?CapePlan.Signal:Line.Signal)-25)) ||
                        (d.Protection==PracticeProtection31.ReverseBoundary && t.Position!=Line.ReverseStop)))return DecodeStatus.Invalid;
                }
                if(!d.Valid)return DecodeStatus.Invalid;value=d;return DecodeStatus.Good;
            }}catch(Exception ex)when(ex is IOException||ex is ArgumentException||ex is OverflowException){return DecodeStatus.Invalid;}
        }
    }
}
