using System;
namespace RailSim {
    // The two mirrored ladders share a diagonal stem. A branch is not a
    // straight line drawn between destinations; its toe is on the parent rail.
    internal static class SortPlan78 {
        internal const int West=3180,East=5180,Centre=4180,Toe=3480,Clear=4040,
            Leads=3380,Berth=4180,Count=14,EastToe=2*Centre-Toe;
        internal const float First=-12.50f,Step=5.60f;
        internal static int Point(int i)=>Toe+(i-1)*40;  // 1..13
        internal static float Axis(int road)=>First-Step*(road-1);
        internal static bool Reserve(float s,float x)=>s>West-32&&s<East+32&&x<0&&x>-115;
        internal static bool Static(int road)=>road==1||road==3||road==5||road==7||road==9||road==11||road==14;
        internal static int Stored(int road)=>Static(road)?road==1?16:road==3?14:road==5?12:road==7?18:road==9?15:road==11?11:13:0;
        internal static char Kind(int road,int i)=>road==1?'T':road==3?'B':road==5?'C':road==7?'P':
            road==9?(i<7?'C':'T'):road==11?'B':i<5?'P':i<10?'C':'B';
        internal static readonly string[] Names={"I","П1","П2","П3","С1","С2","С3","С4","С5","С6","С7","С8","О1","О2","О3"};
        // Integral of a ramp from zero to the 1:7.14 ladder inclination.
        static float Ease(float u)=>u<=0?0:u<40?u*u/80:u-20;
        internal static float X(float s,int road){
            if(road<=0)return 0;
            float u=Centre-Math.Abs(s-Centre);
            if(u<=West)return 0;
            if(u<West+160){
                float t=(u-West)/160;
                return First*t*t*(3-2*t);
            }
            return First-(Step/40)*(Ease(u-Toe)-Ease(u-Point(road)));
        }
        // TrackPose in RailRoute is integrated at one metre. Offset curves
        // differ in length by up to 6%; use their own arc for wheels/couplers.
        internal static float Heading(float s){
            if(s<3670||s>5100)return 0;
            double wave=Math.Sin(Math.PI*(s-3670)/1430);
            return (float)(wave*wave*19*Math.PI/180);
        }
        internal static float Rate(float s,int road)=>1-X(s,road)*(Heading(s+.5f)-Heading(s-.5f));
        internal static float Slope(float s,int road)=>(X(s+.5f,road)-X(s-.5f,road))/Rate(s,road);
        static readonly float[][] distance=new float[Count+1][];
        static float[] Table(int road){
            var a=distance[road];
            if(a!=null)return a;
            a=new float[East-West+1];a[0]=West;
            double v=West;
            for(int j=1;j<a.Length;j++){
                int s=West+j;
                float f=Rate(s-.5f,road),g=X(s,road)-X(s-1,road);
                v+=Math.Sqrt(f*f+g*g);a[j]=(float)v;
            }
            return distance[road]=a;
        }
        internal static float Arc(int road,float s){
            if(s<=West)return s;
            var a=Table(road);if(s>=East)return a[a.Length-1]+s-East;
            int i=(int)s-West;
            return a[i]+(a[i+1]-a[i])*(s-(West+i));
        }
        internal static float Chain(int road,float arc){
            if(arc<=West)return arc;
            var a=Table(road);int lo=0,hi=a.Length-1;
            if(arc>=a[hi])return East+arc-a[hi];
            while(hi-lo>1){int mid=(lo+hi)/2;if(a[mid]<=arc)lo=mid;else hi=mid;}
            return West+lo+(arc-a[lo])/(a[lo+1]-a[lo]);
        }
        internal static float Shuttle(float seconds){
            // Independent east shunter, protected C7 to the east draw-out only.
            float t=seconds%310f;
            t=Math.Max(0,Math.Min(1,(t<155?t-6:304-t)/143));
            return 4205+745*t*t*(3-2*t);
        }
    }
}
