using System;

namespace RailSim
{
    // Geometry and light selection consume the existing dispatch authority.
    // No motion state, signal timing, or persisted enum is changed.
    internal static class SignalAspect34
    {
        internal static Aspect Forward(int chainage,bool coast,bool red)
        {
            if(chainage==Line.Departure)return Aspect.Clear;
            if(chainage==Line.Exit)return coast?Aspect.Clear:Aspect.Stop;
            if(chainage==CapePlan.Exit)return Aspect.Stop;
            if(chainage==Line.Distant)return !coast&&red?Aspect.Caution:Aspect.Clear;
            if(chainage==Line.Signal)return !coast&&red?Aspect.Stop:Aspect.Clear;
            if(chainage==CapePlan.Distant)return coast&&red?Aspect.Caution:Aspect.Clear;
            if(chainage==CapePlan.Signal)return coast&&red?Aspect.Stop:Aspect.Clear;
            throw new ArgumentOutOfRangeException(nameof(chainage));
        }
        internal static Aspect Opposing(MeetState q,float tail)
            =>q.WestProved&&!q.Exited&&tail>MeetPlan.LowJoin-10?Aspect.Clear:Aspect.Stop;
        internal static Aspect Reverse(bool guard)=>guard?Aspect.Stop:Aspect.Clear;
    }
}
