using UnityEngine;
namespace RailSim
{
    internal sealed partial class FleetHost35
    {
        TemRig42 tem;
        Vl85Rig35 towed42;
        internal void KeyPower42(){
            if(Page!=FleetPage35.Driving)return;
            if(!Run.Diesel)Run.TogglePantographA();
            else if(Run.CanSwitchEngine)Run.SwitchEngine();
            else Note38("Остановитесь и снимите тягу");
            ui.Refresh();
        }
        internal void StartFreeTem(int station){
            if(Page==FleetPage35.Depot)Begin(FleetDrive35.FreeRide(station));
        }
        internal void StartTem(Duty40 job,bool vl){
            if(Page!=FleetPage35.Depot)return;
            Begin(FleetDrive35.TemJob(job,vl));
        }
    }

    internal sealed partial class FleetPanel35
    {
        bool temMenu,freePicker;
        void TemMenu(RectTransform page){
            if(freePicker){
                Stage(page,"ТЭМ18ДМ-1450    /    СВОБОДНАЯ ПОЕЗДКА","Станция отправления",
                    "Останавливайтесь по желанию. На конечной смените реверс и пульт, чтобы ехать обратно.");
                float y=(Height-720)*.5f,w2=(Width-104)*.5f;
                for(int i=0;i<4;i++){
                    int station=i;
                    var card=Box(page,42+i%2*(w2+20),y+196+i/2*195,w2,175,Slate).rectTransform;
                    Label(card,"0"+(i+1)+"   /   "+(i==3?"К СОСНОВОЙ":"К СЕВЕРНОМУ МЫСУ"),24,26,w2-48,36,17,Sea,true);
                    Label(card,FleetDrive35.StationName(i)+"   ›",24,65,w2-48,72,32,Light,true);
                    Button(card,()=>{temMenu=freePicker=false;host.StartFreeTem(station);});
                }
                Key35(page,"←   Назад",42,y+615,260,76,()=>{freePicker=false;Rebuild();},Slate,Light);
                return;
            }
            Stage(page,"СЛУЖЕБНОЕ ДЕПО    /    ТЕПЛОВОЗ","ТЭМ18ДМ-1450",
                "Подойдите задним ходом, снимите тягу и затормозите. Для сцепки нажмите кнопку внизу экрана.");
            float top=(Height-720)*.5f,w=(Width-104)*.5f;
            bool available=TemRig42.Available;
            void Job(int i,string code,string name,string text,Duty40 job,bool ok,bool vl=false){
                var card=Box(page,42+(i%2)*(w+20),top+192+(i/2)*198,w,180,Slate).rectTransform;
                var accent=i<2?Orange:Sea;
                Box(card,0,20,6,140,accent,ShapeType.Plain);
                Label(card,"0"+(i+1)+"    /    "+code,25,13,w-60,32,16,accent,true);
                Label(card,name,24,44,w-66,50,27,Light,true);
                Label(card,available&&ok?text:"Модель недоступна",25,94,w-56,70,19,available&&ok?Muted:Red);
                if(!available||!ok)return;
                Label(card,"›",w-56,47,44,48,38,accent,true,C);
                Button(card,()=>{temMenu=false;host.StartTem(job,vl);});
            }
            Job(0,"СЕВЕРНЫЙ МЫС   /   3 км/ч у сцепки","Буксировка ВЛ85",
                "Возьмите ВЛ85 на буксир и пройдите разъезд.\nОтцепите электровоз у конечной метки.",Duty40.Assist,Vl85Rig35.Available,true);
            Job(1,"ОЗЁРНАЯ   /   3 км/ч у сцепки","ЭП20 на буксире",
                "Прицепите неисправный ЭП20 с четырьмя вагонами.\nДоставьте состав на Озёрную.",Duty40.Assist,true);
            Job(2,"ЛЕСНАЯ ПОЛЯНА   /   5 км/ч у сцепки","Буксировка Чижика",
                "Сдайте назад к трамваю и сцепитесь.\nДоставьте «Чижик» к платформе. Лимит 40 км/ч.",Duty40.Regular,Resources.Load<GameObject>("Chizhik018"));
            Job(3,"РАЗЪЕЗД   /   2 ПУТИ","Сбор вагонов",
                "Заберите два вагона с первого пути. Переведите\nстрелку, заберите вторую пару и сдайте все четыре.",Duty40.Shunt,FreightRig35.Available);
            Key35(page,"←   В депо",42,top+615,260,76,()=>{temMenu=false;Rebuild();},Slate,Light);
            Key35(page,"Свободная поездка",322,top+615,Width-661,76,available?()=>{freePicker=true;Rebuild();}:null,available?Orange:Slate,Ink,23);
            Key35(page,"Конструктор  ›",Width-319,top+615,277,76,()=>{temMenu=false;builder41=true;Load41(4);},Sea,Ink,22);
        }
    }
}
