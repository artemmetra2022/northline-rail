using System;using System.Linq;using System.IO;using UnityEngine;
namespace RailSim{public sealed partial class NorthLine {
 public static void RunCabDisplayProof39(){
  int ticks=0,labels=0,exact240=0,release=0,door=0,platform=0;
  foreach(JourneyId j in Enum.GetValues(typeof(JourneyId))){
   string path=Path.Combine(Path.GetTempPath(),"nl-rc-"+Guid.NewGuid());Directory.CreateDirectory(path);PlayerPrefs.D.Clear();
   var n=Boot(path);var hud=new DriverUI();n.ui.Changed=hud.Rebuild;hud.Initialize(n);string pick=j==JourneyId.SignalHold?"Сигнал":j==JourneyId.Local703?"№703 местный":j==JourneyId.Coast705?"№705 береговой":j==JourneyId.Meet707?"№707 разъезд":"Свободный";
   hud.Tap(pick);hud.Tap("Наблюдать");int f=0;while(!n.Run.Finished&&f++<150000)n.Run.Step();
   Assert(n.Run.CanTurn39,"arrive before return");n.RetireCurrent();n.Page=ScreenMode.Result;hud.Rebuild();hud.Tap("Сменить кабину");
   var r=n.Run;Assert(r.Return39,"real return UI started");int i=0;
   while(!r.Finished&&i++<150000){r.Step();ticks++;if(r.Finished)break;
    bool exact=Math.Abs(r.Position-240)<.3f;
    bool inOldRelease=r.Local&&r.MidServed&&r.Position>=ServicePlan.Approach&&r.Position<ServicePlan.Release;
    if(i%149!=0&&!exact&&r.Doors!=DoorPhase.Opening&&!r.CanServeGoal)continue;
    Time.unscaledTime+=.02f;hud.RefreshDrivingView();
    if(r.Doors==DoorPhase.Opening){Assert(hud.Sees("Открываются двери. Тяга заблокирована"),"opening door voice/visual side");door++;}
    if(r.CanServeGoal&&r.State!=RunState.Boarding){Assert(hud.Sees("Откройте двери со стороны платформы"),"platform-side instruction");platform++;}
    if(!r.Reversing)continue;
    r.NextTarget(out float range,out int limit);string expected=r.HoldForSignal39(out float gap)?$"Красный   /   до сигнала {gap:0} м":limit>0?$"Через {range:0} м    ·    {limit} км/ч":$"Метка «ОП»    ·    {range:0.0} м";
    Assert(hud.Sees(expected),"visible HUD target on return at "+r.Position+" expected "+expected);labels++;
    if(exact){Assert(!hud.Sees("100 км/ч"),"outbound 360-m release was behind the cab");exact240++;}
    if(inOldRelease){Assert(!hud.Sees($"Через {ServicePlan.Release-r.Position:0} м    ·    100 км/ч"),"outbound release was behind the cab");release++;}
   }
   Assert(r.CanTurn39,"full legacy return");Directory.Delete(path,true);
  }
  Assert(exact240>0&&release>0&&door>0&&platform>0,"missing counterexample observations "+exact240+"/"+release+"/"+door+"/"+platform);
  Console.WriteLine("PASS five legacy reverse trips, actual menu and HUD: "+ticks+" reverse physics ticks; "+labels+" actual target captions, "+exact240+" around s=240 and "+release+" 703/705/707 release-range samples; "+door+" door-opening labels and "+platform+" platform-side prompts.");
 }
}}
