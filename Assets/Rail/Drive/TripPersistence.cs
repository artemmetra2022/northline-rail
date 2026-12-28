using System;

namespace RailSim
{
    // Pure, value-only data; a background writer never touches a Unity object or a live Trip.
    public struct TripSnapshot
    {
        public RunState State;
        public JourneyId Journey; public MeetState Traffic; public bool Return39,Observer39,Assisted39; public float TrafficOffset39;
        public bool OriginServed,LakeServed,MidServed;
        public float LakeArrival,LakeDeparture,LakeError;
        public float MidArrival,MidDeparture,MidError;
        public float Position, Speed, Power, Brake, Cylinder, Elapsed, SpeedingTime, Peak;
        public int Direction, Emergencies, HeldTicks, DwellTicks, DoorTicks;
        public bool Emergency, Red, Delayed;
        public int PantographDownTicks;
        public bool PantographLowerRequested; public Crossing38 Crossing;
        public DoorPhase Doors;
        public PlatformStop ServiceStop;
    }

    public sealed partial class Trip
    {
        public TripSnapshot Snapshot() => new TripSnapshot
        {
            Return39=Return39,Observer39=Observer39,Assisted39=Assisted39,TrafficOffset39=trafficOffset39,Crossing=CrossingState38,State=State, Journey=Journey,Traffic=traffic,OriginServed=OriginServed,LakeServed=LakeServed,LakeArrival=LakeArrival,LakeDeparture=LakeDeparture,LakeError=LakeError,MidServed=MidServed,MidArrival=MidArrival,MidDeparture=MidDeparture,MidError=MidError, Position=Position, Speed=Speed, Direction=Direction, Power=Power, Brake=Brake, Cylinder=Cylinder,
            Emergency=Emergency, Emergencies=Emergencies, Red=Red, Delayed=Delayed, HeldTicks=heldTicks,
            DwellTicks=dwellTicks, DoorTicks=doorTicks, Doors=Doors, ServiceStop=ServiceStop,
            Elapsed=Elapsed, SpeedingTime=SpeedingTime, Peak=Peak,
            PantographDownTicks=pantographDownTicks,PantographLowerRequested=pantographLowerRequested
        };

        internal static bool Between(float v,float lower,float upper) =>
            !float.IsNaN(v) && !float.IsInfinity(v) && v>=lower && v<=upper;

