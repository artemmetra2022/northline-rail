// Headless hierarchy, captions and registered action targets only. These members
// do not render Unity graphics, measure a device's touch accuracy or emulate URP.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
namespace UnityEngine
{
    public class Object {public static implicit operator bool(Object o)=>o!=null;}
    public struct Color {public float r,g,b,a;public Color(float r,float g,float b,float a=1){this.r=r;this.g=g;this.b=b;this.a=a;}public static Color white=>new Color(1,1,1);public static Color black=>new Color(0,0,0);}
    public struct Color32 {public byte r,g,b,a;public Color32(byte r,byte g,byte b,byte a){this.r=r;this.g=g;this.b=b;this.a=a;} public static implicit operator Color(Color32 c)=>new Color(c.r/255f,c.g/255f,c.b/255f,c.a/255f);}
    public enum TextAnchor{MiddleCenter,MiddleRight,MiddleLeft}
    public enum TouchPhase {Began,Moved,Ended}
    public struct Vector2{public float x,y;public Vector2(float x,float y){this.x=x;this.y=y;}}
    public struct Quaternion{public float z;public static Quaternion Euler(float a,float b,float c)=>new Quaternion{z=c};}
    public class GameObject:Object
    {
        public bool activeSelf=true;public RectTransform rect;
        public bool activeInHierarchy=>activeSelf && (rect.parent==null || rect.parent.gameObject.activeInHierarchy);
        public void SetActive(bool a){activeSelf=a;}
    }
    public class RectTransform:Object
    {
        public readonly GameObject gameObject;public RectTransform parent;public Vector2 sizeDelta,anchoredPosition;public Quaternion localRotation;public Image background;
        public RectTransform(RectTransform p){parent=p;gameObject=new GameObject{rect=this};}
        public T GetComponent<T>() where T:class=>background as T;
    }
}
namespace UnityEngine.UI
{
    public class Graphic:ObjectBase{public Color color; public RectTransform transform,rectTransform;public GameObject gameObject=>transform.gameObject;}
    public class ObjectBase:UnityEngine.Object{}
    public class Text:Graphic{public string text;public int fontSize;public TextAnchor alignment;public bool heavy;}
    public class Image:Graphic{public string shape;}
}
namespace RailSim
{
    public abstract class TouchCanvas:UnityEngine.Object
    {
        protected float Width=1180,Height=720;
        public readonly List<Text> Labels=new List<Text>();public readonly List<Graphic> Graphics=new List<Graphic>();public readonly List<RectTransform> ActionRects=new List<RectTransform>();public readonly List<RectTransform> BlockRects=new List<RectTransform>();readonly Dictionary<RectTransform,Action> actions=new Dictionary<RectTransform,Action>();
        RectTransform root;
        protected enum ShapeType{Rounded,Plain,Circle,Fade}
        protected virtual bool PairEnabled39=>false;protected virtual void Pair39(Vector2 v,float n){}
        protected abstract void Draw(RectTransform page);protected abstract void Pan(Vector2 d);
        protected virtual bool WorldPointer(int id,Vector2 point,TouchPhase phase,float scale)=>false;
        protected virtual void CancelWorldInputs(){}
        protected void Setup()=>Rebuild();
        public void Rebuild(){if(root!=null)root.gameObject.SetActive(false);actions.Clear();Labels.Clear();Graphics.Clear();ActionRects.Clear();BlockRects.Clear();root=new RectTransform(null);Draw(root);}
        public void Layout31(float w,float h){Width=w;Height=h;Rebuild();}
        static RectTransform At(RectTransform p,float x,float y,float w,float h)=>new RectTransform(p){anchoredPosition=new Vector2(x,-y),sizeDelta=new Vector2(w,h)};
        protected Image Box(RectTransform p,float x,float y,float w,float h,Color c,ShapeType k=ShapeType.Rounded)
        {var r=At(p,x,y,w,h);var v=r.background=new Image{transform=r,rectTransform=r,color=c,shape=k.ToString()};Graphics.Add(v);return v;}
        protected Text Label(RectTransform p,string s,float x,float y,float w,float h,int size,Color c,bool heavy=false,TextAnchor a=TextAnchor.MiddleLeft)
        {var r=At(p,x,y,w,h);var t=new Text{transform=r,rectTransform=r,text=s,color=c,fontSize=size,alignment=a,heavy=heavy};Labels.Add(t);Graphics.Add(t);return t;}
        protected void Drag(RectTransform r,Action<Vector2> a){ActionRects.Add(r);}
        protected void OpaqueHUD(RectTransform r){BlockRects.Add(r);}
        protected float CanvasUnit30()=>1;protected Vector2 GuideCanvasPoint30(Vector2 p)=>p;protected bool GuideWorldUncovered30(Vector2 p)=>true;
        protected void Button(RectTransform r,Action a){actions.Add(r,a);ActionRects.Add(r);}
        public void Tap(string caption)
        {
            var b=Labels.Where(t=>t.text==caption && t.gameObject.activeInHierarchy && actions.ContainsKey(t.transform.parent)).ToArray();
            if(b.Length!=1)throw new InvalidOperationException("Expected one visible action ["+caption+"], found "+b.Length);
            actions[b[0].transform.parent]();
        }
        public bool Sees(string part)=>Labels.Any(t=>t.gameObject.activeInHierarchy && t.text.Contains(part));
        public void TapPoint31(float x,float y)
        {
            var hit=actions.Where(a=>a.Key.gameObject.activeInHierarchy && Contains31(a.Key,x,y)).LastOrDefault();
            if(hit.Key==null)throw new InvalidOperationException("No active button at "+x+","+y);hit.Value();
        }
        static bool Contains31(RectTransform r,float x,float y)
        {
            float w=r.sizeDelta.x,h=r.sizeDelta.y;for(;r!=null;r=r.parent){x-=r.anchoredPosition.x;y+=r.anchoredPosition.y;}
            return x>=0&&y>=0&&x<=w&&y<=h;
        }
    }
    public sealed partial class NorthLine:UnityEngine.Object
    {
        public bool Extended39=>false;public string CameraName39=>"Камера";public void Pair39(Vector2 p,float s){}public void ChangeRange39(){ViewSettings39.CycleRange();sky.Apply(Ultra,RenderPressure);}
        public string Notice=>"";public bool DoorCamera=>view==View.Doors;public bool IsCab=>view==View.Cab;
        public void ToggleQuality(){Ultra=!Ultra;ResetPerformance();PlayerPrefs.SetInt("Ultra",Ultra?1:0);}public void ToggleSound(){Sound=!Sound;}
        public void CycleFrameCap(){FrameCap=RenderBudget.NextRate(FrameCap);ApplyDisplay34();ResetPerformance();PlayerPrefs.SetInt("TargetFps",FrameCap);}
        public void ToggleDeskView(){CabFocus=!CabFocus;view=View.Cab;yaw=CabFocus?DeskYaw30:0;pitch=0;ui.Rebuild();ObservePracticeCamera31();}public void CycleCamera(){view=(View)(((int)view+1)%5);ObservePracticeCamera31();}
        public void ToggleDoorCamera(){view=DoorCamera?View.Cab:View.Doors;ObservePracticeCamera31();}public void Menu()=>SimulateMenu();
        int oneShotHornCalls33;public void Horn(){if(Sound)oneShotHornCalls33++;}public void RequestOpen(){Run.OpenDoors();}public void RequestClose(){Run.CloseDoors();}public void Look(Vector2 delta){}public void ClearDeskTouches(){}
        public bool DirectPointer(int id,Vector2 point,TouchPhase phase,float scale)=>false;
        public void DoorCommand(){if(Run.CanCloseDoors)Run.CloseDoors();else if(Run.CanOpenDoors)Run.OpenDoors();}
        static void WeatherScreen(string path)
        {
            UnityEngine.PlayerPrefs.D.Clear();var n=Boot(path);var hud=new DriverUI();n.ui.Changed=hud.Rebuild;hud.Initialize(n);hud.Tap("Погода");
            Assert(hud.Sees("Освещение станций")&&hud.Sees("Ясно"),"environment dialog");
            Assert(hud.TryCloseEnvironment() && !hud.TryCloseEnvironment() && n.Page==ScreenMode.Menu,"back did not close dialog only");hud.Tap("Погода");
            hud.Tap("Ясно");hud.Tap("Пасмурно");hud.Tap("День");hud.Tap("Вечер");hud.Tap("Авто");hud.Tap("Свет выкл.");hud.Tap("Фары вкл.");
            Assert(n.Conditions.Sky==WeatherKind.Rain&&n.Conditions.Hour==DayPart.Night&&n.Conditions.Stations==LampMode.On&&n.Conditions.CabOn&&n.Conditions.HeadOff,"wrong visual switches");
            hud.Tap("Назад");hud.Tap("№705 береговой");hud.Tap("Начать рейс");hud.Tap("Щётки");hud.Tap("Фары");
            Assert(n.WipersActive&&!n.Conditions.HeadOff&&n.Run.Coastal,"driving quick actions");
            n.atmosphere.Set(n.Conditions,true);n.atmosphere.Step(6,6,0,false);n.atmosphere.Step(.12f,.12f,.26f,true);n.cab.WiperSweep=.3344f;
            var expected=n.atmosphere.Snapshot();n.TogglePause();hud.Tap("Погода и свет");Assert(hud.Sees("Дождь")&&hud.Sees("Ночь"),"pause dialog");hud.Tap("Назад");hud.Tap("В меню");
            var n2=Boot(path);var hh=new DriverUI();n2.ui.Changed=hh.Rebuild;hh.Initialize(n2);
            Assert(n2.Conditions.Equals(n.Conditions),"preference lost between boots");hh.Tap("Продолжить рейс");
            Assert(n2.Page==ScreenMode.Paused&&n2.WipersActive&&n2.atmosphere.Snapshot().Equals(expected),"lost field or wipers on resume");
            hh.Tap("Погода и свет");hh.Tap("Дождь");hh.Tap("Назад");hh.Tap("В меню");
            hh.Tap("Погода");Assert(hh.Sees("Снег")&&n2.Conditions.Sky==WeatherKind.Snow,"new snow mode not persisted");hh.Tap("Снег");hh.Tap("Ясно");hh.Tap("Назад");hh.Tap("Продолжить рейс");Assert(n2.Conditions.Sky==WeatherKind.Cloud,"older snapshot overrode menu weather");
        }
        static void MeetScreen(string path)
        {
            UnityEngine.PlayerPrefs.D.Clear();var n=Boot(path);var hud=new DriverUI();n.ui.Changed=hud.Rebuild;hud.Initialize(n);
            Assert(hud.Sees("№707 разъезд")&&hud.Sees("№705 береговой"),"two coastal choices");hud.Tap("№707 разъезд");
            Assert(hud.Sees("08:20")&&hud.Sees("Скрещение"),"missing meeting itinerary");hud.Tap("Начать рейс");
            Assert(n.Run.Meeting&&hud.Sees("№707")&&hud.Sees("№706 отправится"),"wrong service from selector");hud.Tap("Диспетчер");
            Assert(n.Page==ScreenMode.Paused&&hud.Sees("Маршрут №706")&&hud.Sees("04:27"),"dispatch map");hud.Tap("К управлению");
            Assert(n.Page==ScreenMode.Running,"map undid running state");
            for(int i=0;i<23000&&!n.Run.Finished;i++)
            {
                var t=n.Run;if(t.CanCloseDoors)t.CloseDoors();else if(t.CanServeGoal)t.OpenDoors();else if(t.State==RunState.Driving&&i%10==0)
                {t.NextTarget(out float range,out int limit);double k=Math.Max(0,limit-3)/3.6;
                 double v=Math.Min(Math.Sqrt(k*k+2*.58*Math.Max(0,range-2)),(t.Limit-3)/3.6);float e=(float)v-t.Speed;
                 t.SetBrake(v==0?.8f:Math.Max(0f,-e*.75f));t.SetPower(Math.Max(0,e*.7f));}
                t.Step();if(t.Traffic.WaitTicks>=173)break;
            }
            Assert(n.Run.Red&&n.Run.Traffic.WaitTicks==173&&n.Run.Stopped,"hold not reached");UnityEngine.Time.unscaledTime+=2;hud.UpdateReadouts();
            Assert(hud.Sees("хвосту до границы"),"timer instead of route status");var state=n.Run.Snapshot();n.TogglePause();hud.Tap("Диспетчер");hud.Tap("Назад");
            Assert(n.Page==ScreenMode.Paused,"closed mapper resumed previously paused run");hud.Tap("В меню");
            var n2=Boot(path);var h=new DriverUI();n2.ui.Changed=h.Rebuild;h.Initialize(n2);
            Assert(h.Sees("Разъезд №707"),"resume card identity");h.Tap("Продолжить рейс");
            Assert(n2.Run.Snapshot().Equals(state)&&n2.world.Service==JourneyId.Meet707&&n2.previousOppArc==state.Traffic.Arc,"opposing consist reset at resume");
            h.Tap("Диспетчер");Assert(h.Sees("Красный")&&h.Sees("Встречный №706"),"restored board lost red");h.Tap("Назад");
        }
        static void UseScreen(string root)
        {
            var n=Boot(root);var hud=new DriverUI();n.ui.Changed=hud.Rebuild;hud.Initialize(n);
            foreach(string k in new[]{"Свободный","Сигнал","№703 местный","№705 береговой"})Assert(hud.Sees(k),"missing route control "+k);
            hud.Tap("№703 местный");Assert(hud.Sees("04:05") && !hud.Sees("Северный Мыс"),"old №703 timetable changed");
            hud.Tap("№705 береговой");Assert(hud.Sees("Северный Мыс")&&hud.Sees("07:57")&&hud.Sees("04:22")&&hud.Sees("02:09"),"coast timetable missing");
            hud.Tap("Начать рейс");Assert(n.Run.Coastal&&n.Page==ScreenMode.Running&&hud.Sees("остановка 1/3"),"UI routed to wrong service");
            var s=n.Run.Snapshot();s.Position=3000.25f;s.MidServed=true;s.MidArrival=104;s.MidDeparture=129.02f;s.Elapsed=242;
            Assert(Trip.TryRestore(s,out n.Run),"bay fixture");hud.Rebuild();Assert(hud.Sees("остановка 2/3")&&hud.Sees("Озёрная"),"HUD second stop");
            hud.Tap("Открыть двери");Move(n.Run,145);Time.unscaledTime+=.2f;hud.UpdateReadouts();
            Assert(hud.Sees("отправление +04:22") && hud.Sees("Посадка и высадка: Озёрная"),"wrong platform UI");
            n.TogglePause();Assert(hud.Sees("Мыс +07:57"),"pause schedule");hud.Tap("В меню");
            Assert(hud.Sees("Береговой №705")&&hud.Sees("3")&&n.CanResume,"wrong resume card");
            hud.Tap("Новый рейс");Assert(n.NewRunQuestion&&hud.Sees("Заменить рейс?"),"replacement not confirmed");
            hud.Tap("Назад");hud.Tap("Продолжить рейс");Assert(n.Page==ScreenMode.Paused&&n.Run.ServiceStop==PlatformStop.Ozyornaya&&n.world.Service==JourneyId.Coast705,"resume from visible card");
            hud.Tap("Продолжить");while(!n.Run.CanCloseDoors)n.Run.Step();Time.unscaledTime+=1;hud.UpdateReadouts();hud.Tap("Закрыть двери");Move(n.Run,Trip.ClosingTicks);
            Time.unscaledTime+=1;hud.UpdateReadouts();Assert(n.Run.LakeServed&&n.Run.Red && hud.Sees("остановка 3/3")&&hud.Sees("Северный Мыс"),"no coastal dispatch");
            s=n.Run.Snapshot();s.Position=CapePlan.End-.2f;s.Elapsed=465;s.Red=false;
            Assert(Trip.TryRestore(s,out n.Run),"terminal fixture");hud.Rebuild();hud.Tap("Открыть двери");Move(n.Run,Trip.OpeningTicks+2);
            Time.unscaledTime+=1;hud.UpdateReadouts();Assert(hud.Sees("Идёт высадка на Северном Мысе"),"wrong terminal wording");
            Move(n.Run,Trip.BoardingTicks);Time.unscaledTime+=1;hud.UpdateReadouts();hud.Tap("Закрыть двери");Move(n.Run,Trip.ClosingTicks);n.RetireCurrent();n.Page=ScreenMode.Result;hud.Rebuild();
            Assert(n.Run.State==RunState.Complete && hud.Sees("Прибытие на Северный Мыс") && hud.Sees("Озёрная"),"result covers wrong journey");
            hud.Tap("В меню");Assert(!n.CanResume,"finished coastal route resumed");
        }
    }
}
