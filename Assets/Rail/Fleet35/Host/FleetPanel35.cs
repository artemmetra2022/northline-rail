using System;
using UnityEngine;
using UnityEngine.UI;

namespace RailSim
{
    /// Mobile SafeArea UI. Every main control >=72 design units high, two independent multi-touch drags.
    internal sealed partial class FleetPanel35 : DriveCanvas
    {
        new static readonly Color Ink=new Color32(9,24,30,255), Panel=new Color32(12,30,38,235), Slate=new Color32(34,58,66,247);
        static readonly Color Light=new Color32(237,242,231,255);
        new static readonly Color Muted=new Color32(172,191,187,255),Sea=new Color32(95,219,194,255);
        static readonly Color Orange=new Color32(242,167,94,255),Red=new Color32(255,131,105,255);
        const TextAnchor C=TextAnchor.MiddleCenter;
        FleetHost35 host;
        internal void Bind(FleetHost35 h){host=h;game=h.Owner;Setup();}
        protected override bool PairEnabled39=>host&&!host.Rider.Active&&host.Extended39&&host.Page==FleetPage35.Driving;
        protected override void Pair39(Vector2 delta,float spread)=>host.Pair39(delta,spread);
        protected override void Pan(Vector2 d){
            if(InGallery){host.DragGallery(d);return;}
            host.Look(d);
        }
        protected override void Draw(RectTransform page){
            if(host.PreparingMap79)return;
            if(!InGallery)host.CloseGallery();
            if(host.Page==FleetPage35.Pause){
                if(graphicsPanel){GraphicsDialog(page);return;}
                if(weatherPanel){EnvironmentDialog(page);return;}
                if(confirmRestart || confirmDiscard){ConfirmPauseAction(page);return;}
            }else{
                graphicsPanel=weatherPanel=confirmRestart=confirmDiscard=false;
            }
            switch(host.Page){
                case FleetPage35.Depot:if(routes45)Routes45(page);else if(temMenu)TemMenu(page);else if(builder41)Builder41(page);else if(missionMenu)MissionMenu(page);else Depot(page);break;case FleetPage35.Confirm:Confirm(page);break;
                case FleetPage35.Pause:Pause(page);break;case FleetPage35.Result:Result(page);break;
                default:
                    if(host.Run.Sort78!=null){SortDesk78(page);break;}
                    if(host.Run.Sorting77){YardDesk77(page);break;}
                    if(host.Run.ShiftBusy76){ShiftDesk76(page);break;}
                    TestBadge57(page);
                    if(host.Rider.Active){PassengerHud48(page,host.Rider,host.Return48,host.Pause);break;}
                    if(host.Walk.Active){WalkHud(page,host.Walk,host.ToggleWalk,host.Pause);break;}
                    if(host.Flying)FlightHud(page,host.Flight,host.ReturnCamera,()=>host.SelectCamera(0),host.Pause,host.Horn,host.Run.ToggleEmergency);
                    else Driving(page);
                    KlubHud(page,host.Safety,host.IsCab38&&!host.Run.Diesel);
                    if(host.Run.Network&&!host.Flying)RadioDesk76(page);
                    PeopleBanner(page);break;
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
            bool tasks=host.Page==FleetPage35.Depot&&routes45;
            Label(p,title,68,top+62,Width-(tasks?545:135),67,tasks&&Width<1410?39:49,Light,true);
            Label(p,sub,70,top+132,Width-135,42,19,Muted);
        }
        void Confirm(RectTransform p){
            Stage(p,"ДЕПО   /   СОХРАНЕНИЕ","Начать заново?",host.HasSave(host.Pending)?"Будет заменена только запись этого рейса. Остальные не изменятся.":"Старая запись короткого состава останется для 0.3.5. Начать отдельный рейс с длинным составом?");
            float top=(Height-720)*.5f;Key35(p,"Сохранить прежнюю",64,top+380,360,87,()=>host.Confirm(false),Slate,Light);
            Key35(p,"Начать новый рейс",455,top+380,360,87,()=>host.Confirm(true),Orange,Ink);
        }
        static string Fmt(float m){return Mathf.Abs(m)>=1000?(m/1000f).ToString("0.0")+" км":Mathf.RoundToInt(m)+" м";}
        static readonly string[] numbers52=new string[401],percent52=new string[101];
        static string Number52(int i)=>i<0||i>=numbers52.Length?i.ToString():(numbers52[i]??(numbers52[i]=i.ToString()));
        static string Percent52(int i)=>i<0||i>100?i+"%":(percent52[i]??(percent52[i]=Number52(i)+"%"));
        static int clockSecond52=int.MinValue;
        static string clockText52;
        static string Clock35(float s){
            int i=(int)s;
            if(clockText52==null||clockSecond52!=i){
                clockSecond52=i;clockText52=(i/60).ToString("00")+":"+(i%60).ToString("00");
            }
            return clockText52;
        }
        bool confirmRestart, confirmDiscard;

        void Pause(RectTransform page)
        {
            var r=host.Run;
            string train=r.Sort78!=null?"Озёрная-Сортировочная  ·  ТЭМ18ДМ":r.Network?r.Formation.Engine+"  ·  "+r.Terminus45:r.FreeTem?"ТЭМ18ДМ · Свободная поездка":r.Built?r.Formation.Engine+"  ·  "+r.Formation.Service:r.Diesel?"ТЭМ18ДМ · "+r.TemTitle:r.Duty!=Duty40.Regular?r.MissionTitle:r.Rescue?"ВЛ85 · Буксировка Чижика":host.IsFreight?"№801 · ВЛ85-079":"№709 · ЭП20-029";
            string detail=r.Sort78!=null?r.Sort78.Task:r.OneOff?(string.IsNullOrEmpty(r.Notice)?r.TargetName:r.Notice):host.IsFreight ? (r.Loaded?"Грузовой состав с грузом":"Порожний грузовой состав")
                : "Двухэтажный состав  ·  "+r.TargetName;
            var p=PauseFrame(page,train,detail,r.Kmh,r.Position,r.Elapsed,host.Status,host.SaveProblem,
                host.Pause,r.Studio79!=null?"В редактор":"В депо",()=>host.ToDepot(),out _,host.CanRide48&&!host.Rider.Active?(Action)host.Ride48:null);
            if(host.Rider.Active)Key(p,"В кабину",244,9,295,60,host.Return48,Slate,Sea,20);
            else if(r.Sort78==null&&(r.Yard77==null||!r.Sorting77&&r.Front<=FirYard77.First))WalkKey(p,r.Stopped,host.Walk,host.ToggleWalk);
            ServiceKeys(p,r.Observer39,r.Yard77!=null||r.FullShift76||r.OneOff&&!r.Network&&!r.Ed||host.Rider.Active||host.Walk.Active?null:(Action)host.ObserverToggle39,()=>{confirmRestart=true;Rebuild();});
            if(r.Yard77!=null){
                Label(p,"Еловая  ·  "+r.Yard77.Hooks+" из 7  ·  проб "+r.Yard77.Tests,335,444,290,72,18,Muted,false,C);
            }else if(r.Network&&r.Studio79==null){
                string setting=r.Diverging?"вправо":"влево";
                if(r.CanThrow45&&!host.Walk.Active)Key(p,"Стрелка № 1  ·  "+setting+"  ›",335,444,290,72,host.Switch45,Slate,Amber,19);
                else Label(p,"Стрелка № 1  ·  "+setting,335,444,290,72,18,Muted,false,C);
            }
            if(host.SaveProblem)
                Key(p,"Выйти без сохранения",335,444,290,72,()=>{confirmDiscard=true;Rebuild();},Slate,Coral,18);
        }

        internal bool ClosePausePanel()
        {
            if(host.Page==FleetPage35.Depot&&routes45){routes45=false;Rebuild();return true;}
            if(host.Page==FleetPage35.Depot&&temMenu){if(freePicker)freePicker=false;else temMenu=false;Rebuild();return true;}
            if(host.Page==FleetPage35.Depot&&builder41){CloseBuilder41();return true;}
            if(host.Page==FleetPage35.Depot&&missionMenu){missionMenu=false;Rebuild();return true;}
            if(host.Page!=FleetPage35.Pause)return false;
            if(TryCloseGraphics() || TryCloseEnvironment())return true;
            if(!confirmRestart && !confirmDiscard)return false;
            confirmRestart=confirmDiscard=false;
            Rebuild();
            return true;
        }

        void ConfirmPauseAction(RectTransform page)
        {
            var p=Modal(page,350);
            Label(p,confirmDiscard?"Выйти без сохранения?":"Начать заново?",10,20,540,58,32,Frost,true,C);
            Label(p,confirmDiscard?"Последние изменения будут потеряны.":host.Run.OneOff?"Задание начнётся сначала.":"Новый рейс заменит текущую запись.",
                10,85,540,48,20,Muted,false,C);
            Key(p,"Назад к паузе",32,147,496,75,()=>ClosePausePanel(),Slate,Frost,22);
            Key(p,confirmDiscard?"Выйти без сохранения":host.Run.OneOff?"Начать заново":"Заменить и начать",32,238,496,75,()=>{
                bool discard=confirmDiscard;
                confirmRestart=confirmDiscard=false;
                if(discard)host.ExplicitDiscard();else host.RestartPaused();
            },confirmDiscard?Coral:Amber,Ink,22);
        }
        void Result(RectTransform p){
            var r=host.Run;Stage(p,r.Sort78!=null?"ДСП    /    ОЗЁРНАЯ-СОРТИРОВОЧНАЯ":r.Network?"МАРШРУТЫ   /   "+r.Formation.Engine:r.Built?"КОНСТРУКТОР   /   "+r.Formation.Engine:r.Diesel?"ТЭМ18ДМ   /   "+r.TemTitle:r.Duty==Duty40.Regular?"РЕЙС   /   ИТОГ":r.MissionTitle,r.Complete?"Рейс завершён":"Рейс остановлен",r.Notice);
            float y=(Height-720)*.5f;Label(p,r.Score+" / 100",68,y+208,450,98,68,Sea,true);
            Label(p,Clock35(r.Elapsed)+" в пути   ·   "+Fmt(r.Position)+"   ·   "+Mathf.RoundToInt(r.EnergyKwh)+" кВт·ч (игра)",68,y+318,Width-138,68,23,Light);
            if(r.Sort78!=null&&r.Complete)
                Label(p,"Сформировано 2 отправления   ·   6 вагонов   ·   528 т   ·   вытяжка свободна",68,y+388,Width-138,50,20,Sea,true);
            if(r.Yard77!=null&&r.Complete){
                var cars=r.Yard77.Cars;
                string list="";
                for(int i=0;i<cars.Length;i++)list+=(i==0?"Мазут: ":i==3?"     /     Уголь: ":"   ")+cars[i].Number;
                Label(p,list,68,y+388,Width-138,50,19,Sea,true);
            }
            if(r.Ermak){
                float error=-r.DistanceToTarget*r.CabSign39;
                string stop=r.Complete?(Mathf.Abs(error)<.05f?"Точно у отметки":(error<0?"Недоезд ":"Переезд отметки ")+Mathf.Abs(error).ToString("0.00")+" м"):"Остановка не засчитана";
                Label(p,"Пик "+r.Peak62.ToString("0.0")+" км/ч   ·   "+stop,68,y+388,Width-138,50,21,Sea,true);
            }
            Key35(p,r.Studio79!=null?"В редактор":"Вернуться в депо",68,y+460,350,88,()=>host.ToDepot(),Slate,Light,24);
            if(r.OneOff)Key35(p,r.Built?"Повторить рейс":"Повторить задание",438,y+460,395,88,host.RestartPaused,Sea,Ink,22);
            if(r.CanTurn39)Key35(p,"Сменить кабину и вернуться",438,y+460,440,88,host.Turn39,Sea,Ink,22);
        }
        void Driving(RectTransform page){if(host.IsFreight)Driving80138(page);else Driving709R4(page);}
        static void Set(Text t,string s){if(t&&t.text!=s)t.text=s;}
        internal void Refresh(){
            var r=host.Run;if(r==null||host.Page!=FleetPage35.Driving)return;
            if(r.Sort78!=null){SortValues78(r);return;}
            if(r.Sorting77){Values77(r);return;}
            if(r.ShiftBusy76){ShiftValues76(r);return;}
            if(host.Rider.Active||host.Walk.Active)return;
            if(r.Network&&!host.Flying)RadioValues76(r);
            if(host.Flying){FlightValues(host.Flight,r.Kmh,r.MaxKmh);return;}
            if(host.IsFreight)Refresh80138();else Refresh709R4();
        }
    }
}
