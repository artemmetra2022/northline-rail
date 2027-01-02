using System;

namespace RailSim
{
    // The two fouling zones are shared by both fleet paths. Only the
    // fully separated portion of the loop has independent block IDs.
    internal static class CorridorTraffic56
    {
        internal const int Count = 4;
        internal const int PacketSize = 4 + Count * 17 + 1;
        internal const byte PacketTag = 0x56;
        internal const int WestLimit = -500, EastLimit = 5740;
        const int MainLoop = 6, SideLoop = 7, WestPoints = 5, EastPoints = 8;
        static readonly float[] low = { WestLimit, 0, Line.Departure, Line.Signal, 3000, Line.Exit,
            MeetPlan.LowClear, MeetPlan.LowClear, MeetPlan.HighClear, MeetPlan.HighJoin, CapePlan.End, CapePlan.Exit, 1500 };
        static readonly float[] high = { 0, Line.Departure, 1500, 3000, Line.Exit, MeetPlan.LowClear,
            MeetPlan.HighClear, MeetPlan.HighClear, MeetPlan.HighJoin, CapePlan.End, CapePlan.Exit, EastLimit, Line.Signal };
        internal static bool West(int train,bool returning=false) => InLoop(train)!=returning;
        internal static bool Freight(int train) => train < 2;
        internal static bool InLoop(int train) => train % 2 == 0;
        static readonly TrafficDispatch56.Service[] timetable = {
            Service(0, 120,false), Service(1, 90,false), Service(2, 310,false), Service(3, 280,false)
        };

        static readonly TrafficDispatch56.Service[] returnTimetable = {
            Service(0, 120,true), Service(1, 90,true), Service(2, 310,true), Service(3, 280,true)
        };

        static TrafficDispatch56.Service Service(int index, int depart,bool returning)
        {
            bool west = West(index,returning), freight = Freight(index), side=InLoop(index);
            int loop=side?SideLoop:MainLoop;
            int[] order = west ? new[]{11,10,9,8,loop,5,4,3,12,2,1,0} : new[]{0,1,2,12,3,4,5,loop,8,9,10,11};
            var route = new TrafficDispatch56.Leg[order.Length];
            for (int i = 0; i < route.Length; i++)
            {
                int block = order[i];
                bool refuge = block == MainLoop || block == SideLoop || !side && (west ? block == 9 : block == 12 || block == 3) || i == route.Length - 1;
                float start = west ? high[block] : low[block], end = west ? low[block] : high[block];
                int dwell = !freight && (end == 1500 || end == 3000 || end == CapePlan.End || end == 0) ? 450 : block == MainLoop || block == SideLoop ? 100 : 0;
                route[i] = new TrafficDispatch56.Leg(block, start, end, refuge, dwell,
                    block==WestPoints||block==EastPoints ? MeetPlan.ThrowTicks : 0);
            }
            return new TrafficDispatch56.Service(depart * 50, freight ? 127 : 79, freight ? 305 : 360, freight, route);
        }

        internal static TrafficDispatch56 Create(bool returning=false) => new TrafficDispatch56(low.Length, returning?returnTimetable:timetable);

        internal static bool JunctionReserved(TrafficDispatch56 traffic) => traffic!=null&&traffic.Owner(11)>=0;

        internal static void Player(TrafficDispatch56 traffic, float tail, float front)
        {
            for (int i = 0; i < low.Length; i++)
                traffic.SetPlayer(i, i != SideLoop && front >= low[i] && tail <= high[i]);
        }

        internal static float Limit(TrafficDispatch56 traffic, float tail, float front, int direction)
        {
            float limit = float.PositiveInfinity;
            for (int i = 0; i < low.Length; i++)
                if (i != SideLoop && traffic.Owner(i) >= 0)
                {
                    float gap = direction > 0 ? low[i] - front : tail - high[i];
                    if (gap >= 0) limit = Math.Min(limit, Math.Max(0, gap - 1f));
                }
            return limit;
        }

        internal static Aspect AspectFor(TrafficDispatch56 traffic, int at, int direction, Aspect original)
        {
            if (traffic == null || original == Aspect.Stop) return original;
            int next = GameBlock39.Next(at, direction, true);
            if (next == int.MinValue) return original;
            if (Occupied(traffic, at, next)) return Aspect.Stop;
            int following = GameBlock39.Next(next, direction, true);
            return following != int.MinValue && Occupied(traffic, next, following) ? Aspect.Caution : original;
        }

