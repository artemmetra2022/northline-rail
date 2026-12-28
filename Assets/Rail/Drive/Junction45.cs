using System;

namespace RailSim
{
    // Distance along each route is measured on its own centreline. Two circular
    // arcs and a tangent give a parallel approach without stretching the train.
    internal static class Junction45
    {
        internal const int Toe=5650, Yard=6650, Grove=7100, Kamenka=7600;
        internal const string GroveName="Берёзовая Роща", KamenkaName="Каменка";
        internal const int Ramp=125, Tangent=750;
        const double Radius=1250, Angle=Ramp/Radius;
        internal static void Offset(float s,out float x,out float dz,out float yaw,bool yard=false)
        {
            // The western platform road shifts 4.10 m over two 75 m arcs.
            if(yard){
                const double r=1372;
                double t=Math.Max(0,Math.Min(150,s-Yard)), turn=Math.Min(t,150-t)/r;
                double shift=r*(1-Math.Cos(turn)),loss=r*Math.Sin(turn)-turn*r;
                yaw=(float)-turn;
                x=(float)(t<=75?-shift:shift-2*r*(1-Math.Cos(75/r)));
                dz=(float)(t<=75?loss:2*(r*Math.Sin(75/r)-75)-loss);
                return;
            }
            double u=Math.Max(0,s-Toe), a=Math.Min(u,Ramp)/Radius;
            double mid=Math.Min(Tangent,Math.Max(0,u-Ramp));
            double end=Math.Min(Ramp,Math.Max(0,u-Ramp-Tangent)), b=Angle-end/Radius;
            yaw=(float)(a-end/Radius);
            x=(float)(Radius*(1-Math.Cos(a)+Math.Cos(b)-Math.Cos(Angle))+mid*Math.Sin(Angle));
            dz=(float)(Radius*(Math.Sin(a)-a+Math.Sin(Angle)-Math.Sin(b))+mid*(Math.Cos(Angle)-1)-end);
        }
    }
}
