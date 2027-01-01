using System;
namespace RailSim {
    // Game-only interactive depot card. No wall clock, background progress,
    // persistent keys or conversion of an existing save to a new game type.
    internal enum Shift76 {
        Off, Accept, Battery, Supply, Spin, Breaker, Compressor, Charge,
        Apply, Build, Release, Drain, CheckRadio, Request, Permission,
        Run, Secure, Park, Isolate, Coast, Sign, Done
    }
    public sealed partial class FleetDrive35 {
        int shiftAt76,releaseTick76=-1,noticeTill76;
        bool powerBus76;
        internal Shift76 Shift {get;private set;}
        internal bool FullShift76=>Shift!=Shift76.Off;
        internal bool ShiftBusy76=>FullShift76&&Shift!=Shift76.Run&&Shift!=Shift76.Done;
        internal bool Surrender76=>Shift>=Shift76.Secure;
        internal bool AirChecked76 {get;private set;}
        internal bool LinkChecked76 {get;private set;}
        internal float GateTime76=>!FullShift76?Elapsed:releaseTick76<0?0:(ticks-releaseTick76)*StepSeconds;
        internal int CardKey76 {
            get {switch(Shift){
                case Shift76.Accept:case Shift76.Sign:return 0;
                case Shift76.Battery:case Shift76.Isolate:return 1;
                case Shift76.Supply:case Shift76.Breaker:return 2;
                case Shift76.Compressor:return 3;
                case Shift76.Apply:case Shift76.Release:case Shift76.Secure:return 4;
                case Shift76.CheckRadio:case Shift76.Request:return 5;
                default:return -1;
            }}
        }
        internal string CardLabel76(int index){
            switch(index){
                case 0:return Surrender76?"Сдать смену":"Принять состав";
                case 1:return Surrender76?Diesel?"Заглушить дизель":"Отключить и опустить ТП":"Цепи управления";
                case 2:return Diesel?"Запустить дизель":Shift==Shift76.Breaker?(Formation.VL10?"Включить БВ":"Включить ГВ"):
                    Ed?"Поднять ТП секций":Freight&&!Chs?"Поднять ТП II":"Поднять ТП I";
                case 3:return Ed?"Компрессор и ЭПТ":"Компрессор";
                case 4:return Surrender76?"Закрепить состав":Shift==Shift76.Release||Shift==Shift76.Drain?"Отпуск":"Ступень торможения";
                default:return Shift>=Shift76.Request?"Запрос выезда":"Проверка связи";
            }
        }
        internal string CardHint76 {
            get {
                if(ticks<noticeTill76)return "Рано. Проверьте показания и порядок операций.";
                switch(Shift){
                    case Shift76.Spin:return Diesel?"Пуск и набор оборотов…":"Ожидайте контакта с проводом…";
                    case Shift76.Charge:return "Идёт зарядка магистрали и отпуск в хвосте…";
                    case Shift76.Build:return "Проба: ждём наполнения цилиндра в хвосте…";
                    case Shift76.Drain:return "Проба: контролируйте полный отпуск…";
                    case Shift76.Permission:return "Запрос принят. Ожидайте разрешения ДСП…";
                    case Shift76.Park:return "Реверсор 0. Затормаживаем хвост…";
                    case Shift76.Coast:return Diesel?"Остановка дизеля…":"Ожидайте опускания токоприёмника…";
                    default:return CardKey76<0?"":"Следующее действие: "+CardLabel76(CardKey76);
                }
            }
        }
        void Card76(Shift76 state){Shift=state;shiftAt76=ticks;noticeTill76=0;}
        internal bool BeginShift76(){
            if(!Network||!FromShed||FullShift76||Cold62||Observer39||ticks!=0||!Stopped)return false;
            power=0;direction=0;air=.05f;brake=cylinder=1;edValve=-1;
            powerBus76=EngineRunning=raiseA=raiseB=contactA=contactB=false;
            pantoA=pantoB=0;EdCompressor=EdBreaker=EdEpt=false;
            Card76(Shift76.Accept);
            Radio76("Дежурный • Цех 07. Принимайте состав и проверьте тормоза.");
            return true;
        }
        internal bool TouchCard76(int key){
            if(!ShiftBusy76||!Stopped||power!=0)return false;
            if(key!=CardKey76||key<0){noticeTill76=ticks+55;return false;}
            switch(Shift){
                case Shift76.Accept:Card76(Shift76.Battery);break;
                case Shift76.Battery:powerBus76=true;Card76(Shift76.Supply);break;
                case Shift76.Supply:
                    if(!powerBus76)return false;
                    if(!Diesel){raiseB=Freight&&!Chs;raiseA=!raiseB;}
                    Card76(Shift76.Spin);break;
                case Shift76.Breaker:
                    if(!(ContactA||ContactB))return false;
                    EdBreaker=true;Card76(Shift76.Compressor);break;
                case Shift76.Compressor:
                    EdCompressor=true;EdEpt=Ed||Chs;brake=0;Card76(Shift76.Charge);break;
                case Shift76.Apply:
                    if(air<.9f||Line76.TailBrake>.02f)return false;
                    brake=.6f;Card76(Shift76.Build);break;
                case Shift76.Release:
                    if(Line76.TailBrake<.58f)return false;
                    brake=0;Card76(Shift76.Drain);break;
                case Shift76.CheckRadio:
                    if(!AirChecked76)return false;
                    LinkChecked76=true;Radio76("ДСП Сосновой • Слышу хорошо. Назовите маршрут.");
                    Card76(Shift76.Request);break;
                case Shift76.Request:
                    if(!LinkChecked76||!AirChecked76)return false;
                    Radio76("Машинист • Цех 07 — "+Terminus45+". Прошу выезд.");
                    brake=1;Card76(Shift76.Permission);break;
                case Shift76.Secure:
                    direction=0;brake=1;Card76(Shift76.Park);break;
                case Shift76.Isolate:
                    EdBreaker=EdCompressor=raiseA=raiseB=contactA=contactB=EngineRunning=false;
                    powerBus76=false;Card76(Shift76.Coast);break;
                case Shift76.Sign:
                    if(powerBus76||pantoA+pantoB!=0||EngineRunning||direction!=0)return false;
                    Card76(Shift76.Done);phase=FleetPhase35.Complete;break;
                default:return false;
            }
            return true;
        }
        void TickCard76(){
            speed=power=acceleration=0;
            int t=ticks-shiftAt76;
            bool supply=Diesel?EngineRunning:EdBreaker&&(ContactA||ContactB);
            float old=cylinder;
            cylinder=Approach(cylinder,brake,StepSeconds*(brake>cylinder?.55f:.73f));
            if(supply&&EdCompressor)
                air=Unit(air+StepSeconds*(Formation.Cargo?.067f:.095f)-Math.Max(0,cylinder-old)*.085f);
            Line76.Propagate(cylinder,Ed&&EdEpt,Ed&&EdRearCab);
            Line76.Integrate(0,0,0,0);
            if(!Surrender76&&Shift>=Shift76.Compressor&&!supply){
                EdBreaker=false;AirChecked76=LinkChecked76=false;
                Card76(Shift76.Spin);return;
            }
            switch(Shift){
                case Shift76.Spin:
                    if(Diesel&&t>=200){EngineRunning=true;Card76(Shift76.Compressor);}
                    if(!Diesel&&(ContactA||ContactB))Card76(Shift76.Breaker);
                    break;
                case Shift76.Charge:
                    if(air>=.96f&&Line76.TailBrake<.02f)Card76(Shift76.Apply);
                    break;
                case Shift76.Build:
                    if(t>=75&&Line76.TailBrake>=.58f)Card76(Shift76.Release);
                    break;
                case Shift76.Drain:
                    if(t>=70&&Line76.TailBrake<.02f&&air>=.96f){
                        AirChecked76=true;Card76(Shift76.CheckRadio);
                    }break;
                case Shift76.Permission:
                    if(t>=150&&Line76.TailBrake>.95f&&air>=.95f){
                        direction=1;releaseTick76=ticks;
                        Card76(Shift76.Run);Radio76("ДСП • Выезд до Сосновой разрешён. Ждите зелёного.",10);
                    }break;
                case Shift76.Park:
                    if(t>=60&&Line76.TailBrake>.95f)Card76(Shift76.Isolate);
                    break;
                case Shift76.Coast:
                    if(t>=65&&pantoA+pantoB==0)Card76(Shift76.Sign);
                    break;
            }
        }
    }
}
