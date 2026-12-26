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
        internal void Bind(FleetHost35 h){host=h;Setup();}
        protected override bool PairEnabled39=>host&&host.Extended39&&host.Page==FleetPage35.Driving;
        protected override void Pair39(Vector2 delta,float spread)=>host.Pair39(delta,spread);
        protected override void Pan(Vector2 d)=>host.Look(d);
        protected override void Draw(RectTransform page){
            if(host.Page==FleetPage35.Pause&&cameraMenu39){CameraMenu39(page);return;}cameraMenu39=false;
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
            Stage(p,"NORTHLINE    /    ПАРК  038","Служебное депо","Два самостоятельных рейса. Старые маршруты и их сохранения остаются в главном меню.");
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
            if(!f&&ok)Key35(p,host.Owner.ModernEp39?"Кабина: новая  ›":"Кабина: старая  ›",21,200,w-42,72,()=>{host.Owner.NextEp39();Rebuild();},Panel,Sea,19);
            else Label(p,ok?"5,4 км   ·   место встречи на разъезде":"Нужен личный пакет моделей 0.3.5",23,205,w-40,36,17,ok?accent:Red,true);
            float btn=(w-64)/3;
            Key35(p,"Новый рейс",20,273,btn,75,ok?(Action)(()=>host.Choose(k,false)):null,ok?accent:Panel,ok?Ink:Muted);
            Key35(p,"Наблюдать",32+btn,273,btn,75,ok?(Action)(()=>host.Choose39(k,false,true)):null,Slate,ok?accent:Muted,19);
            bool saved=ok&&host.HasSave(k);
            Key35(p,saved?"Продолжить":host.HasShort(k)?"Запись 0.3.5":"Нет записи",44+2*btn,273,btn,75,saved?(Action)(()=>host.Choose(k,true)):null,Panel,saved?Light:Muted);
        }
        void Confirm(RectTransform p){
            Stage(p,"ДЕПО   /   СОХРАНЕНИЕ","Начать заново?",host.HasSave(host.Pending)?"Будет заменена только запись этого рейса. Остальные не изменятся.":"Старая запись короткого состава останется для 0.3.5. Начать отдельный рейс с длинным составом?");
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
            Key35(p,"Настройки камеры",Width-348,y+442,280,75,()=>{cameraMenu39=true;Rebuild();},Slate,Light,20);
            Key35(p,r.Observer39?"Наблюдатель · вкл":"Наблюдатель · выкл",68,y+534,350,76,host.ObserverToggle39,Slate,Light,20);
            if(host.SaveProblem)Key35(p,"Выйти без сохранения",440,y+442,360,75,host.ExplicitDiscard,Red,Ink,19);
        }
        bool cameraMenu39;
        internal bool CloseCameraMenu39(){if(!cameraMenu39||host.Page!=FleetPage35.Pause)return false;cameraMenu39=false;Rebuild();return true;}
        void CameraMenu39(RectTransform p){
            Stage(p,"РЕЙС   /   НАСТРОЙКИ","Камера и видимость","Поездка остаётся на паузе. Изменения общие для всех рейсов.");
            float y=(Height-720)*.5f;
            Label(p,"Дальность обзора",70,y+230,300,75,23,Light);
            Key35(p,ViewSettings39.RangeLabel(host.Owner.Ultra),394,y+230,276,75,()=>{host.Owner.ChangeRange39();Rebuild();},Slate,Sea,23);
            Label(p,"Инверсия оси X",70,y+322,300,75,23,Light);
            Key35(p,ViewSettings39.Invert?"Включена":"Выключена",394,y+322,276,75,()=>{ViewSettings39.ToggleX();Rebuild();},Slate,Sea,23);
            Label(p,"Инверсия оси Y",70,y+414,300,75,23,Light);
            Key35(p,ViewSettings39.InvertY?"Включена":"Выключена",394,y+414,276,75,()=>{ViewSettings39.ToggleY();Rebuild();},Slate,Sea,23);
            Key35(p,"Назад к паузе",70,y+530,350,75,()=>CloseCameraMenu39(),Orange,Ink,22);
        }
        void Result(RectTransform p){
            var r=host.Run;Stage(p,"РЕЙС   /   ИТОГ",r.Complete?"Рейс завершён":"Рейс остановлен",r.Notice);
            float y=(Height-720)*.5f;Label(p,r.Score+" / 100",68,y+208,450,98,68,Sea,true);
            Label(p,Clock35(r.Elapsed)+" в пути   ·   "+Fmt(r.Position)+"   ·   "+Mathf.RoundToInt(r.EnergyKwh)+" кВт·ч (игра)",68,y+318,Width-138,68,23,Light);
            Key35(p,"Вернуться в депо",68,y+460,350,88,()=>host.ToDepot(),Slate,Light,24);
            if(r.CanTurn39)Key35(p,"Сменить кабину и вернуться",438,y+460,440,88,host.Turn39,Sea,Ink,22);
        }
        void Driving(RectTransform page){if(host.IsFreight)Driving80138(page);else Driving709R4(page);}
        static void Set(Text t,string s){if(t&&t.text!=s)t.text=s;}
        internal void Refresh(){
            var r=host.Run;if(r==null||host.Page!=FleetPage35.Driving)return;
            if(host.IsFreight)Refresh80138();else Refresh709R4();
        }
    }
}
