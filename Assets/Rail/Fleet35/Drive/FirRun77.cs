using System;
namespace RailSim {
    public sealed partial class FleetDrive35 {
        internal FirYard77 Yard77 {get;private set;}
        internal bool Sorting77=>Yard77!=null&&!Yard77.Line;
        internal static FleetDrive35 Yelovaya77(){
            var r=RouteRun(new Consist41("M"),4,true,true,false,2);
            r.Yard77=new FirYard77(r);
            r.position=9468;r.rearDuty38=false;r.direction=0;
            r.power=0;r.brake=r.cylinder=1;r.Dispatch=null;
            r.Radio76("ДСП • Возьмите цистерны на II. Путь I оставьте свободным.");
            return r;
        }
        internal void SetDatum77(float at){position=at;speed=0;}
        // The manifest follows the same ordered car instances. Formation is
        // the fleet's immutable traction/braking projection, not a second train.
        internal void Bind77(){
            Formation=new Consist41(Yard77.Formation(Diesel?'M':'L'));
            Initialize76();
        }
        internal void ChangeEngine77(float at){
            SetDatum77(at);Diesel=EngineRunning=false;
            power=aux38=auxCylinder38=0;brake=cylinder=air=1;
            direction=0;raiseA=true;raiseB=false;contactA=contactB=false;pantoA=pantoB=0;
            rearDuty38=false;Bind77();
        }
        internal void Leave77(){
            rearDuty38=true;direction=-1;brake=cylinder=1;power=0;edValve=-1;loaded=true;
            // Start the opposing service only once shunting releases the route.
            Dispatch=new Dispatch76(true,0);
        }
        void SortingTick77(bool a,bool b){
            var y=Yard77;
            if(ticks<int.MaxValue)ticks++;
            if(!Diesel){
                pantoA=Math.Min(PantographTicks,pantoA+1);
                contactA=a&&raiseA&&pantoA==PantographTicks;contactB=b&&raiseB&&pantoB==PantographTicks;
            }
            y.Tick();
            double goal=y.Limit(Speed);
            bool accelerating=Math.Abs(goal)>Math.Abs(speed);
            // A low-speed governor, not a position animation. The same shunter
            // accelerates more slowly with 258 t of tanks on the east coupler.
            float effort=Diesel?100000:170000;
            float rate=accelerating?Math.Min(.52f,effort/MassKg):.77f;
            double prior=speed;
            speed=Approach(Speed,(float)goal,StepSeconds*rate);
            double dx=.5*(prior+speed)*StepSeconds;
            double safe=dx>=0?Math.Max(0,y.Gap-.025f):Math.Max(0,y.WestEnd-y.WestLimit);
            if(Math.Abs(dx)>safe){
                dx=Math.Sign(dx)*safe;speed=0;y.Hold();
            }
            y.Moved((float)dx,(float)(Math.Abs(prior)>Math.Abs(speed)?prior:speed));
            position+=dx;
            direction=y.Move!=0?y.Move:Math.Sign(speed);
            power=accelerating?Math.Min(1,MassKg*rate/effort):goal==0?0:.08f;
            brake=goal==0?y.TestDemand:accelerating?0:Math.Abs(speed)>Math.Abs(goal)?.40f:0;
            cylinder=Approach(cylinder,brake,StepSeconds*(brake>cylinder?.78f:1.2f));
            air=y.BrakeTest?y.Charge:1;
            Line76.Propagate(cylinder,false,false);
            acceleration=(float)((speed-prior)/StepSeconds);
            energy+=Math.Abs(dx)*power*effort/3600000;
        }
    }
}