        public static bool ValidSnapshot(TripSnapshot r)=>ValidSnapshot(r,false);
        internal static bool ValidSnapshot(TripSnapshot r,bool practice)
        {
            if(r.Return39&&!practice){
                // Validate physical geometry at reversed stops before checking the shared door/brake schema.
                if(r.Red||r.HeldTicks!=0||!Between(r.TrafficOffset39,0,100000000)||r.Journey!=JourneyId.Meet707&&r.TrafficOffset39!=0)return false;
                if(!r.OriginServed && r.State==RunState.Boarding && r.ServiceStop==CapePlan.Terminal(r.Journey) && (r.MidServed||r.LakeServed))return false;
                bool c=CapePlan.Coastal(r.Journey),l=c||r.Journey==JourneyId.Local703;
                var goal=c&&!r.LakeServed?PlatformStop.Ozyornaya:l&&!r.MidServed?PlatformStop.ForestHalt:PlatformStop.Sosnovaya;
                if(r.Position<CapePlan.MarkOf(goal)-35 || c&&r.MidServed&&!r.LakeServed)return false;
                if(r.Journey==JourneyId.Meet707 && (!r.Traffic.Valid(r.Elapsed+r.TrafficOffset39)||!r.Traffic.EastProved||
                    !r.Traffic.Exited&&r.Position-MeetPlan.PlayerTail<MeetPlan.LowClear-.005f))return false;
                if(!LegEvent39(r,l,PlatformStop.ForestHalt,r.MidServed,r.MidArrival,r.MidDeparture,r.MidError)
                   ||!LegEvent39(r,c,PlatformStop.Ozyornaya,r.LakeServed,r.LakeArrival,r.LakeDeparture,r.LakeError))return false;
                if(r.State==RunState.Boarding&&((r.ServiceStop!=goal&&r.ServiceStop!=CapePlan.Terminal(r.Journey))||
                   Math.Abs(r.Position-CapePlan.MarkOf(r.ServiceStop))>Line.Tolerance))return false;
                // The baseline validator also checks every shared boundary (finite speed/inputs, moving doors,
                // dwell ticks, emergency, panto, crossing). Normalize only route-specific fields for that pass.
                if(!Between(r.Position,Line.ReverseBoundary,CapePlan.EndOf(r.Journey)+35))return false;
                if(r.Journey!=JourneyId.Meet707&&!r.Traffic.Equals(default(MeetState)))return false;
                if(!ServicePlan.Valid(r.Journey)||r.Delayed!=(r.Journey==JourneyId.SignalHold))return false;
                r.Return39=false;r.TrafficOffset39=0;r.Delayed=false;r.Journey=JourneyId.Clear;r.Traffic=default;
                r.MidServed=r.LakeServed=false;r.MidArrival=r.MidDeparture=r.LakeArrival=r.LakeDeparture=r.MidError=r.LakeError=0;
                r.Position=0;if(r.State==RunState.Boarding)r.ServiceStop=PlatformStop.Sosnovaya;
            }else if(r.Return39||r.TrafficOffset39!=0)return false;
            if(r.Observer39&&(r.Emergency||!r.Assisted39))return false;
            if(!r.Crossing.Valid||r.PantographDownTicks<0 || r.PantographDownTicks>PantographTransitionTicks)return false;
            if(r.State!=RunState.Driving && r.State!=RunState.Boarding) return false;
            if(!ServicePlan.Valid(r.Journey) || r.Delayed!=(r.Journey==JourneyId.SignalHold))return false;
            bool meet=r.Journey==JourneyId.Meet707,coast=CapePlan.Coastal(r.Journey);
            if(meet)
            {if(!r.Traffic.Valid(r.Elapsed) || r.Red!=(r.LakeServed&&!r.Traffic.EastProved) || r.HeldTicks!=0)return false;
             if(r.Traffic.WestGranted && (!r.LakeServed || !r.Traffic.Exited&&r.Position-MeetPlan.PlayerTail<MeetPlan.LowClear-.005f))return false;}
            else if(!r.Traffic.Equals(default(MeetState)))return false;
            bool local=r.Journey==JourneyId.Local703 || coast, servicingMid=r.State==RunState.Boarding && r.ServiceStop==PlatformStop.ForestHalt;
            if(!local && (r.MidServed||servicingMid||r.MidArrival!=0||r.MidDeparture!=0||r.MidError!=0))return false;
            if(local)
            {
                if(!Between(r.MidArrival,0,r.Elapsed+.05f) || !Between(r.MidDeparture,0,r.Elapsed+.05f) ||
                   !Between(r.MidError,0,Line.Tolerance) || (!practice && !r.MidServed && r.Position>ServicePlan.Halt+35))return false;
                if(r.MidServed)
                {if(servicingMid || r.MidDeparture<r.MidArrival || r.MidDeparture+.05f<ServicePlan.MidDepartureDue)return false;}
                else if(r.MidDeparture!=0 || (!servicingMid && (r.MidArrival!=0||r.MidError!=0)))return false;
            }
            bool lakeService=coast && r.State==RunState.Boarding && r.ServiceStop==PlatformStop.Ozyornaya;
            if(!coast && (r.LakeServed||r.LakeArrival!=0||r.LakeDeparture!=0||r.LakeError!=0))return false;
            if(coast)
            {
                if(!Between(r.LakeArrival,0,r.Elapsed+.05f) || !Between(r.LakeDeparture,0,r.Elapsed+.05f) ||
                   !Between(r.LakeError,0,Line.Tolerance) || (!practice && !r.LakeServed && r.Position>Line.Terminus+35))return false;
                if((r.LakeServed||lakeService) && (!r.MidServed || r.LakeArrival<r.MidDeparture))return false;
                if(r.LakeServed)
                {if(lakeService || r.LakeDeparture<r.LakeArrival || r.LakeDeparture+.05f<CapePlan.LakeDeparture)return false;}
                else if(r.Red || r.LakeDeparture!=0 || (!lakeService && (r.LakeArrival!=0 || r.LakeError!=0)))return false;
            }
            if(!Between(r.Position,practice?PracticeRearEdge31:Line.ReverseBoundary,practice?PracticeFrontEdge31(r.Journey):CapePlan.EndOf(r.Journey)+35) || !Between(r.Speed,-160,160) ||
               !Between(r.Power,0,1) || !Between(r.Brake,0,1) || !Between(r.Cylinder,0,1) ||
               !Between(r.Elapsed,0,100000000) || !Between(r.SpeedingTime,0,r.Elapsed+.05f) ||
               !Between(r.Peak,0,600) || r.Peak+.025f<Math.Abs(r.Speed)*3.6f || r.Emergencies<0 ||
               (r.Direction!=1 && r.Direction!=-1)) return false;
            if((r.Power>0 && r.Brake>0) || (r.Emergency && (r.Brake!=1 || r.Power!=0 || r.Emergencies==0))) return false;
            float noseDistance=(coast?CapePlan.Signal:Line.Signal)-(r.Position+Line.LocoLength*.5f);
            if(r.Red && ((!r.Delayed && !coast) || (!practice && noseDistance<=0))) return false;
            if(r.HeldTicks<0 || r.HeldTicks>=SignalTicks || (r.HeldTicks>0 && (!r.Red || r.Speed!=0 || !Line.InWaitWindow(noseDistance)))) return false;
            if(r.DwellTicks<0 || r.DwellTicks>BoardingTicks || r.DoorTicks<0) return false;
            if(r.State==RunState.Driving)
                return r.Doors==DoorPhase.Locked && r.ServiceStop==PlatformStop.None && r.DoorTicks==0 &&
                       (r.DwellTicks==0 || r.DwellTicks==BoardingTicks);
            if(r.Speed!=0 || r.Power!=0 || r.Brake!=1 || r.Emergency || r.HeldTicks!=0) return false;
            bool origin=r.ServiceStop==PlatformStop.Sosnovaya && Math.Abs(r.Position)<=Line.Tolerance;
            bool end=r.ServiceStop==CapePlan.Terminal(r.Journey) && Math.Abs(CapePlan.EndOf(r.Journey)-r.Position)<=Line.Tolerance;
            bool lake=lakeService && !r.LakeServed && Math.Abs(Line.Terminus-r.Position)<=Line.Tolerance &&
                Math.Abs(Math.Abs(Line.Terminus-r.Position)-r.LakeError)<=.0005f;
            bool mid=local && !r.MidServed && servicingMid && Math.Abs(r.Position-ServicePlan.Halt)<=Line.Tolerance &&
                Math.Abs(Math.Abs(r.Position-ServicePlan.Halt)-r.MidError)<=.0005f;
            if((!origin && !end && !mid && !lake) || (local && end && !r.MidServed) || (coast && end && !r.LakeServed)) return false;
            switch(r.Doors)
            {
                case DoorPhase.Opening: return r.DoorTicks<OpeningTicks && r.DwellTicks==0;
                case DoorPhase.Exchange: return r.DoorTicks==0 && r.DwellTicks<BoardingTicks;
                case DoorPhase.AwaitClose: return r.DoorTicks==0 && r.DwellTicks==BoardingTicks;
                case DoorPhase.Closing: return r.DoorTicks<ClosingTicks && r.DwellTicks==BoardingTicks;
                default: return false;
            }
        }

