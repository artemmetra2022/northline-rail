using System;

namespace RailSim
{
    public static class DriveChecks
    {
        static void Require(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException(message);
        }

        static void AdvanceUntil(Trip trip, Func<bool> done, int seconds)
        {
            int steps = (int)Math.Ceiling(seconds / Trip.StepSeconds);
            while (!done() && steps-- > 0)
                trip.Step();
            Require(done(), $"Timeout at {trip.Position:F1} m, {trip.Kmh:F1} km/h, {trip.State}");
        }

        // A test driver samples the controls five times per second, approaching a
        // lower limit or stop along a 0.58 m/s² service braking curve.
        static void Drive(Trip trip)
        {
            trip.NextTarget(out float distance, out int limit);
            double target = Math.Max(0, limit - 3) / 3.6;
            double approach = Math.Sqrt(target * target + 2 * .58 * Math.Max(0, distance - 2));
            double desired = Math.Min(approach, (trip.Limit - 3) / 3.6);
            float error = (float)desired - trip.Speed;
            trip.SetBrake(desired == 0 ? .8f : Math.Max(0f, -error * .75f));
            trip.SetPower(Math.Max(0f, error * .7f));
        }

        static void PassengerRun(bool delayed)
        {
            var trip = new Trip(delayed);
            trip.OpenDoors();
            Require(trip.State == RunState.Driving, "Doors opened away from the destination");
            int signalSteps = 0;
            bool sawCaution = false;
            bool sawStop = false;
            bool sawRelease = false;
            Require(trip.NextAspect == Aspect.Clear, "Departure must be clear");
            for (int step = 0; step < 20000 && !trip.Finished && !trip.CanBoard; ++step)
            {
                if (step % 10 == 0)
                    Drive(trip);
                bool waiting = trip.Red && trip.Stopped && Math.Abs(Line.SignalStop - trip.Position) < 8;
                if (waiting)
                    ++signalSteps;
                if (trip.Front < Line.Signal)
                {
                    sawCaution |= trip.NextAspect == Aspect.Caution;
                    sawStop |= trip.NextAspect == Aspect.Stop;
                    sawRelease |= sawStop && trip.NextAspect == Aspect.Clear;
                }
                trip.Step();
                Require(trip.Kmh <= trip.Limit, "Driver exceeded the posted limit");
                Require(trip.Speed >= 0f, "Unexpected rollback");
                Require(trip.Power == 0f || trip.Brake == 0f, "Simultaneous traction and brake");
            }
            Require(trip.CanBoard, $"Missed station at {trip.Position:F1} m ({trip.State})");
            Require(!trip.Red && (delayed ? signalSteps >= 399 : signalSteps == 0), "Incorrect signal hold");
            Require(sawCaution == delayed && sawStop == delayed && sawRelease == delayed, "Incorrect aspect sequence");
            Require(trip.NextAspect == Aspect.Stop, "Terminus exit must remain closed");
            Require(trip.Stopped && Math.Abs(trip.Remaining) <= Line.Tolerance, "Invalid stop");
            trip.OpenDoors();
            Require(trip.State == RunState.Boarding && trip.Brake > 0, "Boarding failed");
            float parked = trip.Position;
            trip.SetPower(1);
            AdvanceUntil(trip, () => trip.Finished, 7);
            Require(trip.State == RunState.Complete && trip.Position == parked, "Moved during boarding");
            Require(trip.Dwell >= 6 && trip.SpeedingTime == 0 && trip.Score > 0 && trip.Score <= 100,
                "Invalid result for completed run");
            Console.WriteLine($"PASS: delayed={delayed}, {trip.Elapsed:F1} s, {trip.Remaining:F1} m to mark, score {trip.Score}");
        }

        static void EmergencyAndReverse()
        {
            var trip = new Trip(false);
            trip.SetPower(1);
            trip.ToggleDirection();
            Require(trip.Direction == 1, "Reversed under traction");
            AdvanceUntil(trip, () => trip.Kmh > 40, 20);
            trip.SetPower(0);
            trip.ToggleDirection();
            Require(trip.Direction == 1, "Reversed while coasting");
            trip.EmergencyButton();
            trip.Step();
            Require(trip.Cylinder > 0 && trip.Cylinder < 1, "Instantaneous brake cylinder fill");
            trip.EmergencyButton();
            trip.SetBrake(0);
            trip.SetPower(1);
            Require(trip.Emergency && trip.Power == 0 && trip.Brake == 1, "Emergency interlock failed");
            AdvanceUntil(trip, () => trip.Stopped, 12);
            trip.ToggleDirection();
            Require(trip.Direction == 1 && trip.Emergencies == 1, "Emergency reset too early");
            trip.EmergencyButton();
            trip.ToggleDirection();
            Require(!trip.Emergency && trip.Direction == -1, "Reverser did not unlock");
            trip.SetPower(.8f);
            AdvanceUntil(trip, () => trip.Speed < -1f, 4);
            AdvanceUntil(trip, () => trip.Finished, 40);
            Require(trip.State == RunState.EndOfLine, "Reverse end of track not enforced");
            Console.WriteLine("PASS: emergency, direction lock, reverse");
        }

        static void Violation(bool delayed, RunState expected)
        {
            var trip = new Trip(delayed);
            trip.SetPower(1);
            AdvanceUntil(trip, () => trip.Finished, 180);
            Require(trip.State == expected && trip.Score == 0, $"Expected {expected}, got {trip.State}");
            float finalPosition = trip.Position;
            trip.Step();
            Require(trip.Position == finalPosition, "Finished simulation kept running");
            var restart = new Trip(trip.Delayed);
            Require(restart.State == RunState.Driving && restart.Position == 0 && restart.Stopped &&
                restart.Power == 0 && restart.Brake == 0 && restart.Elapsed == 0 && restart.Red == delayed &&
                restart.SpeedingTime == 0 && restart.SignalWait == 0, "Dirty restart");
            Console.WriteLine($"PASS: {expected} and restart");
        }

        public static void Run()
        {
            PassengerRun(false);
            PassengerRun(true);
            EmergencyAndReverse();
            Violation(true, RunState.SignalPassed);
            Violation(false, RunState.Overrun);
        }
    }
}
