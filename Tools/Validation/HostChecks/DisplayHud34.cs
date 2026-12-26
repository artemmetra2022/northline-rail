using System;
using UnityEngine;
namespace RailSim
{
 public sealed partial class NorthLine{
  static void ScreenFpsProof34(string path){
   PlayerPrefs.D.Clear();var n=Boot(path);var h=new DriverUI();n.ui.Changed=h.Rebuild;h.Initialize(n);
   Assert(n.ShowLiveFPS&&n.LiveFpsText34=="— FPS","counter startup confuses target with measured FPS");
   h.Tap("Графика");Assert(h.Sees("Счётчик FPS")&&h.Sees("На экране"),"counter option inaccessible");
   h.Tap("На экране");Assert(!n.ShowLiveFPS&&h.Sees("Скрыт"),"hide did not persist");
   var reload=Boot(path);Assert(!reload.ShowLiveFPS,"overlay preference lost on restart");
   h.Tap("Скрыт");h.Tap("60 FPS");h.Tap("Экран и 120 Гц");
   n.screenRequest34.State=new MobileDisplayState34(120,DisplayRequestStatus34.WindowMode,35,0,1,60,60,3,120,3,0,144,"144, 60, 120, 120, 90* 1920x1080",true,2);
   Time.unscaledTime+=2;h.RefreshDisplay34();
   Assert(h.Sees("120 FPS · заданный предел")&&h.Sees("60 Гц · Android Display")&&h.Sees("Запрошен режим 3 · 120 Гц")&&h.Sees("60 / 120 / 144 Гц")&&h.Sees("экономия вкл."),"reported and requested modes collapsed");
   AssertLayouts31(h,"display34-android-fixture");
   int sent=n.screenRequest34.Attempts;TapCenter31(h,"Повторить запрос");Assert(n.screenRequest34.Attempts==sent+1,"retry didn't issue native request");
   TapCenter31(h,"Назад к графике");Assert(h.Sees("Графика и кадры")&&h.Sees("120 FPS"),"diagnostics back left settings");
   AssertLayouts31(h,"display34-settings");TapCenter31(h,"Назад");h.Tap("№707 разъезд");h.Tap("Начать рейс");
   Assert(n.Page==ScreenMode.Running&&!n.liveFps34.Ready,"counter did not reset on trip start");
   double start=Time.realtimeSinceStartupAsDouble;
   n.StopPerformance(true);n.PollPerformance();
   for(int i=1;i<=30;i++){Time.realtimeSinceStartupAsDouble=start+i/30d;n.PollPerformance();}h.UpdateReadouts();
   Assert(n.FrameCap==120&&n.LiveFpsText34=="30 FPS"&&h.Sees("30 FPS"),"badge reported target not 30 measured callbacks");
   AssertLayouts31(h,"display34-hud-measured");
   n.TogglePause();Assert(n.LiveFpsText34=="— FPS","pause retains live counter");Time.realtimeSinceStartupAsDouble+=1000;
   h.Tap("Графика");TapCenter31(h,"На экране");h.Tap("Назад");h.Tap("Продолжить");h.UpdateReadouts();Assert(!h.Sees("— FPS")&&!h.Sees("30 FPS")&&!n.ShowLiveFPS,"disabled FPS badge remains visible");
   n.ToggleLiveFPS34();n.StopPerformance(true);n.PollPerformance();Time.realtimeSinceStartupAsDouble+=3;n.PollPerformance();
   Assert(n.LiveFpsText34=="<1 FPS","genuine three-second slow frame discarded or mislabelled");
   foreach(int fps in new[]{30,60,120}){var meter=new LiveFps34();for(int i=0;i<fps*4;i++)meter.Add(1d/fps);Assert(meter.Ready&&Math.Abs(meter.Actual-fps)<1e-6,"FPS time estimate drift");meter.Boundary();Assert(!meter.Ready&&!meter.Add(double.NaN)&&!meter.Add(0),"invalid time invented FPS");}
   PlayerPrefs.D.Clear();Console.WriteLine("PASS actual HUD estimate vs 120 target, 30 measured, slow-frame, pause/load/toggle/restart and Android mismatch fixture; both graphics pages × nine layouts. Fake Android values are not observations on iQOO.");
  }
 }
}
