using System;

namespace RailSim
{
    // One-off challenges never enter the two regular save slots. Distances use
    // the centre of the leading locomotive, except RoadGap (front buffer).
    public enum Duty40 { Regular, Assist, Double, Shunt, Crossing, Storm, Late }

    public sealed partial class FleetDrive35
    {
        public Duty40 Duty {get; private set;}
        public bool OneOff => Built || Rescue || Duty!=Duty40.Regular;
        public bool CustomJob => Duty>=Duty40.Assist && Duty<=Duty40.Crossing;
        public const float RescuePoint=720, FirstPair=4230, SecondPair=4200;
        public const int LateBudget=9*60;
        const float ClearPoints=MeetPlan.HighJoin+80, YardEnd=4760, RoadFinish=470;
        const float Lead=FleetProfile36.FreightLead;
        const int ClearTicks=250;
        int stage, clearingTicks;
        bool helperContact;
        string outcome;
        public int Stage40=>stage;
        public bool OnSiding=>Duty==Duty40.Shunt && stage>=2;
        public int WagonCount40=>Built?Formation.Wagons:Duty==Duty40.Shunt?(stage==0?0:stage<3?3:6):FleetProfile36.FreightCount;
        public bool Hooked40=>Duty==Duty40.Assist && stage==1;
        public bool HelperOn=>Duty==Duty40.Double && stage==1;
        public bool HelperLive=>HelperOn && helperContact;
        public bool PickingUp=>Duty==Duty40.Assist && stage==0 || Duty==Duty40.Shunt && (stage==0||stage==2);
        public float RoadGap=>Crossing38.Site-Position-Lead*.5f;
        public float RoadClear01=>clearingTicks/(float)ClearTicks;
        public int SecondsLeft=>Math.Max(0,LateBudget-ticks/50);
        // Timetable from booked start. The train begins 45 seconds behind.
        // Count scheduled dwell at each platform so the indicator does not
        // penalize the driver for the mandatory door cycle.
        static readonly float[] scheduledDeparture={10,172,332,LateBudget+45};
        public int DelaySeconds
        {
            get {
                if(Duty!=Duty40.Late)return 0;
                float due=scheduledDeparture[stop];
                if(Serving){
                    float work=DoorsLocked?0:doors==FleetDoor35.Opening?doorTick:
                        doors==FleetDoor35.Open?OpenTicks+dwell:OpenTicks+BoardTicks+doorTick;
                    due-=10*(1-work/(OpenTicks+BoardTicks+CloseTicks));
                }else if(!Finished&&stop>0){
                    float start=scheduledDeparture[stop-1],track=Stops[stop]-Stops[stop-1];
                    float progress=Unit((Position-Stops[stop-1])/track);
                    due=start+(due-10-start)*progress;
                }
                return (int)Math.Round(Elapsed+45-due);
            }
        }
        public string MissionTitle=>Diesel?TemTitle:Title40(Duty);
        public static string Title40(Duty40 job)
        {
            switch(job){
                case Duty40.Assist:return "Вспомогательный локомотив";
                case Duty40.Double:return "Двойная тяга";
                case Duty40.Shunt:return "Маневровая работа";
                case Duty40.Crossing:return "Авария на переезде";
                case Duty40.Storm:return "Ночной грузовой";
                case Duty40.Late:return "Опоздание";
                default:return "";
            }
        }
        public static FleetDrive35 Mission(Duty40 job)
        {
            if(job<Duty40.Assist||job>Duty40.Late)throw new ArgumentOutOfRangeException(nameof(job));
            var r=new FleetDrive35(job==Duty40.Late?FleetJourney35.Passenger:FleetJourney35.Freight){Duty=job};
            switch(job){
                case Duty40.Assist:r.position=930;r.direction=-1;break;
                case Duty40.Double:r.loaded=true;break;
                case Duty40.Shunt:r.position=4480;r.direction=-1;break;
            }
            return r;
        }

