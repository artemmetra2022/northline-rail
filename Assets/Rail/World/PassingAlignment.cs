using System;
using UnityEngine;
namespace RailSim
{
    internal static class PassingAlignment
    {
        internal static Vector3 Centre(RailRoute main,float s)
        {var f=main.At(s);return f.Position+f.Rotation*Vector3.right*MeetPlan.Offset(s);}
        internal static TrackPose At(RailRoute main,float s)
        {
            var a=main.At(s);if(s<=MeetPlan.LowJoin||s>=MeetPlan.HighJoin)return a;
            var tangent=Centre(main,s+.35f)-Centre(main,s-.35f);
            return new TrackPose(Centre(main,s),Quaternion.LookRotation(tangent,a.Rotation*Vector3.up));
        }
        internal static TrackPose West(RailRoute main,float arc)
        {
            var p=At(main,MeetPlan.Chain(arc));return new TrackPose(p.Position,p.Rotation*Quaternion.Euler(0,180,0));
        }
        internal static readonly float LowFrog=FindFrog(true),HighFrog=FindFrog(false);
        static float FindFrog(bool low)
        {
            float a=low?MeetPlan.LowJoin:MeetPlan.HighParallel,b=low?MeetPlan.LowParallel:MeetPlan.HighJoin;
            for(int i=0;i<24;i++){float mid=(a+b)*.5f;if((LeftRailX(mid)<.797f)==low)a=mid;else b=mid;}return (a+b)*.5f;
        }
        internal static float LeftRailX(float s)
        {float slope=MeetPlan.OffsetSlope(s);return MeetPlan.Offset(s)-.797f*(float)Math.Sqrt(1+slope*slope);}
        internal static int FrogStart(float mid)=>2*(int)Math.Floor((mid-2.8f)*.5f);
        internal static int FrogEnd(float mid)=>2*(int)Math.Ceiling((mid+2.8f)*.5f);
        internal static bool FrogCell(float s)=>(s>=FrogStart(LowFrog)&&s<FrogEnd(LowFrog))||(s>=FrogStart(HighFrog)&&s<FrogEnd(HighFrog));
        internal static bool HasFrog(int d)=>d<=FrogStart(LowFrog)&&d+100>=FrogEnd(LowFrog)||d<=FrogStart(HighFrog)&&d+100>=FrogEnd(HighFrog);
    }
}
