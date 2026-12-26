using System;
using System.Collections.Generic;
using System.Globalization;

namespace RailSim
{
    // Presentation only; the trip and its score are never altered by a summary.
    // Saved times refer to timetable events: opening requested / doors locked,
    // not the instant the wheels stopped or first moved away.
    public sealed class RunSummary31
    {
        public string Title { get; private set; }
        public string[] Rows { get; private set; }
        public string[] StopRows { get; private set; }

        // Only decimal punctuation is localized. Avoid a dependency on an installed
        // culture table in stripped/minimal players; no grouping is used by these formats.
        static readonly NumberFormatInfo Ru = NumberFormatInfo.ReadOnly(new NumberFormatInfo { NumberDecimalSeparator="," });
        static string Number(float value, string format) => value.ToString(format, Ru);
        static string Clock(float seconds)
        {
            long t = Math.Max(0L, (long)Math.Round(seconds));
            return t / 60 + ":" + (t % 60).ToString("00", CultureInfo.InvariantCulture);
        }

        static string Timetable(float actual, int planned)
        {
            float delta = actual - planned;
            return Clock(actual) + " (план " + Clock(planned) + "; " +
                (Math.Abs(delta) < .05f ? "по графику" :
                (delta > 0 ? "+" : "−") + Number(Math.Abs(delta), "0.0") + " с") + ")";
        }

        static string TitleFor(RunState state, bool ended)
        {
            switch (state)
            {
                case RunState.Complete: return "Рейс завершён";
                case RunState.SignalPassed: return "Проезд запрещающего сигнала";
                case RunState.MissedIntermediate: return "Пропуск обязательной остановки";
                case RunState.Overrun: return "Проезд конечной станции";
                case RunState.EndOfLine: return "Выезд за начало линии";
                case RunState.ReverseBlockPassed: return "Въезд в защищённый встречный участок";
                default: return ended ? "Рейс прерван" : "Рейс продолжается";
            }
        }

        static string Origin(TripSnapshot r)
        {
            string label = ServicePlan.StopName(PlatformStop.Sosnovaya) + " · ";
            if (r.State == RunState.Boarding && r.ServiceStop == PlatformStop.Sosnovaya)
                return label + "дверной цикл не завершён; время не учтено";
            return label + (r.OriginServed ? "посадка проведена; время и точность не сохранены" :
                "посадка не отмечена; время и точность не сохранены");
        }

        static string Intermediate(TripSnapshot r, PlatformStop stop, bool served, float arrival, float departure,
            float error, int arrivalDue, int departureDue)
        {
            string label = ServicePlan.StopName(stop) + " · ";
            bool boarding = r.State == RunState.Boarding && r.ServiceStop == stop;
            if (!served && !boarding)
            {
                bool missed = r.State == RunState.MissedIntermediate && r.Position > CapePlan.MarkOf(stop) + 35
                    && (stop != PlatformStop.Ozyornaya || r.MidServed);
                return label + (missed ? "пропущена" : "не обслужена");
            }
            return label + "откр. " + Timetable(arrival, arrivalDue) + "; "
                + (served ? "закр. " + Timetable(departure, departureDue) :
                    "закрытие не завершено") + "; откл. " + Number(error, "0.00") + " м";
        }

        static string Terminal(TripSnapshot r, PlatformStop stop, int due)
        {
            string label = ServicePlan.StopName(stop) + " · ";
            bool complete = r.State == RunState.Complete;
            bool boarding = r.State == RunState.Boarding && r.ServiceStop == stop;
            if (!complete && !boarding)
                return label + (r.State == RunState.Overrun ? "проехали отметку, обслуживание не проведено" : "не обслужена");
            // Terminal door cycle does not advance Elapsed. The recorded elapsed
            // value is therefore the elapsed time at the opening request.
            return label + "откр. " + Timetable(r.Elapsed, due) + "; "
                + (complete ? "дверной цикл завершён" : "дверной цикл не завершён")
                + "; откл. " + Number(Math.Abs(r.Position - CapePlan.MarkOf(stop)), "0.00")
                + " м; отправление не предусмотрено";
        }