        static bool LegEvent39(TripSnapshot r,bool exists,PlatformStop p,bool served,float a,float d,float e){
            bool now=r.State==RunState.Boarding&&r.ServiceStop==p;
            if(!exists)return !served&&a==0&&d==0&&e==0;
            if(!Between(a,0,r.Elapsed+.05f)||!Between(d,0,r.Elapsed+.05f)||!Between(e,0,Line.Tolerance))return false;
            if(served)return !now&&a<=d&&d>0;
            if(now)return d==0&&Math.Abs(e-Math.Abs(r.Position-CapePlan.MarkOf(p)))<.001f;
            return a==0&&d==0&&e==0;
        }
        public static bool TryRestore(TripSnapshot r,out Trip trip)=>TryRestore(r,out trip,false);
        internal static bool TryRestore(TripSnapshot r,out Trip trip,bool practice)
        {
            trip=null;
            if(!ValidSnapshot(r,practice)) return false;
            trip=new Trip(r.Journey)
            {
                Return39=r.Return39,Observer39=r.Observer39,Assisted39=r.Assisted39,trafficOffset39=r.TrafficOffset39,CrossingState38=r.Crossing,State=r.State,traffic=r.Traffic,OriginServed=r.OriginServed,LakeServed=r.LakeServed,LakeArrival=r.LakeArrival,LakeDeparture=r.LakeDeparture,LakeError=r.LakeError,MidServed=r.MidServed,MidArrival=r.MidArrival,MidDeparture=r.MidDeparture,MidError=r.MidError, Position=r.Position, Speed=r.Speed, Direction=r.Direction,
                Power=r.Power, Brake=r.Brake, Cylinder=r.Cylinder, Emergency=r.Emergency, Emergencies=r.Emergencies,
                Red=r.Red, heldTicks=r.HeldTicks, dwellTicks=r.DwellTicks, doorTicks=r.DoorTicks,
                Doors=r.Doors, ServiceStop=r.ServiceStop, Elapsed=r.Elapsed, SpeedingTime=r.SpeedingTime, Peak=r.Peak,
                pantographDownTicks=r.PantographDownTicks,pantographLowerRequested=r.PantographLowerRequested
            };
            return true;
        }
    }

    public struct ViewSnapshot
    {
        public int ViewIndex, FrameCap;
        public WeatherSnapshot Weather;
        public bool CabFocus, Ultra, Sound, Wipers, WasPaused;
        public float Yaw, Pitch, Sweep;
        public bool Valid =>
            Weather.Valid && ViewIndex>=0 && ViewIndex<=12 && (!CabFocus || ViewIndex==0) &&
            (FrameCap==30 || FrameCap==60 || FrameCap==120) &&
            Trip.Between(Yaw,ViewIndex==0?-80:ViewIndex==4?-54:-180,ViewIndex==0?80:ViewIndex==4?54:180) &&
            Trip.Between(Pitch,ViewIndex==10?-89:ViewIndex==0?-30:-10,ViewIndex==10?89:36) && Trip.Between(Sweep,0,1) && Sweep<1;
    }

    public struct RunRecord
    {
        public TripSnapshot Trip;
        public ViewSnapshot View;
        public long UtcTicks;
        public bool Valid => IsValid(false);
        internal bool IsValid(bool practice) => RailSim.Trip.ValidSnapshot(Trip,practice) && View.Valid && UtcTicks>=0 && UtcTicks<=DateTime.MaxValue.Ticks;
    }
}
