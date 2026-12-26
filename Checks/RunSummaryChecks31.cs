using System;

namespace RailSim
{
    // Tests run the same engine-independent production Trip at 50 Hz.
    public static class RunSummaryChecks31
    {
        static int assertions;
        static void Check(bool ok, string why)
        {
            assertions++;
            if (!ok) throw new InvalidOperationException("RunSummary31: " + why);
        }
        static bool Has(string[] rows, string fragment)
        {
            foreach (string row in rows) if (row.Contains(fragment)) return true;
            return false;
        }
        static RunSummary31 Report(Trip t, bool scored, bool userEnded, int protections = 0, bool known = true)
        {
            var before = t.Snapshot();
            int score = t.Score;
            var report = RunSummary31.Build(t, scored, userEnded, protections, known);
            Check(before.Equals(t.Snapshot()) && score == t.Score, "report changed original trip or score");
            return report;
        }
        static void Pilot(Trip t, int step, int delay)
        {
            if (t.CanCloseDoors) { t.CloseDoors(); return; }
            if (t.State != RunState.Driving) return;
            if (t.CanServeGoal) { t.OpenDoors(); return; }
            if (t.Elapsed < delay || step % 10 != 0) return;
            t.NextTarget(out float range, out int limit);
            double k = Math.Max(0, limit - 3) / 3.6;
            double v = Math.Min(Math.Sqrt(k * k + 2 * .58 * Math.Max(0, range - 2)), (t.Limit - 3) / 3.6);
            float e = (float)v - t.Speed;
            t.SetBrake(v == 0 ? .8f : Math.Max(0, -e * .75f));
            t.SetPower(Math.Max(0, e * .7f));
        }

        static Trip Drive(JourneyId j, int delay)
        {
            var t = new Trip(j);
            for (int step = 0; step < 50000 && !t.Finished; step++)
            {
                Pilot(t, step, delay); t.Step();
            }
            Check(t.State == RunState.Complete, "driver didn't finish " + j);
            return t;
        }

        static Trip Violate(JourneyId j, RunState expected)
        {
            var t = new Trip(j); t.SetPower(1);
            for (int step = 0; step < 30000 && !t.Finished; step++) t.Step();
            Check(t.State == expected, "driver didn't reach " + expected);
            return t;
        }

        public static void Run()
        {
            assertions = 0;
            foreach (JourneyId j in Enum.GetValues(typeof(JourneyId)))
            {
                var t = Drive(j, 0);
                var report = Report(t, true, false);
                Check(t.Score == 99 && Has(report.Rows, "Баллы: 99 / 100"), "regular score changed " + j);
                Check(report.Title == "Рейс завершён", "complete title");
                Check(Has(report.Rows, ServicePlan.Title(j)), "route title");
                Check(report.StopRows.Length == (t.Coastal ? 4 : t.Local ? 3 : 2), "stop list");
                Check(report.StopRows[0].Contains("не отмечена") && report.StopRows[0].Contains("не сохранены"),
                    "fabricated origin observation");
                Check(report.StopRows[report.StopRows.Length - 1].Contains("дверной цикл завершён"), "terminal service");
                if (t.Local) Check(report.StopRows[1].Contains("закр.") && t.MidServed && report.StopRows[1].Contains(t.MidError.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture).Replace('.',',') + " м"), "middle times or accuracy missing");
                if (t.Coastal) Check(report.StopRows[2].Contains("закр.") && t.LakeServed, "lake times missing");
                var practice = Report(t, false, false);
                Check(practice.Title == report.Title && Has(practice.Rows, "Баллы и рекорд не начисляются")
                      && !Has(practice.Rows, "/ 100"), "free completion created score");
                Console.WriteLine("PASS summary31 " + j + ": score " + t.Score + ", elapsed " + t.Elapsed.ToString("F2") + "s.");
            }

