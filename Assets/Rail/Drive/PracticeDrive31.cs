using System;

namespace RailSim
{
    // A separate practice simulation, never used for ranked services.
    // These are simulated protective stops, not a model of real train protection.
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
        public bool CanReturnToMark => Trip.Stopped && Trip.State==RunState.Driving &&
            (Protection==PracticeProtection31.Intermediate || Protection==PracticeProtection31.ForwardBoundary ||
             Protection==PracticeProtection31.ReverseBoundary);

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
            Trip.PracticeReturn31(Protection);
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
            drive=new PracticeDrive31(t){Protection=r.Protection,ProtectionCount=r.ProtectionCount};
            return true;
        }
    }

    public sealed partial class Trip
    {
        // The ranked Step, RunCodec, score formula and existing snapshot contract stay unchanged.
        // Practice calls this explicitly, reusing the physical integrator and real door cycle.
        internal PracticeProtection31 PracticeStep31(PracticeProtection31 previous)
        {
            if(Journey!=JourneyId.Clear && Journey!=JourneyId.Coast705 && Journey!=JourneyId.SignalHold)
                throw new InvalidOperationException("Unsupported practice line");
            if(Finished)return PracticeProtection31.None;
            if(State==RunState.Boarding)
            {
                StepPlatform();
                return PracticeProtection31.None;
            }
            Elapsed+=StepSeconds;
            Integrate();
            // The protective stop interrupts the simulated motion. Preserve measured peak and
            // speeding time even though they are not ranked or used for practice penalties.
            Peak=Math.Max(Peak,Kmh);
            if(Speeding)SpeedingTime+=StepSeconds;

            PracticeProtection31 protection=PracticeProtection31.None;
            if(Red && Position>WorkingSignal-25)
            {
                PracticeStop31(WorkingSignal-25);
                protection=PracticeProtection31.Signal;
            }
            else if(Coastal && !MidServed && Position>ServicePlan.Halt+35)
            {
                PracticeStop31(ServicePlan.Halt+35);
                protection=PracticeProtection31.Intermediate;
            }
            else if(Coastal && !LakeServed && Position>Line.Terminus+35)
            {
                PracticeStop31(Line.Terminus+35);
                protection=PracticeProtection31.Intermediate;
            }
            else if(Position>EndMark+35)
            {
                PracticeStop31(EndMark+35);
                protection=PracticeProtection31.ForwardBoundary;
            }
            else if(Position<Line.ReverseStop)
            {
                PracticeStop31(Line.ReverseStop);
                protection=PracticeProtection31.ReverseBoundary;
            }
            else if(PracticeProtectionValid31(previous))protection=previous;

            if(Red)
            {
                if(Stopped && Line.InWaitWindow(SignalDistance))
                {
                    if(++heldTicks>=SignalTicks)
                    {
                        Red=false;
                        heldTicks=0;
                        if(protection==PracticeProtection31.Signal)protection=PracticeProtection31.None;
                    }
                }
                else heldTicks=0;
            }
            return protection;
        }

        private void PracticeStop31(float mark)
        {
            // Hard boundary in the training world; no fictitious emergency button press.
            Position=mark;
            Speed=Power=0;
            Brake=Cylinder=1;
        }

        internal bool PracticeProtectionValid31(PracticeProtection31 p)
        {
            if(p==PracticeProtection31.None)return true;
            if(State!=RunState.Driving || !Stopped)return false;
            switch(p)
            {
                case PracticeProtection31.Signal: return Red && Position==WorkingSignal-25;
                case PracticeProtection31.Intermediate:
                    return Coastal && (Goal==PlatformStop.ForestHalt || Goal==PlatformStop.Ozyornaya) &&
                        Position==CapePlan.MarkOf(Goal)+35;
                case PracticeProtection31.ForwardBoundary: return Goal==Terminal && Position==EndMark+35;
                case PracticeProtection31.ReverseBoundary: return Position==Line.ReverseStop;
                default: return false;
            }
        }

        internal void PracticeReturn31(PracticeProtection31 p)
        {
            if(p==PracticeProtection31.Signal || p==PracticeProtection31.None || !PracticeProtectionValid31(p))
                throw new InvalidOperationException("Return requires a protective stop");
            Position=p==PracticeProtection31.ReverseBoundary?0:
                p==PracticeProtection31.Intermediate?CapePlan.MarkOf(Goal):EndMark;
            Power=Speed=0;
            Brake=Cylinder=1;
            Emergency=false;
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
            if(r.Position<Line.ReverseStop || (r.Red && r.Position>(CapePlan.Coastal(r.Journey)?CapePlan.Signal:Line.Signal)-25))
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
            if(!TryRestore(r,out t))return false;
            if(complete)t.State=RunState.Complete;
            return true;
        }
    }
}
