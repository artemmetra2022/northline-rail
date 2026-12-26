using System;

namespace RailSim
{
    // A separate practice simulation, never used for ranked services.
    // Historical wire names; now record missed marks, not automatic protective stops.
    public enum PracticeProtection31 : byte { None=0, Signal=1, Intermediate=2, ForwardBoundary=3, ReverseBoundary=4 }
    public struct PracticeDriveSnapshot31
    {
        public TripSnapshot Trip;
        public PracticeProtection31 Protection;
        public int ProtectionCount;
    }

    public sealed class PracticeDrive31
    {
        public Trip Trip { get; private set; }
        public PracticeProtection31 Protection { get; private set; }
        public int ProtectionCount { get; private set; }
        public bool CanReturnToMark => Trip.Stopped && Trip.State==RunState.Driving && !Trip.Emergency &&
            Trip.PracticeMissedMark31()!=PracticeProtection31.None;

        public PracticeDrive31(JourneyId journey)
        {
            if(journey!=JourneyId.Clear && journey!=JourneyId.Coast705)
                throw new ArgumentOutOfRangeException(nameof(journey));
            Trip=new Trip(journey);
        }
        private PracticeDrive31(Trip trip) { Trip=trip; }
        internal static PracticeDrive31 NewSignalLesson() => new PracticeDrive31(Trip.PracticeSignalStart31());

        public void Step()
        {
            PracticeProtection31 next=Trip.PracticeStep31(Protection);
            if(next!=PracticeProtection31.None && next!=Protection && ProtectionCount<int.MaxValue)
                ++ProtectionCount;
            Protection=next;
        }

        // This is an explicit training reposition, never simulated passenger service.
        public bool ReturnToMark()
        {
            if(!CanReturnToMark) return false;
            Trip.PracticeReturn31(Trip.PracticeMissedMark31());
            Protection=PracticeProtection31.None;
            return true;
        }

        public PracticeDriveSnapshot31 Snapshot() => new PracticeDriveSnapshot31
        { Trip=Trip.Snapshot(), Protection=Protection, ProtectionCount=ProtectionCount };

        public static bool TryRestore(PracticeDriveSnapshot31 r, out PracticeDrive31 drive)
        {
            drive=null;
            if(r.ProtectionCount<0 || (r.ProtectionCount==0 && r.Protection!=PracticeProtection31.None))return false;
            if(!Trip.TryRestorePractice31(r.Trip,out Trip t))return false;
            if(!t.PracticeProtectionValid31(r.Protection))return false;
            // Legacy signal clamps at Signal-25 are released; old history is retained.
            drive=new PracticeDrive31(t){Protection=r.Protection==PracticeProtection31.Signal && t.SignalDistance>0?PracticeProtection31.None:r.Protection,ProtectionCount=r.ProtectionCount};
            return true;
        }
    }

    public sealed partial class Trip
    {
        // Ranked scoring is independent of practice. Both modes use the same traction and pantograph.
        // Practice calls this explicitly, reusing the physical integrator and real door cycle.
        internal PracticeProtection31 PracticeStep31(PracticeProtection31 previous)
        {
            if(Journey!=JourneyId.Clear && Journey!=JourneyId.Coast705 && Journey!=JourneyId.SignalHold)
                throw new InvalidOperationException("Unsupported practice line");
            if(Finished)return PracticeProtection31.None;
            RoadTick38();StepPantograph();
            if(State==RunState.Boarding)
            {
                StepPlatform();
                return PracticeProtection31.None;
            }
            Elapsed+=StepSeconds;
            Integrate();
            Peak=Math.Max(Peak,Kmh);
            if(Speeding)SpeedingTime+=StepSeconds;

            // RailWorld renders track from -350 to 3650/6050. Leave room for
            // the trailing cars and locomotive nose. End the demonstration,
            // never fabricate a stop, brake command, or rewind at the edge.
            if(Position<PracticeRearEdge31 || Position>PracticeFrontEdge31(Journey))
            {
                State=Position<PracticeRearEdge31?RunState.EndOfLine:RunState.Overrun;
                return previous;
            }
            if(Red)
            {
                if(Stopped && Brake>0 && Power==0 && Line.InWaitWindow(SignalDistance))
                {
                    if(++heldTicks>=SignalTicks){Red=false;heldTicks=0;}
                }
                else heldTicks=0;
            }
            return PracticeMissedMark31();
        }

        internal const int PracticeRearEdge31=-220;
        internal static int PracticeFrontEdge31(JourneyId j)=>CapePlan.Coastal(j)?6030:3630;

        internal PracticeProtection31 PracticeMissedMark31()
        {
            if(State!=RunState.Driving)return PracticeProtection31.None;
            if(Red && Front>=WorkingSignal)return PracticeProtection31.Signal;
            if(Goal!=Terminal && Position>=CapePlan.MarkOf(Goal)+35)return PracticeProtection31.Intermediate;
            if(Position>=EndMark+35)return PracticeProtection31.ForwardBoundary;
            if(Position<=Line.ReverseStop)return PracticeProtection31.ReverseBoundary;
            return PracticeProtection31.None;
        }

        internal bool PracticeProtectionValid31(PracticeProtection31 p)
        {
            if(p==PracticeMissedMark31() || (p==PracticeProtection31.None && State==RunState.Driving &&
                (Position==Line.ReverseStop || Position==EndMark+35 || (Goal!=Terminal && Position==CapePlan.MarkOf(Goal)+35))))return true;
            // Decode genuine 0.3.3 active signal stops. They are never repeated.
            return p==PracticeProtection31.Signal && State==RunState.Driving &&
                Stopped && Red && Position==WorkingSignal-25;
        }

        internal void PracticeReturn31(PracticeProtection31 p)
        {
            if(p==PracticeProtection31.None || p!=PracticeMissedMark31() || !Stopped || Emergency)
                throw new InvalidOperationException("Return requires a manual stop beyond a missed mark");
            Position=p==PracticeProtection31.ReverseBoundary?0:
                p==PracticeProtection31.Signal?WorkingSignal-25:
                p==PracticeProtection31.Intermediate?CapePlan.MarkOf(Goal):EndMark;
            Power=Speed=0;
            Brake=Cylinder=1;
            Direction=1;
            heldTicks=0;
        }

        internal static Trip PracticeSignalStart31()
        {
            // A separate theatre exercise, not a continuation of the origin run.
            return new Trip(JourneyId.SignalHold)
            {Position=Line.SignalStop-120,Brake=1,Cylinder=1};
        }

        internal static bool TryRestorePractice31(TripSnapshot r,out Trip t)
        {
            t=null;
            if(r.Journey!=JourneyId.Clear && r.Journey!=JourneyId.Coast705 && r.Journey!=JourneyId.SignalHold)
                return false;
            // Completed practice states retain the real terminal service. The ordinary codec
            // deliberately excludes finished runs, so validate the common locked-door fields
            // as a driving snapshot, then restore the genuine terminal completion.
            bool complete=r.State==RunState.Complete;
            if(complete)
            {
                if(r.Speed!=0 || r.Power!=0 || r.Brake!=1 || r.Emergency ||
                   r.DwellTicks!=BoardingTicks ||
                   Math.Abs(CapePlan.EndOf(r.Journey)-r.Position)>Line.Tolerance ||
                   (CapePlan.Coastal(r.Journey) && (!r.MidServed || !r.LakeServed)))return false;
                r.State=RunState.Driving;
            }
            if(!TryRestore(r,out t,true))return false;
            if(complete)t.State=RunState.Complete;
            return true;
        }
    }
}
