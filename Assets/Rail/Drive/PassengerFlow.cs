using System;
namespace RailSim
{
    // A deterministic presentation sampler. No passenger can change the train's
    // mass, timetable, traction, signal or door state. Distances are rail chainage.
    public struct PassengerPose
    {
        public float S,X,Y,Yaw,Walk,Idle,Scale,Strength; public int Look,Coach;
        public bool Active,Onboard,Boarder,Rear;
    }
    public static class PassengerFlow
    {
        public const int Slots=8,Actors=4;
        public const float Queue=2.78f,Inside=.55f,Deck=1.066f,Floor=1.264f,DoorZ=11.95f;
        public static float Clamp(float x)=>Math.Max(0,Math.Min(1,x));
        static float E(float t){t=Clamp(t);return t*t*(3-2*t);}
        static float Mix(float a,float b,float t)=>a+(b-a)*t;
        static float Angle(float a,float b,float t){float d=(b-a+540)%360-180;return a+d*E(t);}
        static float Weight(float t,float span)=>E(Math.Min(t,span-t)/.16f);
        static float Along(float t,float d,float duration){return d*Clamp(t/duration);}
        public static bool Served(Trip t,PlatformStop p)=>p==t.StartStop39?t.OriginServed:p==PlatformStop.ForestHalt?t.MidServed:
            p==PlatformStop.Ozyornaya&&t.Coastal?t.LakeServed:t.State==RunState.Complete;
        public static PlatformStop Nearest(Trip trip,float centre)=>Nearest39(centre,trip.Local,trip.Coastal);
        public static PlatformStop Nearest39(float centre,bool local,bool coastal)
        {
            if(Math.Abs(centre)<392)return PlatformStop.Sosnovaya;
            if(local&&Math.Abs(centre-ServicePlan.Halt)<392)return PlatformStop.ForestHalt;
            if(Math.Abs(centre-Line.Terminus)<392)return PlatformStop.Ozyornaya;
            return coastal&&Math.Abs(centre-CapePlan.End)<392?PlatformStop.Cape:PlatformStop.None;
        }
        public static float Clock(Trip t,float substep=0)
        {
            float f=Clamp(substep)*Trip.StepSeconds;
            if(t.Doors==DoorPhase.Opening)return Math.Min(1.6f,t.DoorSeconds+f);
            if(t.Doors==DoorPhase.Exchange)return Math.Min(7.6f,1.6f+t.Dwell+f);
            if(t.Doors==DoorPhase.AwaitClose)return 7.6f;
            if(t.Doors==DoorPhase.Closing)return Math.Min(9.4f,7.6f+t.DoorSeconds+f);
            return 0;
        }
        public static float Plate(float travel)=>E((travel-.80f)/.20f);
        public static float Ramp(float x)=>Mix(Deck,Floor,Clamp((2.02f-x)/.72f));
        public static float DoorBehind(int coach,bool rear)=>11f+27.1f*(coach-.5f)+(rear?DoorZ:-DoorZ);
        public static int Detail(float d,int previous,bool ultra)
        {
            float boundary=ultra?49:33;if(previous==0)boundary+=3;else if(previous==1)boundary-=3;
            return d<boundary?0:1;
        }
        public static float Alpha(float d,bool ultra)=>Clamp(((ultra?155:106)-d)/(ultra?22:16));
        public static PassengerPose Sample(Trip t,PlatformStop p,int id,float trainCentre,float substep=0)
        {
            if(p==PlatformStop.None || id<0||id>=Slots)return default;
            int stat=(int)p;bool rear=p==PlatformStop.Ozyornaya||p==PlatformStop.Cape;
            int coach=id%4+1;float mark=CapePlan.MarkOf(p),offset=DoorBehind(coach,rear),nom=mark-offset;
            var a=new PassengerPose{Active=true,Coach=coach,Rear=rear,Look=(id+stat*2+(int)t.Journey)%3,
                Scale=.975f+.012f*((id*7+stat)%4),Idle=t.Elapsed+id*.81f+stat*.37f};
            if(id>=Actors)
            {
                a.S=mark-22-(id-Actors)*27.1f;a.X=3.92f;a.Y=Deck;a.Yaw=-76+((stat*11+id*13)%34);return a;
            }
            bool board=p==t.StartStop39 || (p!=t.Terminal && (id+stat)%2==0);
            bool already=Served(t,p),active=t.State==RunState.Boarding&&t.ServiceStop==p && !already;
            a.Boarder=board;
            float anchor=nom+(id%2==0?.14f:-.14f),door=trainCentre-offset;
            float now=active?Clock(t,substep):0;
            float wait=.09f+.035f*id;
            if((!active && !already && board) || (!active && already && !board))
            {a.S=anchor;a.X=Queue;a.Y=Deck;a.Yaw=-90;return a;}
            if((!active && already && board) || (!active && !already && !board))
            {a.S=door;a.X=Inside;a.Y=Floor;a.Yaw=board?-90:90;a.Onboard=true;return a;}
            if(board)
            {
                float dz=door-anchor;float along=Math.Abs(dz)/1.67f;
                float zYaw=dz<0?180:0;
                float zTime=now-wait-.10f;
                float stage=Math.Max(1.71f,wait+.10f+along+.15f);
                a.S=along<.001f?door:anchor+Along(zTime,dz,along);
                a.X=Mix(Queue,Inside,Clamp((now-stage)/1.56f));
                if(now>=stage)a.S=door;
                a.Y=Ramp(a.X);a.Onboard=a.X<1.17f;
                if(Math.Abs(dz)>.16f && zTime<along+.15f)
                    a.Yaw=zTime<0?Angle(-90,zYaw,(now-wait)/.10f):zTime<along?zYaw:Angle(zYaw,-90,(zTime-along)/.15f);
                else a.Yaw=-90;
                if(zTime>0 && zTime<along){a.Walk=(Math.Abs(a.S-anchor)+.01f);a.Strength=Weight(zTime,along);}
                if(now>stage && now<stage+1.56f){a.Walk=(Math.Abs(dz)+Queue-a.X+.01f);a.Strength=Weight(now-stage,1.56f);}
            }
            else
            {
                float cross=1.64f+id*.025f,duration=1.53f;
                a.X=Mix(Inside,Queue,Clamp((now-cross)/duration));
                float dz=anchor-door;float along=Math.Abs(dz)/2.02f,go=cross+duration+.17f,tm=now-go;
                a.S=door+(along>.001f?Along(tm,dz,along):0);
                if(tm>=along)a.S=anchor;
                a.Onboard=a.X<1.17f;a.Y=Ramp(a.X);
                float zYaw=dz<0?180:0;
                a.Yaw=now<=cross+duration?90:tm<0?Angle(90,zYaw,(tm+.17f)/.17f):
                    tm<along?zYaw:Angle(zYaw,-90,(tm-along)/.17f);
                if(now>cross&&now<cross+duration){a.Walk=(a.X-Inside+.01f);a.Strength=Weight(now-cross,duration);}
                if(tm>0&&tm<along){a.Walk=(Queue-Inside+Math.Abs(a.S-door)+.01f);a.Strength=Weight(tm,along);}
            }
            return a;
        }
    }
}
