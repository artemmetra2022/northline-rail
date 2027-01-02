using System;
namespace RailSim
{
    // All reservations are expressed in the player's physical line chainage;
    // movement of №706 is integrated in its own (slightly different) siding arc.
    public static class MeetPlan
    {
        public const int LowJoin=3310,LowParallel=3460,HighParallel=4300,HighJoin=4450;
        public const float Spacing=7.20f;
        public const int LowClear=3480,HighClear=4280,WestHold=3570;
        public const int Start=5263,Leave=-430,Depart=267,ArrivalDue=500;
        public const int TrafCoaches=2,ThrowTicks=60;
        public const float TrafTail=65.2f,PlayerTail=119.4f;
        static readonly float[] arcs=Table();
        static float Quint(float u)=>u*u*u*(10+u*(-15+6*u));
        public static float Offset(float s)
        {
            if(s<=LowJoin||s>=HighJoin)return 0;
            if(s<LowParallel)return Spacing*Quint((s-LowJoin)/(LowParallel-LowJoin));
            if(s<=HighParallel)return Spacing;
            return Spacing*Quint((HighJoin-s)/(HighJoin-HighParallel));
        }
        public static float OffsetSlope(float s)
        {
            bool low=s>LowJoin&&s<LowParallel,high=s>HighParallel&&s<HighJoin;if(!low&&!high)return 0;
            float u=low?(s-LowJoin)/(LowParallel-LowJoin):(HighJoin-s)/(HighJoin-HighParallel);
            return (low?1f:-1f)*Spacing*30*u*u*(1-u)*(1-u)/150f;
        }
        static float Metric(float s)
        {
            // Derivative of the original 19-degree coastal bend (zero elsewhere on this siding).
            double yawPrime=s>3670&&s<5100?19*Math.PI/180*Math.PI/1430*Math.Sin(2*Math.PI*(s-3670)/1430):0;
            double grade=Line.Grade(s),h=Math.Sqrt(Math.Max(0,1-grade*grade))-Offset(s)*yawPrime,dx=OffsetSlope(s);
            return (float)Math.Sqrt(h*h+grade*grade+dx*dx);
        }
        // An editor loop is laid on a level tangent. Reusing the coastal
        // radius would vary the coupling length through the parallel track.
        static class Straight79 { internal static readonly float[] Arc=Table(true); }
        static float[] Table(bool straight=false)
        {
            var a=new float[HighJoin-LowJoin+1];double sum=LowJoin;a[0]=LowJoin;
            for(int i=1;i<a.Length;i++){
                float s=LowJoin+i-.5f;
                sum+=straight?(float)Math.Sqrt(1+OffsetSlope(s)*OffsetSlope(s)):Metric(s);
                a[i]=(float)sum;
            }
            return a;
        }
        public static float Arc(float s)=>Arc(s,arcs);
        internal static float FlatArc79(float s)=>Arc(s,Straight79.Arc);
        static float Arc(float s,float[] arcs)
        {
            if(s<=LowJoin)return s;if(s>=HighJoin)return arcs[arcs.Length-1]+s-HighJoin;
            float f=s-LowJoin;int i=(int)f;return arcs[i]+(arcs[i+1]-arcs[i])*(f-i);
        }
        public static float Chain(float a)=>Chain(a,arcs);
        internal static float FlatChain79(float s)=>Chain(s,Straight79.Arc);
        static float Chain(float a,float[] arcs)
        {
            if(a<=LowJoin)return a;int hi=arcs.Length-1;if(a>=arcs[hi])return HighJoin+(a-arcs[hi]);
            int lo=0;while(hi-lo>1){int m=(hi+lo)/2;if(arcs[m]<=a)lo=m;else hi=m;}
            return LowJoin+lo+(a-arcs[lo])/(arcs[hi]-arcs[lo]);
        }
        public static float TailS(MeetState s)=>Chain(s.Arc+TrafTail);
        internal static float FlatTail79(MeetState s)=>FlatChain79(s.Arc+TrafTail);
        public static bool Site(float s,float x)=>s>LowJoin-16&&s<HighJoin+16&&x>2.65f&&x<Math.Max(Offset(s),Math.Max(Offset(s-8),Offset(s+8)))+6.35f;
    }
    public struct MeetState
    {
        public bool Began,EastClear,WestGranted,Exited;
        public double ArcPrecise;
        public float Arc=> (float)ArcPrecise;
        public float Speed,ReleaseAt,WestAt;
        public int WaitTicks,EastThrow,WestThrow;
        public bool EastProved=>EastClear&&EastThrow==MeetPlan.ThrowTicks;
        public bool WestProved=>WestGranted&&WestThrow==MeetPlan.ThrowTicks;
        public static MeetState Initial=>new MeetState{ArcPrecise=MeetPlan.Arc(MeetPlan.Start)};
        public bool Holding=>Began&&!WestProved&&Speed==0&&Math.Abs(Arc-MeetPlan.Arc(MeetPlan.WestHold))<.035f;
        public bool Valid(float elapsed)
        {
            if(double.IsNaN(ArcPrecise)||double.IsInfinity(ArcPrecise)||ArcPrecise<MeetPlan.Leave-.01||ArcPrecise>MeetPlan.Arc(MeetPlan.Start)+.01 ||
               !Trip.Between(Speed,0,16.2f)||!Trip.Between(ReleaseAt,0,elapsed+.07f)||!Trip.Between(WestAt,0,elapsed+.07f)||
               WaitTicks<0||WaitTicks*Trip.StepSeconds>elapsed+.1f)return false;
            if(EastThrow<0||EastThrow>MeetPlan.ThrowTicks||WestThrow<0||WestThrow>MeetPlan.ThrowTicks||(!EastClear&&EastThrow!=0)||(!WestGranted&&WestThrow!=0))return false;
            if(!Began)return ArcPrecise==Initial.ArcPrecise&&Speed==0&&!EastClear&&!WestGranted&&!Exited&&ReleaseAt==0&&WestAt==0;
            if(elapsed+.05f<MeetPlan.Depart)return false;
            if(EastClear!=(MeetPlan.TailS(this)<=MeetPlan.HighClear) || (EastProved?ReleaseAt<MeetPlan.Depart:ReleaseAt!=0))return false;
            if(WestGranted && !EastClear || (!WestProved && Arc<MeetPlan.Arc(MeetPlan.WestHold)-.015f) || (WestProved?WestAt<MeetPlan.Depart:WestAt!=0))return false;
            return Exited?(WestGranted&&Math.Abs(Arc-MeetPlan.Leave)<.02f&&Speed==0):Arc>MeetPlan.Leave;
        }
        static float Restriction(float a)
        {
            float s=MeetPlan.Chain(a);
            float max=s>=CapePlan.Approach?40:s>MeetPlan.HighJoin+5?55:s>=MeetPlan.LowJoin-5?36:s>2650?40:58;
            // Do not engine-brake at the very first point of the turnout.
            if(s>MeetPlan.HighJoin+5)max=Math.Min(max,(float)Math.Sqrt(10*10+2*.55*Math.Max(0,a-MeetPlan.Arc(MeetPlan.HighJoin+5)))*3.6f);
            if(s>3160)max=Math.Min(max,(float)Math.Sqrt(10.9*10.9+2*.55*Math.Max(0,a-MeetPlan.Arc(3160)))*3.6f);
            return max/3.6f;
        }
        internal void Step(float elapsed,float playerCentre,bool playerStoppedAtRed)
        {
            StepRelative79(elapsed,playerCentre-MeetPlan.PlayerTail,playerStoppedAtRed,MeetPlan.Depart,MeetPlan.Leave,0,false);
        }
        // The interlocking is operated in local turnout coordinates. An
        // edited alignment supplies the actual tail, timetable and portal.
        internal void StepRelative79(float elapsed,float tail,bool playerStoppedAtRed,float depart,float leave,float speedCap,bool straight,float stopAt=float.NegativeInfinity)
        {
            if(playerStoppedAtRed && WaitTicks<int.MaxValue)WaitTicks++;
            if(Exited||elapsed<depart)return;
            Began=true;
            if(!EastClear && (straight?MeetPlan.FlatTail79(this):MeetPlan.TailS(this))<=MeetPlan.HighClear)EastClear=true;
            if(EastClear && !WestGranted && tail>=MeetPlan.LowClear+.25f)WestGranted=true;
            if(EastClear && EastThrow<MeetPlan.ThrowTicks && ++EastThrow==MeetPlan.ThrowTicks)ReleaseAt=elapsed;
            if(WestGranted && WestThrow<MeetPlan.ThrowTicks && ++WestThrow==MeetPlan.ThrowTicks)WestAt=elapsed;
            float stop=WestProved?Math.Max(leave,stopAt):straight?MeetPlan.FlatArc79(MeetPlan.WestHold):MeetPlan.Arc(MeetPlan.WestHold);
            double remain=Math.Max(0,ArcPrecise-stop);float want=Math.Min(speedCap>0?speedCap:Restriction(Arc),(float)Math.Sqrt(2*.58*remain));
            float old=Speed;Speed=old<want?Math.Min(want,old+.54f*Trip.StepSeconds):Math.Max(want,old-.79f*Trip.StepSeconds);
            double move=(old+Speed)*.5*Trip.StepSeconds;
            if(move>=remain){ArcPrecise=stop;Speed=0;if(WestProved&&stop==leave)Exited=true;}
            else ArcPrecise-=move;
            // This is physical rear clearance, not yet route authority: the 60-step
            // point motor must complete its visible throw before the signal opens.
            if(!EastClear && (straight?MeetPlan.FlatTail79(this):MeetPlan.TailS(this))<=MeetPlan.HighClear)EastClear=true;
        }
    }
}
