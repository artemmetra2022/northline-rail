using System;
namespace RailSim
{
    // №705 is a distinct 5.4 km service. Existing save IDs and №703's 3 km
    // terminus do not change. Distances are centre chainages (signals use the nose).
    internal static class CapePlan
    {
        internal const string Name="Северный Мыс";
        internal const int End=5400, Exit=5450, Distant=3540, Signal=4020;
        internal const int LakeArrival=245, LakeDeparture=262, EndDue=477;
        internal const int Accel=3160, Slow=4540, Approach=5030;
        // First applicable row; subsequent rows are changes to the current limit.
        internal static readonly int[] Mark={0,360,ServicePlan.Approach,ServicePlan.Release,2220,2650,Accel,Slow,Approach};
        internal static readonly int[] Speed={60,100,50,100,60,40,85,65,40};
        internal static int Limit(float s)
        {for(int i=Mark.Length-1;i>0;i--)if(s>=Mark[i])return Speed[i];return Speed[0];}
        internal static bool Coastal(JourneyId j)=>j==JourneyId.Coast705||j==JourneyId.Meet707;
        internal static int EndOf(JourneyId j)=>Coastal(j)?End:Line.Terminus;
        internal static PlatformStop Terminal(JourneyId j)=>Coastal(j)?PlatformStop.Cape:PlatformStop.Ozyornaya;
        internal static int Due(JourneyId j)=>j==JourneyId.Meet707?MeetPlan.ArrivalDue:j==JourneyId.Coast705?EndDue:j==JourneyId.Local703?ServicePlan.FinalDue:Line.Schedule;
        internal static int MarkOf(PlatformStop p)=>p==PlatformStop.ForestHalt?ServicePlan.Halt:p==PlatformStop.Cape?End:p==PlatformStop.Ozyornaya?Line.Terminus:0;
        internal static float Grade(float s)=>s<3720||s>4980?0f:.006f*(float)Math.Sin((s-3720)*(2*Math.PI/1260));
        internal static void Target(Trip t,out float distance,out int limit)
        {
            float s=t.Position;int goal=MarkOf(t.Goal);limit=0;
            if(t.Reversing)
            {
                if(s>=goal-Line.Tolerance){distance=Math.Max(0,s-goal);return;}
                if(t.Red && t.SignalDistance>=0 && t.SignalDistance<=Line.WaitFar)
                {distance=Math.Max(0,(Line.WaitNear+Line.WaitFar)*.5f-t.SignalDistance);return;}
                for(int i=Mark.Length-1;i>0;i--)if(s>Mark[i] && Speed[i-1]<Speed[i])
                {distance=s-Mark[i];limit=Speed[i-1];return;}
                distance=Math.Max(0,s-Line.ReverseStop);return;
            }
            float stop=t.Red?Math.Min(goal,Signal-25):goal;
            for(int i=1;i<Mark.Length;i++)if(Mark[i]>s && Mark[i]<stop && Speed[i]<Speed[i-1])
            {distance=Mark[i]-s;limit=Speed[i];return;}
            distance=stop-s;
        }
    }
}
