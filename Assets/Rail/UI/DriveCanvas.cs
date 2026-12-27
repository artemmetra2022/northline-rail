using System;
using UnityEngine;
using UnityEngine.UI;

namespace RailSim
{
    public abstract partial class DriveCanvas : TouchCanvas
    {
        protected static readonly Color Ink = new Color32(9, 22, 31, 255);
        protected static readonly Color Panel = new Color32(9, 23, 33, 224);
        protected static readonly Color Frost = new Color32(225, 238, 239, 255);
        protected static readonly Color Muted = new Color32(172, 196, 205, 255);
        protected static readonly Color Amber = new Color32(255, 190, 64, 255);
        protected static readonly Color Sea = new Color32(95, 235, 206, 255);
        protected static readonly Color Coral = new Color32(255, 109, 91, 255);
        protected static readonly Color Slate = new Color32(42, 63, 76, 238);
        protected const TextAnchor Center = TextAnchor.MiddleCenter;
        protected const TextAnchor Right = TextAnchor.MiddleRight;

        protected NorthLine game;
        protected Text Key(RectTransform parent, string title, float x, float y, float w, float h,
                 Action tap, Color bg, Color fg, int size = 21)
        {
            var key = Box(parent, x, y, w, h, bg).rectTransform;
            Button(key, tap);
            return Label(key, title, 0, 0, w, h, size, fg, true, Center);
        }

        protected void OpenEnvironment(){weatherPanel=true;Rebuild();}
        public bool TryCloseEnvironment()
        {if(!weatherPanel)return false;weatherPanel=false;Rebuild();return true;}
        protected void EnvironmentDialog(RectTransform page)
        {
            var p=Modal(page,650);Label(p,"Погода и свет",22,20,516,55,36,Frost,true,Center);
            Label(p,game.InStorm40?"Ночь и гроза заданы сценарием.":"Условия меняются плавно. График рейса прежний.",16,82,528,34,18,Muted,false,Center);
            void Item(int y,string label,string value,Action action)
            {
                Label(p,label,30,y,245,54,22,Frost);
                if(game.InStorm40&&(y==133||y==199)){Label(p,value,288,y,240,54,21,Muted,true,Center);return;}
                Key(p,value,288,y,240,54,()=>{action();Rebuild();},Slate,Sea,21);
            }
            var c=game.Conditions;
            Item(133,"Погода",NorthLine.WeatherName(c.Sky),game.NextWeather);
            Item(199,"Время суток",NorthLine.HourName(c.Hour),game.NextHour);
            Item(265,"Фары локомотива",c.HeadOff?"Фары выкл.":"Фары вкл.",game.ToggleHeadlamps);
            Item(331,"Освещение кабины",c.CabOn?"Свет вкл.":"Свет выкл.",game.ToggleCabLamp);
            Item(397,"Освещение станций",NorthLine.LampName(c.Stations),game.NextStationLamps);
            Item(463,"Люди на путях",game.PeopleEnabled?"Есть":"Нет",game.TogglePeople);
            Key(p,"Назад",52,563,456,62,()=>TryCloseEnvironment(),Amber,Ink,23);
        }
        protected RectTransform Modal(RectTransform page, float height)
        {
            Box(page, -150,-150,Width+300,Height+300,new Color(.01f,.04f,.07f,.54f), ShapeType.Plain);
            return Box(page,(Width-560)*.5f,(Height-height)*.5f,560,height,Ink).rectTransform;
        }

        protected bool weatherPanel;

        // One safe-area layout for all services. The row at y=444 is route-specific.
        protected RectTransform PauseFrame(RectTransform page, string title, string detail,
            float kmh, float metres, float seconds, string note, bool warning,
            Action resume, string destination, Action leave, out Text status)
        {
            Box(page,-150,-150,Width+300,Height+300,new Color(.01f,.04f,.07f,.65f),ShapeType.Plain);
            var p=Box(page,(Width-960)*.5f,(Height-660)*.5f,960,660,Ink).rectTransform;
            Box(p,32,28,6,66,Sea,ShapeType.Plain);
            Label(p,"Пауза",56,16,215,56,40,Frost,true);
            Label(p,title,57,71,510,32,20,Sea,true);
            int t=(int)seconds;
            Label(p,$"{kmh:0} км/ч   ·   {metres/1000f:0.00} км   ·   {t/60:00}:{t%60:00}",
                566,25,362,49,21,Frost,true,Right);
            Label(p,detail,32,108,896,48,18,Muted,false,Center);
            Key(p,"Продолжить",32,168,896,86,resume,Amber,Ink,29);
            void Change(Action change){change();Rebuild();}
            Key(p,"Графика",32,276,290,72,OpenGraphics,Slate,Frost,22);
            Key(p,"Настройки камеры",335,276,290,72,OpenPauseCamera,Slate,Frost,21);
            Key(p,"Погода и свет",638,276,290,72,OpenEnvironment,Slate,Frost,21);
            Key(p,game.Sound?"Звук вкл.":"Звук выкл.",32,360,290,72,()=>Change(game.ToggleSound),Slate,game.Sound?Sea:Frost,21);
            Key(p,$"{game.FrameCap} FPS",335,360,290,72,()=>Change(game.CycleFrameCap),Slate,Sea,21);
            Key(p,game.ShowLiveFPS?"Счётчик FPS  ·  вкл":"Счётчик FPS  ·  выкл",638,360,290,72,
                ()=>Change(game.ToggleLiveFPS34),Slate,game.ShowLiveFPS?Sea:Frost,20);
            Box(p,32,534,896,2,Slate,ShapeType.Plain);
            status=Label(p,note,32,545,592,48,16,warning?Amber:Sea);
            Label(p,game.PerformanceSummary,32,596,592,32,17,Muted);
            Key(p,destination,638,556,290,76,leave,Slate,Frost,22);
            return p;
        }

        protected void ServiceKeys(RectTransform p,bool observer,Action toggle,Action restart)
        {
            if(toggle!=null)Key(p,observer?"Наблюдатель: вкл":"Наблюдатель: выкл",32,444,290,72,toggle,Slate,observer?Sea:Frost,20);
            Key(p,"Начать заново",638,444,290,72,restart,Slate,Amber,20);
        }
    }
}
