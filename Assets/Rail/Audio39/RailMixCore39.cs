using System;
namespace RailSim {
    // All values are presentation only. Reservoir is a sound envelope, never a driving or brake calculation.
    internal enum Foley39 { HornEP,HornVL,Whistle,DriveEP,DriveVL,Roll,Vent,Charge,Compressor,Wind,Rain,JointA,JointB,DoorOpen,DoorClose,CollectorUp,CollectorDown,Emergency }
    [Flags] internal enum Trans39 { None=0, JointA=1,JointB=2,Open=4,Close=8,Up=16,Down=32,Dump=64 }
    internal struct Heard39 {
        public float EngineDist, BodyDist, DoorDist, EnginePan, BodyPan, DoorPan, Rain, Cloud;
        public int Room; // 0 outdoors, 1 cab, 2 passenger compartment
        public static Heard39 Cab=>new Heard39{Room=1};
    }
    internal struct TrainSound39 {
        public bool Freight, LiveA, LiveB, RaiseA, RaiseB, Emergency;
        public float Kmh,Pos,Power,Cylinder,Elapsed;
        public int Door; // signed +1 opening, -1 closing; zero at rest.
        internal static TrainSound39 From(Trip x)=>new TrainSound39{
            Kmh=x.Kmh,Pos=x.Position,Power=x.TractionPower,Cylinder=x.Cylinder,Elapsed=x.Elapsed,
            LiveA=x.PantographInContact,RaiseA=x.PantographRaisedCommand,Emergency=x.Emergency,
            Door=x.Doors==DoorPhase.Opening?1:x.Doors==DoorPhase.Closing?-1:0};
        internal static TrainSound39 From(FleetDrive35 x,float s)=>new TrainSound39{
            Freight=x.Kind==FleetJourney35.Freight,Kmh=x.Kmh,Pos=s,Power=x.EffectiveTraction,
            Cylinder=Math.Max(x.BrakeCylinder,x.AuxCylinder38*.72f),Elapsed=x.Elapsed,LiveA=x.ContactA,LiveB=x.ContactB,
            RaiseA=x.PantographACommand,RaiseB=x.PantographBCommand,Emergency=x.Emergency,
            Door=x.Doors==FleetDoor35.Opening?1:x.Doors==FleetDoor35.Closing?-1:0};
    }
    internal struct Levels39 {
        public float Motor,MotorPitch,Roll,RollPitch,Vent,Charge,Compressor,Rain,Wind,Joint,Door,Collector,Dump,Horn;
        public float EnginePan,BodyPan,DoorPan,MotorHz,HornHz;
        public Trans39 Hits;
    }
    internal sealed class RailMixCore39 {
        bool live,pump; float reservoir=.86f,pumpAge,vent,charge,clock,lastJoint=-2,lastPanto=-2;
        TrainSound39 prev;
        static float U(float f)=>Math.Max(0,Math.Min(1,f));
        static float Slew(float v,float target,float dt,float response)=>v+(target-v)*(1f-(float)Math.Exp(-response*dt));
        static float Dist(float m,float full,float reach){
            float d=Math.Max(0,m-full)/reach;return 1/(1+d*d);
        }
        public void Reset(){live=false;vent=charge=0;reservoir=.86f;pump=false;pumpAge=0;clock=0;lastJoint=lastPanto=-2;}
        public Levels39 Tick(TrainSound39 s,Heard39 h,bool on,float dt,float master){
            if(!on||master<=0){Reset();return default;}
            dt=Math.Max(0,Math.Min(.15f,dt));clock+=dt;
            // Do not turn a load/resume or teleported camera into a burst of contacts and door noises.
            bool seed=!live||s.Elapsed<prev.Elapsed||Math.Abs(s.Pos-prev.Pos)>12||s.Elapsed-prev.Elapsed>1.25f;
            if(seed){prev=s;live=true;vent=charge=0;lastJoint=clock-.11f;lastPanto=clock-.12f;}
            var hits=Trans39.None;float ds=s.Elapsed-prev.Elapsed;
            if(ds>0&&!seed){
                float c=s.Cylinder-prev.Cylinder, rate=c/Math.Max(ds,.008f);
                vent=Slew(vent,U(rate*1.6f),ds,rate>0?13:7);
                charge=Slew(charge,U(-rate*2.7f),ds,rate<0?13:6);
                reservoir-=.105f*Math.Abs(c);
                reservoir-=ds*(s.LiveA||s.LiveB?.0011f:.00045f);
                if(pump&&(s.LiveA||s.LiveB)){reservoir+=ds*.031f;pumpAge+=ds;}
                if(pump&&(reservoir>.94f&&pumpAge>2||!s.LiveA&&!s.LiveB))pump=false;
                if(!pump&&reservoir<.68f&&(s.LiveA||s.LiveB)){pump=true;pumpAge=0;}
                reservoir=Math.Max(.42f,Math.Min(.96f,reservoir));
            }
            if(!seed){
                if(s.Door!=prev.Door && s.Door!=0){hits|=s.Door>0?Trans39.Open:Trans39.Close;reservoir-=.023f;}
                if(s.Emergency&&!prev.Emergency)hits|=Trans39.Dump;
                if((prev.RaiseA!=s.RaiseA||prev.RaiseB!=s.RaiseB)&&clock-lastPanto>.10f){
                    hits|=(s.RaiseA&&!prev.RaiseA||s.RaiseB&&!prev.RaiseB)?Trans39.Up:Trans39.Down;lastPanto=clock;
                }
                if(s.Kmh>1.15f&&clock-lastJoint>.047f){
                    // Two axles per local bogie. Independent of direction. No taps at rest.
                    if(Math.Floor(s.Pos/25)!=Math.Floor(prev.Pos/25)){hits|=Trans39.JointA;lastJoint=clock;}
                    else if(Math.Floor((s.Pos-2.65f)/25)!=Math.Floor((prev.Pos-2.65f)/25)){hits|=Trans39.JointB;lastJoint=clock;}
                }
            }
            prev=s;master=U(master);
            float speed=U(s.Kmh/105),power=U(s.Power),rain=U(h.Rain),cloud=U(h.Cloud);
            bool cab=h.Room==1,coach=h.Room==2,room=cab||coach;
            float engine=Dist(h.EngineDist,9,47)*(cab?.63f:coach?.38f:1)*master,
                  body=Dist(h.BodyDist,6,49)*(room?.57f:1)*master,
                  doors=Dist(h.DoorDist,4,36)*(cab?.53f:coach?.93f:1)*master,
                  pressure=engine*(room?.76f:1);
            return new Levels39{
                Motor=(s.LiveA||s.LiveB)?engine*(.056f+power*(.23f+.16f*(float)Math.Sqrt(speed))):0,
                MotorPitch=(s.Freight?.68f:.78f)+(float)Math.Sqrt(speed)*(s.Freight?1.26f:1.55f)+.10f*power,
                Roll=body*(float)Math.Sqrt(speed)*.55f,RollPitch=.64f+.89f*speed,
                Vent=pressure*vent*.63f,Charge=pressure*charge*.49f,Compressor=pump?engine*.35f:0,
                Wind=master*(room?.07f:.18f)*(.23f+cloud*.4f+(room||h.BodyDist<20?speed*.40f:0)),
                Rain=master*rain*(room?.175f:.31f),Joint=body*U(.17f+(float)Math.Sqrt(speed)*.65f),
                Door=doors*.62f,Collector=engine*.53f,Dump=pressure*.78f,Horn=engine*(room?.92f:.82f),
                EnginePan=h.EnginePan*(room?.25f:.84f),BodyPan=h.BodyPan*(room?.24f:.75f),DoorPan=h.DoorPan*(room?.25f:.8f),
                MotorHz=room?(cab?2450:1800):Math.Max(2400,16500-45*h.EngineDist),
                HornHz=room?(cab?3150:1950):Math.Max(1700,17500-54*h.EngineDist),Hits=hits};
        }
    }
}