            var free = new Trip(JourneyId.Coast705);
            free.OpenDoors();
            var interrupted = Report(free, false, true, 2, false);
            Check(interrupted.Title == "Рейс прерван" && Has(interrupted.Rows, "2 (с момента возобновления"),
                "interrupted free or partial guard history");
            Check(interrupted.StopRows[0].Contains("не завершён") && !Has(interrupted.Rows, "/ 100"), "unfinished origin fabricated award");
            for (int i = 0; i < Trip.OpeningTicks + Trip.BoardingTicks; i++) free.Step();
            free.CloseDoors();
            for (int i = 0; i < Trip.ClosingTicks; i++) free.Step();
            interrupted = Report(free, false, true, -1);
            Check(free.OriginServed && free.Elapsed == 0 && interrupted.StopRows[0].Contains("посадка проведена"),
                "optional origin service not observed");
            Check(Has(interrupted.Rows, "Пропуски меток / прежняя защита: нет данных"), "unknown guard history treated as zero");

            // A real in-progress intermediate door cycle, resumed from snapshot.
            for (int i = 0; i < 30000 && free.State != RunState.Boarding; i++) { Pilot(free, i, 0); free.Step(); }
            Check(free.ServiceStop == PlatformStop.ForestHalt && !free.MidServed, "partial stop fixture");
            var snapshot = free.Snapshot();
            Check(Trip.TryRestore(snapshot, out free), "partial stop restore");
            interrupted = Report(free, false, true, 0, false);
            Check(interrupted.StopRows[1].Contains("откр.") && interrupted.StopRows[1].Contains("закрытие не завершено")
                && !interrupted.StopRows[1].Contains("закр. "), "unrecorded departure fabricated");

            var late = Drive(JourneyId.Local703, 60);
            var lateReport = Report(late, true, false);
            Check(late.Score == 81 && Has(lateReport.Rows, "Баллы: 81 / 100") && Has(lateReport.StopRows, "+"), "late time or score");
            Console.WriteLine("PASS late: " + string.Join(" | ", lateReport.StopRows));
            var speed = new Trip(false); speed.SetPower(1);
            for (int i = 0; i < 3000 && speed.SpeedingTime < 1; i++) speed.Step();
            Check(speed.SpeedingTime >= 1 && !speed.Finished, "speed fixture");
            speed.EmergencyButton();
            var unsafeReport = Report(speed, false, true, 1);
            Check(Has(unsafeReport.Rows, "превышение: " + speed.SpeedingTime.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture).Replace('.',',')),
                "speeding duration");
            Check(Has(unsafeReport.Rows, "Экстренные торможения: 1 (активно)") && Has(unsafeReport.Rows, "Пропуски меток / прежняя защита: 1"),
                "emergency and actual guard count");
            Check(!Has(unsafeReport.Rows, "/ 100") && unsafeReport.Title == "Рейс прерван", "free failure incorrectly scored");
            Console.WriteLine("PASS free early: elapsed " + speed.Elapsed.ToString("F2") + "s, speeding " + speed.SpeedingTime.ToString("F2") + "s, emergency " + speed.Emergencies + ", observed guard 1, no points.");

            var missed = Violate(JourneyId.Local703, RunState.MissedIntermediate);
            var missedReport = Report(missed, true, false);
            Check(missedReport.Title.Contains("Пропуск") && missedReport.StopRows[1].Contains("пропущена") &&
                !missedReport.StopRows[2].Contains("пропущена") && Has(missedReport.Rows, "Баллы: 0 / 100"), "missed mandatory stop");
            var red = Violate(JourneyId.SignalHold, RunState.SignalPassed);
            var redReport = Report(red, false, true);
            Check(redReport.Title.Contains("Проезд запрещающего") && Has(redReport.Rows, "проезд красного")
                && !Has(redReport.Rows, "/ 100"), "red violation masked by user end");
            var overrun = Violate(JourneyId.Clear, RunState.Overrun);
            Check(Report(overrun, true, false).StopRows[1].Contains("проехали отметку"), "terminal overrun hidden");
            Console.WriteLine("PASS terminal statuses: " + missedReport.Title + "; " + redReport.Title + "; " + overrun.State + ".");
            Console.WriteLine("PASS: " + assertions + " summary31 assertions.");
        }
    }
}
