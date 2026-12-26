using System;
using System.IO;

namespace RailSim
{
    internal enum DecodeStatus { Good, Invalid, Newer, Older }
    internal static class RunCodec
    {
        const uint Magic=0x53524C4E; // NLRS in little-endian byte order
        internal const ushort Current=11;
        internal const int MaxBytes=768;
        static uint Check(byte[] data,int count)
        {
            uint crc=0xFFFFFFFFu;
            for(int i=0;i<count;i++) {crc^=data[i];for(int j=0;j<8;j++)crc=(crc>>1)^((crc&1)!=0?0xEDB88320u:0u);}
            return ~crc; // accidental damage detection, not a security signature
        }
        static bool Flag(BinaryReader r)
        {
            byte b=r.ReadByte();if(b>1)throw new InvalidDataException("Invalid flag");
            return b!=0;
        }
        internal static byte[] Encode(RunRecord value,long epoch,long sequence,ushort version=Current,bool practice=false)
        {
            if(!value.IsValid(practice) || epoch<=0 || sequence<=0 || (version<1 || version>Current || (version<3 && value.Trip.Journey==JourneyId.Local703) || (version<4 && value.Trip.Journey==JourneyId.Coast705) || (version<7 && value.Trip.Journey==JourneyId.Meet707)))
                throw new ArgumentException("Cannot checkpoint invalid state");
            if(version<11 && (value.Trip.Return39||value.Trip.Assisted39||value.Trip.Observer39||value.Trip.TrafficOffset39!=0))throw new ArgumentException("Cannot discard duty state");
            if(version<8 && (value.Trip.PantographDownTicks!=0 || value.Trip.PantographLowerRequested))
                throw new ArgumentException("Cannot discard pantograph state");
            using(var buf=new MemoryStream())
            using(var w=new BinaryWriter(buf))
            {
                w.Write(Magic);w.Write(version);w.Write((ushort)0);w.Write(epoch);w.Write(sequence);w.Write(value.UtcTicks);
                var t=value.Trip;
                w.Write((byte)t.State);w.Write(t.Position);w.Write(t.Speed);w.Write((sbyte)t.Direction);
                w.Write(t.Power);w.Write(t.Brake);w.Write(t.Cylinder);w.Write(t.Emergency);w.Write(t.Emergencies);
                w.Write(t.Delayed);w.Write(t.Red);w.Write(t.HeldTicks);w.Write(t.DwellTicks);w.Write(t.DoorTicks);
                w.Write((byte)t.Doors);w.Write((byte)t.ServiceStop);w.Write(t.Elapsed);w.Write(t.SpeedingTime);w.Write(t.Peak);
                var v=value.View;
                w.Write((byte)v.ViewIndex);w.Write(v.Yaw);w.Write(v.Pitch);w.Write(v.Ultra);w.Write(v.Sound);w.Write((byte)v.FrameCap);
                // v1 is the specified baseline interchange layout, not a claim 0.2.1 wrote save files.
                if(version>=2) {w.Write(v.CabFocus);w.Write(v.Wipers);w.Write(v.Sweep);w.Write(v.WasPaused);}
                if(version>=3){w.Write((byte)t.Journey);w.Write(t.MidServed);w.Write(t.MidArrival);w.Write(t.MidDeparture);w.Write(t.MidError);}
                if(version>=4){w.Write(t.LakeServed);w.Write(t.LakeArrival);w.Write(t.LakeDeparture);w.Write(t.LakeError);}
                if(version>=5)w.Write(t.OriginServed);
                if(version>=6)
                {
                    var env=v.Weather;var a=env.Frame;w.Write((byte)env.Choice.Packed);
                    w.Write(a.Cloud);w.Write(a.Rain);w.Write(a.Dusk);w.Write(a.Night);w.Write(a.Wet);w.Write(env.RainTime);w.Write(env.Deposit);
                    w.Write(env.Glass!=null);if(env.Glass!=null)w.Write(Convert.FromBase64String(env.Glass));
                }
                if(version>=7 && t.Journey==JourneyId.Meet707)
                {var c=t.Traffic;w.Write(c.Began);w.Write(c.EastClear);w.Write(c.WestGranted);w.Write(c.Exited);w.Write(c.ArcPrecise);w.Write(c.Speed);w.Write(c.ReleaseAt);w.Write(c.WestAt);w.Write(c.WaitTicks);w.Write((byte)c.EastThrow);w.Write((byte)c.WestThrow);}
                if(version>=8){w.Write((byte)t.PantographDownTicks);w.Write(t.PantographLowerRequested);}
                if(version>=9)t.Crossing.Write(w);
                if(version>=11){w.Write(t.Return39);w.Write(t.Observer39);w.Write(t.Assisted39);w.Write(t.TrafficOffset39);}
                w.Flush();
                byte[] body=buf.ToArray();
                w.Write(Check(body,body.Length));w.Flush();
                return buf.ToArray();
            }
        }

