using UnityEngine;

namespace RailSim
{
    internal sealed partial class FleetHost35
    {
        const string ShedKey="northline.sosnovaya.shed";
        internal bool ShedEnabled=>PlayerPrefs.GetInt(ShedKey,1)!=0;
        internal void ToggleShed(){
            PlayerPrefs.SetInt(ShedKey,ShedEnabled?0:1);PlayerPrefs.Save();
        }
        internal void Depart45(Consist41 plan,int origin,bool via,bool reverse,bool observer,bool cold=false)
        {
            if(Page==FleetPage35.Depot&&CanBuild(plan)){
                var fresh=FleetDrive35.NetworkRun(plan,origin,via,reverse,observer);
                if(ShedEnabled)fresh.StartInShed();
                if(cold)fresh.Prepare62();
                ui.EndRouteSelection45();
                Begin(fresh);
            }
        }
        void Align45()
        {
            rail.Branch45=Run.Diverging;rail.Yard45=Run.Yard45;
            rail.WireEnd45=Run.WireEnd;
            head?.SetWireLimits(Run.FromShed?PantographGeometry35.ShedWire:PantographGeometry35.MinWire,Run.WireEnd);
            world.SelectNetwork45(Run.Network,Run.Diverging,Run.Yard45);
        }
        internal void Switch45()
        {
            if(Page!=FleetPage35.Pause||Walk.Active||!Run.Throw45())return;
            Align45();cinema39.Reset();Status="";ui.Rebuild();
        }
    }

    internal sealed partial class FleetPanel35
    {
        bool routes45,back45,via45;
        int origin45,train45;
        static readonly string[] codes45={"EDDDDDD","VAUBUPNFUTCGUBP","M",Ed301.Short,Ed301.Local,"LAUBUPNFUTCGUBP","KAUBUPNFUTCGUBP","SDDDDDD"};
        static readonly string[] names45={"ЭП20 · 6 ваг.","ВЛ85 · 14 ваг.","ТЭМ18ДМ","ЭД4М · 4 ваг.","ЭД4М · 6 ваг.","ВЛ10 · 14 ваг.","2ЭС5К · 14 ваг.","ЧС4Т · 6 ваг."};
        RectTransform routePage45;
        internal void EndRouteSelection45(){
            routes45=false;
            if(routePage45)routePage45.gameObject.SetActive(false);
            routePage45=null;
            CancelCaptures();
        }
        void Routes45(RectTransform p)
        {
            routePage45=p;
            float y=(Height-720)*.5f,w=Width-104;
            var plan=new Consist41(codes45[train45]);
            string from=FleetDrive35.StationName(origin45),to=via45?Junction45.KamenkaName:Junction45.GroveName;
            string title=back45?to+"  →  "+from:from+"  →  "+to;
            bool canShed=origin45==0&&!back45;
            bool shed=canShed&&host.ShedEnabled;
            float km=(FleetDrive35.Distance45(origin45,via45)-(shed?FleetDrive35.ShedCentre:0))/1000f;
            Stage(p,"ДЕПО    /    СЕВЕРНАЯ ЛИНИЯ    /    16 МАРШРУТОВ",title,
                $"{km:0.0} км    ·    "+(plan.Coaches>0?"С остановками на всех станциях":"Без промежуточных остановок")+"    ·    Разовый рейс без сохранения");
            void Choice(string name,float x,float top,float width,bool chosen,System.Action tap,int font=21)
            {
                Key35(p,name,x,y+top,width,76,()=>{tap();Rebuild();},chosen?Sea:Slate,chosen?Ink:Light,font);
            }
            float a=(w-12*(codes45.Length-1))/codes45.Length,b=(w-36)/4,c=(w-12)/2;
            for(int i=0;i<codes45.Length;i++){int j=i;Choice(names45[i],52+i*(a+12),187,a,i==train45,()=>train45=j,16);}
            Label(p,back45?"КУДА":shed?"ОТКУДА    /    ЦЕХ 07   →   СОСНОВАЯ":"ОТКУДА",54,y+276,w,32,16,Muted,true);
            for(int i=0;i<4;i++){int j=i;Choice(FleetDrive35.StationName(i),52+i*(b+12),311,b,i==origin45,()=>origin45=j);}
            Label(p,(back45?"ОТКУДА":"КУДА")+"    /    СТРЕЛКА № 1",54,y+398,w,33,16,Muted,true);
            Choice("Влево    ·    Берёзовая Роща    ·    "+(plan.Coaches>0?"II":"I"),52,434,c,!via45,()=>via45=false);
            Choice("Отклонение вправо    ·    Каменка",64+c,434,c,via45,()=>via45=true);
            bool ok=host.CanBuild(plan);
            if(canShed)Key35(p,shed?"Старт из ангара  ✓":"Старт со станции",52,y+522,252,62,
                ()=>{host.ToggleShed();Rebuild();},shed?Sea:Slate,shed?Ink:Light,18);
            float indent=canShed?268:0;
            Label(p,!ok?"Нет модели выбранного состава":!string.IsNullOrEmpty(host.Status)?host.Status:
                plan.Ermak?Vl10Rig58.Credit62:plan.VL10?Vl10Rig58.Credit:back45?"Обратный рейс. Стрелка установлена по направлению движения.":"До подхода к стрелке направление можно изменить в паузе.",
                54+indent,y+515,w-indent-(plan.Ermak?270:0),79,plan.Twin58?17:19,ok?Muted:Orange);
            if(plan.Ermak&&ok)Key35(p,"Холодный пуск",Width-310,y+522,252,62,
                ()=>host.Depart45(plan,origin45,via45,back45,false,true),Slate,Sea,19);
            void Start45(bool observer)=>host.Depart45(plan,origin45,via45,back45,observer);
            Key35(p,"←   В депо",52,y+598,b,84,BackFromRoutes,Slate,Light);
            Key35(p,"Сменить направление",64+b,y+598,b,84,()=>{back45=!back45;Rebuild();},Slate,Sea,18);
            Key35(p,"Наблюдатель",76+2*b,y+598,b,84,ok?(System.Action)(()=>Start45(true)):null,Slate,Light);
            Key35(p,"Вести поезд",88+3*b,y+598,b,84,ok?(System.Action)(()=>Start45(false)):null,ok?Orange:Slate,Ink);
        }
    }
}
