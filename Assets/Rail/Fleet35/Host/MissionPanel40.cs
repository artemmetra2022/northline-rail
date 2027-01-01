using UnityEngine;

namespace RailSim
{
    internal sealed partial class FleetPanel35
    {
        bool missionMenu;
        void MissionMenu(RectTransform page)
        {
            Stage(page,"СЛУЖЕБНОЕ ДЕПО    /    06","Сценарии","Разовые задания. Сохранения обычных рейсов останутся на месте.");
            float top=(Height-720)*.5f,w=(Width-104)*.5f;
            void Card40(Duty40 job,string train,string goal)
            {
                int i=(int)job-1;
                bool ready=job==Duty40.Late?host.PassengerOK:host.FreightOK;
                Color accent=i<3?Orange:Sea;
                var card=Box(page,42+(i%2)*(w+20),top+185+(i/2)*139,w,126,Slate).rectTransform;
                Box(card,0,15,5,96,accent,ShapeType.Plain);
                Label(card,"0"+(i+1)+"    /    "+train,23,9,w-56,26,16,accent,true);
                Label(card,FleetDrive35.Title40(job),22,35,w-66,43,26,Light,true);
                Label(card,ready?goal:"Недоступны модели поезда",23,78,w-42,38,17,ready?Muted:Red);
                if(!ready)return;
                Label(card,"›",w-46,32,36,47,38,accent,true,C);
                Button(card,()=>{missionMenu=false;host.StartMission(job);});
            }
            Card40(Duty40.Assist,"ВЛ85 + ЭП20","Отбуксируйте неисправный ЭП20 на Озёрную.");
            Card40(Duty40.Double,"2 × ВЛ85   •   14 вагонов","Подключите второй ВЛ85 и везите груз на Мыс.");
            Card40(Duty40.Shunt,"ВЛ85   •   разъезд","Соберите по три вагона с путей I и II. Сдайте в парк.");
            Card40(Duty40.Crossing,"ВЛ85   •   175-й метр","Остановитесь у машины и вызовите помощь.");
            Card40(Duty40.Storm,"ВЛ85   •   гроза","Погрузка на Озёрной. Мокрые рельсы, до 55 км/ч.");
            Card40(Duty40.Late,"ЭП20   •   +45 с","За "+FleetDrive35.LateBudget/60+" минут обслужите все станции без превышений.");
            Key35(page,"←   В депо",42,top+615,260,76,()=>{missionMenu=false;Rebuild();},Slate,Light);
            Label(page,"Следуйте подсказкам. Удерживайте «Камера» для выбора вида.",323,top+615,Width-365,76,18,Muted);
        }
    }

    internal sealed partial class FleetHost35
    {
        Vl85Rig35 helper;
        System.Func<float,TrackPose> sidingPath;
        System.Func<float,TrackPose> DrivePath=>Run.Yard77!=null?Path77(Run.Yard77.Road):Run.OnSiding?sidingPath:mainPath;
        internal void StartMission(Duty40 duty)
        {
            if(Page!=FleetPage35.Depot)return;
            Begin(FleetDrive35.Mission(duty));
        }
        void BuildFreight40()
        {
            if(Run.TowVL){
                towed42=new Vl85Rig35(scene);towed42.SetWireRoute(rail,false);
                spacing=new FleetSpacing35(Run.LeadLength,towed42.Length);
                cargo=System.Array.Empty<FreightRig35>();
            }else if(Run.Duty==Duty40.Assist){
                old.gameObject.SetActive(true);old.FleetCoachBodies35(true);old.ShowLoco(true);old.SetDoors(0);
                spacing=FleetSpacing35.Passenger(Run.LeadLength,RollingStock.LocoLength,27.1f,27.1f,27.1f,27.1f);
                cargo=System.Array.Empty<FreightRig35>();
            }else{
                cargo=new FreightRig35[Run.Duty==Duty40.Shunt?6:FleetProfile36.FreightCount];
                var pitch=new float[cargo.Length];
                for(int i=0;i<cargo.Length;i++){
                    cargo[i]=new FreightRig35(scene,FleetProfile36.FreightAsset(i));pitch[i]=cargo[i].Length;
                }
                if(Run.Duty==Duty40.Double){
                    helper=new Vl85Rig35(scene);helper.SetWireRoute(rail,false);
                    helper.SetWireLimits(PantographGeometry35.MinWire,PantographGeometry35.CoastWireEnd);
                    spacing=FleetSpacing35.Tandem(Run.LeadLength,pitch);
                }else spacing=new FleetSpacing35(Run.LeadLength,pitch);
                if(!Run.CustomJob)yard=new FleetYard35(scene,rail,spacing);
            }
            ConsistLength=spacing.Length;
        }
        float Tail40(float s)
        {
            if(Run.Rescue&&!Run.Coupled || Run.Duty==Duty40.Assist&&!Run.Hooked40)return s-Run.LeadLength*.5f;
            if(Run.Duty==Duty40.Shunt)return s-Run.LeadLength*.5f-FleetProfile36.Span(Run.WagonCount40);
            return spacing.LastEnd(s);
        }
        void PresentFreight40(float s,Vector3 pos,bool ultra,float a,float b)
        {
            if(helper!=null){
                helper.Present(mainPath,s-Run.LeadLength,s,pos,ultra,a,b);
                helper.Headlights(false,false);
            }
            if(Run.TowVL){
                float at=Run.Stage40==0?Run.PickupMark:s;
                towed42.Present(mainPath,spacing.Centre(at,0),at-Run.PickupMark,pos,ultra,0,0);
            }else if(Run.Duty==Duty40.Assist){
                float at=Run.Stage40==0?Run.PickupMark:s;
                old.Place(spacing.Centre(at,0),0,JourneyId.Meet707);
                old.WeatherLights(false,0,false);old.UpdateDetail(pos,ultra,Owner.RenderPressure);
            }
            for(int i=0;i<cargo.Length;i++){
                bool parked=Run.Duty==Duty40.Shunt&&i>=Run.WagonCount40;
                float at=parked?(i<3?FleetDrive35.FirstPair:FleetDrive35.SecondPair):s;
                var path=parked?(i<3?mainPath:sidingPath):DrivePath;
                float roll=Run.Duty==Duty40.Shunt?at-(i<3?FleetDrive35.FirstPair:FleetDrive35.SecondPair):s;
                cargo[i].Present(path,spacing.Centre(at,i),roll,pos,ultra,Run.CargoFill01);
            }
        }
        string Detail40=>Run!=null&&Run.Built?BuiltDetail:Run!=null&&Run.Rescue?"Чижик":Run!=null&&Run.CustomJob?
            (Run.Duty==Duty40.Crossing?"Переезд":Run.Duty==Duty40.Double?"Второй ВЛ85":"Сцепка"):IsFreight?"Полувагон":"Тамбур";
    }
}