        internal static DecodeStatus Decode(byte[] bytes,long expectedEpoch,long expectedSequence,out RunRecord value,out ushort version,bool practice=false)
        {
            value=default;version=0;
            if(bytes==null || bytes.Length<36 || bytes.Length>MaxBytes) return DecodeStatus.Invalid;
            try
            {
                using(var b=new MemoryStream(bytes,false))
                using(var r=new BinaryReader(b))
                {
                    if(r.ReadUInt32()!=Magic)return DecodeStatus.Invalid;
                    version=r.ReadUInt16();ushort flags=r.ReadUInt16();long e=r.ReadInt64(),s=r.ReadInt64();
                    if(e!=expectedEpoch || s!=expectedSequence)return DecodeStatus.Invalid;
                    b.Position=bytes.Length-4;
                    if(r.ReadUInt32()!=Check(bytes,bytes.Length-4)) return DecodeStatus.Invalid;
                    if(version>Current) return DecodeStatus.Newer;
                    if(version<1) return DecodeStatus.Older;
                    if(flags!=0) return DecodeStatus.Invalid;
                    b.Position=24;var data=new RunRecord();data.UtcTicks=r.ReadInt64();
                    var t=new TripSnapshot();
                    t.State=(RunState)r.ReadByte();t.Position=r.ReadSingle();t.Speed=r.ReadSingle();t.Direction=r.ReadSByte();
                    t.Power=r.ReadSingle();t.Brake=r.ReadSingle();t.Cylinder=r.ReadSingle();t.Emergency=Flag(r);t.Emergencies=r.ReadInt32();
                    t.Delayed=Flag(r);t.Red=Flag(r);t.HeldTicks=r.ReadInt32();t.DwellTicks=r.ReadInt32();t.DoorTicks=r.ReadInt32();
                    t.Doors=(DoorPhase)r.ReadByte();t.ServiceStop=(PlatformStop)r.ReadByte();t.Elapsed=r.ReadSingle();t.SpeedingTime=r.ReadSingle();t.Peak=r.ReadSingle();
                    var v=new ViewSnapshot();
                    v.ViewIndex=r.ReadByte();v.Yaw=r.ReadSingle();v.Pitch=r.ReadSingle();v.Ultra=Flag(r);v.Sound=Flag(r);v.FrameCap=r.ReadByte();
                    if(version>=2){v.CabFocus=Flag(r);v.Wipers=Flag(r);v.Sweep=r.ReadSingle();v.WasPaused=Flag(r);}else{v.WasPaused=true;}
                    if(version>=3){t.Journey=(JourneyId)r.ReadByte();t.MidServed=Flag(r);t.MidArrival=r.ReadSingle();t.MidDeparture=r.ReadSingle();t.MidError=r.ReadSingle();}
                    else t.Journey=t.Delayed?JourneyId.SignalHold:JourneyId.Clear;
                    if(version>=4){t.LakeServed=Flag(r);t.LakeArrival=r.ReadSingle();t.LakeDeparture=r.ReadSingle();t.LakeError=r.ReadSingle();}
                    else if(t.Journey==JourneyId.Coast705)return DecodeStatus.Invalid;
                    if(version>=5)t.OriginServed=Flag(r);
                    // Old versions never stored whether the optional first stop was served.
                    // An already exchanged car must not produce a new crowd on rollback.
                    else t.OriginServed=t.DwellTicks==Trip.BoardingTicks && t.State==RunState.Driving;
                    if(version>=6)
                    {
                        var env=new WeatherSnapshot();if(!WeatherChoice.TryUnpack(r.ReadByte(),out env.Choice))return DecodeStatus.Invalid;
                        env.Frame=new WeatherFrame{Cloud=r.ReadSingle(),Rain=r.ReadSingle(),Dusk=r.ReadSingle(),Night=r.ReadSingle(),Wet=r.ReadSingle()};
                        env.RainTime=r.ReadSingle();env.Deposit=r.ReadSingle();if(Flag(r)){var map=r.ReadBytes(WindGlass.Cells);if(map.Length!=WindGlass.Cells)return DecodeStatus.Invalid;env.Glass=Convert.ToBase64String(map);}
                        v.Weather=env;
                    }
                    if(t.Journey==JourneyId.Meet707)
                    {
                        if(version<7)return DecodeStatus.Invalid;
                        t.Traffic=new MeetState{Began=Flag(r),EastClear=Flag(r),WestGranted=Flag(r),Exited=Flag(r),ArcPrecise=r.ReadDouble(),Speed=r.ReadSingle(),ReleaseAt=r.ReadSingle(),WestAt=r.ReadSingle(),WaitTicks=r.ReadInt32(),EastThrow=r.ReadByte(),WestThrow=r.ReadByte()};
                    }
                    if(version>=8){t.PantographDownTicks=r.ReadByte();t.PantographLowerRequested=Flag(r);}
                    if(version>=9){t.Crossing=Crossing38.Read(r);
                        if(version==9){bool wants=Crossing38.Wants(t.Position-MeetPlan.PlayerTail,t.Position+Line.LocoLength*.5f,t.Speed);
                            if(t.Journey==JourneyId.Meet707&&t.Traffic.Began&&!t.Traffic.Exited)
                                wants|=Crossing38.Wants(MeetPlan.Chain(t.Traffic.Arc)-Line.LocoLength*.5f,MeetPlan.TailS(t.Traffic),-t.Traffic.Speed);
                            t.Crossing.UpgradeR2(wants);}
                    }
                    if(version>=11){t.Return39=Flag(r);t.Observer39=Flag(r);t.Assisted39=Flag(r);t.TrafficOffset39=r.ReadSingle();}
                    if(b.Position!=bytes.Length-4) return DecodeStatus.Invalid;
                    data.Trip=t;data.View=v;if(!data.IsValid(practice)) return DecodeStatus.Invalid;
                    value=data;return DecodeStatus.Good;
                }
            }
            catch(EndOfStreamException){return DecodeStatus.Invalid;}
            catch(InvalidDataException){return DecodeStatus.Invalid;}
        }
    }
}