        // protections = -1 means no guard record available. A known count on a
        // resumed run uses protectionHistoryComplete=false (partial observation).
        public static RunSummary31 Build(Trip run, bool scored, bool userEnded, int protections = -1,
            bool protectionHistoryComplete = true)
        {
            if (run == null) throw new ArgumentNullException(nameof(run));
            if (protections < -1) throw new ArgumentOutOfRangeException(nameof(protections));
            var r = run.Snapshot();
            var terminal = run.Terminal;
            bool coast = CapePlan.Coastal(r.Journey);
            bool local = r.Journey == JourneyId.Local703 || coast;
            var rows = new List<string>();
            var stops = new List<string>();
            rows.Add((scored ? "Оценочный рейс" : "Свободный / учебный рейс · без баллов") + " · " + ServicePlan.Title(r.Journey));
            rows.Add(ServicePlan.StopName(run.StartStop39)+" — "+ServicePlan.StopName(terminal) + " · " + Number(CapePlan.EndOf(r.Journey) / 1000f, "0.0") + " км");
            rows.Add(scored ? (run.Finished ? "Баллы: " + run.Score + " / 100" : "Баллы: не начислены") : "Баллы и рекорд не начисляются");
            rows.Add("Время рейса: " + Clock(r.Elapsed) + " · план конечной " + Clock(CapePlan.Due(r.Journey)));
            rows.Add("Пик скорости: " + Number(r.Peak, "0.0") + " км/ч · превышение: " + Number(r.SpeedingTime, "0.00") + " с");
            rows.Add("Экстренные торможения: " + r.Emergencies + (r.Emergency ? " (активно)" : ""));
            if(!scored)rows.Add("Пропуски меток / прежняя защита: " + (protections < 0 ? "нет данных" :
                protections + (protectionHistoryComplete ? "" : " (с момента возобновления; ранее нет данных)")));
            rows.Add("Положение: " + Number(r.Position, "0.0") + " м от начала линии · скорость " + Number(run.Kmh, "0.0") + " км/ч");
            if (r.State == RunState.MissedIntermediate) rows.Add("Пропущена: " + run.GoalName);
            if (r.State == RunState.SignalPassed) rows.Add("Зафиксирован проезд красного");
            if (r.State == RunState.ReverseBlockPassed) rows.Add("Нарушена граница занятого встречного участка");
            if (r.Journey == JourneyId.Meet707) rows.Add("Ожидание у сигнала разъезда: " + Number(run.DispatchWaitSeconds, "0.00") + " с");
            rows.Add("Время остановок: запрос открытия / запирание дверей; дверные циклы начальной и конечной не входят в таймер");
            if(run.Return39){
                stops.Add(ServicePlan.StopName(run.StartStop39)+" · "+(r.OriginServed?"посадка проведена":"посадка не отмечена"));
                if(coast)stops.Add(Intermediate(r,PlatformStop.Ozyornaya,r.LakeServed,r.LakeArrival,r.LakeDeparture,r.LakeError,(int)(run.Due*(1f-Line.Terminus/(float)run.EndMark)),(int)(run.Due*(1f-Line.Terminus/(float)run.EndMark))+12));
                if(local)stops.Add(Intermediate(r,PlatformStop.ForestHalt,r.MidServed,r.MidArrival,r.MidDeparture,r.MidError,(int)(run.Due*(1f-ServicePlan.Halt/(float)run.EndMark)),(int)(run.Due*(1f-ServicePlan.Halt/(float)run.EndMark))+12));
            }else{stops.Add(Origin(r));
            if (local) stops.Add(Intermediate(r, PlatformStop.ForestHalt, r.MidServed,
                r.MidArrival, r.MidDeparture, r.MidError, ServicePlan.MidArrivalDue, ServicePlan.MidDepartureDue));
            if (coast) stops.Add(Intermediate(r, PlatformStop.Ozyornaya, r.LakeServed,
                r.LakeArrival, r.LakeDeparture, r.LakeError, CapePlan.LakeArrival, CapePlan.LakeDeparture));
            }stops.Add(Terminal(r, terminal, CapePlan.Due(r.Journey)));
            return new RunSummary31 { Title = (!scored && (r.State==RunState.Overrun || r.State==RunState.EndOfLine)?"Достигнут край учебного пути":TitleFor(r.State, userEnded)), Rows = rows.ToArray(), StopRows = stops.ToArray() };
        }
    }
}
