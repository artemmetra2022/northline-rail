using System;
using UnityEngine;

namespace RailSim
{
    internal sealed partial class FleetPanel35
    {
        const string LayoutKey41="rail.depot.layout.";
        static readonly string[] Defaults41={"EDDD","VABNPUFT","EDDBPNU","VEVE","MVE"};
        bool builder41;
        int slot41,selected41;
        Consist41 draft41,previous41;

        void OpenBuilder41(){
            builder41=true;
            Load41(Mathf.Clamp(PlayerPrefs.GetInt(LayoutKey41+"active",0),0,Defaults41.Length-1));
        }
        void Load41(int slot){
            slot41=slot;
            var code=PlayerPrefs.GetString(LayoutKey41+slot,Defaults41[slot]);
            draft41=new Consist41(Consist41.Valid(code)?code:Defaults41[slot]);
            selected41=draft41.Count-1;previous41=null;
            Rebuild();
        }
        void Save41(){
            PlayerPrefs.SetString(LayoutKey41+slot41,draft41.Code);
            if(slot41<Defaults41.Length)PlayerPrefs.SetInt(LayoutKey41+"active",slot41);
            PlayerPrefs.Save();
        }
        void CloseBuilder41(){Save41();builder41=false;Rebuild();}
        void Edit41(string code,int index){
            if(code==draft41.Code)return;
            previous41=draft41;draft41=new Consist41(code);
            selected41=Mathf.Min(index,draft41.Count-1);
            Save41();Rebuild();
        }
        void Shift41(int delta){
            int i=selected41+1;
            var code=draft41.Code.ToCharArray();
            char tmp=code[i];code[i]=code[i+delta];code[i+delta]=tmp;
            if(code[i]==tmp){selected41+=delta;Rebuild();}
            else Edit41(new string(code),selected41+delta);
        }

        void Wagon41(RectTransform parent,int i){
            bool filled=i<draft41.Count,focus=i==selected41;
            float x=157*(i%7),y=166+94*(i/7);
            Color bg=focus?Sea:filled?Slate:Panel,ink=focus?Ink:Light;
            var card=Box(parent,x,y,176,86,bg).rectTransform;
            card.localScale=new Vector3(.86f,1,1);
            if(!filled){
                Label(card,(i+1).ToString("00"),0,0,176,86,22,Muted,true,C);
                return;
            }
            Button(card,()=>{selected41=i;Rebuild();});
            char car=draft41.Car(i);
            string title=draft41.Ed?(car=='R'?"Моторный":car=='H'?"Головной":"Прицепной"):car=='E'?"ЭП20":car=='V'?"ВЛ85":car=='D'?"Двухэтажный":car=='B'?"Крытый":car=='P'?"Хоппер":car=='A'?"TCL-1":car=='F'?"TCL-4":car=='N'?"12-7023":car=='U'?"12-7023 уголь":car=='T'?"Цистерна":car=='C'?"Уголь":"Порожний";
            Label(card,(i+1).ToString("00"),8,4,30,30,17,focus?Ink:Muted,true,C);
            Label(card,title,0,51,176,31,18,ink,true,C);
            Color shell=car=='D'?(focus?Light:Sea):Orange;
            Box(card,39,39,106,5,ink,ShapeType.Plain);
            for(int j=0;j<4;j++)Box(card,45+12*j+(j>=2?47:0),42,10,10,ink,ShapeType.Circle);
            if(draft41.Ed){
                Box(card,39,14,106,25,focus?Light:Sea,ShapeType.Plain);
                for(int j=0;j<6;j++)Box(card,45+16*j,19,11,10,Ink,ShapeType.Plain);
                if(car=='R')Box(card,60,7,27,5,ink,ShapeType.Plain);
            }else if(Consist41.IsEngine(car)){
                bool vl=car=='V';
                Color paint=focus?Light:vl?new Color32(145,195,247,255):new Color32(255,154,134,255);
                Box(card,39,14,106,25,paint,ShapeType.Plain);
                Box(card,40,30,104,4,Ink,ShapeType.Plain);
                for(int j=0;j<2;j++){
                    Box(card,42+85*j,17,15,10,Ink,ShapeType.Plain);
                    Box(card,54+55*j,9,21,5,ink,ShapeType.Plain);
                    Box(card,59+55*j,6,13,3,ink,ShapeType.Plain);
                    for(int t=0;t<3;t++)Box(card,64+j*34+t*5,18,3,8,Ink,ShapeType.Plain);
                }
                if(vl)Box(card,90,14,4,25,bg,ShapeType.Plain);
            }else if(car=='D'){
                Box(card,40,9,104,30,shell,ShapeType.Plain);
                for(int j=0;j<12;j++)Box(card,46+16*(j%6),14+12*(j/6),11,7,Ink,ShapeType.Plain);
            }else if(car=='T'){
                Box(card,49,10,86,29,shell);
                Box(card,84,6,16,5,ink,ShapeType.Plain);
            }else{
                if(car=='C'||car=='U')Box(card,49,9,86,21,Ink);
                Box(card,41,17,102,22,shell,ShapeType.Plain);
                for(int j=0;j<6;j++)Box(card,46+18*j,18,2,20,Ink,ShapeType.Plain);
            }
            if(draft41.Outside==i+1)Box(card,7,77,162,5,Red,ShapeType.Plain);
        }

