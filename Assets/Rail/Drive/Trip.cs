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
        // The target is locomotive-centre chainage; the wait window is measured from the nose.
        public const int SignalStop = Signal - 25;
        public const int WaitNear = 10;
        public const int WaitFar = 110;
        public const int ReverseBoundary = -62;
        public const int ReverseStop = ReverseBoundary + 10;
        public static bool InWaitWindow(float metresToNose) => metresToNose >= WaitNear && metresToNose <= WaitFar;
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
            if(s>3650)return CapePlan.Grade(s);
            if (s < 240 || s > 1740) return 0;
            return .009f * (float)Math.Sin((s - 240) * (2 * Math.PI / 1500));
        }
    }

    public enum RunState { Driving, Boarding, Complete, SignalPassed, Overrun, EndOfLine, MissedIntermediate, ReverseBlockPassed }
    public enum Aspect { Clear, Caution, Stop }
    public enum PantographPhase { RaisedContact, RaisedNoContact, Raising, Lowering, Lowered }
    public enum DoorPhase { Locked, Opening, Exchange, AwaitClose, Closing }
    public enum PlatformStop { None, Sosnovaya, Ozyornaya, ForestHalt, Cape }

    public sealed partial class Trip
    {
        const float Mass = 342000f; // kg, locomotive and four occupied coaches (scenario estimates)
        const float ServiceDeceleration = 1.03f;
        const float EmergencyDeceleration = 1.48f;
        public const int SignalTicks = 400;  // 8 s at 50 Hz, no floating point drift.
        public const int BoardingTicks = 300;    // full-open exchange, 6 s at 50 Hz
        public const int OpeningTicks = 80;
        public const int ClosingTicks = 90;
        int heldTicks, dwellTicks, doorTicks;
        public const float StepSeconds = .02f;
        public RunState State { get; private set; }
        public float Position { get; private set; }
        public float Speed { get; private set; }
        public float Kmh => Math.Abs(Speed) * 3.6f;
        public int Direction { get; private set; } = 1;
        public float Power { get; private set; }
        // Integer animation ticks are deterministic in both driving modes and on resume.
        // Zero/default snapshot fields intentionally mean the original fully raised state.
        public const int PantographTransitionTicks = 100;
        int pantographDownTicks;
        bool pantographLowerRequested;
        public bool PantographRaisedCommand => !pantographLowerRequested;
        public float PantographTravel => 1f - pantographDownTicks / (float)PantographTransitionTicks;
        public bool PantographInContact => PantographGeometry35.HasContact(Journey,Position,PantographTravel);
        // Power is the driver's lever setting; traction is always gated separately.
        public float TractionPower => PantographRaisedCommand && PantographInContact ? Power : 0f;
        public PantographPhase PantographStatus => pantographLowerRequested ?
            (pantographDownTicks==PantographTransitionTicks?PantographPhase.Lowered:PantographPhase.Lowering) :
            pantographDownTicks!=0?PantographPhase.Raising :
            PantographInContact?PantographPhase.RaisedContact:PantographPhase.RaisedNoContact;

        public void SetPantograph(bool raised)
        {
            if(Finished)return;
            pantographLowerRequested=!raised;
        }

        void StepPantograph()
        {
            if(pantographLowerRequested)
            {
                if(pantographDownTicks<PantographTransitionTicks)++pantographDownTicks;
            }
            else if(pantographDownTicks>0)--pantographDownTicks;
        }
        public float Brake { get; private set; }
        public float Cylinder { get; private set; }
        public bool Emergency { get; private set; }
        public bool Red { get; private set; }
        public bool Delayed { get; }
        public JourneyId Journey { get; }
        public bool Coastal=>CapePlan.Coastal(Journey);
        public bool Meeting=>Journey==JourneyId.Meet707;
        MeetState traffic;
        public MeetState Traffic=>traffic;
        public float OppCentre=>MeetPlan.Chain(traffic.Arc);
        public float OppTail=>MeetPlan.TailS(traffic);
        public bool EastBlocked=>Meeting && !traffic.EastProved;
        public float DispatchWaitSeconds=>traffic.WaitTicks*StepSeconds;
        public bool WestGuard=>Meeting && traffic.WestGranted && !traffic.Exited;
        public string DispatchText=>!traffic.Began?"№706 отправится с Мыса в +04:27":traffic.Exited?"№706 освободил линию":traffic.Holding?"№706 ждёт на боковом пути":
            !traffic.EastClear?"№706 принимает боковой путь":!traffic.EastProved?"Хвост прошёл · перевод стрелки":!traffic.WestProved?"Встречный на боковом · главный свободен":
            OppCentre>MeetPlan.LowJoin?"№706 следует по боковому":"№706 проследовал к Сосновой";
        public bool Local => Journey==JourneyId.Local703 || Coastal;
        public int EndMark => CapePlan.EndOf(Journey);
        public int Due => CapePlan.Due(Journey);
        public PlatformStop Terminal => CapePlan.Terminal(Journey);
        public bool OriginServed { get; private set; }
        public float DoorSeconds => doorTicks*StepSeconds;
        public bool LakeServed { get; private set; }
        public float LakeArrival { get; private set; }
        public float LakeDeparture { get; private set; }
        public float LakeError { get; private set; }
        public int WorkingSignal => Coastal?CapePlan.Signal:Line.Signal;
        public int GoalDue => Goal==PlatformStop.ForestHalt?ServicePlan.MidArrivalDue:Coastal&&Goal==PlatformStop.Ozyornaya?CapePlan.LakeArrival:Due;
        public int DepartDue => ServiceStop==PlatformStop.Ozyornaya && Coastal?CapePlan.LakeDeparture:ServicePlan.MidDepartureDue;
        public bool AtIntermediate => ServiceStop==PlatformStop.ForestHalt || (ServiceStop==PlatformStop.Ozyornaya && Coastal);
        public bool MidServed { get; private set; }
        public float MidArrival { get; private set; }
        public float MidDeparture { get; private set; }
        public float MidError { get; private set; }
        public PlatformStop Goal => Local&&!MidServed ? PlatformStop.ForestHalt : Coastal&&!LakeServed?PlatformStop.Ozyornaya:Terminal;
        public string GoalName => ServicePlan.StopName(Goal);
        public float ToGoal => CapePlan.MarkOf(Goal)-Position;
        public bool CanServeGoal => CanOpenDoors && AtPlatform==Goal;
        public float DispatchWait => AtIntermediate && Doors==DoorPhase.AwaitClose
            ? Math.Max(0f,DepartDue-ClosingTicks*StepSeconds-Elapsed) : 0f;
        public float SignalWait => heldTicks * StepSeconds;
        public float WaitRemaining => (SignalTicks - heldTicks) * StepSeconds;
        public bool WaitingForSignal => Red && heldTicks > 0;
        public float Dwell => dwellTicks * StepSeconds;
        public DoorPhase Doors { get; private set; }
        public PlatformStop ServiceStop { get; private set; }
        public bool DoorsLocked => Doors == DoorPhase.Locked;
        public float DoorTravel
        {
            get
            {
                if (Doors == DoorPhase.Locked) return 0f;
                if (Doors == DoorPhase.Opening) return doorTicks / (float)OpeningTicks;
                if (Doors == DoorPhase.Closing) return 1f - doorTicks / (float)ClosingTicks;
                return 1f;
            }
        }
        public PlatformStop AtPlatform
        {
            get
            {
                if (Math.Abs(Position) <= Line.Tolerance) return PlatformStop.Sosnovaya;
                if(Math.Abs(ToGoal)<=Line.Tolerance)return Goal;
                return PlatformStop.None;
            }
        }
        public bool CanOpenDoors => State == RunState.Driving && DoorsLocked && Stopped && Power == 0 &&
                                    !Emergency && AtPlatform != PlatformStop.None;
        public bool CanCloseDoors => State == RunState.Boarding && Doors == DoorPhase.AwaitClose && DispatchWait<=0;
        public float ExchangeRemaining => (BoardingTicks - dwellTicks) * StepSeconds;
        public float Elapsed { get; private set; }
        public float SpeedingTime { get; private set; }
        public float Peak { get; private set; }
        public int Emergencies { get; private set; }
        public int Limit => Coastal?CapePlan.Limit(Position):Local && Position>=ServicePlan.Approach && Position<ServicePlan.Release ? ServicePlan.HaltLimit : Line.Limit(Position);
        public float Remaining => EndMark - Position;
        public float Front => Position + Line.LocoLength * .5f;
        public float SignalDistance => WorkingSignal - Front;
        // Actual direction of travel also covers gravity rollback; at rest use the reverser.
        public bool Reversing => Speed == 0 ? Direction < 0 : Speed < 0;
        public Aspect NextAspect
        {
            get
            {
                if(Coastal)
                {
                    if(Front<Line.Exit)return Aspect.Clear;
                    if(Front<CapePlan.Distant)return Red?Aspect.Caution:Aspect.Clear;
                    if(Front<CapePlan.Signal)return Red?Aspect.Stop:Aspect.Clear;
                    return Aspect.Stop;
                }
                if (Front < Line.Departure) return Aspect.Clear;
                if (Front < Line.Distant) return Red ? Aspect.Caution : Aspect.Clear;
                if (Front < Line.Signal) return Red ? Aspect.Stop : Aspect.Clear;
                return Aspect.Stop;
            }
        }
        public bool Stopped => Speed == 0;
        public bool CanBoard => CanOpenDoors && AtPlatform == Terminal;
        public bool Finished => State != RunState.Driving && State != RunState.Boarding;
        public bool Speeding => Kmh > Limit + 1;
        public int Score => State == RunState.Complete ? Math.Max(0, 100 - (int)Math.Round(
            Math.Abs(Remaining) * 2 + SpeedingTime * 1.4f + Emergencies * 5 + Math.Max(0, Elapsed - Due) * .25f
            + (Coastal ? LakeError + Math.Max(0f,LakeArrival-CapePlan.LakeArrival)*.15f : 0f)
            + (Local ? MidError + Math.Max(0f,MidArrival-ServicePlan.MidArrivalDue)*.15f : 0f))) : 0;

        public Trip(bool delay) : this(delay?JourneyId.SignalHold:JourneyId.Clear) { }
        public Trip(JourneyId journey)
        {
            if(!ServicePlan.Valid(journey))throw new ArgumentOutOfRangeException(nameof(journey));
            Journey=journey;Delayed=Red=journey==JourneyId.SignalHold;if(Meeting)traffic=MeetState.Initial;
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
            if (!CanOpenDoors) return;
            ServiceStop = AtPlatform;
            if(ServiceStop==PlatformStop.ForestHalt)
            {MidArrival=Elapsed;MidError=Math.Abs(Position-ServicePlan.Halt);}
            if(Coastal && ServiceStop==PlatformStop.Ozyornaya)
            {LakeArrival=Elapsed;LakeError=Math.Abs(Position-Line.Terminus);}
            Power = 0;
            Brake = 1;
            doorTicks = dwellTicks = 0;
            Doors = DoorPhase.Opening;
            State = RunState.Boarding;
        }

        public void CloseDoors()
        {
            if (!CanCloseDoors) return;
            Doors = DoorPhase.Closing;
            doorTicks = 0;
        }

        // All doors on the platform side must be locked before a train can move.
        // Real time spent in the optional initial service does not count towards the running timetable.
        void StepPlatform()
        {
            if(AtIntermediate)Elapsed+=StepSeconds;
            Cylinder = Math.Min(1f, Cylinder + StepSeconds / 2.4f);
            if (Doors == DoorPhase.Opening && ++doorTicks >= OpeningTicks)
            {
                Doors = DoorPhase.Exchange;
                doorTicks = 0;
            }
            else if (Doors == DoorPhase.Exchange && ++dwellTicks >= BoardingTicks)
            {
                Doors = DoorPhase.AwaitClose;
            }
            else if (Doors == DoorPhase.Closing && ++doorTicks >= ClosingTicks)
            {
                Doors = DoorPhase.Locked;
                doorTicks = 0;
                if(ServiceStop==PlatformStop.Sosnovaya)OriginServed=true;
                if(ServiceStop==PlatformStop.ForestHalt){MidServed=true;MidDeparture=Elapsed;}
                if(Coastal && ServiceStop==PlatformStop.Ozyornaya){LakeServed=true;LakeDeparture=Elapsed;Red=!Meeting || !traffic.EastProved;}
                State = ServiceStop == Terminal ? RunState.Complete : RunState.Driving;
                ServiceStop = PlatformStop.None;
            }
        }

        public Crossing38 CrossingState38;
        void RoadInputs38(out bool approaching,out bool occupies){
            float tail=Position-MeetPlan.PlayerTail,front=Front;
            approaching=Crossing38.Wants(tail,front,Speed);occupies=Crossing38.Overlap(tail,front);
            if(Meeting&&traffic.Began&&!traffic.Exited){float l=OppCentre-Line.LocoLength*.5f,h=OppTail;approaching|=Crossing38.Wants(l,h,-traffic.Speed);occupies|=Crossing38.Overlap(l,h);}
        }
        void RoadTick38(){RoadInputs38(out bool a,out bool b);CrossingState38.Step(a,b);}
        public Crossing38 VisibleCrossing38{get{var c=CrossingState38;if(!c.Started){RoadInputs38(out bool a,out bool b);c.Seed(a||b);}return c;}}
        public void Step()
        {
            if (Finished) return;
            RoadTick38();StepPantograph();
            if(Meeting && !(State==RunState.Boarding && (ServiceStop==PlatformStop.Sosnovaya||ServiceStop==Terminal)))
            {
                traffic.Step(Elapsed,Position,Red && Stopped && Line.InWaitWindow(SignalDistance));
                Red=LakeServed && !traffic.EastProved;
            }
            if (State == RunState.Boarding)
            {
                StepPlatform();
                return;
            }

            Elapsed += StepSeconds;
            Integrate();
            Peak = Math.Max(Peak, Kmh);
            if (Speeding) SpeedingTime += StepSeconds;
            if(Meeting && Red && Front>=WorkingSignal)State=RunState.SignalPassed;
            if(WestGuard && Speed<0 && Position-MeetPlan.PlayerTail<MeetPlan.LowClear)State=RunState.ReverseBlockPassed;
            if (Red && !Meeting)
            {
                if (Front >= WorkingSignal) State = RunState.SignalPassed;
                if (Stopped && Line.InWaitWindow(SignalDistance))
                {
                    if (++heldTicks >= SignalTicks)
                    {
                        Red = false;
                        heldTicks = 0;
                    }
                }
                else heldTicks = 0;
            }
            if(Local && !MidServed && Position>ServicePlan.Halt+35) State=RunState.MissedIntermediate;
            else if(Coastal && !LakeServed && Position>Line.Terminus+35)State=RunState.MissedIntermediate;
            else if (Position > EndMark + 35) State = RunState.Overrun;
            if (Position < Line.ReverseBoundary) State = RunState.EndOfLine;
        }

        void Integrate()
        {
            // Gradual fill and release, traction limited by force at low speed and by power at speed.
            float change = StepSeconds / (Emergency ? .48f : Brake > Cylinder ? 2.4f : 1.65f);
            Cylinder += Math.Max(-change, Math.Min(Brake - Cylinder, change));
            float v = Math.Abs(Speed);
            float force = Math.Min(310000, 6600000 / Math.Max(1, v)) * TractionPower;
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
            if(Coastal)
            {
                CapePlan.Target(this,out distance,out limit);
                if(WestGuard && Reversing)
                {float guard=Math.Max(0,Position-MeetPlan.PlayerTail-MeetPlan.LowClear-9f);if(guard<distance){distance=guard;limit=0;}}
                return;
            }
            if (Reversing)
            {
                limit = 0;
                if(Local && !MidServed && Position>=ServicePlan.Halt-Line.Tolerance)
                    distance=Math.Max(0f,Position-ServicePlan.Halt);
                else if (Position >= Line.Terminus - Line.Tolerance)
                    distance = Math.Max(0, Position - Line.Terminus);
                else if (Red && SignalDistance <= Line.WaitFar && SignalDistance >= 0)
                    distance = Math.Max(0, (Line.WaitNear + Line.WaitFar) * .5f - SignalDistance);
                else if(Local && Position>ServicePlan.Release)
                {distance=Position-ServicePlan.Release;limit=ServicePlan.HaltLimit;}
                else if (Position > 360)
                {
                    distance = Position - 360;
                    limit = 60;
                }
                else distance = Math.Max(0, Position - Line.ReverseStop);
                return;
            }
            if(Local && !MidServed)
            {
                if(Position<ServicePlan.Approach){distance=ServicePlan.Approach-Position;limit=ServicePlan.HaltLimit;}
                else{distance=ServicePlan.Halt-Position;limit=0;}
                return;
            }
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
                float speed = Math.Abs(Speed);
                return speed > desired + .35f && distance <= speed * 2.4f + (speed * speed - desired * desired) / 1.28f;
            }
        }
    }

    // Self-contained road scenery for the game. It reads rolling-stock envelopes; it never commands a train.
    public struct Crossing38
    {
        public const int Site=175;
        public const int Travel=188,Warning=90,ClearHold=60;
        const float Stop=-11f,Exit=8.5f,Limit=5.5f,Decel=4,Accel=2,Dt=.02f;
        internal const int Bytes=1+3*4+4*4+2;
        public bool Started,CommitA,CommitB;
        public int Gate,Alert,Clock; // raised fraction Gate/Travel; Alert 0=open, >0 blocks new road entries
        public float PosA,PosB,VelA,VelB;
        public bool Lit=>Started&&Alert!=0;
        public bool LeftLit=>Lit&&Clock<30;
        public float Raised=>Started?(float)Gate/Travel:1f;
        // A stopped train can move back toward the road, from either end. Inside this short
        // pocket keep the road reserved even if Speed rounds to zero or has changed sign.
        // 66 m from centre leaves 57.5 m from the protected apron: >11 s from rest for the
        // quickest stock here (0.91 m/s²). A fully committed car clears in <5 s; closing
        // takes 3.76 s. Beyond the pocket, use speed towards (not away from) the crossing.
        public const float RestartGuard=66f;
        public static bool Wants(float lo,float hi,float speed)
        {
            if(lo>hi){float swap=lo;lo=hi;hi=swap;}
            if(lo<=Site+RestartGuard&&hi>=Site-RestartGuard)return true;
            return (speed>0&&hi<Site&&Site-hi<=RestartGuard+15f*speed)||(speed<0&&lo>Site&&lo-Site<=RestartGuard-15f*speed);
        }
        // Only used while importing older R2 visual states. Never overrides a valid R3
        // animation phase or gives any command to the train. First frame must already agree.
        internal void UpgradeR2(bool wants){
            if(!Started||!wants||Gate==0&&Alert>0)return;
            Gate=0;Alert=Warning+ClearHold+1;CommitA=CommitB=false;
            if(PosA>Stop&&PosA<Exit){PosA=Stop;VelA=0;}
            if(PosB>Stop&&PosB<Exit){PosB=Stop;VelB=0;}
        }
        bool Commit(float pos,float vel)=>pos<Exit&&(pos>Stop+.0001f||vel>.30f&&pos>Stop-vel*vel/(2*Decel)-.08f);
        void Move(ref float p,ref float v,ref bool committed,float cruise)
        {
            bool halt=Alert!=0&&!committed&&p<=Stop+.0001f;
            float aim=halt?(float)Math.Sqrt(2*Decel*Math.Max(0,Stop-p)):cruise;
            aim=Math.Min(aim,cruise);float prior=v;
            v=v<aim?Math.Min(aim,v+Accel*Dt):Math.Max(aim,v-Decel*Dt);
            p+=(prior+v)*.5f*Dt;
            if(halt&&p>=Stop){p=Stop;v=0;}
            if(p>=Exit)committed=false;
            if(p>81){p=-81;v=cruise;committed=false;}
        }
        public void Seed(bool hazard){
            Started=true;Gate=hazard?0:Travel;Alert=hazard?Warning+ClearHold+1:0;PosA=-46;PosB=-68;VelA=4.8f;VelB=Limit;
        }
        public void Step(bool request,bool overlap)
        {
            if(!Started)Seed(request||overlap);
            if(request){
                if(Alert==0){CommitA=Commit(PosA,VelA);CommitB=Commit(PosB,VelB);}
                if(Alert<0){Alert=Warning+ClearHold+1;} // second train during release, no new road entries
                else Alert=Math.Min(Warning+ClearHold+1,Alert+1);
            }else if(Alert>0){Alert=-ClearHold;}
            else if(Alert< -1){Alert++;}
            bool closing=request&&Alert>=Warning&&!CommitA&&!CommitB;
            if(closing)Gate=Math.Max(0,Gate-1);
            if(!request&&Alert==-1){Gate=Math.Min(Travel,Gate+1);if(Gate==Travel){Alert=0;CommitA=CommitB=false;}}
            Clock=(Clock+1)%60;
            Move(ref PosA,ref VelA,ref CommitA,4.8f);Move(ref PosB,ref VelB,ref CommitB,Limit);
        }
        internal bool Valid=>!Started ? Equals(default(Crossing38)) : Gate>=0&&Gate<=Travel&&Alert>=-ClearHold&&Alert<=Warning+ClearHold+1&&Clock>=0&&Clock<60&&
            Trip.Between(PosA,-81,81.2f)&&Trip.Between(PosB,-81,81.2f)&&Trip.Between(VelA,0,Limit+.001f)&&Trip.Between(VelB,0,Limit+.001f)&&
            (Alert!=0||Gate==Travel&&!CommitA&&!CommitB)&&(Gate==Travel||Math.Abs(PosA)>7.1f&&Math.Abs(PosB)>7.1f);
        internal void Write(System.IO.BinaryWriter w){w.Write(Started);w.Write(Gate);w.Write(Alert);w.Write(Clock);w.Write(PosA);w.Write(PosB);w.Write(VelA);w.Write(VelB);w.Write(CommitA);w.Write(CommitB);}
        internal static Crossing38 Read(System.IO.BinaryReader r){bool F(){byte b=r.ReadByte();if(b>1)throw new System.IO.InvalidDataException();return b==1;}
            var c=new Crossing38{Started=F(),Gate=r.ReadInt32(),Alert=r.ReadInt32(),Clock=r.ReadInt32(),PosA=r.ReadSingle(),PosB=r.ReadSingle(),VelA=r.ReadSingle(),VelB=r.ReadSingle(),CommitA=F(),CommitB=F()};
            if(!c.Valid)throw new System.IO.InvalidDataException("crossing state");return c;}
        public static bool Overlap(float lo,float hi)=>lo<=Site+8.5f&&hi>=Site-8.5f;
    }
}
