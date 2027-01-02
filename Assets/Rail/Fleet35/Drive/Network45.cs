using System;

namespace RailSim
{
    // Route-specific inputs only. Physics, vehicle controls, interlocks,
    // doors and the cab remain the standard fleet service.
    internal interface IStudioRoute79 : IStudioWalk79 {
        void Stops(out float[] distances,out string[] names);
        float Grade(float s);
        bool CrossingSound79(float a,float b,float offset);
        float PassingSound79(float s);
        int Limit(FleetDrive35 run);
        float Advisory(FleetDrive35 run,out float metres,out int speed);
        Aspect Signal(FleetDrive35 run,out float metres);
        void Tick(FleetDrive35 run);
        string AfterMove(FleetDrive35 run);
        string AdvisoryText {get;}
        PantographGeometry35.ContactSample Contact(float s,float travel,float half,float shoe);
    }
    public sealed partial class FleetDrive35
    {
        internal IStudioRoute79 Studio79 {get;private set;}
        internal static FleetDrive35 TestRide79(Consist41 plan,IStudioRoute79 route,bool pilot,bool reverse){
            var r=FromConsist(plan);
            r.Studio79=route;
            route.Stops(out r.networkStops,out r.networkNames);
            if(!r.PassengerService){
                int last=r.networkStops.Length-1;
                r.networkStops=new[]{r.networkStops[0],r.networkStops[last]};
                r.networkNames=new[]{r.networkNames[0],r.networkNames[last]};
            }
            r.EdRearCab=r.Ed&&reverse;r.Return39=reverse;
            r.direction=r.CabSign39;r.rearDuty38=r.Freight&&reverse;
            r.position=reverse?r.LineEnd:0;
            r.Initialize76();
            r.SetObserver39(pilot);
            return r;
        }
        internal float Tolerance79=>Studio79!=null?Line.Tolerance:StopTolerance;
        float[] networkStops;
        string[] networkNames;
        internal bool Network=>networkStops!=null;
        internal int Origin45 {get;private set;}
        internal int ExtensionStops {get;private set;}
        internal bool ExtendedLine=>ExtensionStops!=0;
        internal bool Diverging {get;private set;}
        internal bool Yard45=>Studio79==null&&Network&&!Diverging&&!PassengerService&&(Roster76&2)==0&&!Reassigned76;
        internal float LineEnd=>Network?networkStops[networkStops.Length-1]:CapePlan.End;
        internal float WireEnd=>Network?LineEnd+150:PantographGeometry35.CoastWireEnd;
        internal string Terminus45=>Names[Return39?0:Names.Length-1];
        internal const int ShedCentre=-730;
        internal bool FromShed {get;private set;}
        internal bool LeavingShed72=>FromShed&&Position<ShedCentre+42;
        internal bool GateLocked=>FromShed&&GateTime76<6;
        internal void StartInShed(){
            if(!Network||Return39||Origin45!=0||ticks!=0)return;
            // Car 0 is the powered end, irrespective of the last gallery/cab,
            // multiple-unit symmetry, or a locomotive hauled at the other end.
            FromShed=true;position=ShedCentre;phase=FleetPhase35.Running;
            EdRearCab=false;rearDuty38=false;direction=1;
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
            r.Initialize76();r.Schedule76(0);r.SetObserver39(observe);
            return r;
        }
        // Same chainage sequence as the right arm, extended past the old buffer.
        // A returning train uses its other cab; the physical car order stays fixed.
        static readonly float[] forestStops={0,ServicePlan.Halt,Line.Terminus,CapePlan.End,
            Junction45.Kamenka,Junction45.Olkhovo,Junction45.Yelovaya};
        static readonly string[] forestNames={"Сосновая",ServicePlan.HaltName,"Озёрная",CapePlan.Name,
            Junction45.KamenkaName,Junction45.OakName,Junction45.FirName};
        internal static string NetworkName(int index)=>forestNames[index];
        internal static float RouteDistance(int origin,bool branch,int extension)=>
            extension==0?Distance45(origin,branch):forestStops[4+extension]-forestStops[origin];
        internal static FleetDrive35 RouteRun(Consist41 plan,int origin,bool branch,bool reverse,bool observe,int extension)
        {
            if(extension==0)return NetworkRun(plan,origin,branch,reverse,observe);
            if(extension<1||extension>2||origin<0||origin>=4+extension||!branch)
                throw new ArgumentOutOfRangeException(nameof(extension));
            var r=FromConsist(plan);
            int last=4+extension,count=r.PassengerService?last-origin+1:2;
            r.Origin45=origin;r.Diverging=true;r.ExtensionStops=extension;
            r.networkStops=new float[count];r.networkNames=new string[count];
            for(int i=0;i<count;i++){
                int j=i==count-1?last:origin+i;
                r.networkStops[i]=forestStops[j];r.networkNames[i]=forestNames[j];
            }
            r.EdRearCab=r.Ed&&reverse;r.Return39=reverse;r.direction=r.CabSign39;r.rearDuty38=r.Freight&&reverse;
            r.position=reverse?r.LineEnd:r.networkStops[0];
            r.Initialize76();r.Schedule76(0);r.SetObserver39(observe);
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
        internal bool CanThrow45=>Studio79==null&&Network&&!ExtendedLine&&!Finished&&!Return39&&Front<Junction45.Toe-35&&!CorridorTraffic56.JunctionReserved(CorridorTraffic);
        internal bool Throw45(){
            if(!CanThrow45)return false;
            Align45(!Diverging);
            Radio76(Diverging?"ДНЦ • Маршрут изменён на Каменку.":Yard45?
                "ДНЦ • Изменение приёма: Берёзовая Роща, путь I.":"ДНЦ • Изменение приёма: Берёзовая Роща, путь II.");
            return true;
        }
        internal Aspect Exit45=>Return39||Front>=CapePlan.Exit?Aspect.Stop:Diverging?Aspect.Caution:Aspect.Clear;
    }
}
