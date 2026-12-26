using System;
using System.IO;
using System.Linq;
using UnityEngine;
namespace RailSim
{
    public sealed partial class NorthLine
    {
        static void PracticeIntegration31(string root)
        {
            PlayerPrefs.D.Clear();var n=Boot(root);var global=n.Conditions;
            n.StartTrip(JourneyId.Meet707);n.Run.SetPower(.6f);Move(n.Run,330);n.TogglePause();var ranked=n.Run.Snapshot();n.SimulateMenu();
            string rankedRoot=Path.Combine(root,"northline-journeys");
            string Fingerprint()=>string.Join(";",Directory.GetFiles(rankedRoot,"*.nlr",SearchOption.AllDirectories).OrderBy(x=>x).Select(x=>Convert.ToBase64String(File.ReadAllBytes(x))));
            string head=Fingerprint();var scoredBefore=n.vault.Read();
            n.StartPractice31(PracticeMode31.Free,JourneyId.Meet707,WeatherKind.Rain,DayPart.Night);Assert(n.PracticeMode==PracticeMode31.None,"free accepted meeting service");
            n.StartPractice31(PracticeMode31.Free,JourneyId.Coast705,WeatherKind.Rain,DayPart.Night);
            Assert(n.Page==ScreenMode.Running&&n.PracticeMode==PracticeMode31.Free&&n.Run.Journey==JourneyId.Coast705&&n.Conditions.Sky==WeatherKind.Rain,"free entry");
            n.Run.SetBrake(0);n.Run.SetPower(.7f);for(int i=0;i<1200;i++)n.StepPractice31();
            n.TogglePause();var free=n.Run.Snapshot();n.NextStationLamps();int localWeather=n.Conditions.Packed;n.SimulateMenu();
            Assert(n.PracticeMode==PracticeMode31.None&&n.Conditions.Equals(global)&&n.PracticeHasSave31(PracticeMode31.Free)&&n.CanResume,"scope leaked on menu");
            n.StartPractice31(PracticeMode31.Lesson,JourneyId.Clear,WeatherKind.Clear,DayPart.Day);
            Assert(n.lesson31.Stage==PracticeStage31.Camera,"lesson start");n.CycleCamera();Assert(n.lesson31.Stage==PracticeStage31.Doors,"real camera not observed");
            n.Run.OpenDoors();for(int i=0;i<53;i++)n.StepPractice31();var partial=n.Run.Snapshot();n.OnApplicationQuit();
            var a=Boot(root);Assert(a.CanResume&&a.PracticeHasSave31(PracticeMode31.Lesson)&&a.PracticeHasSave31(PracticeMode31.Free),"three simultaneous active slots");
            a.ResumePractice31(PracticeMode31.Free);Assert(a.Page==ScreenMode.Paused&&a.Run.Snapshot().Equals(free)&&a.Conditions.Packed==localWeather,"wrong journey/weather recovered");
            a.RequestEndPractice31();Assert(a.PracticeQuestion31,"early end not confirmed");a.AnswerPractice31(false);Assert(a.ActivePractice31&&a.Page==ScreenMode.Paused,"cancel retired free");
            a.SimulateMenu();a.StartPractice31(PracticeMode31.Free,JourneyId.Clear,WeatherKind.Clear,DayPart.Day);
            Assert(a.PracticeQuestion31&&a.Page==ScreenMode.Menu,"no replace confirmation");a.AnswerPractice31(false);
            a.ResumePractice31(PracticeMode31.Lesson);Assert(a.Run.Snapshot().Equals(partial)&&a.lesson31.Stage==PracticeStage31.Doors&&a.previousDoor==a.Run.DoorTravel,"partial service progress reset");
            a.RepeatLesson31();Assert(a.lesson31.Stage==PracticeStage31.Doors&&a.Run.DoorsLocked&&!a.Run.OriginServed,"repeat did not restart actual exercise");
            a.SkipLesson31();a.SkipLesson31();a.SkipLesson31();Assert(a.lesson31.Stage==PracticeStage31.Signal&&a.Run.Red&&a.previousPosition==a.Run.Position,"interpolation teleported from previous run");
            a.SkipLesson31();Assert(a.Page==ScreenMode.Result && a.PracticeStageTitle31.Contains("пропущено")&&!a.PracticeHasSave31(PracticeMode31.Lesson),"skipped steps counted as successful");
            a.SimulateMenu();a.ResumePractice31(PracticeMode31.Free);a.RequestEndPractice31();a.AnswerPractice31(true);
            Assert(a.Page==ScreenMode.Result&&!a.PracticeHasSave31(PracticeMode31.Free)&&a.Summary31().Rows.Any(x=>x.Contains("не начисляются")),"free result scored or not retired");
            a.SimulateMenu();a.ResumeTrip();Assert(a.Page==ScreenMode.Paused&&a.Run.Snapshot().Equals(ranked)&&a.vault.Read().Epoch==scoredBefore.Epoch&&Fingerprint()==head,
                "practice damaged original NLRS data");
            Assert(!PlayerPrefs.D.ContainsKey(ServicePlan.RecordKey(JourneyId.Clear))&&!PlayerPrefs.D.ContainsKey(ServicePlan.RecordKey(JourneyId.Coast705)),"practice wrote a record score");
            string badRoot=Path.Combine(root,"blocked");Directory.CreateDirectory(badRoot);File.WriteAllText(Path.Combine(badRoot,"northline-practice-31"),"leave me");
            var unavailable=Boot(badRoot);unavailable.StartPractice31(PracticeMode31.Free,JourneyId.Clear,WeatherKind.Clear,DayPart.Day);
            Assert(unavailable.PracticeQuestion31&&unavailable.Page==ScreenMode.Menu,"silent no-disk start");unavailable.AnswerPractice31(true);
            unavailable.SimulateMenu();Assert(unavailable.PracticeHasSave31(PracticeMode31.Free)&&File.ReadAllText(Path.Combine(badRoot,"northline-practice-31"))=="leave me","lost in-memory session or clobbered filesystem");
            var blockedLesson=Boot(Path.Combine(root,"school-guard"));
            blockedLesson.StartPractice31(PracticeMode31.Lesson,JourneyId.Clear,WeatherKind.Clear,DayPart.Day);
            blockedLesson.Run.SetBrake(0);blockedLesson.Run.SetPower(.08f);
            for(int i=0;i<70000&&blockedLesson.Run.Position<blockedLesson.Run.EndMark+35;i++)blockedLesson.StepPractice31();
            Assert(blockedLesson.Run.Speed>0&&!blockedLesson.Driver31.CanReturnToMark,"school mark interrupted motion");
            blockedLesson.Run.SetBrake(1);
            for(int i=0;i<12000&&!blockedLesson.Driver31.CanReturnToMark;i++)blockedLesson.StepPractice31();
            Assert(blockedLesson.Driver31.CanReturnToMark && blockedLesson.PracticeHint31.Contains("Повторить этап") &&
                !blockedLesson.PracticeHint31.Contains("Вернуться к метке"),"school guard points at a non-existent button");
            blockedLesson.TogglePause();blockedLesson.RepeatLesson31();
            Assert(!blockedLesson.Driver31.CanReturnToMark&&blockedLesson.Run.Position==0,"school guard could not be reset with its advertised button");
            var edge=Boot(Path.Combine(root,"free-edge"));edge.StartPractice31(PracticeMode31.Free,JourneyId.Clear,WeatherKind.Clear,DayPart.Day);
            edge.Run.SetPower(1);
            for(int i=0;i<24000&&edge.Page==ScreenMode.Running;i++)edge.StepPractice31();
            Assert(edge.Page==ScreenMode.Result&&edge.Run.Speed>0&&edge.Run.Power==1&&edge.Run.Brake==0&&
                edge.Summary31().Title=="Достигнут край учебного пути"&&!edge.PracticeHasSave31(PracticeMode31.Free),
                "edge did not honestly finish and retire free run");
            Console.WriteLine("PASS: scored №707, coastal free and school ran independently; exact byte-preserved ranked revision tree and record keys, real mode routing, weather restore, quit in mid-door, skip/repeat, explicit end and unavailable storage.");
        }
    }
}
