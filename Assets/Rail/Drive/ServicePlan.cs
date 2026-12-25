using System;
namespace RailSim
{
    // Stable persisted IDs. Never renumber the two 0.2.2 services.
    public enum JourneyId : byte { Clear = 0, SignalHold = 1, Local703 = 2, Coast705 = 3, Meet707 = 4 }
    public static class ServicePlan
    {
        public const int Halt=1500, Approach=1180, Release=1610, HaltLimit=50;
        public const int MidArrivalDue=114, MidDepartureDue=129, FinalDue=245;
        public const int DeckStart=Halt-144, DeckEnd=Halt+18;
        public const float InnerEdge=1.98f, OuterEdge=6.75f, DeckHeight=1.05f;
        public const string HaltName="Лесная Поляна";
        public static string Title(JourneyId j)=>j==JourneyId.Meet707?"Разъезд №707":j==JourneyId.Coast705?"Береговой №705":j==JourneyId.Local703?"Пригородный №703":j==JourneyId.SignalHold?"Ожидание сигнала":"Свободный путь";
        public static string RecordKey(JourneyId j)=>j==JourneyId.Meet707?"BestMeet707":j==JourneyId.Coast705?"BestCoast705":j==JourneyId.Local703?"BestLocal703":j==JourneyId.SignalHold?"BestDelay":"BestClear";
        public static bool Valid(JourneyId j)=>j==JourneyId.Clear||j==JourneyId.SignalHold||j==JourneyId.Local703||j==JourneyId.Coast705||j==JourneyId.Meet707;
        public static string Clock(float seconds) {int t=Math.Max(0,(int)seconds);return $"{t/60:00}:{t%60:00}";}
        public static string StopName(PlatformStop station)=>station==PlatformStop.Sosnovaya?"Сосновая":
            station==PlatformStop.Cape?CapePlan.Name:station==PlatformStop.ForestHalt?HaltName:station==PlatformStop.Ozyornaya?"Озёрная":"";
        public static bool SiteStrip(float metres,float x)=>metres>=DeckStart-2 && metres<=DeckEnd+3 && x>1.8f && x<22f;
    }
}