        public float JobTarget
        {
            get {
                switch(Duty){
                    case Duty40.Assist:return stage==0?PickupMark:TowVL?CapePlan.End:Line.Terminus;
                    case Duty40.Double:return stage==0?0:CapePlan.End;
                    case Duty40.Shunt:return stage==0?FirstPair:stage==1?ClearPoints:stage==2?SecondPair:YardEnd;
                    case Duty40.Crossing:return stage<2?Crossing38.Site-Lead*.5f-16:RoadFinish;
                    default:return Stops[Location39];
                }
            }
        }
        string JobLocation
        {
            get {
                switch(Duty){
                    case Duty40.Assist:return TowVL?(stage==0?"ВЛ85 • сцепка":CapePlan.Name):stage==0?"ЭП20 • сцепка":"Озёрная";
                    case Duty40.Double:return stage==0?"Сосновая":CapePlan.Name;
                    case Duty40.Shunt:return stage==0?"Путь I • 3 вагона":stage==1?"За стрелкой":stage==2?"Путь II • 3 вагона":"Парк • 6 вагонов";
                    case Duty40.Crossing:return stage<2?"Переезд":"За переездом";
                    default:return Names[Location39];
                }
            }
        }
        public string JobButton
        {
            get {
                switch(Duty){
                    case Duty40.Assist:return TowVL?(stage==0?"Сцепить ВЛ85":"Отцепить ВЛ85"):stage==0?"Сцепить ЭП20":"Отцепить ЭП20";
                    case Duty40.Double:return stage==0?"Включить ВЛ85 №2":"Сдать груз";
                    case Duty40.Shunt:return PickingUp?"Сцепить группу":stage==1?"Перевести стрелку":"Сдать вагоны";
                    case Duty40.Crossing:return stage==0?"Вызвать помощь":stage==1?"Эвакуация…":"Завершить";
                    default:return "";
                }
            }
        }
        bool InZone40 {
            get {
                if(PickingUp)return Math.Abs(DistanceToTarget)<=.65f;
                if(Duty==Duty40.Shunt&&stage==1)return Position>=ClearPoints && Position<=ClearPoints+60;
                if(Duty==Duty40.Crossing&&stage<2)return RoadGap>=6 && RoadGap<=30;
                return Math.Abs(DistanceToTarget)<=StopTolerance;
            }
        }
        public bool JobReady=>CustomJob && !Finished && !emergency && Stopped && power==0 && brake>=.5f && InZone40 &&
            !(Duty==Duty40.Crossing&&stage==1);
        public void JobAction()
        {
            if(!JobReady)return;
            brake=1;
            if(PickingUp){position=JobTarget;stage++;direction=1;return;}
            switch(Duty){
                case Duty40.Assist:stage=2;EndJob(TowVL?"Неисправный ВЛ85 доставлен на Северный Мыс.":"ЭП20 с пассажирскими вагонами доставлен на Озёрную.");break;
                case Duty40.Double:
                    if(stage==0){stage++;direction=1;}
                    else EndJob("Два ВЛ85 доставили 14 гружёных вагонов на Северный Мыс.");
                    break;
                case Duty40.Shunt:
                    if(stage==1){stage++;direction=-1;}
                    else EndJob("Шесть вагонов собраны с двух путей и сданы в парк.");
                    break;
                case Duty40.Crossing:
                    if(stage==0)stage++;
                    else EndJob("Автомобиль убран. Весь состав проследовал переезд.");
                    break;
            }
        }
        void EndJob(string reason,bool failure=false)
        {
            failed=failure;outcome=reason;phase=FleetPhase35.Complete;
            speed=power=acceleration=0;brake=1;direction=0;
        }
        string JobNotice()
        {
            if(outcome!=null)return outcome;
            if(Complete)return Duty==Duty40.Late?"Расписание восстановлено без превышения скорости.":"Ночной рейс завершён. Груз выгружен на Северном Мысе.";
            if(Failed)return "Граница маршрута пройдена.";
            if(emergency)return "Сбросьте экстренный тормоз на остановке";
            if(!CustomJob)return null;
            if(Duty==Duty40.Crossing&&stage==1)return "Идёт эвакуация • удерживайте тормоз";
            if(JobReady)return "Нажмите «"+JobButton+"»";
            if(InZone40)return "Остановитесь • тяга 0, тормоз от 50%";
            if(Kmh>MaxKmh+1)return "Превышение скорости";
            if(!Diesel&&!ContactA&&!ContactB)return "Нет контакта с проводом";
            if(PickingUp)return "Назад • у сцепки не более 3 км/ч";
            if(Duty==Duty40.Shunt&&stage==1)return Position>ClearPoints+60?"Сдайте назад к стрелке":"Выведите вагоны за стрелку";
            if(Duty==Duty40.Crossing&&stage==0)return "Остановитесь за 6–30 м до переезда";
            if(HelperOn&&!helperContact)return "Нет контакта у второго ВЛ85";
            return DistanceToTarget<0?"Вернитесь к метке":"Остановитесь у метки • допуск 3 м";
        }
        float DutyLimit {
            get {
                switch(Duty){
                    case Duty40.Assist:return stage==0?15:45;
                    case Duty40.Double:return 75;
                    case Duty40.Shunt:return 20;
                    case Duty40.Crossing:return stage<2?30:45;
                    case Duty40.Storm:return 55;
                    default:return Built?Formation.SpeedLimit:Freight?85:100;
                }
            }
        }
        bool Hold40=>Duty==Duty40.Double&&stage==0 || Duty==Duty40.Crossing&&stage==1;
        // The helper shares the controller, but needs contact on its own roof.
        public void SetHelperContact(bool value){helperContact=value;}
        float JobMass {
            get {
                switch(Duty){
                    case Duty40.Assist:return LeadMass+(Hooked40?TowVL?FleetProfile36.VL85Mass:FleetProfile36.EP20Mass+4*FleetProfile36.CoachMass:0);
                    case Duty40.Shunt:return LeadMass+FleetProfile36.PayloadMass(WagonCount40,false);
                    case Duty40.Double:return FleetProfile36.Mass(true,true)+FleetProfile36.VL85Mass;
                    default:return Built?Formation.Mass:FleetProfile36.Mass(Freight,loaded);
                }
            }
        }
        double JobGrade()
        {
            if(Built)return Formation.Grade(Position,Yard77!=null,Studio79);
            if(Rescue || Duty==Duty40.Shunt || Duty==Duty40.Assist)return Line.Grade(Position);
            if(Duty==Duty40.Double)return (FleetProfile36.VL85Mass*Line.Grade(Position)
                +FleetProfile36.Mass(true,true)*FleetProfile36.Grade(true,true,Position-Lead))/MassKg;
            return FleetProfile36.Grade(Freight,loaded,Position);
        }
        double BrakeCapacity()
        {
            if(Built)return Formation.BrakeForce;
            if(Rescue)return LeadMass*.98f;
            if(Duty==Duty40.Shunt || Duty==Duty40.Assist)return LeadMass*.98f+(MassKg-LeadMass)*.74;
            return FleetProfile36.ServiceForce(Freight,loaded)*(Duty==Duty40.Storm?.78:1)
                +(Duty==Duty40.Double?FleetProfile36.VL85Mass*.98f:0);
        }
        // Returns true for jobs that own their stops. Storm and Late reuse the
        // normal boarding, cargo and terminal state machines.
        bool StepJob()
        {
            if(Duty==Duty40.Late){
                if(ticks>LateBudget*50)EndJob("Время вышло. Завершите высадку и закройте двери за "+LateBudget/60+" минут.",true);
                else if(Kmh>MaxKmh+.05f)EndJob("Превышен лимит "+MaxKmh+" км/ч. Расписание не засчитано.",true);
                return Finished;
            }
            if(!CustomJob)return false;
            if(PickingUp && position<=JobTarget){
                position=JobTarget;
                if(Kmh>3.01f)EndJob("Жёсткая сцепка. Снизьте скорость до 3 км/ч перед касанием.",true);
                else{speed=power=acceleration=0;brake=1;}
            }
            if(Duty==Duty40.Crossing&&stage<2){
                if(RoadGap<6)EndJob("Состав въехал в опасную зону. Остановитесь за 6–30 м.",true);
                else if(stage==1&&++clearingTicks>=ClearTicks)stage++;
            }
            if(position< -46 || position>CapePlan.End+26 ||
               Duty==Duty40.Shunt&&(position<4100||position>YardEnd+60) ||
               Duty==Duty40.Assist&&(position>(TowVL?CapePlan.End:Line.Terminus)+60||position<PickupMark-1))
                EndJob("Состав вышел за пределы задания.",true);
            return true;
        }
    }
}
