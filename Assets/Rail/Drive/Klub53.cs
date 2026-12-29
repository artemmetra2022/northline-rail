using System;

namespace RailSim
{
    // Simulation rules, in 50 Hz physics ticks. No wall clock or UI timers.
    internal sealed class Klub53
    {
        internal enum Fault { None, Vigilance, Speed, Signal }
        internal Fault TripReason {get;private set;}
        internal bool Active,Auto,Shunt,HasSignal,RedTarget;
        internal Aspect Code;
        internal int Allowed,Target,Actual,Remaining,CheckIn,Position,SignalMetres;
        internal bool Exceed;
        internal int Prompt {get;private set;}
        internal int Grace {get;private set;}
        internal int Events {get;private set;}
        internal bool Holding=>TripReason!=Fault.None;
        object service;
        int direction,elapsed,over,previousSignal;
        bool moving,previousRed,ack;
        Aspect prior;
        internal void Confirm(){if(Prompt>0)ack=true;}
        void Trip(Fault reason){
            TripReason=reason;Events++;Prompt=0;ack=false;
        }
        internal void Step(object run,bool enabled,bool automatic,bool shunt,int sign,
            float position,float kmh,float line,float distance,int target,Aspect code,float signal,
            float adhesion,bool freight,bool emergency,bool stopped)
        {
            if(service!=run){
                service=run;Events=0;TripReason=Fault.None;Active=false;
            }
            if(Holding&&stopped&&!emergency)TripReason=Fault.None;
            bool reset=!Active||direction!=sign||Auto!=automatic||Shunt!=shunt;
            Active=enabled||Holding;
            Auto=automatic;Shunt=shunt;direction=sign;
            if(reset||!Active||stopped||automatic||emergency){
                Prompt=elapsed=over=0;moving=previousRed=ack=false;
            }
            if(!Active)return;
            Code=code;HasSignal=!shunt&&signal>=0;
            SignalMetres=HasSignal?(int)signal:0;
            Actual=(int)Math.Round(kmh);Position=(int)Math.Round(position);
            // Station stops are advisory. Only a restrictive signal or track
            // speed reduction enforces the approach curve.
            double decel=(freight?.36:.52)*Math.Max(.5f,adhesion);
            double Curve(float metres,int endSpeed)=>Math.Sqrt(endSpeed*endSpeed+
                25.92*decel*Math.Max(0,metres-kmh/3.6*1.5));
            double allowed=shunt?Math.Min(25,line):line;
            if(!shunt&&target>0)allowed=Math.Min(allowed,Curve(distance,target));
            bool red=HasSignal&&code==Aspect.Stop;
            RedTarget=red&&(target<=0||signal<=distance||Curve(signal-8,0)<=allowed);
            if(red)allowed=Math.Min(allowed,Curve(signal-8,0));
            Target=shunt?(int)allowed:RedTarget?0:target;
            Remaining=(int)Math.Max(0,RedTarget?signal:distance);
            Allowed=(int)Math.Floor(allowed);
            Exceed=kmh>allowed+.5;
            int interval=shunt?1500:!HasSignal||code!=Aspect.Clear?1000:3000;
            CheckIn=Math.Max(0,interval-elapsed);
            Grace=0;
            if(stopped||automatic||emergency||Holding)return;
            if(previousRed&&previousSignal<=5&&(!HasSignal||signal>previousSignal+10)){
                Trip(Fault.Signal);return;
            }
            previousRed=red;previousSignal=SignalMetres;
            bool change=moving&&HasSignal&&code!=prior&&code!=Aspect.Clear;
            prior=code;
            if(ack){ack=false;Prompt=elapsed=0;}
            if(Prompt>0){
                if(--Prompt==0){Trip(Fault.Vigilance);return;}
            }else if(change||(!moving&&kmh>=3)||++elapsed>=interval){
                Prompt=300;elapsed=0;
            }
            if(kmh>=3)moving=true;
            if(kmh>allowed+(red?1:3)){
                int delay=red?50:150;
                Grace=Math.Max(0,delay-++over);
                if(over>=delay)Trip(red&&signal<=12?Fault.Signal:Fault.Speed);
            }else over=0;
        }
    }
}
