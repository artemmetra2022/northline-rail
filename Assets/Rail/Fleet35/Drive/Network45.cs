using System;

namespace RailSim
{
    public sealed partial class FleetDrive35
    {
        float[] networkStops;
        string[] networkNames;
        internal bool Network=>networkStops!=null;
        internal int Origin45 {get;private set;}
        internal bool Diverging {get;private set;}
        internal bool Yard45=>Network&&!Diverging&&!PassengerService;
        internal float LineEnd=>Network?networkStops[networkStops.Length-1]:CapePlan.End;
        internal float WireEnd=>Network?LineEnd+150:PantographGeometry35.CoastWireEnd;
        internal string Terminus45=>Names[Return39?0:Names.Length-1];
        internal const int ShedCentre=-730;
        internal bool FromShed {get;private set;}
        internal bool GateLocked=>FromShed&&Elapsed<6;
        internal void StartInShed(){
            if(!Network||Return39||Origin45!=0||ticks!=0)return;
            FromShed=true;position=ShedCentre;phase=FleetPhase35.Running;
            power=0;brake=1;
        }
        internal float Progress45=>FromShed&&Position<0?0:(Return39?LineEnd-Position:Position-Stops[0])/(LineEnd-Stops[0]);
        internal float Mark45(int i)=>(Stops[i]-Stops[0])/(LineEnd-Stops[0]);
        internal static float Distance45(int origin,bool branch)=>
            (branch?Junction45.Kamenka:Junction45.Grove)-passengerStops[origin];
        internal static FleetDrive35 NetworkRun(Consist41 plan,int origin,bool branch,bool reverse,bool observe)
        {
            if(origin<0||origin>=passengerStops.Length)throw new ArgumentOutOfRangeException(nameof(origin));
            var r=FromConsist(plan);
            int n=r.PassengerService?passengerStops.Length-origin+1:2;
            r.Origin45=origin;r.networkStops=new float[n];r.networkNames=new string[n];
            Array.Copy(passengerStops,origin,r.networkStops,0,n-1);
            Array.Copy(passengerNames,origin,r.networkNames,0,n-1);
            r.Align45(branch);
            r.EdRearCab=r.Ed&&reverse;r.Return39=reverse;r.direction=r.CabSign39;r.rearDuty38=r.Freight&&reverse;
            r.position=reverse?r.LineEnd:r.networkStops[0];
            r.SetObserver39(observe);
            return r;
        }
        void Align45(bool branch)
        {
            Diverging=branch;
            int last=networkStops.Length-1;
            networkStops[last]=branch?Junction45.Kamenka:Junction45.Grove;
            networkNames[last]=branch?Junction45.KamenkaName:Junction45.GroveName;
        }
        // The entire consist is behind Front even when reversing. Never move
        // points under a vehicle or reroute a train approaching from a branch.
        internal bool CanThrow45=>Network&&!Finished&&!Return39&&Front<Junction45.Toe-35&&!CorridorTraffic56.JunctionReserved(CorridorTraffic);
        internal bool Throw45(){
            if(!CanThrow45)return false;
            Align45(!Diverging);return true;
        }
        internal Aspect Exit45=>Return39||Front>=CapePlan.Exit?Aspect.Stop:Diverging?Aspect.Caution:Aspect.Clear;
    }
}
