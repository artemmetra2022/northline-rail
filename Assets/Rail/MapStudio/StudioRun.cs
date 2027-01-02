using System;

namespace RailSim
{
    // One immutable editor revision, borrowed for the duration of a ride.
    // Motion, controllers, braking, passengers and scoring belong exclusively
    // to FleetDrive35. This is not a second train simulator.
    internal sealed partial class StudioRun
    {
        internal readonly StudioLine Map;
        readonly int[] ends;
        int held;
        internal bool Waiting=>held>0;
        internal string Result {get;private set;}
        internal StudioRun(StudioLine line)
        {
            Map=line;
            ends=new int[line.Count];
            for(int i=0;i<line.Count;i++)ends[i]=line.Start(i+1);
        }
        int SignalAt(int index)=>ends[index]-Map.Sections[index].Metres+Map.Sections[index].Post;
        public int NearestDeck(float position)
        {
            int best=0;
            for(int i=0;i<ends.Length;i++)
                if(Map.Sections[i].Station!=""&&Math.Abs(position-ends[i])<Math.Abs(position-best))best=ends[i];
            return best;
        }
        public float Offset(float s)=>TrackII79==null?0:MeetPlan.Offset(s-Shift79);
        public bool ClearForWalk(float s,float x)
        {
            int i=Map.SectionAt(s);
            var part=Map.Sections[i];
            if(part.Object!=StudioObject.None&&Math.Abs(s-Map.Start(i)-part.Site)<6){
                if(part.Object==StudioObject.Bridge){
                    if(Math.Abs(x)>11.6f||Math.Abs(Math.Abs(x)-8)<1.1f)return false;
                }else if(Math.Abs(x-part.Side*13)<4.6f)return false;
            }
            if(TrackII79==null||Traffic79.Exited)return true;
            float local=s-Shift79;
            return local<MeetPlan.FlatChain79(Traffic79.Arc)-12||local>MeetPlan.FlatTail79(Traffic79)+1||
                   Math.Abs(x-MeetPlan.Offset(local))>2.1f;
        }
    }
}
