using UnityEngine;

namespace RailSim
{
    public sealed partial class RailRoute
    {
        // A separate instance. The 5 km maximum and 500 m scenic buffer end
        // before Junction45.Toe; no stock junction flags or poses are mutated.
        internal RailRoute(RailRoute main,int shift79)
        {
            // Route the actual standard turnout kit onto the selected straight;
            // this table contains no position from the ordinary map.
            poses=new TrackPose[MeetPlan.Start+Origin+501];
            for(int i=0;i<poses.Length;i++)poses[i]=main.At(i-Origin+shift79);
        }
        internal RailRoute(StudioLine line)
        {
            poses??=new TrackPose[line.Length+Origin+501];
            int section=0, start=0, heading=0;
            Vector3 point=Vector3.back*Origin;
            for (int i=0;i<poses.Length;i++)
            {
                int s=i-Origin;
                if (section+1<line.Count && s>=start+line.Sections[section].Metres)
                {
                    start+=line.Sections[section].Metres;
                    heading+=line.Sections[section++].Turn;
                }
                var span=line.Sections[section];
                Quaternion Aim(float local)=>Quaternion.Euler(-Mathf.Asin(span.Grade(local))*Mathf.Rad2Deg,
                    heading+span.Heading(local),0);
                poses[i]=new TrackPose(point,Aim(s-start));
                point+=Aim(s-start+.5f)*Vector3.forward;
            }
        }
    }
}
