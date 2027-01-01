using System;

namespace RailSim
{
    public sealed partial class FleetDrive35
    {
        internal readonly Adhesion78 Grip78=new Adhesion78(Consist41.Limit+1);
        internal float EdSand=>Grip78.SandSeconds;
        internal float WheelPower78=>EffectiveTraction*Grip78.PullRatio;
        internal int DrivenAxles78=>Ed?4*LiveMotors:VL10||Ermak?8:Diesel||Chs||!Freight?6:HelperLive?24:12;
        float PoweredKg78=>Ed?LiveMotors*Ed301.Mass('R'):Freight?LeadMass*(HelperLive?2:1):FleetProfile36.EP20Mass;
        int liveCars78;
        internal void Sand78(){
            if(!Observer39&&!Finished&&!ShiftBusy76&&!Sorting77&&!Serving&&!GateLocked)Grip78.Sand();
        }
        double Tractive78(double velocity)
        {
            Grip78.Begin(Climate,(float)velocity,Ermak||!Freight,Observer39);
            float demand=Ed?EdDemand:EffectiveTraction;
            double start=Ed?EdForce:Diesel?290000:Chs?300000:Ermak?348000:VL10?307000:Freight?340000:214000;
            double watts=Ed?LiveMotors*940000:Diesel?900000:Chs?5.1e6:Ermak?6.56e6:VL10?4.6e6:Freight?8.3e6:4.8e6;
            // Sand treats rail contact, not wire ice, a dead motor or a diesel's power ceiling.
            double request=Math.Min(start,watts/Math.Max(1,Math.Abs(velocity)))*demand;
            if(!Diesel)request*=1-.04f*Climate.Ice;
            if(HelperLive)request*=2;
            if(Duty==Duty40.Storm)request*=.8;
            return Grip78.Pull((float)request,PoweredKg78,DrivenAxles78,MassKg,Ermak||!Freight&&!Ed);
        }

        // Separate cylinder histories in a network train. Short and saved
        // services have no draft-gear model and use simultaneous application.
        double Brakes78(double airForce,ref double electric,ref double auxiliary,float mean)
        {
            if(airForce==0&&electric==0&&auxiliary==0){Grip78.Release();return 0;}
            airForce*=Grip78.PadFactor;
            auxiliary*=Grip78.PadFactor;
            if(Built){
                double total=0,recovered=0;
                for(int i=0;i<=Formation.Count;i++){
                    char type=Formation.Code[i];
                    float kg=i!=0?Formation.CarMass(i-1):Ed?Ed301.Mass('H'):Freight?LeadMass:FleetProfile36.EP20Mass;
                    int axles=type=='V'?12:type=='K'||type=='L'?8:type=='E'||type=='M'||type=='S'?6:4;
                    bool motor=Ed?type=='R':i==0;
                    float ratio=Line76==null?1:mean>0?Line76.Cylinder(i)/mean:0;
                    double pneumatic=airForce*ratio*Formation.BrakeShare78(i);
                    double regen=LiveMotors>0&&(liveCars78&(1<<i))!=0?electric/LiveMotors:0;
                    double request=pneumatic+regen+(i==0?auxiliary:0);
                    float grip=Grip78.Brake(i,(float)request,kg,axles,motor);
                    double applied=(pneumatic+regen)*grip;
                    total+=applied;recovered+=regen*grip;
                    if(i==0)auxiliary*=grip;
                    if(Line76!=null)Line76.SetBrake78(i,(float)applied);
                }
                electric=recovered;
                return total;
            }
            // Standard rakes: group the fixed wagons separately from the six
            // open cars. Their brake rigging is unchanged when coal is loaded.
            float lead=Freight?LeadMass:FleetProfile36.EP20Mass;
            int wheels=Diesel||!Freight?6:12;
            bool coal=Freight&&!Rescue&&Duty!=Duty40.Assist&&Duty!=Duty40.Shunt;
            float loose=coal?FleetProfile36.Pairs*(FleetProfile36.GondolaTare+(loaded?FleetProfile36.CoalPerCar:0)):0;
            float other=MassKg-lead-loose;
            double a=lead*(Freight?.98:1.04);
            double b=loose>0?FleetProfile36.Pairs*(FleetProfile36.GondolaTare*.94+(loaded?FleetProfile36.CoalPerCar*.74:0)):0;
            double c=Rescue?0:other*(Freight?coal?.90:.74:1.02);
            double q=airForce/(a+b+c);
            float local=Grip78.Brake(0,(float)(q*a+auxiliary),lead,wheels,true);
            auxiliary*=local;
            float cars=Grip78.Brake(1,(float)(q*b),loose,FleetProfile36.Pairs*4,false);
            int otherAxles=!Freight?4*FleetProfile36.CoachCount:
                coal?32+(Duty==Duty40.Double?12:0):
                Hooked40?(TowVL?12:22):Math.Max(4,WagonCount40*4);
            float rest=Grip78.Brake(2,(float)(q*c),other,otherAxles,false);
            return q*(a*local+b*cars+c*rest);
        }
    }
}
