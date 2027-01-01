using System;

namespace RailSim
{
    // Do not call Step(): native services have fixed signals, speed changes,
    // a level crossing and up to four hard-coded stops. Keep their *mechanics*.
    public sealed partial class Trip
    {
        // Present passengers against the standard 204 m town-deck sampler.
        // This is a presentation-only snapshot; it must not alter door timers.
        internal void CopyPlatform(Trip source,bool already)
        {
            State=source.State; Doors=source.Doors; doorTicks=source.doorTicks;
            dwellTicks=source.dwellTicks; Elapsed=source.Elapsed; LakeServed=already;
            ServiceStop=PlatformStop.Ozyornaya;
        }
        internal void StudioOpen()
        {
            if (State!=RunState.Driving || !Stopped || Power>0 || Emergency) return;
            ServiceStop=PlatformStop.None;
            Brake=1; doorTicks=dwellTicks=0;
            Doors=DoorPhase.Opening; State=RunState.Boarding;
        }
        internal void StudioStep(float grade,int speedLimit)
        {
            StepPantograph(); Elapsed+=StepSeconds;
            if (State==RunState.Boarding)
            {
                // None is neither a stock intermediate nor its terminus, so
                // the standard leaf/timer/interlock cycle returns to Driving.
                StepPlatform();
                return;
            }
            // The editor always wires the complete alignment, including both
            // end overruns. Never sample the legacy line's pantograph path.
            Integrate(grade,PantographRaisedCommand && PantographTravel==1?Power:0);
            Peak=Math.Max(Peak,Kmh);
            if (Kmh>speedLimit+1) SpeedingTime+=StepSeconds;
        }
    }

    internal sealed class StudioRun
    {
        internal readonly StudioLine Map;
        internal readonly Trip Engine = new Trip(JourneyId.Coast705);
        internal readonly Trip Actors = new Trip(JourneyId.Coast705);
        internal int NearestDeck(float position)
        {
            int best=0;
            for (int i=0;i<ends.Length;i++)
                if (Map.Sections[i].Station!="" && Math.Abs(position-ends[i])<Math.Abs(position-best)) best=ends[i];
            Actors.CopyPlatform(Engine,best<ends[goal] || Arrived);
            return best;
        }
        readonly bool[] released;
        readonly int[] ends;
        int goal, held;
        internal bool Pilot { get; private set; }
        internal int Served { get; private set; }
        internal string Result { get; private set; }
        internal bool Finished=>Result!=null;
        internal bool Arrived=>Served==Map.Stops-1;
        internal float Error { get; private set; }
        internal float Distance=>ends[goal]-Engine.Position;
        internal string Goal=>Map.Sections[goal].Station;
        internal int Index=>Map.SectionAt(Engine.Position);
        internal int Limit=>AtLimit(Index,Engine.Position);
        internal float Wait=>(Trip.SignalTicks-held)*Trip.StepSeconds;
        internal bool Waiting=>held>0;
        internal bool Ready=>Math.Abs(Distance)<=Line.Tolerance && Engine.Stopped && !Engine.Emergency && Engine.Power==0;
        internal int Score=>Math.Max(0,100-(int)Math.Round(Error*2+Engine.SpeedingTime+5*Engine.Emergencies));
        internal StudioRun(StudioLine line)
        {
            Map=line;
            released=new bool[line.Count];
            ends=new int[line.Count];
            for(int i=0;i<line.Count;i++) ends[i]=line.Start(i+1);
            while (line.Sections[goal].Station=="") goal++;
        }
        internal void TogglePilot()
        {
            if (Finished || Engine.Emergency) return;
            Pilot=!Pilot;
            Engine.SetPower(0);
        }
        internal void Emergency()
        {
            Pilot=false;
            Engine.EmergencyButton();
        }
        internal string DoorButton()
        {
            if (Pilot) return "Отключите автоведение.";
            if (Engine.CanCloseDoors) Engine.CloseDoors();
            else if (!Engine.DoorsLocked) return "Дождитесь окончания посадки.";
            else if (Ready) Engine.StudioOpen();
            else return "Остановитесь в пределах 8 м от ОП и снимите тягу.";
            return null;
        }
        int SignalAt(int index)=>ends[index]-Map.Sections[index].Metres+Map.Sections[index].Post;
        bool Hold(int i)=>Map.Sections[i].Signal==StudioSignal.Hold && !released[i];
        internal Aspect Light(int i)
        {
            if (Hold(i)) return Aspect.Stop;
            if (Map.Sections[i].Signal==StudioSignal.Yellow) return Aspect.Caution;
            for (int j=i+1;j<Map.Count;j++)
                if (Map.Sections[j].Signal!=StudioSignal.None) return Hold(j)?Aspect.Caution:Aspect.Clear;
            return Aspect.Clear;
        }
        internal int NextSignal
        {
            get
            {
                for (int i=Index;i<Map.Count;i++)
                    if (Map.Sections[i].Signal!=StudioSignal.None && SignalAt(i)>Engine.Front) return i;
                return -1;
            }
        }
        internal Aspect AspectAhead=>NextSignal<0?Aspect.Stop:Light(NextSignal);
        internal float SignalDistance=>NextSignal<0?Map.Length+60-Engine.Front:SignalAt(NextSignal)-Engine.Front;