        internal static bool Occupied(TrafficDispatch56 traffic, int a, int b)
        {
            float from = Math.Min(a,b), to = Math.Max(a,b);
            for (int i = 0; i < low.Length; i++)
                if (i != SideLoop && low[i] < to && high[i] > from && traffic.Owner(i) >= 0) return true;
            return false;
        }

        internal static float SidingPoints(TrafficDispatch56 traffic, bool west)
        {
            int owner = traffic.Owner(west ? WestPoints : EastPoints);
            if (owner < 0 || !InLoop(owner)) return 0;
            var state = traffic.Train(owner);
            return state.Phase == TrafficDispatch56.Phase.Aligning
                ? 1f - state.Dwell / (float)MeetPlan.ThrowTicks : 1;
        }
        internal static Aspect SidingExit(TrafficDispatch56 traffic,bool returning=false)
        {
            int owner = traffic.Owner(WestPoints);
            return !returning && owner >= 0 && InLoop(owner) && traffic.Train(owner).Phase != TrafficDispatch56.Phase.Aligning ? Aspect.Clear : Aspect.Stop;
        }

        internal static void Crossing(TrafficDispatch56 traffic, bool returning, ref bool request, ref bool occupied)
        {
            for (int i = 0; i < traffic.Count; i++)
            {
                var state = traffic.Train(i);
                if (state.Phase == TrafficDispatch56.Phase.Waiting || state.Phase == TrafficDispatch56.Phase.Exited) continue;
                float a = traffic.Chain(i), b = traffic.Chain(i, traffic.Length(i));
                float tail = Math.Min(a,b), head = Math.Max(a,b);
                request |= Crossing38.Wants(tail, head, state.Speed * (West(i,returning) ? -.05f : .05f));
                occupied |= Crossing38.Overlap(tail, head);
            }
        }
    }

    public sealed partial class FleetDrive35
    {
        internal TrafficDispatch56 CorridorTraffic { get; private set; }
        internal void EnableCorridorTraffic()
        {
            if (ticks != 0 || CorridorTraffic != null || CustomJob || Rescue || FreeTem) return;
            CorridorTraffic = CorridorTraffic56.Create(Return39);
        }
        void StepCorridorTraffic()
        {
            if (CorridorTraffic == null) return;
            // Do not admit a fresh AI route inside the player's braking distance.
            // Already granted routes retain ownership until their last axle clears.
            float approach=18f+Speed*Speed/.96f+Math.Abs(Speed)*1.5f;
            bool west=Stopped?Return39:Speed<0;
            CorridorTraffic56.Player(CorridorTraffic, Tail-(west?approach:0), Front+(west?0:approach));
            CorridorTraffic.Step();
        }
        double ApproachTraffic(double velocity,double next)
        {
            if((CorridorTraffic==null&&Dispatch==null&&!ExtendedLine&&!KamenkaSignals80.Active(this))||next==0)return next;
            int sign=Math.Sign(next);
            float gap=TrafficGap76(sign);
            if(float.IsPositiveInfinity(gap))return next;
            if(gap<=2.05f&&Math.Abs(velocity)<.05){power=0;if(Math.Abs(velocity)<.0096)return 0;}
            // Smooth approach to the stop line, including a one-tick allowance.
            double available=Math.Max(0,gap-2-Math.Abs(velocity)*StepSeconds);
            double permitted=Math.Sqrt(.96*available);
            if(Math.Abs(next)<=permitted)return next;
            double decel=Math.Abs(velocity)*Math.Abs(velocity)/(2*Math.Max(.1,available));
            double coast=Math.Max(0,Math.Abs(velocity)-Math.Min(1.05,Math.Max(.48,decel))*StepSeconds);
            return sign*Math.Min(Math.Abs(next),Math.Max(permitted,coast));
        }
        double GuardTrafficMovement(double delta)
        {
            if ((CorridorTraffic == null&&Dispatch==null&&!ExtendedLine&&!KamenkaSignals80.Active(this)) || delta == 0) return delta;
            int sign = Math.Sign(delta);
            return sign * Math.Min(Math.Abs(delta), TrafficGap76(sign));
        }
    }
}
