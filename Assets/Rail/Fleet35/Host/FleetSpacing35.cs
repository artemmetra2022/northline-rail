using System;
namespace RailSim
{
    // Geometry-derived pitches; no legacy CoachPitch, DoorZ, TrafTail or Mk.707 position is silently reused.
    internal sealed class FleetSpacing35
    {
        readonly float[] offsets;internal float LeadLength{get;}internal float Length{get;}internal int Count=>offsets.Length;
        internal FleetSpacing35(float lead,params float[] lengths):this(lead,0f,lengths){}
        // Only this mixed-model connection needs a correction. Donor EP20+DD knuckles intersected by
        // 0.233..0.243 m on sampled curves. Distinct from wagon pitches, preserving all other couplings.
        internal static FleetSpacing35 Passenger(float lead,params float[] lengths)=>new FleetSpacing35(lead,FleetProfile36.PassengerGap,lengths);
        internal static FleetSpacing35 Tandem(float lead,float[] sizes)=>new FleetSpacing35(lead,lead,sizes);
        internal FleetSpacing35(Consist41 plan){
            LeadLength=plan.LeadLength;Length=plan.Length;
            offsets=new float[plan.Count];
            for(int i=0;i<plan.Count;i++)offsets[i]=plan.Offset(i);
        }
        FleetSpacing35(float lead,float firstGap,float[] lengths){
            if(!Valid(lead)||lengths==null||lengths.Length>Consist41.Limit)throw new ArgumentException("Fleet lead/pitches");
            LeadLength=lead;offsets=new float[lengths.Length];float end=lead*.5f+firstGap;
            for(int i=0;i<lengths.Length;i++){float pitch=lengths[i];if(!Valid(pitch))throw new ArgumentException("Fleet pitch");offsets[i]=end+pitch*.5f;end+=pitch;}
            Length=end+lead*.5f;
        }
        static bool Valid(float n)=>!float.IsNaN(n)&&!float.IsInfinity(n)&&n>=5&&n<=65;
        internal TrainLine76 Line76;
        internal bool East77;
        internal float Centre(float leadCentre,int i)=>leadCentre+(East77?1:-1)*(offsets[i]+(Line76?.Offset(i)??0));
        internal float DoorChain(float leadCentre,int i,float localZ)=>Centre(leadCentre,i)+localZ;
        internal float LeadEnd(float leadCentre)=>East77?leadCentre-LeadLength*.5f+Length+(Line76?.End??0):leadCentre+LeadLength*.5f;
        internal float LastEnd(float leadCentre)=>LeadEnd(leadCentre)-Length-(Line76?.End??0);
        internal float Midpoint(float leadCentre)=>LeadEnd(leadCentre)-Length*.5f;
    }
}
