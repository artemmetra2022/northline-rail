using System;

namespace RailSim
{
    public static class DriveChecks
    {
        static int assertions;
        static void Require(bool condition, string message)
        {
            ++assertions;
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
            Require(trip.AtPlatform==PlatformStop.Sosnovaya && trip.CanOpenDoors && !trip.CanBoard,
                "Optional departure service is missing");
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
            for (int i=0; i<Trip.OpeningTicks+Trip.BoardingTicks; i++) trip.Step();
            Require(trip.CanCloseDoors && !trip.Finished && trip.Position==parked,"Manual closing prompt missing");
            trip.CloseDoors();
            for (int i=0; i<Trip.ClosingTicks; ++i) trip.Step();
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

        // Test-only state injection puts the nose exactly on each boundary, without
        // asking a numerical driver to park at a particular floating-point coordinate.
        static Trip Fixture(float position, float speed = 0, bool red = true, bool reverse = false)
        {
            var t = new Trip(red);
            if (reverse) t.ToggleDirection();
            typeof(Trip).GetProperty("Position").SetValue(t, position);
            typeof(Trip).GetProperty("Speed").SetValue(t, speed);
            return t;
        }

        static void SignalBoundaries()
        {
            foreach (float d in new[] { -1f, 0f, .01f, 9.99f, 10f, 10.01f, 60f, 109.99f, 110f, 110.01f, 115f })
            {
                var t = Fixture(Line.Signal - Line.LocoLength * .5f - d);
                bool allowed = d >= 10 && d <= 110;
                for (int i = 0; i < Trip.SignalTicks - 1; i++) t.Step();
                Require(t.Red && t.WaitingForSignal == allowed, "Early release or incorrect boundary: " + d);
                t.Step();
                Require((!t.Red) == allowed && !t.WaitingForSignal && t.SignalWait == 0, "Incorrect release/reset: " + d);
                if (allowed)
                {
                    t.SetPower(1);
                    for (int i=0; i<120; ++i) t.Step();
                    Require(t.Speed > 0 && !t.WaitingForSignal && t.SignalWait == 0, "Stale countdown after release");
                }
            }
            var moves = Fixture(Line.SignalStop);
            for (int i=0; i<200; i++) moves.Step();
            moves.SetPower(.4f); moves.Step();
            Require(moves.Red && !moves.WaitingForSignal && moves.SignalWait == 0, "Hold was not continuous");
            Console.WriteLine("PASS: nose boundaries, reset and exact eight-second stop");
        }

        static void ReverseTargets()
        {
            var recovery = Fixture(Line.Terminus+18, -7, false, true);
            recovery.NextTarget(out float d, out int limit);
            Require(d == 18 && limit == 0 && recovery.BrakeAdvised, "Missing brake curve while backing to platform");
            var buffer = Fixture(Line.ReverseStop+10,-5,false,true);
            buffer.NextTarget(out d, out limit);
            Require(d == 10 && limit == 0 && buffer.BrakeAdvised, "Missing rear boundary curve");
            var rollback = Fixture(365,-22,false);
            rollback.NextTarget(out d,out limit);
            Require(rollback.Reversing && d == 5 && limit == 60 && rollback.BrakeAdvised, "Signed speed on rollback");
            var red = Fixture(Line.Signal-Line.LocoLength*.5f-9,-1,true,true);
            red.NextTarget(out d,out limit);
            Require(d == 51 && limit == 0, "Reverse target before red");
            Console.WriteLine("PASS: reverse approach, rear boundary and rollback");
        }

        static void PresentationPolicy()
        {
            var rear61=new RearWindow61();
            rear61.Follow(1500,200,false,false);
            Require(rear61.Behind(800)==500,"rear starts at tail");
            rear61.Follow(1490,200,false,false);
            Require(rear61.Sign==1&&rear61.Reserve==0,"short station correction");
            rear61.Follow(1400,200,false,false);
            Require(rear61.Sign==1&&rear61.Reserve>0,"preload reverse");
            rear61.Follow(1349,200,false,false);
            Require(rear61.Sign==-1&&rear61.Behind(2000)>500,"reverse run");
            rear61.Follow(1349,200,false,true);
            Require(rear61.Behind(2000)==0,"free camera");
            rear61.Reset();rear61.Follow(2000,200,false,false);rear61.Follow(2000,200,true,false);
            Require(rear61.Sign==-1,"terminal swap");
            Require(RenderBudget.ValidRate(56)==60 && RenderBudget.NextRate(30)==60 &&
                RenderBudget.NextRate(60)==90 && RenderBudget.NextRate(90)==120 && RenderBudget.ValidRate(90)==90 && RenderBudget.NextRate(120)==30 &&
                Trip.StepSeconds==.02f,"Frame cap altered physics");
            foreach(bool ultra in new[] {true,false})
            {
                float n=ultra?42:27, f=ultra?100:66;
                Require(RenderBudget.Detail(n+2,0,ultra)==0 && RenderBudget.Detail(n-2,1,ultra)==1,"Near hysteresis");
                Require(RenderBudget.Detail(f+5,1,ultra)==1 && RenderBudget.Detail(f-5,2,ultra)==2,"Far hysteresis");
                Require(RenderBudget.Detail(0,2,ultra)==0 && RenderBudget.Detail(500,0,ultra)==2,"Camera jumps");
            }
            Console.WriteLine("PASS: frame rate persistence policy and LOD hysteresis");
        }

        static void TouchGestures()
        {
            var g=new CabGestures();
            Require(g.Begin(10,CabControl.DoorOpen,0,0,0) && g.Down(CabControl.DoorOpen),"No button capture");
            g.Begin(11,CabControl.DoorOpen,0,0,0);
            g.Advance(11,0,0,true,false,out CabMotion m);
            Require(!m.Tap && g.Down(CabControl.DoorOpen),"Second finger stole a switch");
            g.Advance(10,6,6,true,false,out m);
            Require(m.Tap && m.Control==CabControl.DoorOpen && !g.Down(CabControl.DoorOpen),"Tap ownership");
            g.Begin(2,CabControl.DoorClose,10,10,0);
            g.Advance(2,27,11,false,false,out m);Require(!m.Tap && m.PanX==17 && m.PanY==1,"Touch drag");
            g.Advance(2,10,10,true,false,out m);Require(!m.Tap,"Swipe returning to origin triggered a switch");
            g.Begin(1,CabControl.Power,0,0,.2f);g.Begin(2,CabControl.Brake,0,0,.8f);
            g.Advance(1,0,145,true,false,out m);Require(m.SetLever && m.LeverValue==1,"Final point not applied to power");
            g.Advance(2,0,-200,false,false,out m);Require(m.SetLever && m.LeverValue==0,"Brake clamp");
            g.Advance(2,0,200,true,true,out m);Require(!m.SetLever && !m.Tap && !g.Has(2),"Cancel changed controls");
            g.Begin(3,CabControl.Horn,0,0,0);g.Clear();Require(!g.Advance(3,0,0,true,false,out m),"Stale page tap");
            Require(!g.Begin(4,CabControl.None,5,5,0),"Blank area swallowed camera gesture");
            Console.WriteLine("PASS: physical cab multi-touch, tap/drag separation, release, cancellation");
        }

        static void DoorSafety()
        {
            foreach (bool terminus in new[] {false,true})
            {
                var t=Fixture(terminus ? Line.Terminus : 0,0,false);
                float parked=t.Position;
                Require(t.DoorsLocked && t.DoorTravel==0 && t.CanOpenDoors && !t.CanCloseDoors,"Wrong initial door state");
                t.OpenDoors(); t.OpenDoors(); t.CloseDoors();
                Require(t.State==RunState.Boarding && t.Doors==DoorPhase.Opening && !t.CanCloseDoors,"Door entry");
                for (int i=1;i<=Trip.OpeningTicks;++i)
                {
                    float prior=t.DoorTravel;
                    t.SetPower(1);t.ToggleDirection();t.SetBrake(0);t.CloseDoors();t.Step();
                    Require(t.Position==parked && t.Power==0 && t.Brake==1 && t.Direction==1 &&
                        t.DoorTravel>=prior && t.DoorTravel<=1 && !t.DoorsLocked,"Opening interlock");
                }
                Require(t.Doors==DoorPhase.Exchange && t.DoorTravel==1 && t.Dwell==0,"Exchange started before full open");
                for (int i=1;i<=Trip.BoardingTicks;i++)
                {
                    t.CloseDoors();t.Step();Require(t.DoorTravel==1 && t.Stopped && t.Position==parked,"Premature closure");
                }
                Require(t.CanCloseDoors,"Close not authorised after exchange");
                for(int i=0;i<500;i++){t.SetPower(1);t.Step();}
                Require(t.State==RunState.Boarding && !t.Finished && t.Power==0 && t.DoorTravel==1,"Automatic completion without lock");
                t.CloseDoors();
                for(int i=1;i<=Trip.ClosingTicks;i++)
                {
                    float p=t.DoorTravel;t.SetBrake(0);t.SetPower(1);t.OpenDoors();t.Step();
                    Require(t.Position==parked && t.Power==0 && t.Brake==1 && t.DoorTravel<=p &&
                        (t.DoorsLocked==(i==Trip.ClosingTicks)),"Closing interlock");
                }
                Require(t.DoorTravel==0 && t.Finished==terminus &&
                    t.State==(terminus ? RunState.Complete : RunState.Driving),"Wrong locked transition");
                if(!terminus)
                {
                    t.SetPower(1);Require(t.Power==0,"Brake was silently released");
                    t.SetBrake(0);t.SetPower(1);
                    AdvanceUntil(t,()=>t.Speed>1,6);
                    t.OpenDoors();Require(t.DoorsLocked,"Opened after departing");
                }
            }
            foreach (float s in new[] { -8.01f,-8f,0f,8f,8.01f,Line.SignalStop,2991.99f,2992f,3000f,3008f,3008.01f })
            {
                var t=Fixture(s,0,false);bool ok=Math.Abs(s)<=Line.Tolerance || Math.Abs(s-Line.Terminus)<=Line.Tolerance;
                t.OpenDoors();Require(!t.DoorsLocked==ok,"Stop tolerance "+s);
            }
            foreach(float velocity in new[]{-1f,-.001f,.001f,2f})
            {
                var t=Fixture(Line.Terminus,velocity,false);t.OpenDoors();Require(t.DoorsLocked,"Opened in motion");
            }
            var underPower=Fixture(0,0,false);underPower.SetPower(.1f);underPower.OpenDoors();Require(underPower.DoorsLocked,"Opened under traction");
            var emergency=Fixture(0,0,false);emergency.EmergencyButton();emergency.OpenDoors();Require(emergency.DoorsLocked,"Opened with emergency latched");
            // Motion is monotonic. Longitudinal translation starts only once the leaf clears the handrails.
            for(int coach=1;coach<=4;coach++)foreach(bool rear in new[]{false,true})
            {
                float oldPlug=0,oldSlide=0;
                for(int k=0;k<=1000;k++)
                {
                    DoorMotion.Travel(k/1000f,coach,rear,out float plug,out float slide);
                    Require(plug>=oldPlug && slide>=oldSlide && plug<=DoorMotion.PlugMetres && slide<=DoorMotion.SlideMetres,"Door travel");
                    Require(slide==0 || Math.Abs(plug-DoorMotion.PlugMetres)<.00001f,"Sliding before unplug");
                    oldPlug=plug;oldSlide=slide;
                }
                Require(oldPlug==DoorMotion.PlugMetres && oldSlide==DoorMotion.SlideMetres,"Incomplete stroke");
            }
            Console.WriteLine("PASS: departure/arrival service, geometry travel, interlocks and station boundaries");
        }

        static void FrameCadence()
        {
            // Integer units of 1/600 s let 30/60/120 display and 50 Hz physics coexist without drift.
            float result = -1;
            foreach (int fps in new[] { 30, 60, 120 })
            {
                var t = new Trip(false); t.SetPower(.4f);
                int accumulator=0, steps=0;
                for (int frame=0; frame<10*fps; frame++)
                {
                    accumulator += 600 / fps;
                    while (accumulator >= 12) { t.Step(); accumulator -= 12; ++steps; }
                }
                Require(steps == 500 && accumulator == 0 && (result < 0 || t.Position == result),
                    "Display cadence changed motion");
                result=t.Position;
            }
            Console.WriteLine("PASS: identical ten-second motion at 30, 60 and 120 display FPS");
        }

        public static void Run()
        {
            assertions=0;
            SignalBoundaries();
            ReverseTargets();
            PresentationPolicy();
            FrameCadence();
            DoorSafety();
            TouchGestures();CabInteractionChecks30.Run();PanelGestureChecks33.Run();AutostopAcceptance34.Run();
            PassengerRun(false);
            PassengerRun(true);
            EmergencyAndReverse();
            Violation(true, RunState.SignalPassed);
            Violation(false, RunState.Overrun);
            SaveChecks.Run();
            Local703Checks.Run();
            Legacy22Fixtures.Verify();
            Legacy23Fixtures.Verify();
            Legacy24Fixtures.Verify();
            Legacy25Fixtures.Verify();
            Legacy26Fixtures.Verify();
            Coast705Checks.Run();
            PassengerChecks.Run();
            WeatherChecks.Run();
            Meet707Checks.Run();
            PerformanceChecks.Run();
            GlassPerformanceChecks.Run();
            Legacy27Fixtures.Verify();Legacy29CabFixture.Verify();PracticeDriveChecks31.Run();RunSummaryChecks31.Run();PracticeStoreChecks31.Run();PracticeCadence31.Run();PantographChecks35.Run();
            Console.WriteLine($"PASS: {assertions} drive/gesture assertions.");
        }
    }
}
