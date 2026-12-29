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

        Text flightStatus,flightRate,flightLens;
        float nextFlightStatus;
        internal void FlightHud(RectTransform page,RailCamera39 cam,Action home,Action cab,Action pause,Action horn,Action emergency)
        {
            cam.StopFlightInput();flightStatus=flightRate=null;nextFlightStatus=0;
            void Toggle(){cam.Minimal=!cam.Minimal;Rebuild();}
            if(cam.Minimal){
                Key(page,"HUD",Width-96,18,78,56,Toggle,new Color(0,0,0,.32f),Frost,16);
                return;
            }
            var info=Box(page,20,18,354,82,Panel).rectTransform;
            Label(info,"СВОБОДНАЯ КАМЕРА",16,6,320,28,16,Sea,true);
            flightStatus=Label(info,"",16,33,327,39,19,Frost,true);
            flightLens=Key(page,"Угол",Width-682,18,122,72,()=>{cam.ChangeLens();nextFlightStatus=0;},Panel,Sea,17);
            Key(page,"К поезду",Width-550,18,148,72,home,Slate,Frost,19);
            Key(page,"Кабина",Width-392,18,131,72,cab,Sea,Ink,19);
            Key(page,"Скрыть",Width-251,18,111,72,Toggle,Slate,Frost,18);
            Key(page,"Пауза",Width-130,18,110,72,pause,Panel,Frost,18);
            var pad=Box(page,34,Height-240,208,208,Panel,ShapeType.Circle).rectTransform;
            Box(pad,24,103,160,2,Slate,ShapeType.Plain);
            Box(pad,103,24,2,160,Slate,ShapeType.Plain);
            var knob=Box(pad,70,70,68,68,Sea,ShapeType.Circle).rectTransform;
            Continuous(pad,p=>{
                var v=Vector2.ClampMagnitude(new Vector2(p.x-104,104-p.y)/70,1);
                cam.Stick=v.magnitude<.10f?Vector2.zero:v;
                knob.anchoredPosition=new Vector2(70,-70)+70*cam.Stick;
            },()=>{cam.Stick=Vector2.zero;if(knob)knob.anchoredPosition=new Vector2(70,-70);});
            void Vertical(bool up,float y){
                var padY=Box(page,Width-164,y,138,84,Panel).rectTransform;
                var text=Label(padY,up?"Вверх":"Вниз",0,0,138,84,21,Sea,true,Center);
                Continuous(padY,_=>{if(up)cam.Climb=1;else cam.Drop=1;text.color=Amber;},
                    ()=>{if(up)cam.Climb=0;else cam.Drop=0;if(text)text.color=Sea;});
            }
            Vertical(true,Height-216);Vertical(false,Height-120);
            float x=Width*.5f-222;
            flightRate=Key(page,"",x,Height-108,178,72,()=>{cam.CycleSpeed();nextFlightStatus=0;},Slate,Sea,18);
            Key(page,"Тифон",x+188,Height-108,116,72,horn,Panel,Frost,18);
            Key(page,"Экстр.",x+314,Height-108,130,72,emergency,Panel,Coral,19);
            Label(page,Application.isMobilePlatform?"Свайп — обзор   ·   Два пальца — перемещение":
                "WASD • Q/E высота • Shift быстрее • Tab скорость • ПКМ обзор",
                255,Height-158,Width-470,38,16,Frost,true,Center);
        }
        internal void FlightValues(RailCamera39 cam,float kmh,float limit)
        {
            if(!flightStatus||Time.unscaledTime<nextFlightStatus)return;
            nextFlightStatus=Time.unscaledTime+.1f;
            flightStatus.text=$"Высота {cam.Height:0} м   ·   {kmh:0} / {limit:0} км/ч";
            flightStatus.color=kmh>limit?Coral:Frost;
            flightLens.text=$"Угол  {cam.Fov:0}°";
            flightRate.text=$"Полёт  {cam.FlightSpeed:0} м/с";
        }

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
            var p=Modal(page,656);
            var c=game.Conditions;
            var climate=new RailClimate(game.ActiveSeason,c,Atmosphere.Target(c));
            Label(p,"Времена года",24,12,324,52,32,Frost,true);
            string temp=climate.Celsius.ToString("+0;-0;0")+" °C";
            Label(p,temp,362,14,174,48,28,game.ActiveSeason==Season.Winter?Sea:Amber,true,Right);
            void Tab(Season season,int x)
            {
                bool active=game.SelectedSeason==season;
                string name=NorthLine.SeasonName(season);
                if(game.InStorm40){
                    Label(p,name,x,71,98,52,19,season==Season.Summer?Sea:Muted,true,Center);
                    return;
                }
                Key(p,name,x,71,98,52,()=>{game.SelectSeason(season);Rebuild();},
                    active?Sea:Slate,active?Ink:Frost,19);
            }
            Tab(Season.Spring,23);Tab(Season.Summer,127);Tab(Season.Autumn,231);
            Tab(Season.Winter,335);Tab(Season.Auto,439);
            string surface=climate.Ice>.3f?"Иней на проводах":game.ActiveSeason==Season.Autumn?"Листопад":
                c.Sky==WeatherKind.Fog?"Туман":c.Sky==WeatherKind.Rain?"Мокрые рельсы":
                game.ActiveSeason==Season.Spring?"Оттепель":"Сухой путь";
            string seasonNote=game.SelectedSeason==Season.Auto?"По календарю · "+NorthLine.SeasonName(game.ActiveSeason):surface;
            Label(p,game.InStorm40?"Летняя гроза и ночь заданы сценарием":
                seasonNote+"   /   Сцепление "+Mathf.RoundToInt((1-climate.Slip)*100)+" %",
                12,128,536,36,18,climate.Slip>.16f?Amber:Muted,false,Center);
            void Item(int y,string label,string value,Action action,bool locked=false)
            {
                Label(p,label,29,y,255,52,21,Frost);
                if(locked){Label(p,value,294,y,240,52,21,Muted,true,Center);return;}
                Key(p,value,294,y,240,52,()=>{action();Rebuild();},Slate,Sea,21);
            }
            Item(174,"Погода",NorthLine.WeatherName(c.Sky),game.NextWeather,game.InStorm40);
            Item(238,"Время суток",NorthLine.HourName(c.Hour),game.NextHour,game.InStorm40);
            Item(302,"Фары локомотива",c.HeadOff?"Фары выкл.":"Фары вкл.",game.ToggleHeadlamps);
            Item(366,"Освещение кабины",c.CabOn?"Свет вкл.":"Свет выкл.",game.ToggleCabLamp);
            Item(430,"Освещение станций",NorthLine.LampName(c.Stations),game.NextStationLamps);
            Item(494,"Люди на путях",game.PeopleEnabled?"Есть":"Нет",game.TogglePeople);
            Key(p,"Назад",26,571,508,62,()=>TryCloseEnvironment(),Amber,Ink,23);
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
            Action resume, string destination, Action leave, out Text status,Action passenger=null)
        {
            Box(page,-150,-150,Width+300,Height+300,new Color(.01f,.04f,.07f,.65f),ShapeType.Plain);
            var p=Box(page,(Width-960)*.5f,(Height-660)*.5f,960,660,Ink).rectTransform;
            Box(p,32,28,6,66,Sea,ShapeType.Plain);
            Label(p,"Пауза",56,16,215,56,40,Frost,true);
            Label(p,title,57,71,510,32,20,Sea,true);
            int t=(int)seconds;
            Label(p,$"{kmh:0} км/ч   ·   {metres/1000f:0.00} км   ·   {t/60:00}:{t%60:00}",
                566,25,362,49,21,Frost,true,Right);
            var routeDetail=Label(p,detail,32,108,595,48,18,Muted,false,Center);
            routeDetail.resizeTextForBestFit=true;routeDetail.resizeTextMinSize=11;routeDetail.resizeTextMaxSize=18;
            if(kmh==0)Key(p,KlubOn?"КЛУБ-У  ·  вкл":"КЛУБ-У  ·  выкл",638,101,290,56,ToggleKlub,Slate,KlubOn?Sea:Muted,19);
            else Label(p,"КЛУБ-У  ·  смена на стоянке",638,101,290,56,16,Muted,false,Center);
            Key(p,"Продолжить",32,168,passenger==null?896:432,86,resume,Amber,Ink,29);
            if(passenger!=null)Key(p,"Пассажир  ·  Автоведение",476,168,452,86,passenger,Sea,Ink,23);
            void Change(Action change){change();Rebuild();}
            Key(p,"Графика",32,276,290,72,OpenGraphics,Slate,Frost,22);
            Key(p,"Настройки камеры",335,276,290,72,OpenPauseCamera,Slate,Frost,21);
            Key(p,"Сезон и погода",638,276,290,72,OpenEnvironment,Slate,Frost,21);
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
