using System;using System.Linq;using UnityEngine;
namespace RailSim{public sealed partial class NorthLine {
 static void TestViewSettings39(string path){
   PlayerPrefs.D.Clear();ViewSettings39.Load();var n=Boot(path);var h=new DriverUI();n.ui.Changed=h.Rebuild;h.Initialize(n);
   TapCenter31(h,"Графика");TapCenter31(h,"Камера и видимость");Assert(h.Sees("Дальность обзора")&&h.Sees("1430 м"),"view settings not reachable from menu");
   AssertLayouts31(h,"camera039-menu");TapCenter31(h,"1430 м");Assert(ViewSettings39.Range==2,"long not selected");TapCenter31(h,"Выключена");Assert(ViewSettings39.X(17)==-17,"axis toggle not effective");
   TapCenter31(h,"Назад к графике");TapCenter31(h,"Назад");h.Tap("Начать рейс");n.TogglePause();TapCenter31(h,"Графика");TapCenter31(h,"Камера и видимость");
   Assert(h.Sees("1973 м")&&h.Sees("Включена"),"preferences differ in pause");AssertLayouts31(h,"camera039-pause");TapCenter31(h,"1973 м");
   Assert(h.Sees("2860 м"),"extended range missing");ViewSettings39.Load();
   Assert(ViewSettings39.Range==3&&ViewSettings39.RangeLabel(false)=="1620 м","extended range persistence");
   TapCenter31(h,"2860 м");Assert(h.Sees("5000 м"),"maximum missing");
   ViewSettings39.Load();Assert(ViewSettings39.Range==4&&ViewSettings39.RangeLabel(false)=="2832 м","maximum persistence");
   TapCenter31(h,"5000 м");Assert(h.Sees("887 м"),"short label wrong");
   var saved=ViewSettings39.Range;ViewSettings39.Load();Assert(ViewSettings39.Range==saved&&ViewSettings39.Invert,"preferences failed process boot");
   var old=n.CaptureCurrent();for(int idx=0;idx<12;idx++){var rec=old;rec.View.ViewIndex=idx;rec.View.CabFocus=false;Assert(rec.IsValid(false),"save rejected camera "+idx);var bytes=RunCodec.Encode(rec,3,7);Assert(RunCodec.Decode(bytes,3,7,out var back,out _)==DecodeStatus.Good&&back.View.ViewIndex==idx,"camera index failed save roundtrip");}
   TapCenter31(h,"Включена");TapCenter31(h,"887 м");Assert(ViewSettings39.Range==1&&!ViewSettings39.Invert,"cycle back to original");
   PlayerPrefs.SetInt(ViewSettings39.RangeKey,99);ViewSettings39.Load();Assert(ViewSettings39.Range==4,"corrupt high range");
   PlayerPrefs.SetInt(ViewSettings39.RangeKey,-99);ViewSettings39.Load();Assert(ViewSettings39.Range==0,"corrupt low range");
   PlayerPrefs.D.Clear();ViewSettings39.Load();Console.WriteLine("PASS 039 menu / paused route real graphics buttons and complete settings submenu x 9 safe layouts, preference cold load and 12 allowed view indices.");
 }
}}
