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
        internal void Depart45(Consist41 plan,int origin,bool via,bool reverse,bool observer,bool cold=false,int extension=0,bool full=false,int roster=0)
        {
            if(extension>0&&!ForestData70.Available)return;
            if(Page==FleetPage35.Depot&&CanBuild(plan)){
                var fresh=FleetDrive35.RouteRun(plan,origin,via,reverse,observer,extension);
                if(full&&(origin!=0||reverse||observer||cold))return;
                if(ShedEnabled||full)fresh.StartInShed();
                fresh.Schedule76(roster);
                if(full&&!fresh.BeginShift76())return;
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
            world.SelectNetwork45(Run.Network,Run.Diverging,Run.Yard45,Run.ExtensionStops);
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
        Consist41 custom72;
        // A new visit never inherits the last train's departure end.
        void OpenRoutes72(int preset,Consist41 built=null){
            train45=preset;custom72=built;roster76=0;origin45=0;back45=false;via45=ForestData70.Available;
            extension70=via45?2:0;routes45=true;builder41=false;Rebuild();
        }
        int origin45,train45,extension70,roster76;
        internal static readonly string[] codes45={"EDDDDDD","VAUBUPNFUTCGUBP","M",Ed301.Short,Ed301.Local,"LAUBUPNFUTCGUBP","KAUBUPNFUTCGUBP","SDDDDDD"};
        internal static readonly string[] names45={"ЭП20 · 6 ваг.","ВЛ85 · 14 ваг.","ТЭМ18ДМ","ЭД4М · 4 ваг.","ЭД4М · 6 ваг.","ВЛ10 · 14 ваг.","2ЭС5К · 14 ваг.","ЧС4Т · 6 ваг."};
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
            var plan=custom72??new Consist41(codes45[train45]);
            bool extended=ForestData70.Available;
            if(!extended){
                extension70=0;
                origin45=System.Math.Min(origin45,3);
            }
            int origins=4+extension70;
            string from=FleetDrive35.NetworkName(origin45),to=extension70>0?FleetDrive35.NetworkName(origins):via45?Junction45.KamenkaName:Junction45.GroveName;
            string title=back45?to+"  →  "+from:from+"  →  "+to;
            bool canShed=origin45==0&&!back45;
            bool shed=canShed&&host.ShedEnabled;
            float km=(FleetDrive35.RouteDistance(origin45,via45,extension70)-(shed?FleetDrive35.ShedCentre:0))/1000f;
            Stage(p,"ДЕПО    /    СЕВЕРНАЯ ЛИНИЯ    /    "+(extended?"38":"16")+" МАРШРУТОВ",title,
                $"{km:0.0} км    ·    "+(plan.Coaches>0?"С остановками на всех станциях":"Без промежуточных остановок")+"    ·    Разовый рейс без сохранения");
            if(host.Available78)Key35(p,"Сортировка",Width-465,y+39,168,71,host.Begin78,Orange,Ink,18);
            if(extended&&host.Available77)
                Key35(p,"Манёвры • Еловая",Width-287,y+39,233,71,host.Begin77,Sea,Ink,19);
            void Choice(string name,float x,float top,float width,bool chosen,System.Action tap,int font=21)
            {
                Key35(p,name,x,y+top,width,76,()=>{tap();Rebuild();},chosen?Sea:Slate,chosen?Ink:Light,font);
            }
            float a=(w-12*(codes45.Length-1))/codes45.Length,b=(w-36)/4,c=(w-12*(origins-1))/origins;
            if(custom72==null){
                for(int i=0;i<codes45.Length;i++){int j=i;Choice(names45[i],52+i*(a+12),187,a,i==train45,()=>train45=j,16);}
            }else{
                Key35(p,"‹  Изменить состав",52,y+187,274,76,()=>{builder41=true;routes45=false;Rebuild();},Slate,Sea,19);
                Label(p,plan.Engine+"   ·   "+plan.Service+"   ·   "+plan.Code,346,y+187,w-294,76,23,Light,true);
            }
            Label(p,back45?"КУДА":shed?"ОТКУДА    /    ЦЕХ 07   →   СОСНОВАЯ":"ОТКУДА",54,y+276,w,32,16,Muted,true);
            for(int i=0;i<origins;i++){int j=i;Choice(FleetDrive35.NetworkName(i),52+i*(c+12),311,c,i==origin45,()=>origin45=j,origins>4?17:21);}
            Label(p,(back45?"ОТКУДА":"КУДА")+"    /    СТРЕЛКА № 1",54,y+398,w,33,16,Muted,true);
            void Pick(bool via,int extra){
                via45=via;extension70=extra;
                origin45=System.Math.Min(origin45,3+extra);
            }
            float dest=extended?b:(w-12)*.5f;
            Choice("Берёзовая Роща · "+(plan.Coaches>0||(roster76&2)!=0?"II":"I"),52,434,dest,!via45,()=>Pick(false,0),18);
            Choice("Каменка",64+dest,434,dest,via45&&extension70==0,()=>Pick(true,0));
            if(extended){
                Choice(Junction45.OakName,76+2*b,434,b,extension70==1,()=>Pick(true,1));
                Choice(Junction45.FirName,88+3*b,434,b,extension70==2,()=>Pick(true,2));
            }
            bool ok=host.CanBuild(plan);
            if(canShed)Key35(p,shed?"Старт из ангара  ✓":"Старт со станции",52,y+522,252,62,
                ()=>{host.ToggleShed();Rebuild();},shed?Sea:Slate,shed?Ink:Light,18);
            if(canShed&&ok)Key35(p,"Полная смена",316,y+522,211,62,
                ()=>host.Depart45(plan,0,via45,false,false,false,extension70,true,roster76),Slate,Sea,19);
            float indent=canShed?487:0;
            bool oak76=extension70==2&&origin45<=4;
            if(oak76||!via45&&plan.Coaches==0){
                if(back45)roster76&=3;
                string slot=oak76?(roster76&1)==0?"ДНЦ: задержка":"ДНЦ: по графику":
                    (roster76&4)!=0?"ДНЦ: перенос на II":(roster76&2)==0?"Приём: I путь":"Приём: II путь";
                Key35(p,slot,Width-275,y+119,221,56,()=>{
                    if(oak76)roster76^=1;
                    else roster76=(roster76&1)|((roster76&6)==0?2:(roster76&2)!=0&&!back45?4:0);
                    Rebuild();
                },Slate,Light,17);
            }
            Label(p,!ok?"Нет модели выбранного состава":!string.IsNullOrEmpty(host.Status)?host.Status:
                plan.Ermak?Vl10Rig58.Credit62:plan.VL10?Vl10Rig58.Credit:extension70>0?(origin45>=4?"Лесной ход · путь I":"Через Каменку · стрелка закреплена вправо"):back45?"Обратный рейс. Стрелка установлена по направлению движения.":"До подхода к стрелке направление можно изменить в паузе.",
                54+indent,y+515,w-indent-(plan.Ermak?270:0),79,plan.Ermak?14:plan.Twin58?17:19,ok?Muted:Orange);
            if(plan.Ermak&&ok)Key35(p,"Холодный пуск",Width-310,y+522,252,62,
                ()=>host.Depart45(plan,origin45,via45,back45,false,true,extension70,false,roster76),Slate,Sea,19);
            void Start45(bool observer)=>host.Depart45(plan,origin45,via45,back45,observer,false,extension70,false,roster76);
            Key35(p,"←   В депо",52,y+598,b,84,BackFromRoutes,Slate,Light);
            Key35(p,"Сменить направление",64+b,y+598,b,84,()=>{back45=!back45;Rebuild();},Slate,Sea,18);
            Key35(p,"Наблюдатель",76+2*b,y+598,b,84,ok?(System.Action)(()=>Start45(true)):null,Slate,Light);
            Key35(p,"Вести поезд",88+3*b,y+598,b,84,ok?(System.Action)(()=>Start45(false)):null,ok?Orange:Slate,Ink);
        }
    }
}
