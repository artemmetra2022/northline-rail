using System;

namespace RailSim
{
    // One metre of chainage is one metre of rail on both arms. Equal and
    // opposite headings put corresponding sleepers on the same terrain row.
    internal static class Junction45
    {
        internal const int Toe=5650, Yard=6650, Grove=7100, Kamenka=7600;
        internal const string GroveName="Берёзовая Роща", KamenkaName="Каменка";
        internal const int TunnelStart=6450,TunnelEnd=6950;
        internal const int GroveArc=6800, GroveCentre=7004, GroveArcEnd=7250;
        internal const double PlatformRadius=602.14;
        const double YardRadius=1372;
        internal static readonly double YardLoss=150-2*YardRadius*Math.Sin(75/YardRadius);
        internal static readonly double InnerRadius=PlatformRadius-2*YardRadius*(1-Math.Cos(75/YardRadius));
        // Keep the curved Grove and both terminal throats exactly as built.
        // Turn the outbound Kamenka tangent north before the two straight decks.
        internal const int ExtensionStart=7750, Straight=8610;
        internal const int Olkhovo=8900, Yelovaya=10100, RoadEnd=10250, LandEnd=10850;
        internal const int OakCentre=8810, FirCentre=10000, OakHalf=110, FirHalf=162;
        internal const string OakName="Ольхово", FirName="Еловая";
        internal static bool NearSite(float s,float pad)=>
            Math.Abs(s-OakCentre)<OakHalf+pad || Math.Abs(s-FirCentre)<FirHalf+pad;
        const int Samples=LandEnd-Toe+101;
        static readonly float[] east=new float[Samples],loss=new float[Samples],angle=new float[Samples];

        static Junction45(){
            double x=0,dz=0,a=0,entry=0;
            for(int i=1;i<Samples;i++){
                double u=i-.5;
                // Transition curves between circular arcs. Straight approach and
                // a constant tangent through the second set of points.
                double k=1.0/2500+(1.0/1060-1.0/2500)*Ramp(u,165,245)
                    -(1.0/1060+1.0/1600)*Ramp(u,655,745)
                    +Ramp(u,923,997)/1600;
                // The supplied station has concentric rails at 598.04 and
                // 602.14 m. Its complete deck fits inside the constant arc.
                if(u>=GroveArc-Toe&&u<GroveArcEnd-Toe)k=1/PlatformRadius;
                // Unwind the right road before the tangent at Kamenka.
                if(u>=GroveArcEnd-Toe)k=-(Ramp(u,1600,1620)-Ramp(u,1685,1730))/680;
                if(u>=ExtensionStart-Toe){
                    if(i==ExtensionStart-Toe+1)entry=a;
                    double t=Ramp(i+Toe,ExtensionStart,Straight);
                    k=entry*(1-t*t*(3-2*t))-a;
                }
                x+=Math.Sin(a+k*.5);dz+=Math.Cos(a+k*.5)-1;a+=k;
                east[i]=(float)x;loss[i]=(float)dz;angle[i]=(float)a;
            }
        }
        static double Ramp(double u,double a,double b)=>Math.Max(0,Math.Min(1,(u-a)/(b-a)));
        static float Sample(float[] v,float s){
            float d=Math.Max(0,Math.Min(Samples-1,s-Toe));int i=Math.Min((int)d,Samples-2);
            return v[i]+(v[i+1]-v[i])*(d-i);
        }
        internal static float East(float s)=>Sample(east,s);
        internal static float Heading(float s)=>Sample(angle,s);
        internal static float Loss(float s)=>Sample(loss,s);
        internal static void Offset(float s,out float x,out float dz,out float yaw,bool yard=false,bool branch=true)
        {
            float sign=branch&&!yard?1:-1;
            x=sign*East(s);dz=Loss(s);yaw=sign*Heading(s);
            if(!yard||s<=Yard)return;
            // Shift 4.10 m left in the local frame of the Grove tangent.
            const double r=YardRadius;
            double t=Math.Min(150,s-Yard),turn=Math.Min(t,150-t)/r;
            double side=r*(1-Math.Cos(turn)),along=r*Math.Sin(turn)-turn*r;
            if(t>75){side=2*r*(1-Math.Cos(75/r))-side;along=2*(r*Math.Sin(75/r)-75)-along;}
            double a=Heading(Yard);
            if(s>GroveArc){
                // Concentric roads have different arc lengths. Keep physical
                // distance on the inner road, including the turnout's small loss.
                double run=s-GroveArc, radius=PlatformRadius-side;
                // Finish the remaining 75 mm of tangent before entering the arc.
                turn=Math.Max(0,run-YardLoss)/radius;
                side+=radius*(1-Math.Cos(turn));
                along=run<YardLoss?run-YardLoss:radius*Math.Sin(turn);
                x=-East(GroveArc);
                dz=Loss(GroveArc)-(float)run;
                yaw=(float)-a;
            }
            x+=(float)(-side*Math.Cos(a)-along*Math.Sin(a));
            dz+=(float)(-side*Math.Sin(a)+along*Math.Cos(a));
            yaw-=(float)turn;
        }
    }
}
