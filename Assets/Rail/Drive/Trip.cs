using System;

namespace RailSim
{
    // Distances refer to the locomotive centre. Keep the simulation independent of Unity and frame rate.
    public static class Line
    {
        public const int Terminus = 3000;
        public const int LocoLength = 22;
        public const int Departure = 48;
        public const int Distant = 1250;
        public const int Signal = 1940;
        public const int Exit = Terminus + 50;
        public const int SignalStop = Signal - 25;
        public const int Tolerance = 8;
        public const int Schedule = 232;

        public static int Limit(float s)
        {
            if (s < 360) return 60;
            if (s < 2220) return 100;
            return s < 2650 ? 60 : 40;
        }

        public static float Grade(float s)
        {
            // Each hill joins the level station approaches with zero slope.
            if (s < 240 || s > 1740) return 0;
            return .009f * (float)Math.Sin((s - 240) * (2 * Math.PI / 1500));
        }
    }

    public enum RunState { Driving, Boarding, Complete, SignalPassed, Overrun, EndOfLine }
    public enum Aspect { Clear, Caution, Stop }

    public sealed class Trip
    {
        const float Mass = 342000f; // kg, locomotive and four occupied coaches (scenario estimates)
        const float ServiceDeceleration = 1.03f;
        const float EmergencyDeceleration = 1.48f;
        const float SignalDelay = 8;
        const float BoardingTime = 6;
        public const float StepSeconds = .02f;
        public RunState State { get; private set; }
        public float Position { get; private set; }
        public float Speed { get; private set; }
        public float Kmh => Math.Abs(Speed) * 3.6f;
        public int Direction { get; private set; } = 1;
        public float Power { get; private set; }
        public float Brake { get; private set; }
        public float Cylinder { get; private set; }
        public bool Emergency { get; private set; }
        public bool Red { get; private set; }
        public bool Delayed { get; }
        public float SignalWait { get; private set; }
        public float Dwell { get; private set; }
        public float Elapsed { get; private set; }
        public float SpeedingTime { get; private set; }
        public float Peak { get; private set; }
        public int Emergencies { get; private set; }
        public int Limit => Line.Limit(Position);
        public float Remaining => Line.Terminus - Position;
        public float Front => Position + Line.LocoLength * .5f;
        public Aspect NextAspect
        {
            get
            {
                if (Front < Line.Departure) return Aspect.Clear;
                if (Front < Line.Distant) return Red ? Aspect.Caution : Aspect.Clear;
                if (Front < Line.Signal) return Red ? Aspect.Stop : Aspect.Clear;
                return Aspect.Stop;
            }
        }
        public bool Stopped => Speed == 0;
        public bool CanBoard => State == RunState.Driving && Stopped && Math.Abs(Remaining) <= Line.Tolerance;
        public bool Finished => State != RunState.Driving && State != RunState.Boarding;
        public bool Speeding => Kmh > Limit + 1;
        public int Score => State == RunState.Complete ? Math.Max(0, 100 - (int)Math.Round(
            Math.Abs(Remaining) * 2 + SpeedingTime * 1.4f + Emergencies * 5 + Math.Max(0, Elapsed - Line.Schedule) * .25f)) : 0;

        public Trip(bool delay)
        {
            Delayed = Red = delay;
        }

        public void SetPower(float value)
        {
            if (State != RunState.Driving || Emergency || Brake > 0) return;
            Power = Math.Max(0, Math.Min(value, 1));
        }

        public void SetBrake(float value)
        {
            if (State != RunState.Driving || Emergency) return;
            Brake = Math.Max(0, Math.Min(value, 1));
            if (Brake > 0) Power = 0;
        }

        public void ToggleDirection()
        {
            if (State == RunState.Driving && Stopped && Power == 0 && !Emergency)
                Direction *= -1;
        }

        public void EmergencyButton()
        {
            if (State != RunState.Driving) return;
            if (Emergency)
            {
                if (Stopped)
                {
                    Emergency = false;
                    Brake = 0;
                }
                return;
            }
            SetBrake(1);
            Emergency = true;
            Emergencies++;
        }

        public void OpenDoors()
        {
            if (!CanBoard) return;
            Power = 0;
            Brake = 1;
            State = RunState.Boarding;
        }

        public void Step()
        {
            if (Finished) return;
            if (State == RunState.Boarding)
            {
                Dwell += StepSeconds;
                if (Dwell >= BoardingTime) State = RunState.Complete;
                return;
            }

            Elapsed += StepSeconds;
            Integrate();
            Peak = Math.Max(Peak, Kmh);
            if (Speeding) SpeedingTime += StepSeconds;
            if (Red)
            {
                if (Front >= Line.Signal) State = RunState.SignalPassed;
                if (Stopped && Position >= Line.Signal - 125 && Front < Line.Signal)
                {
                    SignalWait += StepSeconds;
                    if (SignalWait >= SignalDelay) Red = false;
                }
                else SignalWait = 0;
            }
            if (Position > Line.Terminus + 35) State = RunState.Overrun;
            if (Position < -62) State = RunState.EndOfLine;
        }

        void Integrate()
        {
            // Gradual fill and release, traction limited by force at low speed and by power at speed.
            float change = StepSeconds / (Emergency ? .48f : Brake > Cylinder ? 2.4f : 1.65f);
            Cylinder += Math.Max(-change, Math.Min(Brake - Cylinder, change));
            float v = Math.Abs(Speed);
            float force = Math.Min(310000, 6600000 / Math.Max(1, v)) * Power;
            float grade = (Line.Grade(Position) + Line.Grade(Position - 60) + Line.Grade(Position - 112)) / 3;
            float applied = Direction * force / Mass - 9.81f * grade;
            float resistance = (4800 + 130 * v + 10 * v * v) / Mass;
            float retardation = resistance + Cylinder * (Emergency ? EmergencyDeceleration : ServiceDeceleration);
            float next = Speed + applied * StepSeconds;
            // Friction can consume the available momentum but cannot reverse the train.
            next = Math.Sign(next) * Math.Max(0, Math.Abs(next) - retardation * StepSeconds);
            Position += (Speed + next) * (.5f * StepSeconds);
            Speed = next;
        }

        public void NextTarget(out float distance, out int limit)
        {
            if (Red)
            {
                distance = Line.SignalStop - Position;
                limit = 0;
            }
            else if (Position < 2220)
            {
                distance = 2220 - Position;
                limit = 60;
            }
            else if (Position < 2650)
            {
                distance = 2650 - Position;
                limit = 40;
            }
            else
            {
                distance = Remaining;
                limit = 0;
            }
        }

        public bool BrakeAdvised
        {
            get
            {
                NextTarget(out float distance, out int target);
                float desired = target / 3.6f;
                return Speed > desired + .35f && distance <= Speed * 2.4f + (Speed * Speed - desired * desired) / 1.28f;
            }
        }
    }
}
