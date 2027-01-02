using UnityEngine;
using UnityEngine.UI;
namespace RailSim {
 internal sealed partial class FleetPanel35 {
    // Common legibility and sided motion with the EP20; freight strip, two pickup repeaters,
    // a brass notch scale and manual section transfer are specific to this engine.
    static readonly Color Enamel38=new Color32(16,43,41,234),Cream38=new Color32(241,234,203,255),Brass38=new Color32(238,185,104,255),Mint38=new Color32(150,221,183,255);
    Text limit38,speed38,route38,progress38,pA38,pB38,cam38,desk38,sec38,ahead38,back38,em38,load38,stat38,shunt38,ta38,tb38,note38,fp38;
    RectTransform ha38,hb38,boxnote38;Text head38,cabLamp38,wipe38;
    RectTransform Lever38(RectTransform p,bool pull,out Text label){float w=108;var box=Box(p,pull?18:Width-w-18,Height-360,w,245,Enamel38).rectTransform;
        Label(box,pull?"КМ • ТЯГА":"КРАН • ТМ",0,6,w,26,15,Cream38,true,C);label=Label(box,"0",0,34,w,32,22,pull?Mint38:Brass38,true,C);
        Box(box,51,80,6,130,Ink,ShapeType.Plain);for(int i=0;i<7;i++){Box(box,25,81+21.5f*i,i%3==0?19:11,2,Brass38,ShapeType.Plain);}
        var grip=Box(box,14,197,w-28,28,pull?Mint38:Brass38).rectTransform;Box(grip,15,12,w-58,3,Ink,ShapeType.Plain);
        Drag(box,q=>{var r=host.Run;if(r==null||host.Page!=FleetPage35.Driving)return;float n=Mathf.Clamp01((211-q.y)/130f);if(pull)r.SetPower(Mathf.Round(n*12)/12);else if(r.Ermak||r.Chs)r.EdValve(Mathf.RoundToInt((1-n)*6));else r.SetBrake(Mathf.Round(n*10)/10);Refresh();});return grip;
    }
    void Driving80138(RectTransform p){
        float w=Width,h=Height;
        var pace=Box(p,18,16,258,93,Enamel38).rectTransform;OpaqueHUD(pace);Box(pace,0,9,4,73,Brass38,ShapeType.Plain);
        speed38=Label(pace,"0",6,2,100,64,44,Cream38,true,C);
        Label(pace,"км/ч",106,14,63,38,17,Brass38,true,C);
        var sign=Box(pace,179,9,72,72,Red,ShapeType.Circle).rectTransform;
        Box(sign,6,6,60,60,Cream38,ShapeType.Circle);
        limit38=Label(sign,"",2,0,68,72,26,Ink,true,C);
        fp38=Label(pace,"",12,65,161,23,14,Mint38);
        var way=Box(p,w*.5f-188,16,376,102,Enamel38).rectTransform;OpaqueHUD(way);route38=Label(way,"",12,5,353,34,21,Cream38,true);
        progress38=Label(way,"",12,43,353,27,17,Brass38);sec38=Label(way,"",12,72,353,23,15,Mint38,true);
        desk38=Key709(p,"Пульт",w-324,16,101,70,host.Desk38,Enamel38,Mint38,18);
        cam38=Key709(p,"Камера",w-216,16,111,70,host.CameraNext,Enamel38,Cream38,18);
        CameraHold(cam38,14,()=>host.CameraIndex,host.CameraLabel,host.CanUseCamera,host.SelectCamera);
        Key709(p,"Пауза",w-97,16,79,70,host.Pause,Enamel38,Cream38,15);
        pA38=Key709(p,"ТП I",18,122,105,66,host.KeyPower42,Enamel38,Mint38,15);
        pB38=Key709(p,"ТП II",132,122,108,66,()=>{if(host.Run.Diesel)host.CabSwitch38();else host.Key38(VlKey38.PantoB);},Enamel38,Mint38,15);
        head38=Key709(p,"Фары",18,200,105,65,()=>host.Key38(VlKey38.Light),Enamel38,Cream38,17);
        cabLamp38=Key709(p,"Свет",132,200,108,65,()=>host.Key38(VlKey38.Dome),Enamel38,Cream38,17);
        wipe38=Key709(p,"Щётки",18,277,105,65,()=>{if(host.Run.Diesel)host.Run.SetAux38(host.Run.Aux38>0?0:1);else host.Key38(VlKey38.Wiper);},Enamel38,Cream38,17);
        if(host.Run.Twin58)Key709(p,"Свисток",132,277,108,65,()=>host.Key38(VlKey38.Whistle62),Enamel38,Brass38,16);
        if((host.Run.Ermak||host.Run.Chs)){
            Key709(p,"ГВ",w-230,121,96,52,()=>host.Key38(VlKey38.Breaker62),Enamel38,Mint38,17);
            Key709(p,"МК",w-126,121,103,52,()=>host.Key38(VlKey38.Compressor62),Enamel38,Mint38,17);
            Key709(p,"215  −",w-230,266,96,60,()=>host.Run.SetAux38(host.Run.Aux38-.2f),Enamel38,Brass38,17);
            Key709(p,"215  +",w-126,266,103,60,()=>host.Run.SetAux38(host.Run.Aux38+.2f),Enamel38,Brass38,17);
        }
        BuildGrip78(p,host.Run.Sand78,true);
        ha38=Lever38(p,true,out ta38);hb38=Lever38(p,false,out tb38);
        ahead38=Key709(p,"Вперёд",18,h-92,102,70,()=>host.SetLocalGear38(1),Enamel38,Cream38,17);back38=Key709(p,"Назад",129,h-92,100,70,()=>host.SetLocalGear38(-1),Enamel38,Cream38,17);Key709(p,"Тифон",239,h-92,107,70,host.Horn,Enamel38,Brass38,18);
        load38=Key709(p,"Груз",w*.5f-112,h-92,224,70,host.Operate,Enamel38,Brass38,18);
        em38=Key709(p,"Экстр.",w-171,h-92,153,70,()=>host.Key38(VlKey38.Emergency,true),new Color32(143,54,46,245),Cream38,18);
        stat38=Key709(p,"Станция",w-240,181,103,66,host.ShowStation37,Enamel38,Cream38,15);shunt38=Key709(p,"Манёвр",w-128,181,110,66,host.RequestStationShunt37,Enamel38,Mint38,15);
        boxnote38=Box(p,w*.5f-232,129,464,48,Enamel38).rectTransform;OpaqueHUD(boxnote38);note38=Label(boxnote38,"",5,0,454,48,17,Brass38,true,C);
    }
    void Refresh80138(){
        if(!speed38||!speed38.gameObject.activeInHierarchy)return;
        var r=host.Run;bool d=host.Focus38&&host.IsCab38;int km=Mathf.RoundToInt(r.Kmh);
        Set(speed38,Number52(km));speed38.color=r.Kmh>r.MaxKmh?Red:Cream38;
        Set(limit38,Number52(Mathf.RoundToInt(r.MaxKmh)));
        Set(fp38,host.Owner.ShowLiveFPS?host.Owner.LiveFpsText34:r.Chs?"ЧС4Т-285":r.Ermak?"2ЭС5К-165":r.VL10?"ВЛ10-1773":r.Diesel?"ТЭМ18ДМ-1450":"ВЛ85-079");
        bool standard=!r.Rescue&&!r.CustomJob&&!r.Built&&!r.FreeTem;
        bool special=r.Network||r.Duty==Duty40.Storm;
        if(standard)Set(route38,"801  /  "+(r.Return39?"Сосновая":r.StopIndex==1?"Озёрная":"Северный Мыс")+"   "+Fmt(r.DistanceToTarget*r.CabSign39));
        if(standard&&!special)Set(progress38,"14 вагонов  ·  "+Mathf.RoundToInt(r.MassKg/1000f)+" т  ·  "+(r.Loaded?"с грузом":"порожний"));
        Set(sec38,(r.Ermak?"215 "+Mathf.RoundToInt(r.Aux38*100)+"%  ":"")+(host.Rear38?"II":"I")+" · РЕВ: "+VlDirection38.Name(host.LocalGear38)+" · "+(host.LocalMotion38==0?"СТОЯНКА":("ХОД: "+VlDirection38.Name(host.LocalMotion38))));
        if(r.Rescue){
            Set(route38,r.Coupled?"Лесная Поляна  ·  "+Fmt(r.TowGap):"До сцепки  ·  "+Mathf.Abs(r.TowGap).ToString("0.0")+" м");
            Set(progress38,r.Coupled?"Чижик на буксире  ·  "+Mathf.RoundToInt(r.MassKg/1000f)+" т":(r.Diesel?"ТЭМ18ДМ":"ВЛ85")+"  ·  маневровый ход");
        }
        if(r.Diesel){
            Set(pA38,r.EngineRunning?"Дизель вкл":"Запустить");
            pA38.color=r.EngineRunning?Mint38:Brass38;
            Set(pB38,host.Rear38?"К пульту I":"К пульту II");pB38.color=Cream38;
        }else {Set(pA38,"ТП I  "+(r.ContactA?"есть":r.PantographACommand?"ход":"нет"));Set(pB38,"ТП II  "+(r.ContactB?"есть":r.PantographBCommand?"ход":"нет"));pA38.color=r.ContactA?Mint38:Brass38;pB38.color=r.ContactB?Mint38:Brass38;}
        if(r.Diesel)Set(wipe38,r.Aux38>0?"Отпуск":"Торм. лок.");
        Set(desk38,d?"Обзор":"Пульт");Set(cam38,host.IsCab38?"Камера":host.ViewName);
        head38.color=host.Owner.Conditions.HeadOff?Muted:Brass38;cabLamp38.color=host.Owner.Conditions.CabOn?Brass38:Muted;wipe38.color=r.Diesel?(r.Aux38>0?Red:Brass38):host.Owner.WipersActive?Mint38:Muted;
        Show709(ha38.parent.gameObject,!d);Show709(hb38.parent.gameObject,!d);ha38.anchoredPosition=new Vector2(14,-197+130*r.Power);hb38.anchoredPosition=new Vector2(14,-197+130*((r.Ermak||r.Chs)?1-r.EdHandle:r.Brake));
        Set(ta38,"ПОЗ. "+Mathf.RoundToInt(r.Power*12));Set(tb38,(r.Ermak||r.Chs)?r.EdLabel:Percent52(Mathf.RoundToInt(r.Brake*100)));ahead38.color=host.LocalGear38>0?Mint38:Muted;back38.color=host.LocalGear38<0?Mint38:Muted;
        Set(load38,r.CargoCommandAvailable?(r.Loaded?"Выгрузить уголь":"Погрузить уголь"):r.ServiceProgress>0&&r.ServiceProgress<1?"Операция "+Mathf.RoundToInt(100*r.ServiceProgress)+"%":r.Loaded?"Груз принят":"Порожний");Set(em38,r.Emergency&&r.Stopped?"Сброс ЭКСТР":"Экстр.");Show709(stat38.transform.parent.gameObject,!d&&host.StationNear37);Show709(shunt38.transform.parent.gameObject,host.View==FleetView35.Station&&host.StationShuntReady37);
        if(r.Rescue){Set(load38,r.Coupled?"Отцепить":"Сцепить");load38.color=r.TowReady?Mint38:Brass38;}
        if(r.CustomJob){
            float gap=r.DistanceToTarget;
            string distance=(gap<0?"← ":"→ ")+Mathf.Abs(gap).ToString(Mathf.Abs(gap)<10?"0.0":"0")+" м";
            Set(route38,r.TargetName+"   "+distance);
            string hint=r.MissionTitle+"  ·  "+Mathf.RoundToInt(r.MassKg/1000f)+" т";
            if(r.PickingUp&&Mathf.Abs(gap)<25)hint="Перед касанием • не более 3 км/ч";
            else if(r.Duty==Duty40.Shunt)hint="Манёвры  ·  "+r.WagonCount40+" / 6 вагонов  ·  путь "+(r.OnSiding?"II":"I");
            if(r.Duty==Duty40.Double)hint=(r.HelperLive?"2 × ВЛ85":"ВЛ85 №2 без тяги")+"  ·  "+Mathf.RoundToInt(r.MassKg/1000f)+" т";
            if(r.Duty==Duty40.Crossing&&r.Stage40<2)hint="До переезда "+Mathf.RoundToInt(r.RoadGap)+" м от носа";
            if(r.Duty==Duty40.Crossing&&r.Stage40==1)hint="Эвакуация  ·  "+Mathf.RoundToInt(r.RoadClear01*100)+"%";
            Set(progress38,hint);Set(load38,r.JobButton);load38.color=r.JobReady?Mint38:Brass38;
        }
        if(r.Built){
            Set(route38,r.TargetName+"   "+Fmt(r.DistanceToTarget*r.CabSign39));
            if(!special&&!r.FreeTem)Set(progress38,r.Formation.Engines+" лок.  ·  "+r.Formation.Wagons+" ваг.  ·  "+Mathf.RoundToInt(r.MassKg/1000f)+" т  ·  "+Mathf.RoundToInt(r.Formation.Length)+" м");
            Set(load38,!r.PassengerService?(host.View==FleetView35.Train?"Кабина":"Состав"):
                r.DoorsLocked?"Открыть двери":r.DoorCommandAvailable?"Закрыть двери":"Посадка / высадка");
            load38.color=r.DoorCommandAvailable?Mint38:Brass38;
        }
        if(r.FreeTem){
            Set(route38,r.TargetName+"   "+Fmt(Mathf.Abs(r.DistanceToTarget)));
            if(!special)Set(progress38,"Свободная поездка  ·  "+(r.Reverse?"к Сосновой":"к Северному Мысу"));
        }
        if(r.Network&&r.Duty!=Duty40.Storm)Set(progress38,(r.Observer39?"Автоведение":"Машинист")+"  ·  "+(r.ExtendedLine||r.Studio79!=null?r.Terminus45:r.Yard45?"Роща, путь I":"Каменка, вправо"));
        if(r.Yard77!=null)Set(progress38,"Каменка   ·   7 вагонов   ·   826 т   ·   ТМ соединена");
        if(r.Duty==Duty40.Storm)Set(progress38,"Гроза  ·  мокрые рельсы  ·  "+Mathf.RoundToInt(r.MassKg/1000f)+" т");
        if(r.Cold62)Set(progress38,r.Startup62);
        if((ForestSignals72.AtExit(r)||KamenkaSignals80.AtExit(r))&&r.Direction*r.CabSign39>=0){
            Aspect a=host.NextSignalR4(out float range);
            Set(progress38,"Выходной "+ForestSignals72.ExitName(r.Return39,false)+"  ·  "+
                (a==Aspect.Clear?"Зелёный":a==Aspect.Caution?"Жёлтый":"Красный")+"  ·  "+Fmt(range));
        }
        ShowGrip78(r.Grip78,r.Phase==FleetPhase35.Running&&!r.GateLocked,r.Observer39);
        string info=host.CabHint38;if(info.Length==0)info=r.Notice;if(info.Length==0&&host.View==FleetView35.Station&&r.ShuntRequested37)info=r.ShuntMessage37;Set(note38,info);Show709(boxnote38.gameObject,info.Length>0);
    }
 }
}