        int AtLimit(int i,float s)
        {
            var section=Map.Sections[i];
            return section.Signal==StudioSignal.Yellow && s+Line.LocoLength/2>=SignalAt(i)?40:section.Speed;
        }
        // Most restrictive speed envelope, not just the first post. A hold
        // signal can lie in the following section even when it has no stop.
        internal float Envelope(out float range,out int limit)
        {
            float target=Distance;
            int restriction=0;
            float brake=.78f*Engine.Climate.Brake;
            float cap=brake*Math.Max(0,Distance-2);
            void Consider(float distance,int kmh)
            {
                if (distance<0 || distance>=Distance) return;
                float v=Math.Max(0,kmh-3)/3.6f;
                float candidate=v*v+brake*Math.Max(0,distance-2);
                if (candidate<cap || kmh==0 && distance<target)
                {
                    target=distance; restriction=kmh; cap=candidate;
                }
            }
            for (int i=Index;i<=goal;i++)
            {
                var s=Map.Sections[i];
                if (i>Index) Consider(ends[i-1]-Engine.Position,s.Speed);
                if (s.Signal==StudioSignal.Yellow) Consider(SignalAt(i)-Engine.Front,40);
                if (Hold(i)) Consider(Math.Max(0,SignalAt(i)-Engine.Front-18),0);
            }
            range=target; limit=restriction;
            return Math.Min((Limit-3)/3.6f,(float)Math.Sqrt(cap));
        }
        void Drive()
        {
            var t=Engine;
            if (t.CanCloseDoors) { t.CloseDoors(); return; }
            if (!t.DoorsLocked) return;
            if (t.Stopped && Math.Abs(Distance)<=Line.Tolerance)
            {
                t.SetPower(0); t.StudioOpen(); return;
            }
            bool back=Distance < -Line.Tolerance;
            int direction=back?-1:1;
            if (t.Direction!=direction)
            {
                t.SetBrake(1);
                if (t.Stopped) t.ToggleDirection();
                return;
            }
            float desired=back?1.6f:Envelope(out _,out _);
            float e=desired-t.Speed*direction;
            t.SetBrake(desired==0?1:Math.Max(0,-e*.86f));
            t.SetPower(Math.Max(0,e*.72f));
        }

        internal void Step(RailClimate climate)
        {
            if (Finished) return;
            var t=Engine;
            t.Climate=climate;
            if (Pilot) Drive();
            float s=t.Position;
            bool boarding=!t.DoorsLocked;
            t.StudioStep((Map.Grade(s)+Map.Grade(s-60)+Map.Grade(s-112))/3,Limit);
            if (boarding && t.DoorsLocked)
            {
                Error+=Math.Abs(Distance); Served++;
                if (goal==Map.Count-1) { Result="Рейс завершён"; return; }
                do { goal++; } while (Map.Sections[goal].Station=="");
                if (Pilot) t.SetBrake(0);
            }
            bool waiting=false;
            for (int i=0;i<Map.Count;i++)
            {
                if (!Hold(i)) continue;
                float gap=SignalAt(i)-t.Front;
                if (gap<=0) { Result="Проезд на красный"; return; }
                // Also let a manually stopped train recover at 0..10 m.
                if (t.Stopped && gap<=Line.WaitFar)
                {
                    waiting=true;
                    if (++held>=Trip.SignalTicks) { released[i]=true; held=0; }
                }
                break;
            }
            if (!waiting) held=0;
            if (Distance< -35) Result="Пропущена станция";
            if (t.Position<Line.ReverseBoundary) Result="Выезд за границу пути";
        }
    }
}
