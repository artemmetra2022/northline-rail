using System;
using UnityEngine;
using UnityEngine.UI;

namespace RailSim
{
    /// Mobile SafeArea UI. Every main control >=72 design units high, two independent multi-touch drags.
    internal sealed partial class FleetPanel35 : TouchCanvas
    {
        static readonly Color Ink=new Color32(9,24,30,255), Panel=new Color32(12,30,38,235), Slate=new Color32(34,58,66,247);
        static readonly Color Light=new Color32(237,242,231,255),Muted=new Color32(172,191,187,255),Sea=new Color32(95,219,194,255),Orange=new Color32(242,167,94,255),Red=new Color32(255,131,105,255);
        const TextAnchor C=TextAnchor.MiddleCenter;
        FleetHost35 host;
        Text speed,station,phase,context,gear,panto,tPower,tBrake,operation,cam,fps,stationCam37,stationShunt37;
        Image powerBar,brakeBar;
        internal void Bind(FleetHost35 h){host=h;Setup();}
        protected override void Pan(Vector2 d)=>host.Look(d);
        protected override void Draw(RectTransform page){
            speed=station=phase=context=gear=panto=tPower=tBrake=operation=cam=fps=stationCam37=stationShunt37=null;powerBar=brakeBar=null;
            switch(host.Page){
                case FleetPage35.Depot:Depot(page);break;case FleetPage35.Confirm:Confirm(page);break;
                case FleetPage35.Pause:Pause(page);break;case FleetPage35.Result:Result(page);break;
                default:Driving(page);break;
            }Refresh();
        }
        Text Key35(RectTransform p,string label,float x,float y,float w,float h,Action tap,Color bg,Color fg,int sz=21){
            var box=Box(p,x,y,w,h,bg).rectTransform;if(tap!=null)Button(box,tap);
            return Label(box,label,4,0,w-8,h,sz,fg,true,C);
        }
        void Stage(RectTransform p,string section,string title,string sub){
            Box(p,-120,-120,Width+240,Height+240,new Color(.024f,.062f,.077f,.95f),ShapeType.Plain);
            float top=(Height-720)*.5f;
            Box(p,40,top+38,7,82,Sea,ShapeType.Plain);
            Label(p,section,70,top+30,Width-135,32,17,Sea,true);
            Label(p,title,68,top+62,Width-135,67,49,Light,true);
            Label(p,sub,70,top+132,Width-135,42,19,Muted);
        }
        void Depot(RectTransform p){
            Stage(p,"NORTHLINE    /    ПАРК  037","Служебное депо","Два самостоятельных рейса. Старые маршруты и их сохранения остаются в главном меню.");
            float top=(Height-720)*.5f;float w=(Width-104)*.5f;
            Card(p,42,top+201,w,FleetJourney35.Freight);Card(p,62+w,top+201,w,FleetJourney35.Passenger);
            Key35(p,"←   Главное меню",42,top+615,260,76,host.Leave,Slate,Light);
            Label(p,string.IsNullOrEmpty(host.Status)?"Личная коллекция  /  без публичного распространения":"Депо: "+host.Status,320,top+615,Width-365,76,18,Muted);
        }
        void Card(RectTransform parent,float x,float y,float w,FleetJourney35 k){
            bool f=k==FleetJourney35.Freight,ok=f?host.FreightOK:host.PassengerOK;Color accent=f?Orange:Sea;
            var p=Box(parent,x,y,w,377,Slate).rectTransform;
            Box(p,0,20,5,85,accent,ShapeType.Plain);
            Label(p,f?"ГРУЗОВОЙ   /   801":"ПАССАЖИРСКИЙ   /   709",23,16,w-42,31,16,accent,true);
            Label(p,f?"ВЛ85-079":"ЭП20 + два этажа",22,51,w-38,56,35,Light,true);
            Label(p,f?"12 вагонов: 6 цистерн + 6 полувагонов":"6 двухэтажных • посадка во все вагоны",23,113,w-40,41,20,Light);
            Label(p,f?"Уголь: Озёрная → Северный Мыс":"Сосновая → Поляна → Озёрная → Мыс",23,164,w-40,35,18,Muted);
            Label(p,ok?"5,4 км   ·   место встречи на разъезде":"Нужен личный пакет моделей 0.3.5",23,205,w-40,36,17,ok?accent:Red,true);
            float btn=(w-60)*.5f;
            Key35(p,"Новый рейс",20,273,btn,75,ok?(Action)(()=>host.Choose(k,false)):null,ok?accent:Panel,ok?Ink:Muted);
            bool saved=ok&&host.HasSave(k);
            Key35(p,saved?"Продолжить":host.HasShort(k)?"Запись 0.3.5":"Нет записи",38+btn,273,btn,75,saved?(Action)(()=>host.Choose(k,true)):null,Panel,saved?Light:Muted);
        }
        void Confirm(RectTransform p){
            Stage(p,"ДЕПО   /   СОХРАНЕНИЕ","Начать заново?",host.HasSave(host.Pending)?"Будет заменена только запись этого рейса 0.3.7. Остальные не изменятся.":"Старая запись короткого состава останется для 0.3.5. Начать отдельный рейс с длинным составом?");
            float top=(Height-720)*.5f;Key35(p,"Сохранить прежнюю",64,top+380,360,87,()=>host.Confirm(false),Slate,Light);
            Key35(p,"Начать новый рейс",455,top+380,360,87,()=>host.Confirm(true),Orange,Ink);
        }
        static string Fmt(float m){return Mathf.Abs(m)>=1000?(m/1000f).ToString("0.0")+" км":Mathf.RoundToInt(m)+" м";}
        static string Clock35(float s){int i=(int)s;return (i/60).ToString("00")+":"+(i%60).ToString("00");}
        void Pause(RectTransform p){
            var r=host.Run;Stage(p,"РЕЙС   /   ПАУЗА","Поездка приостановлена",host.Status);
            float y=(Height-720)*.5f;
            Label(p,(host.IsFreight?"ВЛ85-079":"ЭП20-029")+"   •   "+Fmt(r.Position)+"   •   "+Clock35(r.Elapsed),68,y+206,Width-140,58,27,Light,true);
            Key35(p,"Продолжить",68,y+329,350,86,host.Pause,Sea,Ink,27);
            Key35(p,"В депо",440,y+329,258,86,()=>host.ToDepot(),Slate,Light);
            Key35(p,host.Owner.ShowLiveFPS?"Счётчик FPS  ·  вкл":"Счётчик FPS  ·  выкл",68,y+442,350,75,()=>{host.Owner.ToggleLiveFPS34();Rebuild();},Slate,Light,20);
            if(host.SaveProblem)Key35(p,"Выйти без сохранения",440,y+442,360,75,host.ExplicitDiscard,Red,Ink,19);
        }
        void Result(RectTransform p){
            var r=host.Run;Stage(p,"РЕЙС   /   ИТОГ",r.Complete?"Рейс завершён":"Рейс остановлен",r.Notice);
            float y=(Height-720)*.5f;Label(p,r.Score+" / 100",68,y+208,450,98,68,Sea,true);
            Label(p,Clock35(r.Elapsed)+" в пути   ·   "+Fmt(r.Position)+"   ·   "+Mathf.RoundToInt(r.EnergyKwh)+" кВт·ч (игра)",68,y+318,Width-138,68,23,Light);
            Key35(p,"Вернуться в депо",68,y+460,420,88,()=>host.ToDepot(),Sea,Ink,26);
        }
        void Driving(RectTransform page){
            if(!host.IsFreight){Driving709R4(page);return;}
            var r=host.Run;float w=Width,h=Height;
            var top=Box(page,18,15,w-36,110,Panel).rectTransform;OpaqueHUD(top);
            speed=Label(top,"",14,18,194,78,43,Light,true,C);
            Box(top,214,21,3,68,Sea,ShapeType.Plain);
            station=Label(top,"",234,14,w-690,39,23,Light,true);
            phase=Label(top,"",234,57,w-690,38,17,Muted);
            fps=Label(top,"",w-448,22,82,48,16,Sea,true,C);
            cam=Key35(top,"Камера",w-351,23,171,74,host.CameraNext,Slate,Light,18);
            Key35(top,"Пауза",w-165,23,104,74,host.Pause,Slate,Light,19);
            var b=Box(page,18,h-169,w-36,152,Panel).rectTransform;OpaqueHUD(b);
            float sw=(w-656)*.5f;Slider(b,18,10,sw,126,true);Slider(b,34+sw,10,sw,126,false);
            float x=48+sw*2; operation=Key35(b,"Обслужить",x,20,226,101,host.Operate,Sea,Ink,20);
            Key35(b,host.Controls?"Пульт ×":"Пульт",x+239,20,138,101,host.ToggleControls,Slate,Light);
            Key35(b,"Экстр.",x+390,20,142,101,()=>{r.ToggleEmergency();Refresh();},new Color32(139,54,46,242),Light);
            context=Label(page,"",23,136,w-47,40,19,Light,true);
            if(!host.Controls){
                stationCam37=Key35(page,"Станция",23,184,179,73,host.ShowStation37,Slate,Light,18);
                stationShunt37=Key35(page,"Манёвр · путь II",216,184,288,73,host.RequestStationShunt37,Sea,Ink,18);
            }
            if(host.Controls){
                float ww=614,hh=259;var p=Box(page,(w-ww)*.5f,(h-hh)*.48f,ww,hh,Panel).rectTransform;OpaqueHUD(p);
                gear=Label(p,"",16,6,ww-32,32,17,Muted,true);
                Key35(p,"Реверс",14,49,134,74,host.Reverse,Slate,Light,17);
                Key35(p,host.IsFreight?"Пант. I":"Пантограф",159,49,145,74,()=>{r.TogglePantographA();Refresh();},Slate,Sea,17);
                if(host.IsFreight)Key35(p,"Пант. II",315,49,142,74,()=>{r.TogglePantographB();Refresh();},Slate,Sea,17);
                else Key35(p,"Щётки",315,49,142,74,host.Owner.ToggleWeatherWipers,Slate,Sea,17);
                Key35(p,"Гудок",468,49,132,74,host.Horn,Slate,Light,17);
                Key35(p,"Фары",14,139,134,75,host.Owner.ToggleHeadlamps,Slate,Light,17);
                Key35(p,"Свет кабины",159,139,145,75,host.Owner.ToggleCabLamp,Slate,Light,16);
                Key35(p,"Камера",315,139,142,75,host.CameraNext,Slate,Light,17);
                Key35(p,"Закрыть",468,139,132,75,host.ToggleControls,Sea,Ink,17);
                panto=Label(p,"",16,218,ww-32,31,17,Muted);
            }
        }
        void Slider(RectTransform p,float x,float y,float w,float h,bool traction){
            var bg=Box(p,x,y,w,h,Slate).rectTransform;
            var txt=Label(bg,"",10,8,w-20,44,21,Light,true,C);
            Box(bg,14,72,w-28,15,new Color32(21,37,42,255),ShapeType.Plain);
            var bar=Box(bg,14,72,w-28,15,traction?Sea:Orange,ShapeType.Plain);
            Label(bg,"0",9,91,36,26,15,Muted);Label(bg,"100",w-42,91,35,26,15,Muted);
            Drag(bg,q=>{var r=host.Run;if(r==null||host.Page!=FleetPage35.Driving)return;
            float n=Mathf.Clamp01((q.x-14)/(w-28));if(n<.025f)n=0;if(n>.975f)n=1;
                if(traction)r.SetPower(n);else r.SetBrake(n);Refresh();});
            if(traction){tPower=txt;powerBar=bar;}else{tBrake=txt;brakeBar=bar;}
        }
        static void Set(Text t,string s){if(t&&t.text!=s)t.text=s;}
        internal void Refresh(){
            var r=host.Run;if(r==null||host.Page!=FleetPage35.Driving)return;
            if(!host.IsFreight){Refresh709R4();return;}
            if(stationCam37)stationCam37.transform.parent.gameObject.SetActive(host.StationNear37);
            if(stationShunt37)stationShunt37.transform.parent.gameObject.SetActive(host.StationShuntReady37);
            Set(speed,Mathf.RoundToInt(r.Kmh)+" км/ч");Set(station,r.TargetName+"   "+Fmt(r.DistanceToTarget));
            Set(phase,(host.IsFreight?"ГРУЗОВОЙ 801":"ДВУХЭТАЖНЫЙ 709")+"   ·   "+(int)r.MaxKmh+" км/ч   ·   "+Clock35(r.Elapsed));
            Set(fps,host.Owner.ShowLiveFPS?host.Owner.LiveFpsText34:"");Set(cam,host.ViewName+"  ›");
            Set(tPower,"Тяга  "+Mathf.RoundToInt(100*r.Power)+"%");Set(tBrake,"Тормоз  "+Mathf.RoundToInt(100*r.Brake)+"%");
            if(powerBar)powerBar.rectTransform.localScale=new Vector3(r.Power,1,1);if(brakeBar)brakeBar.rectTransform.localScale=new Vector3(r.Brake,1,1);
            string block=!r.TractionAvailable?(r.Emergency?"ЭКСТРЕННЫЙ ТОРМОЗ":!r.DoorsLocked?"ДВЕРИ НЕ ЗАПЕРТЫ":!r.ContactA&&!r.ContactB?"НЕТ КОНТАКТА С ПРОВОДОМ":""):"";
            string advice=r.Notice;
            if(advice.Length==0){if(r.Stopped&&r.Brake>.08f)advice="Отпустите тормоз и плавно добавьте тягу.";
                else if(r.AdvisoryKmh+3<r.Kmh)advice="К остановке или ограничению: ориентир "+Mathf.RoundToInt(r.AdvisoryKmh)+" км/ч.";
                else if(host.MeetingInView)advice="ВЛ85 на соседнем пути. Камера «Разъезд» доступна.";
                else advice=host.IsFreight?(r.Loaded?"Груз принят. Следуйте к месту выгрузки.":"Следуйте в Озёрную для погрузки."):
                    "У метки остановитесь, снимите тягу и откройте двери.";}
            if(host.StationNear37&&r.ShuntRequested37&&host.ViewName=="Станция")advice=r.ShuntMessage37+" · главный путь независим";
            Set(context,(block.Length>0?block+"   ·   ":"")+advice);
            Set(operation,host.IsFreight?(r.CargoCommandAvailable?(r.Loaded?"Выгрузить уголь":"Погрузить уголь"):r.ServiceProgress>0&&r.ServiceProgress<1?"Операция  "+Mathf.RoundToInt(r.ServiceProgress*100)+"%":r.Loaded?"Уголь на борту":"Порожний"):r.Doors==FleetDoor35.Locked?"Открыть двери":r.Doors==FleetDoor35.Open?"Закрыть двери":(r.Doors==FleetDoor35.Opening?"Открытие ":"Закрытие ")+Mathf.RoundToInt(100*r.DoorTravel)+"%");
            Set(gear,(r.Direction<0?"НАЗАД":r.Direction>0?"ВПЕРЁД":"НЕЙТРАЛЬ")+"   ·   ИГРОВОЙ ПУЛЬТ   ·   "+(r.Emergency?"ЭКСТРЕННОЕ":"ГОТОВ"));
            Set(panto,(r.ContactA?"I: контакт":"I: нет контакта")+(host.IsFreight?(r.ContactB?"    II: контакт":"    II: нет контакта"):""));
        }
    }
}
