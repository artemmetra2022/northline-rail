using UnityEngine;
using UnityEngine.UI;
namespace RailSim {
    internal sealed partial class FleetHost35 {
        internal bool Available77=>ForestData70.Available&&CanBuild(new Consist41("M"))&&CanBuild(new Consist41("LTC"));
        internal void Begin77(){
            if(Page!=FleetPage35.Depot||!Available77)return;
            ui.EndRouteSelection45();
            Begin(FleetDrive35.Yelovaya77());
        }
        partial void Sync77(FirYard77 y);
        internal void Press77(YardCmd77 cmd){
            if(Page!=FleetPage35.Driving||Run==null||!Run.Sorting77)return;
            var y=Run.Yard77;
            if(y.Command(cmd))Sync77(y);
        }
    }
    internal sealed partial class FleetPanel35 {
        Text hint77,read77,rules77,status77;
        readonly Text[] buttons77=new Text[9];
        partial void Map77(RectTransform p);
        partial void MoveMap77(FleetDrive35 r);
        static string Road77(int n)=>n==3?"III":n==2?"II":"I";
        static string Work77(FirYard77 y){
            switch(y.Stage){
                case YardStep77.Tanks:return "Сцепить цистерны";
                case YardStep77.Coal:return "Сцепить группы";
                case YardStep77.Collect:return "Сцепить ВЛ10";
                case YardStep77.PipeTanks:case YardStep77.PipeCoal:case YardStep77.PipeLead:return "Соединить рукава";
                case YardStep77.Apply:return "Проба: тормоз";
                case YardStep77.Release:return "Проба: отпуск";
                case YardStep77.Secure:return "Закрепить состав";
                case YardStep77.Separate:return "Отцепить ТЭМ";
                case YardStep77.Park:return "Принять ВЛ10";
                case YardStep77.Clearance:return "Запросить выезд";
                default:return "Ждите проверки";
            }
        }
        static string Hint77(FleetDrive35 r){
            var y=r.Yard77;
            if(y.Alert!="")return y.Alert;
            if(!y.Drive){
                if(y.Stage==YardStep77.Charge)return "Зарядка магистрали. Контролируйте хвост по приборам.";
                if(y.Stage==YardStep77.Filling)return "Тормозная волна идёт по составу. Ждите доклада.";
                if(y.Stage==YardStep77.Draining)return "Дождитесь отпуска тормозов последнего вагона.";
                return r.LastRadio76;
            }
            if(y.Ready)return "Зазор выбран. Подтвердите сцепку справа.";
            if(y.Parked)return r.Stopped?"ТЭМ на II. Подтвердите смену локомотива.":"Вы в зоне стоянки. Нажмите «Стоп».";
            if(!y.FirstSet)return "Переведите №1 с главного на грузовую ветку.";
            bool park=y.Stage==YardStep77.Park;
            bool third=!park&&y.Stage!=YardStep77.Tanks;
            if(y.Third!=third){
                if(!y.LockB)return third?"Стрелка свободна. Переведите №2 на III.":"Стрелка свободна. Переведите №2 на II.";
                if(!y.Permit)return "Запросите ДСП для вытяжки назад за стрелку №2.";
                if(y.Clearance>=0)return "Хвост вышел за №2. Стоп, затем переведите стрелку.";
                return "← К Каменке: освободите №2. Осталось "+(-y.Clearance).ToString("0")+" м.";
            }
            if(!y.Permit)return "Маршрут выставлен. Запросите разрешение у ДСП.";
            if(park)return r.Position<FirYard77.ParkCentre?"К упорам → до метки ТЭМ на II. В зоне нажмите «Стоп».":"← Верните ТЭМ к метке стоянки на II.";
            if(y.Gap<4)return "Для сцепки на малом ходу: 1,8 км/ч → до касания.";
            return y.Stage==YardStep77.Tanks?"К упорам → за 3 цистернами. Для стыковки выберите 1,8.":
                y.Stage==YardStep77.Coal?"Осаживайте → цистерны к 4 полувагонам на III.":"Подайте ВЛ10 → на III за семью вагонами.";
        }
        void YardDesk77(RectTransform p){
            var r=host.Run;
            var y=r.Yard77;
            float top=Height-206,half=(Width-80)*.5f;
            Box(p,20,12,Width-40,139,new Color(.025f,.060f,.077f,.92f));
            Map77(p);
            rules77=Label(p,"",half+40,23,half-163,35,19,Sea,true);
            read77=Label(p,"",half+40,61,half-65,34,20,Light,true);
            status77=Label(p,"",half+40,101,half-42,36,17,Muted);
            Key35(p,"Пауза",Width-162,20,130,45,host.Pause,Slate,Light,18);
            Box(p,20,top,Width-40,193,new Color(.025f,.060f,.077f,.94f));
            hint77=Label(p,"",35,top+2,Width-70,43,20,Orange,true,C);
            float w=(Width-106)/5,b=(Width-96)/4;
            void Add(YardCmd77 cmd,string title,int index,int row){
                float cell=row==0?w:b;
                bool main=cmd==YardCmd77.Work||cmd==YardCmd77.Stop;
                buttons77[(int)cmd]=Key35(p,title,33+index*(cell+10),top+46+row*73,cell,64,()=>{
                    if(host.Run!=r||!r.Sorting77||host.Page!=FleetPage35.Driving)return;
                    host.Press77(cmd);
                    if(r.Sorting77)Values77(r);
                },main?Orange:Slate,main?Ink:Light,18);
            }
            Add(YardCmd77.First,"Стрелка 1",0,0);
            Add(YardCmd77.Second,"Стрелка 2",1,0);
            Add(YardCmd77.Permit,"Запрос ДСП",2,0);
            Add(YardCmd77.Camera,"Камера",3,0);
            Add(YardCmd77.Work,Work77(y),4,0);
            Add(YardCmd77.West,"←  К Каменке",0,1);
            Add(YardCmd77.Stop,"СТОП",1,1);
            Add(YardCmd77.East,"К упорам  →",2,1);
            Add(YardCmd77.Speed,"Скорость",3,1);
            Values77(r);
        }
        void Values77(FleetDrive35 r){
            var y=r.Yard77;
            MoveMap77(r);
            bool park=y.Stage==YardStep77.Park&&y.Road==2;
            Set(rules77,"ЕЛОВАЯ   /   "+(r.Diesel?"ТЭМ18ДМ":"ВЛ10")+"    •    "+y.Hooks+" из 7    •    "+(r.MassKg/1000).ToString("0")+" т");
            Set(read77,y.BrakeTest?$"ТМ {y.Charge:0%}   •   ТЦ головы {r.BrakeCylinder:0%}   •   хвоста {r.Line76.TailBrake:0%}":
                $"{r.Kmh:0.0} км/ч    •    "+(park?"Метка "+(FirYard77.ParkCentre-r.Position).ToString("+0;-0;0"):
                y.Move<0?"До границы "+(y.WestEnd-y.WestLimit).ToString("0"):"Зазор "+y.Gap.ToString("0.00"))+" м");
            Set(status77,y.Drive&&r.RadioLine76!=""?r.RadioLine76:
                "Путь "+Road77(y.Road)+"   /   "+(y.Continuous?"Рукава соединены":"Магистраль разобщена")+"   /   Пробы "+y.Tests+" из 2");
            Set(hint77,Hint77(r));
            Set(buttons77[0],"←  К Каменке");Set(buttons77[2],"К упорам  →");
            Set(buttons77[3],"Лимит   "+y.Selected.ToString("0.#")+" км/ч");
            Set(buttons77[4],"№1   "+(y.FirstSet?"II / III":"I")+(y.LockA?"   занят":""));
            Set(buttons77[5],"№2   "+(y.Third?"III":"II")+(y.LockB?"   занят":""));
            Set(buttons77[6],y.Permit?"ДСП • разрешено":"Запрос ДСП");
            Set(buttons77[7],Work77(y));
            Set(buttons77[8],y.Camera==0?"Вид: общий":y.Camera==1?"Вид: сцепка":"Вид: кабина");
            buttons77[6].color=y.Permit?Sea:Light;
            buttons77[0].color=y.Move<0?Sea:Light;
            buttons77[2].color=y.Move>0?Sea:Light;
            buttons77[4].color=y.LockA?Muted:Light;buttons77[5].color=y.LockB?Muted:Light;
        }
    }
}
