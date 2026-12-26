using System;using System.IO;using UnityEngine;
namespace RailSim{public sealed partial class NorthLine {
 public static void Legacy39Entry(){
  foreach(JourneyId j in Enum.GetValues(typeof(JourneyId))){
   string path=Path.Combine(Path.GetTempPath(),"nl-turn-"+Guid.NewGuid());Directory.CreateDirectory(path);PlayerPrefs.D.Clear();
   var n=Boot(path);var h=new DriverUI();n.ui.Changed=h.Rebuild;h.Initialize(n);
   string label=j==JourneyId.SignalHold?"Сигнал":j==JourneyId.Local703?"№703 местный":j==JourneyId.Coast705?"№705 береговой":j==JourneyId.Meet707?"№707 разъезд":"Свободный";
   h.Tap(label);h.Tap("Наблюдать");Assert(n.Run.Observer39&&n.Run.Journey==j,"legacy observe entry");
   n.TogglePause();h.Tap("Наблюдатель: вкл");Assert(!n.Run.Observer39&&n.Run.Assisted39,"legacy manual takeover");h.Tap("Наблюдатель: выкл");h.Tap("Продолжить");int ticks=0;
   while(!n.Run.Finished&&ticks++<140000)n.Run.Step();
   Assert(n.Run.CanTurn39,"legacy arrival");n.RetireCurrent();n.Page=ScreenMode.Result;h.Rebuild();var pos=n.Run.Position;h.Tap("Сменить кабину");
   Assert(n.Page==ScreenMode.Running&&n.Run.Position==pos&&n.Run.Return39&&n.Run.LocalGear39==1&&!h.Sees("Сменить кабину"),"legacy terminal trip return");
   for(int i=0;i<2200;i++)n.Run.Step();
   n.TogglePause();var expected=n.Run.Snapshot();h.Tap("В меню");var fresh=Boot(path);var g=new DriverUI();fresh.ui.Changed=g.Rebuild;g.Initialize(fresh);
   g.Tap("Продолжить рейс");Assert(fresh.Run.Snapshot().Equals(expected)&&fresh.Run.Return39,"disk resume reversed");
   g.Tap("Продолжить");g.Tap("Камера");Assert(fresh.Run.Observer39,"camera does not break observer");ticks=0;
   while(!fresh.Run.Finished&&ticks++<140000)fresh.Run.Step();Assert(fresh.Run.CanTurn39&&fresh.Run.AtPlatform==PlatformStop.Sosnovaya,"return completed");
   Console.WriteLine("PASS legacy menu/turnaround/actual journal/observer/camera "+j);Directory.Delete(path,true);
  }
 }
}}