        void Builder41(RectTransform page){
            Box(page,-120,-120,Width+240,Height+240,new Color(.024f,.062f,.077f,.98f),ShapeType.Plain);
            var p=Box(page,(Width-1096)*.5f,(Height-720)*.5f,1096,720,Color.clear,ShapeType.Plain).rectTransform;
            var plan=draft41;
            int n=plan.Count,k=selected41;
            Label(p,plan.Engine+"   /   "+plan.Service.ToUpperInvariant(),0,7,450,27,17,Sea,true);
            Label(p,"Конструктор составов",0,30,480,45,36,Light,true);
            void Stat(int i,string title,string value){
                float x=488+i*154;
                Label(p,title,x,10,146,26,17,Muted,false,C);
                Label(p,value,x,35,146,38,25,Light,true,C);
            }
            Stat(0,"За ведущим",n+" / "+Consist41.Limit);Stat(1,"Масса",Mathf.RoundToInt(plan.Mass/1000f)+" т");
            Stat(2,"Длина",Mathf.RoundToInt(plan.Length)+" м");Stat(3,"Макс. скорость",plan.SpeedLimit+" км/ч");
            void Choice(string name,int x,int w,bool on,Action tap){
                Key35(p,name,x,84,w,72,on?null:tap,on?Sea:Slate,on?Ink:Light,20);
            }
            string tail=plan.Ed?"DDD":plan.Code.Substring(1);
            Choice("ЭП20",0,72,!plan.Twin58&&!plan.Ed&&!plan.VL&&!plan.Tem,()=>Edit41("E"+tail,plan.Ed?2:k));
            Choice("ВЛ10",76,72,plan.VL10,()=>Edit41("L"+tail,plan.Ed?2:k));
            Choice("ВЛ85",152,72,plan.VL,()=>Edit41("V"+tail,plan.Ed?2:k));
            Choice("ТЭМ18ДМ",228,112,plan.Tem,()=>Edit41("M"+tail,plan.Ed?2:k));
            Choice("ЭД4М",344,77,plan.Ed,()=>Edit41(Ed301.Local,4));
            Choice("2ЭС5К",425,91,plan.Ermak,()=>Edit41("K"+tail,plan.Ed?2:k));
            Choice("ЧС4Т",520,76,plan.Chs,()=>Edit41("S"+tail,plan.Ed?2:k));
            for(int i=0;i<Defaults41.Length;i++){
                int slot=i;
                Choice("Схема "+(slot+1),600+99*i,95,i==slot41,()=>Load41(slot));
            }
            for(int i=0;i<Consist41.Limit;i++)Wagon41(p,i);
            void Add(int i,string title,char type){
                bool ok=n<Consist41.Limit;
                Key35(p,"+ "+title,(i%6)*184,354+41*(i/6),176,38,ok?()=>Edit41(plan.Code+type,n):null,ok?Slate:Panel,
                    ok?(Consist41.IsEngine(type)?Orange:Sea):Muted,18);
            }
            if(plan.Ed){
                Key35(p,"4 вагона   ·   Г М М Г",0,356,515,72,()=>Edit41(Ed301.Short,2),n==3?Sea:Slate,n==3?Ink:Light,22);
                Key35(p,"6 вагонов   ·   Г М П М М Г",532,356,564,72,()=>Edit41(Ed301.Local,4),n==5?Sea:Slate,n==5?Ink:Light,22);
                Label(p,"Сосновая   00:12     /     Лесная   02:46     /     Озёрная   05:24     /     Северный Мыс   08:30",0,440,1096,72,20,Light,true,C);
            }else{
            Add(0,"ЭП20",'E');Add(1,"ВЛ85",'V');Add(2,"Двухэтажный",'D');
            Add(3,"Цистерна",'T');Add(4,"Порожний",'G');Add(5,"С углём",'C');
            Add(6,"Крытый",'B');Add(7,"Хоппер",'P');Add(8,"TCL-1",'A');
            Add(9,"TCL-4",'F');Add(10,"12-7023",'N');Add(11,"12-7023 уголь",'U');
            void Tool(int i,string title,bool ok,Action tap,Color fg){
                Key35(p,title,i*222,440,208,72,ok?tap:null,ok?Slate:Panel,ok?fg:Muted,20);
            }
            Tool(0,"К голове",k>0,()=>Shift41(-1),Light);
            Tool(1,"К хвосту",k>=0&&k<n-1,()=>Shift41(1),Light);
            Tool(2,"Отцепить",n>0,()=>Edit41(plan.Code.Remove(k+1,1),k),Red);
            Tool(3,"Убрать все",n>0,()=>Edit41(plan.Code.Substring(0,1),-1),Red);
            Tool(4,"Отменить",previous41!=null,()=>{draft41=previous41;previous41=null;selected41=draft41.Count-1;Save41();Rebuild();},Light);
            }
            bool ready=host.CanBuild(plan);
            string hint=plan.Ed?"ЭД4М-0431   /   3 кВ   ·   "+(n==3?"2":"3")+" моторных вагона   ·   фиксированные секции":plan.TooLong?"Состав не помещается на пути в Сосновой. Отцепите часть состава или замените ВЛ85 на ЭП20.":
                plan.Outside>0?"Двери вагона №"+plan.Outside+" за краем платформы. Переставьте вагон ближе к голове состава или отцепите его.":
                !ready?"Для этой схемы не хватает моделей поезда.":n==0?"Для перегонки добавьте локомотивы кнопками «+ ЭП20» и «+ ВЛ85».":
                Consist41.IsEngine(plan.Car(k))?(plan.Car(k)=='V'?"ВЛ85":"ЭП20")+"   /   "+Mathf.RoundToInt(plan.CarMass(k)/1000f)+" т     ·     Тягу даёт ведущий "+plan.Engine+". У остальных локомотивов токоприёмники опущены.":
                "Вагон №"+(k+1)+"   /   "+Mathf.RoundToInt(plan.CarMass(k)/1000f)+" т     ·     Выберите вагон на схеме и перемещайте его на одно место за нажатие.";
            Label(p,hint,0,519,1096,37,18,ready?Light:Red);
            Key35(p,"Маршруты   ›   Ольхово • Еловая",0,557,728,52,
                ready?()=>{Save41();OpenRoutes72(0,plan);}:null,ready?Sea:Panel,ready?Ink:Muted,20);
            Label(p,plan.Ed?"Вагонов "+(plan.Count+1):"Локомотивов "+plan.Engines+"   /   Вагонов "+plan.Wagons,758,559,338,40,19,Light,true,TextAnchor.MiddleRight);
            Key35(p,"В депо",0,616,211,79,CloseBuilder41,Slate,Light,23);
            if(plan.Ed){if(host.EdSlot(plan)!=null)Key35(p,"Продолжить №6201",230,616,480,79,()=>{Save41();builder41=false;host.ResumeEd(plan);},Sea,Ink,22);else Label(p,"Отдельное автосохранение",220,616,510,79,19,Muted,false,C);}
            else if(plan.Twin58)Label(p,plan.Chs?"ЧС4Т-285  ·  126 т  ·  Vladimir Agafonov (vold)":plan.Ermak?Vl10Rig58.Credit62:Vl10Rig58.Credit,216,616,516,79,16,Sea,true,C);
            else Label(p,"Схемы сохраняются автоматически.\nПрогресс рейса не сохраняется.",220,616,510,79,19,Muted,false,C);
            Key35(p,plan.Ed?"Новый рейс №6201":"Отправиться в рейс",737,616,359,79,ready?()=>{Save41();builder41=false;host.DriveBuilt(plan);}:null,
                ready?Orange:Slate,ready?Ink:Muted,24);
        }
    }
}
