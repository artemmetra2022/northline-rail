using System;
using System.IO;

namespace RailSim
{
    // Private supplementary driving services. These are illustrative GAME physics,
    // not real locomotive operating instructions or a signalling authority.
    public enum FleetJourney35 : byte { Freight, Passenger }
    public enum FleetDoor35 : byte { Locked, Opening, Open, Closing }
    public enum FleetPhase35 : byte { Start, Running, Stop, Final, Complete }

    public sealed partial class FleetDrive35
    {
        public const float StepSeconds=.02f;
        public const int PantographTicks=100, OpenTicks=80, CloseTicks=90, BoardTicks=300, CargoTicks=200;
        public const float StopTolerance=3.0f;
        public const float OpposingStart=4230, OpposingEnd=3490, OpposingTrigger=3350;
        // Station limits use the active leading vehicle datum. Freight: midpoint of the
        // entire two-section locomotive; Passenger: EP20 centre. No legacy save IDs.
        static readonly float[] passengerStops={0,ServicePlan.Halt,Line.Terminus,CapePlan.End};
        static readonly float[] freightStops={0,Line.Terminus,CapePlan.End};
        static readonly string[] passengerNames={"Сосновая",ServicePlan.HaltName,"Озёрная",CapePlan.Name};
        static readonly string[] freightNames={"Сосновая","Грузовой пункт · Озёрная","Грузовой пункт · Северный Мыс"};
        readonly FleetJourney35 kind;
        FleetPhase35 phase;
        FleetDoor35 doors;
        double position, speed, energy, oppArc;
        float power, brake, air=1, cylinder, acceleration, oppSpeed;
        int direction=1,ticks,stop,doorTick,dwell,pantoA=PantographTicks,pantoB,overspeed,overruns;
        bool emergency,loaded,cargoHandled,cargoAction,raiseA=true,raiseB,contactA,contactB,opposingStarted,failed,overshot;
        public FleetDrive35(FleetJourney35 kind)
        {
            if(kind!=FleetJourney35.Freight&&kind!=FleetJourney35.Passenger)throw new ArgumentOutOfRangeException(nameof(kind));
            this.kind=kind;phase=Freight?FleetPhase35.Running:FleetPhase35.Start;stop=Freight?1:0;
            raiseB=Freight;pantoB=Freight?PantographTicks:0;oppArc=MeetPlan.Arc(OpposingStart);edValve=-1;brake=1;
        }
        bool Freight=>kind==FleetJourney35.Freight;
        float[] Stops=>Network?networkStops:FreeTem||PassengerService?passengerStops:Built?directStops:freightStops;
        string[] Names=>Network?networkNames:FreeTem||PassengerService?passengerNames:Built?directNames:freightNames;
        public FleetJourney35 Kind=>kind;
        public FleetPhase35 Phase=>phase;
        public float Position=>(float)position;
        public float Speed=>(float)speed;
        public float SpeedKmh=>Math.Abs(Speed)*3.6f;
        public float Kmh=>SpeedKmh;
        public float Elapsed=>ticks*StepSeconds;
        public float Power=>power;
        public float Brake=>brake;
        public int Direction=>direction;
        public bool Reverse=>direction<0;
        public bool Emergency=>emergency;
        public bool Stopped=>speed==0;
        public bool Loaded=>loaded;
        // Pure progress for rendering, normalized empty=0/full=1. Physical
        // mass and committed Loaded state switch only after the 4s transfer.
        public float CargoFill01=>!Freight?0f:Serving&&cargoAction?
            (phase==FleetPhase35.Stop?(float)dwell/CargoTicks:1f-(float)dwell/CargoTicks):(loaded?1f:0f);
        public bool CargoHandled=>cargoHandled;
        public FleetDoor35 Doors=>doors;
        public bool DoorsLocked=>doors==FleetDoor35.Locked;
        public float DoorTravel=>doors==FleetDoor35.Open?1f:doors==FleetDoor35.Opening?doorTick/(float)OpenTicks:doors==FleetDoor35.Closing?1f-doorTick/(float)CloseTicks:0;
        bool Serving=>phase==FleetPhase35.Start||phase==FleetPhase35.Stop||phase==FleetPhase35.Final;
        public bool DoorCommandAvailable=>(!Ed||!EdDoorBlock||!DoorsLocked)&&PassengerService&&Serving&&Stopped&&!emergency&&power==0&&(DoorsLocked||doors==FleetDoor35.Open&&dwell>=BoardTicks);
        public bool CargoCommandAvailable=>!Built&&Freight&&Serving&&Stopped&&!emergency&&power==0&&!cargoAction&&(phase==FleetPhase35.Stop?!loaded&& !cargoHandled:phase==FleetPhase35.Final&&loaded&&cargoHandled);
        public float DwellElapsed=>dwell*StepSeconds;
        public float DwellRequired=>!PassengerService?CargoTicks*StepSeconds:BoardTicks*StepSeconds;
        public float ServiceProgress=>Serving?Math.Min(1f,(float)dwell/(PassengerService?BoardTicks:CargoTicks)):0f;
        public bool PantographACommand=>raiseA;
        public bool PantographBCommand=>raiseB;
        public float PantographATravel=>pantoA/(float)PantographTicks;
        public float PantographBTravel=>pantoB/(float)PantographTicks;
        public bool ContactA=>contactA&&raiseA&&pantoA==PantographTicks;
        public bool ContactB=>Freight&&contactB&&raiseB&&pantoB==PantographTicks;
        public bool TractionAvailable=>(!(Ed||Chs||Ermak)||EdBreaker)&&!GateLocked&&!Cold62&&!Hold40&&!Finished&&phase==FleetPhase35.Running&&DoorsLocked&&direction!=0&&!emergency&&(Diesel?EngineRunning:ContactA||ContactB);
        public float EffectiveTraction=>TractionAvailable&&brake<.08f&&cylinder<.14f&&aux38<.08f&&auxCylinder38<.14f?power:0;
        float aux38,auxCylinder38; bool rearDuty38;
        public float Aux38=>aux38;public float AuxCylinder38=>auxCylinder38;
        public bool RearDuty38=>rearDuty38;
        public bool Observer39 {get;private set;}
        public float Peak62 {get;private set;}
        internal bool Cold62 {get;private set;}
        internal int Screen62 {get; private set;}
        internal void CycleScreen62(){if(Ermak)Screen62=(Screen62+1)%3;}
        internal void Prepare62(){
            if(!Ermak||!Stopped||Observer39||ticks!=0)return;
            Cold62=true;EdBreaker=EdCompressor=false;
            contactA=contactB=raiseA=raiseB=false;pantoA=pantoB=0;
            power=0;air=.55f;brake=cylinder=1;edValve=3;
        }
        internal string Startup62=>!raiseA&&!raiseB?"Поднять ТП I или II":
            !(contactA||contactB)?"Ожидание контакта":!EdBreaker?"Включить ГВ":
            !EdCompressor?"Включить компрессор":air<.75f?"Зарядка резервуара":
            edValve!=1?"Кран №395 в положение II":"Готов к отправлению";
        public bool Return39 {get;private set;}
        bool driver39;
        public int CabSign39=>Return39?-1:1;
        public bool CanTurn39=>!OneOff&&Complete&&DoorsLocked&&Stopped&&Math.Abs(position-Target)<=StopTolerance;
        public bool Turn39(){
            if(!CanTurn39)return false;
            Grip78.Reset();Return39=!Return39;if(CorridorTraffic!=null)CorridorTraffic=CorridorTraffic56.Create(Return39);rearDuty38=Freight&&Return39;direction=CabSign39;
            phase=Freight?FleetPhase35.Running:FleetPhase35.Start;
            // Pорожний рейс обратно не требует несуществующего угольного двора на Сосновой.
            stop=Freight?(Return39?Stops.Length-1:1):0;loaded=cargoHandled=cargoAction=emergency=overshot=false;
            power=aux38=0;edValve=-1;brake=1;dwell=doorTick=overspeed=overruns=0;
            return true;
        }
        public void SetObserver39(bool on){if(FullShift76||Yard77!=null||Sort78!=null)return;if((!OneOff||Network||Built&&PassengerService)&&!Finished&&(!emergency||!on)){Observer39=on;if(!on&&Studio79!=null){power=0;if(Stopped)brake=1;}if(on){Cold62=false;power=0;edValve=-1;EdBreaker=EdEpt=EdCompressor=true;EdDoorBlock=false;}}}
        void Pilot39(){
            if(!Observer39)return;driver39=true;
            try{
                if(Diesel&&!EngineRunning&&CanSwitchEngine)SwitchEngine();
                if(!Diesel&&!raiseA)TogglePantographA();
                if(Freight&&aux38!=0)SetAux38(0);
                if(Serving){if(DoorCommandAvailable)ToggleDoor();if(CargoCommandAvailable)SetLoaded(!Loaded);return;}
                float to=DistanceToTarget*CabSign39;bool correcting=to< -Tolerance79||direction==-CabSign39&&to<0;int desired=correcting?-CabSign39:CabSign39;
                if(direction!=desired){SetPower(0);SetBrake(1);if(Stopped)SetReverser(desired);return;}
                if(correcting){float slow=Math.Min(1.4f,(float)Math.Sqrt(.55f*Math.Max(0,-to-1.6f)));float dif=slow-Speed*desired;SetPower(0);SetBrake(slow==0?1:Math.Max(0,-dif));if(dif>.05)SetPower(Math.Min(1,dif*.65f));return;}
                float want=Math.Min(AdvisoryKmh,MaxKmh-2f)/3.6f;
                if(CorridorTraffic!=null||Dispatch!=null||KamenkaSignals80.Active(this)){
                    float gap=CorridorTraffic!=null||Dispatch!=null?TrafficGap76(desired):KamenkaSignals80.Gap(this,desired);
                    want=Math.Min(want,(float)Math.Sqrt(.84*Math.Max(0,gap-3)));
                }
                float e=want-Speed*CabSign39;
                if(want==0||e<-.18f){SetPower(0);SetBrake(want==0?1:Math.Min(.95f,Math.Max(.14f,-e*.48f)));}
                else if(e>.15f){
                    // Allow enough torque to start a loaded train on the grade at the halt.
                    float minimum=.1f;
                    if((Network||Built&&PassengerService)&&Speed*desired<.9f){
                        double resistance=MassKg*9.81*(.0018+JobGrade()*desired);
                        minimum=Math.Max(minimum,(float)(resistance/(Diesel?290000:Chs?300000:Ermak?348000:VL10?307000:Freight?340000:214000))+.09f);
                    }
                    SetBrake(0);SetPower(Math.Min(1,Math.Max(minimum,e*.5f)));
                }
                else{SetPower(0);SetBrake(0);}
            }finally{driver39=false;}
        }
        public void SetAux38(float value){if(!ShiftBusy76&&(!Observer39||driver39)&&Freight&&!Finished)aux38=Unit(value);}
        public void SetRearDuty38(bool rear){if(Freight&&CanTurn39)rearDuty38=rear;}
        public float Air=>air;
        public float BrakeCylinder=>cylinder;
        public float EnergyKwh=>(float)energy;
        public float Acceleration=>acceleration;
        // An optional station movement on a physically separate, buffer-ended track. No main-route authority is issued.
        int shuntAt37=-1;
        public bool ShuntRequested37=>shuntAt37>=0;
        public bool ShuntAvailable37=>!OneOff&&!ShuntRequested37&&!Finished&&!emergency&&Stopped&&power==0&&brake>=.5f&&Math.Abs(Position)<3;
        public bool RequestShunt37(){if(!ShuntAvailable37)return false;shuntAt37=ticks;return true;}
        public float ShuntTime37=>shuntAt37<0?-1:(ticks-shuntAt37)*StepSeconds;
        public static float ShuntDistance37(float elapsed){
            // After route setting + a departure delay: eased acceleration, 4 m/s traverse, symmetric stop.
            float t=Math.Max(0,elapsed-6);if(t<10)return .2f*t*t;
            if(t<55.5f)return 20f+4f*(t-10f);if(t<65.5f){float q=t-55.5f;return 202f+4f*q-.2f*q*q;}
            return 222f;
        }
        public float ShuntCentre37=>19f-ShuntDistance37(ShuntTime37);
        public bool ShuntWhite37=>ShuntTime37>=4 && ShuntCentre37-22.4366f> -33;
        public string ShuntMessage37=>!ShuntRequested37?"Путь II: манёвр по запросу":ShuntTime37<4?"Путь II: подготовка":ShuntTime37<6?"М2: лунно-белый":ShuntTime37<71.5f?"Путь II: идёт манёвр":"Путь II: манёвр завершён";
        // One-off recovery duty. Never serialized into the regular freight slot.
        public bool Rescue {get;private set;}
        public bool Coupled {get;private set;}
        public const float Pickup=-8f;
        public float TowGap=>(Coupled?ServicePlan.Halt:Pickup)-Position;
        public static FleetDrive35 Recovery()
        {
            var r=new FleetDrive35(FleetJourney35.Freight);
            r.Rescue=true;r.direction=-1;return r;
        }
        public bool TowReady=>Rescue&&!Finished&&!emergency&&Stopped&&power==0&&brake>=.5f&&
            Math.Abs(TowGap)<=(Coupled?3f:.65f);
        public void TowAction()
        {
            if(!TowReady)return;
            if(!Coupled){if(Diesel)position=Pickup;Coupled=true;direction=1;edValve=-1;brake=1;}
            else {phase=FleetPhase35.Complete;edValve=-1;brake=1;direction=0;}
        }
        public float MassKg=>Rescue?LeadMass+(Coupled?45000f:0f):JobMass;
        public int StopIndex=>FreeTem?FreeStation():stop;
        public int StopCount=>Stops.Length;
        int Location39=>FreeTem?FreeStation():Return39?Stops.Length-1-stop:stop;
        public float Target=>JobTarget;
        public float DistanceToTarget=>Target-Position;
        public string TargetName=>JobLocation;
        public float MaxKmh=>Studio79!=null?Math.Min(Studio79.Limit(this),DutyLimit):FromShed&&Position<0?(Position<ShedCentre+90?15:25):Rescue?(Coupled?Math.Min(40,CapePlan.Limit(Position)):5):Math.Min(CapePlan.Limit(Position),DutyLimit);
        // Conservative GAME driver hint only. Looks ahead to board restrictions
        // and the required stop; it never applies brakes or controls the vehicle.
        static readonly float[] advisoryMarks={360,1180,1610,2220,2650,3160,4540,5030};
        static readonly int[] advisoryLimits={100,50,100,60,40,85,65,40};
        internal RailClimate Climate { get; set; }
        public float AdvisoryKmh
        {
            get {
                if(phase!=FleetPhase35.Running)return 0;
                if(Studio79!=null)return Studio79.Advisory(this,out _,out _);
                double remain=direction<0?-DistanceToTarget:DistanceToTarget;
                if(remain<0)return 0;
                double want=Math.Min(MaxKmh/3.6,Math.Sqrt(2*.32*Climate.AdvisoryFactor*Math.Max(0,remain-1.15)));
                if(direction>=0)for(int i=0;i<advisoryMarks.Length;i++)
                {
                    float d=advisoryMarks[i]-Position;if(d<=0||d>=remain)continue;
                    want=Math.Min(want,Math.Sqrt(Math.Pow(Math.Min(advisoryLimits[i],Freight?85:100)/3.6,2)+2*.44*Climate.AdvisoryFactor*Math.Max(0,d-12)));
                }
                else for(int i=advisoryMarks.Length-1;i>=0;i--)
                {
                    float d=Position-advisoryMarks[i];if(d<=0||d>=remain)continue;
                    int limit=i==0?60:advisoryLimits[i-1];
                    want=Math.Min(want,Math.Sqrt(Math.Pow(Math.Min(limit,Freight?85:100)/3.6,2)+2*.44*Climate.AdvisoryFactor*Math.Max(0,d-12)));
                }
                if(Duty==Duty40.Late&&remain<20)want=Math.Min(want,Math.Max(.9,.19*(remain-1.6)));
                else if(Duty!=Duty40.Late&&remain<90)want=Math.Min(want,Math.Max(.64,.075*(remain-1.75)));
                if(Dispatch!=null||KamenkaSignals80.Active(this)){
                    float authority=Dispatch!=null?TrafficGap76(direction):KamenkaSignals80.Gap(this,direction);
                    want=Math.Min(want,Math.Sqrt(.72*Math.Max(0,authority-4)));
                }
                return remain<=2.1?0:(float)(want*3.6);
            }
        }
        public bool Complete=>phase==FleetPhase35.Complete&&!failed;
        public bool Failed=>failed;
        public bool Finished=>phase==FleetPhase35.Complete;
        public int Score=>failed?0:(int)Math.Max(0L,100L-(overspeed/100L)-overruns*5L);
        // Entire 44.9 m pair remains inside the parallel (7.2 m lateral) corridor.
        // At west and east limits there is >7 m buffer even with a 46 m bounding envelope.
        public bool OpposingActive=>Studio79==null&&CorridorTraffic==null&&Duty!=Duty40.Shunt;
        public float OpposingChain=>MeetPlan.Chain((float)oppArc);
        public float OpposingDistance=>Math.Max(0,MeetPlan.Arc(OpposingStart)-(float)oppArc);
        public float OpposingSpeed=>oppSpeed;
        public bool OpposingStarted=>opposingStarted;
        public string Notice
        {
            get {
                if(Studio79!=null&&!string.IsNullOrEmpty(Studio79.AdvisoryText))return Studio79.AdvisoryText;
                if(GateLocked)return GateTime76<1?"Цех 07  •  Подготовка выезда":"Открываются ворота  •  Дождитесь зелёного";
                if(Diesel&&aux38>.01f&&!Finished&&!emergency)return "Тормоз локомотива • "+Math.Round(100*aux38)+"%";
                if(Diesel&&!EngineRunning&&!Finished)return "Запустите дизель • тяга на нуле";
                if(Rescue)
                {
                    if(Failed)return Coupled?"Вы вышли за пределы задания.":"Слишком резкое сближение с трамваем.";
                    if(Complete)return "Чижик доставлен на Лесную Поляну.";
                    if(emergency)return "Сбросьте экстренный тормоз на остановке";
                    if(Kmh>MaxKmh+1)return "Превышение скорости";
                    if(TowReady)return Coupled?"Отцепите трамвай":"Нажмите «Сцепить»";
                    if(Math.Abs(TowGap)<=(Coupled?3f:.65f))return "Снимите тягу, тормоз от 50%";
                    if(Diesel&&Coupled&&TowGap>3&&TowGap<Speed*Speed/.45f+8&&Speed>1)return "Снижайте скорость перед платформой";
                    if(!Coupled)return "Сдайте назад к трамваю • до 5 км/ч";
                    return TowGap<0?"Вернитесь к метке":"Остановитесь у метки • допуск 3 м";
                }
                if(FromShed&&!Finished&&!emergency&&!Cold62&&Position<ShedCentre+90&&(Diesel||ContactA||ContactB))
                    return Kmh>16?"Снизьте скорость  •  15 км/ч":"Выезд разрешён  •  До 15 км/ч";
                if(Duty!=Duty40.Regular){var hint=JobNotice();if(hint!=null)return hint;}
                if(Failed)return "Граница маршрута пройдена. Рейс завершён.";
                if(Complete&&Sort78!=null)return "Озёрная-Сортировочная  •  О1: 2 цистерны, О2: 2 полувагона и 2 крытых.";
                if(Complete&&Yard77!=null)return "Каменка • Сдано: 3 цистерны, 4 полувагона. Масса вагонов 642 т.";
                if(Complete&&Network)return "Рейс завершён • "+Terminus45;
                if(Complete&&Built)return "Ваш состав прибыл на Северный Мыс.";
                if(Complete&&Return39)return Freight?"Порожний состав вернулся на Сосновую.":"Обратный рейс завершён на Сосновой.";
                if(Complete)return Freight?"Уголь доставлен и выгружен. Рейс завершён.":"Пассажирский рейс завершён.";
                if(emergency)return "Экстренное торможение · сбросьте на остановке";
                if(Serving)
                {
                    if(!PassengerService)return cargoAction?"Идёт обслуживание груза":phase==FleetPhase35.Final?"Выгрузите уголь":"Загрузите уголь";
                    if(doors==FleetDoor35.Opening)return "Открываются двери";
                    if(doors==FleetDoor35.Closing)return "Закрываются двери";
                    if(doors==FleetDoor35.Open)return dwell<BoardTicks?"Посадка / высадка":"Закройте двери для отправления";
                    return "Откройте двери у платформы";
                }
                if(!Diesel&&!ContactA&&!ContactB)return "Нет контакта · тяга отключена";
                if(FreeTem){
                    if(Position<=0&&direction<0||Position>=CapePlan.End&&direction>0)return "Конец пути • смените направление";
                    if(Stopped&&Math.Abs(DistanceToTarget)<=StopTolerance)return TargetName+" • свободная поездка";
                    return Kmh>MaxKmh+1?"Превышение скорости":"";
                }
                if(Studio79!=null&&Math.Abs(DistanceToTarget)<150&&!Serving&&!Finished)return "Остановка у метки • допуск 8 м";
                if(Built&&!PassengerService&&Math.Abs(DistanceToTarget)<150&&DistanceToTarget*CabSign39>=0)return "Остановитесь у метки • допуск 3 м";
                if(overshot&&DistanceToTarget*CabSign39 < -StopTolerance)return "Вернитесь к метке остановки";
                if(SpeedKmh>MaxKmh+1)return "Превышение скорости";
                return "";
            }
        }
        static float Unit(float x)=>float.IsNaN(x)||float.IsInfinity(x)?0:Math.Max(0,Math.Min(1,x));
        static float Approach(float from,float target,float step)=>from<target?Math.Min(target,from+step):Math.Max(target,from-step);
        public void SetPower(float value){if(!ShiftBusy76&&(!Observer39||driver39)&&!Finished)power=GateLocked||Serving||emergency?0:Unit(value);}
        public void SetBrake(float value){if(!ShiftBusy76&&(!Observer39||driver39)&&!Finished){edValve=-1;brake=Unit(value);}}
        public void SetReverser(int next)
        {if(!ShiftBusy76&&(!Observer39||driver39)&&!Finished&&Stopped&&power==0&&next>=-1&&next<=1&&(!LeavingShed72||next>=0))direction=next;}
        public void ToggleEmergency()
        {
            if(Finished||ShiftBusy76||Sorting77||Sort78!=null)return;
            Observer39=false;edValve=-1;if(emergency){if(Stopped){emergency=false;edValve=-1;brake=1;}return;}
            emergency=true;power=0;
        }
        public void TogglePantographA(){if(!ShiftBusy76&&!Diesel&&(!Observer39||driver39)&&!Finished){raiseA=!raiseA;if(!raiseA)contactA=false;}}
        public void TogglePantographB(){if(!ShiftBusy76&&!Diesel&&(!Observer39||driver39)&&Freight&&!Finished){raiseB=!raiseB;if(!raiseB)contactB=false;}}
        public void ToggleDoor()
        {
            if(Observer39&&!driver39||!DoorCommandAvailable)return;
            if(DoorsLocked){doors=FleetDoor35.Opening;doorTick=0;dwell=0;power=0;}
            else{doors=FleetDoor35.Closing;doorTick=0;power=0;}
        }
        public void SetLoaded(bool value)
        {
            if(Observer39&&!driver39||!CargoCommandAvailable||value!=(phase==FleetPhase35.Stop))return;
            cargoAction=true;power=0;dwell=0;
        }
        void Depart()
        {
            if(phase==FleetPhase35.Final&&Shift==Shift76.Run){
                power=0;edValve=-1;brake=1;
                Card76(Shift76.Secure);Radio76("ДСП • Прибыли. Закрепите состав и сдайте смену.");
                return;
            }
            if(phase==FleetPhase35.Final)
            {phase=FleetPhase35.Complete;power=0;edValve=-1;brake=1;contactA=contactB=false;return;}
            phase=FleetPhase35.Running;stop++;overshot=false;power=0;edValve=-1;brake=1;
            dwell=0;doorTick=0;cargoAction=false;
        }
        void Service()
        {
            speed=0;acceleration=0;power=0;
            if(emergency)return;
            if(!PassengerService)
            {
                if(cargoAction&&++dwell>=CargoTicks){loaded=phase==FleetPhase35.Stop;if(loaded)cargoHandled=true;Depart();}
                return;
            }
            if(doors==FleetDoor35.Opening&&++doorTick>=OpenTicks){doors=FleetDoor35.Open;doorTick=0;dwell=0;}
            else if(doors==FleetDoor35.Open&&dwell<BoardTicks)dwell++;
            else if(doors==FleetDoor35.Closing&&++doorTick>=CloseTicks){doors=FleetDoor35.Locked;doorTick=0;Depart();}
        }
        void OpposingStep()
        {
            if(!opposingStarted&&Position>=OpposingTrigger)opposingStarted=true;
            if(!opposingStarted)return;
            double end=MeetPlan.Arc(OpposingEnd),remain=Math.Max(0,oppArc-end);
            float want=Math.Min(9.2f,(float)Math.Sqrt(2*.6*remain));
            float old=oppSpeed;
            oppSpeed=Approach(oppSpeed,want,.6f*StepSeconds);
            double move=(oppSpeed+old)*.5*StepSeconds;
            if(move>=remain){oppArc=end;oppSpeed=0;}
            else oppArc-=move;
        }
        public Crossing38 CrossingState38;
        void RoadInputs38(out bool request,out bool occupy){
            float lo=Tail,hi=Front;
            if(Rescue)lo=Position-LeadLength*.5f-(Coupled?34.2f:0);
            if(Duty==Duty40.Double)lo-=FleetProfile36.FreightLead;
            float ol=OpposingChain-FleetProfile36.FreightLead*.5f,oh=OpposingChain+FleetProfile36.FreightLead*.5f;
            request=Crossing38.Wants(lo,hi,Speed)||Crossing38.Wants(ol,oh,-oppSpeed);occupy=Crossing38.Overlap(lo,hi)||Crossing38.Overlap(ol,oh);
            if(CorridorTraffic!=null)CorridorTraffic56.Crossing(CorridorTraffic,Return39,ref request,ref occupy);
        }
        public Crossing38 VisibleCrossing38{get{var c=CrossingState38;if(!c.Started){RoadInputs38(out bool a,out bool b);c.Seed(a||b);}return c;}}
        public void Step(bool hasContactA,bool hasContactB)
        {
            if(Finished)return;
            if(Sort78!=null){Step78();return;}
            if(Sorting77){SortingTick77(hasContactA,hasContactB);return;}
            if(Ed)hasContactA=CheckEdContact();
            if(Studio79==null){
                if(Network)DispatchStep76();StepCorridorTraffic();
            }
            else Studio79.Tick(this);
            if(!GateLocked)Pilot39();
            if(Studio79==null){RoadInputs38(out bool roadRequest,out bool roadOccupied);CrossingState38.Step(roadRequest,roadOccupied);}
            if(ticks<int.MaxValue)ticks++;
            pantoA=Math.Max(0,Math.Min(PantographTicks,pantoA+(raiseA?1:-1)));
            pantoB=Freight?Math.Max(0,Math.Min(PantographTicks,pantoB+(raiseB?1:-1))):0;
            contactA=hasContactA&&raiseA&&pantoA==PantographTicks;contactB=Freight&&hasContactB&&raiseB&&pantoB==PantographTicks;
            if(ShiftBusy76){TickCard76();return;}
            // Reservoir and cylinder are dimensionless indicators for the game.
            if(Cold62&&EdBreaker&&EdCompressor&&(contactA||contactB)&&air>=.75f&&edValve==1)Cold62=false;
            if(Ed||Chs||Ermak)StepEdValve();
            float aim=emergency||Cold62?1:brake;float prior=cylinder;
            cylinder=Approach(cylinder,aim,StepSeconds*(emergency?4.5f:aim>cylinder?1.4f:(Ed||Chs||Ermak)&&edValve==0?3.6f:2.2f));
            air=Unit(air+StepSeconds*(Cold62?(EdBreaker&&EdCompressor&&(contactA||contactB)?.039f:0):(Ed||Chs||Ermak)&&!EdCompressor?0:aim<.15f?.036f:.007f)-Math.Max(0,cylinder-prior)*(emergency?.28f:.19f));
            if(Freight)auxCylinder38=Approach(auxCylinder38,aux38,StepSeconds*1.6f);
            float service76=Line76==null?cylinder:Line76.Propagate(cylinder,Ed&&EdEpt&&!emergency,Ed&&EdRearCab);
            if(OpposingActive)OpposingStep();
            if(Duty==Duty40.Late&&Serving&&StepJob())return;
            if(GateLocked){power=0;brake=1;edValve=-1;return;}
            if(Serving){Grip78.Reset();Line76?.Integrate(0,0,0,0);Service();return;}
            if(Hold40){speed=power=acceleration=0;edValve=-1;brake=1;StepJob();return;}
            double mass=MassKg,velocity=speed;
            double grade=JobGrade();
            double engine=Tractive78(velocity);
            double drive=engine*direction-mass*9.81*grade;
            double drag=mass*9.81*.0018+Math.Abs(velocity)*Math.Abs(velocity)*50;
            double request=BrakeCapacity()*(emergency?1.45:1)*service76;
            double electric=Ed?Math.Min(request*ElectricalFraction,LiveMotors*780000/Math.Max(1,Math.Abs(velocity))):0;
            double airForce=(request-electric)*(.45+.55*air);
            double auxiliary=Freight&&auxCylinder38>cylinder?LeadMass*.98f*(auxCylinder38-cylinder)*(.45+.55*air):0;
            double trainBrake76=Brakes78(airForce,ref electric,ref auxiliary,service76);
            if(Line76!=null)Line76.Integrate((float)(engine*direction)*(Yard77!=null?-1:1),(float)trainBrake76,
                (float)auxiliary,Math.Sign(velocity)*(Yard77!=null?-1:1),LiveMotors,liveCars78);
            double resistance=drag+trainBrake76+auxiliary;
            double net=drive-(velocity==0?Math.Sign(drive):Math.Sign(velocity))*resistance;
            if(velocity==0&&Math.Abs(drive)<=resistance)net=0;
            double next=velocity+net/mass*StepSeconds;
            if(velocity!=0&&velocity*next<=0&&Math.Abs(drive)<=resistance)next=0;
            if(velocity!=0&&velocity*next<0&&drive*velocity>=0)next=0;
            if(Math.Abs(next)<.0008&&Math.Abs(drive)<=resistance)next=0;
            next=ApproachTraffic(velocity,next);
            double movement=(velocity+next)*.5*StepSeconds;
            double safeMovement=GuardTrafficMovement(movement);
            if(safeMovement!=movement)next=0;
            acceleration=(float)((next-velocity)/StepSeconds);speed=next;
            position+=safeMovement;
            if(Ermak)Peak62=Math.Max(Peak62,SpeedKmh);
            energy+=Math.Max(0,engine*direction*(velocity+next)*.5)*StepSeconds/3600000;
            if(electric>0)energy=Math.Max(0,energy-.58*electric*Math.Abs(velocity+next)*.5*StepSeconds/3600000);
            if(SpeedKmh>MaxKmh+1&&overspeed<int.MaxValue)overspeed++;
            if(Rescue)
            {
                if(!Coupled && position<=Pickup)
                {
                    position=Pickup;
                    failed=SpeedKmh>5;
                    speed=power=0;edValve=-1;brake=1;
                }
                if(position < -46 || position>(Coupled?ServicePlan.Halt+60:50))failed=true;
                if(failed){phase=FleetPhase35.Complete;speed=power=0;edValve=-1;brake=1;}
                return;
            }
            if(Studio79!=null&&Studio79.AfterMove(this)!=null){
                failed=true;phase=FleetPhase35.Complete;speed=power=0;edValve=-1;brake=1;contactA=contactB=false;return;
            }
            if(FreeTem){FreeStep();return;}
            if(Duty!=Duty40.Regular&&StepJob())return;
            if((position-Target)*CabSign39>Tolerance79&&!overshot){overshot=true;if(overruns<int.MaxValue)overruns++;}
            bool terminal72=ExtendedLine&&Front>=ForestSignals72.Mast(ExtensionStops==2,false)-1;
            if(terminal72)position=ForestSignals72.Mast(ExtensionStops==2,false)-1-LeadLength*.5;
            if(Studio79==null&&(terminal72||position<(FromShed?ShedCentre-8:-46)||position>LineEnd+26))
            {failed=true;phase=FleetPhase35.Complete;speed=0;power=0;edValve=-1;brake=1;contactA=contactB=false;return;}
            if(Stopped&&Math.Abs(position-Target)<=Tolerance79)
            {phase=FromShed&&stop==0?FleetPhase35.Start:stop==Stops.Length-1?FleetPhase35.Final:FleetPhase35.Stop;power=0;edValve=-1;brake=1;dwell=0;cargoAction=false;
                // The ChS4T uses a freight rig internally but its coaches require passenger dwell both ways.
                if(!PassengerService&&(Built||Return39&&Freight))Depart();}
        }

        // Snapshot payload has a fixed schema. FleetSave35 independently authenticates
        // this payload and journal generation before any state is restored.
        internal byte[] Capture()
        {
            using(var outp=new MemoryStream())using(var w=new BinaryWriter(outp))
            {
                w.Write((byte)kind);w.Write((byte)phase);w.Write((byte)doors);
                w.Write(position);w.Write(speed);w.Write(energy);w.Write(oppArc);
                w.Write(power);w.Write(brake);w.Write(air);w.Write(cylinder);w.Write(acceleration);w.Write(oppSpeed);
                w.Write(direction);w.Write(ticks);w.Write(stop);w.Write(doorTick);w.Write(dwell);w.Write(pantoA);w.Write(pantoB);w.Write(overspeed);w.Write(overruns);
                w.Write(emergency);w.Write(loaded);w.Write(cargoHandled);w.Write(cargoAction);w.Write(raiseA);w.Write(raiseB);w.Write(contactA);w.Write(contactB);w.Write(opposingStarted);w.Write(failed);w.Write(overshot);
                if(aux38>0||auxCylinder38>0||rearDuty38){w.Write(shuntAt37);w.Write((byte)38);w.Write(aux38);w.Write(auxCylinder38);w.Write(rearDuty38);}
                else if(shuntAt37>=0)w.Write(shuntAt37);
                if(CrossingState38.Started){w.Write((byte)93);CrossingState38.Write(w);}
                int edFlags=Ed?((edValve+1)<<3)|(!EdBreaker?64:0)|(!EdEpt?128:0):0;
                if(Return39||Observer39||EdRearCab||edFlags!=0){
                    w.Write((byte)0x39);w.Write((byte)1);
                    w.Write((byte)((Return39?1:0)|(Observer39?2:0)|(EdRearCab?4:0)|edFlags));
                }
                if(CorridorTraffic!=null){
                    CorridorTraffic.Write(w);
                    w.Write(CorridorTraffic56.PacketTag);
                }
                w.Flush();return outp.ToArray();
            }
        }
        static bool Range(double a,double lo,double hi)=>!double.IsNaN(a)&&!double.IsInfinity(a)&&a>=lo&&a<=hi;
        bool Valid()
        {
            if(!Range((int)phase,0,4)||!Range((int)doors,0,3)||stop<0||stop>=Stops.Length||
                !Range(position,-48,CapePlan.End+28)||!Range(speed,-90,90)||!Range(energy,0,10000000)||
                !Range(oppArc,MeetPlan.Arc(OpposingEnd)-.001,MeetPlan.Arc(OpposingStart)+.001)||
                !Range(power,0,1)||!Range(brake,0,1)||!Range(air,0,1)||!Range(cylinder,0,1)||!Range(acceleration,-200,200)||!Range(oppSpeed,0,9.3)||
                !Range(direction,-1,1)||!Range(ticks,0,int.MaxValue)||!Range(pantoA,0,PantographTicks)||!Range(pantoB,0,PantographTicks)||overspeed<0||overspeed>ticks||overruns<0||overruns>ticks||
                contactA&&(!raiseA||pantoA!=PantographTicks)||contactB&&(!raiseB||pantoB!=PantographTicks)||
                !opposingStarted&&(oppSpeed!=0||oppArc!=MeetPlan.Arc(OpposingStart))||
                oppArc<=MeetPlan.Arc(OpposingEnd)&&oppSpeed!=0)
                return false;
            if(Serving&&(speed!=0||power!=0||Math.Abs(position-Target)>StopTolerance)||
                !Serving&&!DoorsLocked||emergency&&power!=0||failed&&!Finished||
                Finished&&(speed!=0||power!=0)||!failed&&Finished&&(stop!=Stops.Length-1||Math.Abs(position-Target)>StopTolerance)||
                phase==FleetPhase35.Start&&(Freight||stop!=0)||phase==FleetPhase35.Running&&stop==0||
                phase==FleetPhase35.Stop&&(stop<1||stop>=Stops.Length-1)||phase==FleetPhase35.Final&&stop!=Stops.Length-1)
                return false;
            if(Observer39&&emergency)return false;
            if(Freight&&Return39){
                if(!DoorsLocked||doorTick!=0||dwell!=0||cargoAction||loaded||cargoHandled||stop!=Stops.Length-1||Serving)return false;
            }else if(Freight)
            {
                if(!DoorsLocked||doorTick!=0||dwell<0||dwell>CargoTicks||stop==0||
                    stop==1&&cargoHandled||stop==2&&!cargoHandled||
                    phase==FleetPhase35.Running&&(cargoAction||dwell!=0||loaded!=(stop==2))||
                    phase==FleetPhase35.Stop&&(loaded||!cargoAction&&dwell!=0||dwell>=CargoTicks)||
                    phase==FleetPhase35.Final&&(!loaded||!cargoAction&&dwell!=0||dwell>=CargoTicks)||
                    !failed&&Finished&&(loaded||!cargoHandled||!cargoAction||dwell!=CargoTicks))
                    return false;
            }
            else
            {
                if(loaded||cargoHandled||cargoAction||raiseB||pantoB!=0||contactB||dwell<0||dwell>BoardTicks||
                    doors==FleetDoor35.Opening&&(doorTick<0||doorTick>=OpenTicks||dwell!=0)||
                    doors==FleetDoor35.Closing&&(doorTick<0||doorTick>=CloseTicks||dwell!=BoardTicks)||
                    phase==FleetPhase35.Running&&dwell!=0||!failed&&Finished&&dwell!=BoardTicks||
                    Serving&&DoorsLocked&&dwell!=0||
                    (doors==FleetDoor35.Locked||doors==FleetDoor35.Open)&&doorTick!=0)return false;
            }
            return true;
        }
        internal static bool Restore(byte[] payload,FleetJourney35 expected,out FleetDrive35 drive, Consist41 unit=null)
        {
            drive=null;
            try {
                using(var r=new BinaryReader(new MemoryStream(payload,false)))
                {
                    var k=(FleetJourney35)r.ReadByte();if(k!=expected)return false;
                    var x=new FleetDrive35(k){phase=(FleetPhase35)r.ReadByte(),doors=(FleetDoor35)r.ReadByte(),
                        position=r.ReadDouble(),speed=r.ReadDouble(),energy=r.ReadDouble(),oppArc=r.ReadDouble(),
                        power=r.ReadSingle(),brake=r.ReadSingle(),air=r.ReadSingle(),cylinder=r.ReadSingle(),acceleration=r.ReadSingle(),oppSpeed=r.ReadSingle(),
                        direction=r.ReadInt32(),ticks=r.ReadInt32(),stop=r.ReadInt32(),doorTick=r.ReadInt32(),dwell=r.ReadInt32(),pantoA=r.ReadInt32(),pantoB=r.ReadInt32(),overspeed=r.ReadInt32(),overruns=r.ReadInt32(),
                        emergency=r.ReadBoolean(),loaded=r.ReadBoolean(),cargoHandled=r.ReadBoolean(),cargoAction=r.ReadBoolean(),raiseA=r.ReadBoolean(),raiseB=r.ReadBoolean(),contactA=r.ReadBoolean(),contactB=r.ReadBoolean(),opposingStarted=r.ReadBoolean(),failed=r.ReadBoolean(),overshot=r.ReadBoolean()};
                    x.Formation=unit;
                    long tail=r.BaseStream.Length-r.BaseStream.Position;
                    bool traffic=tail>=CorridorTraffic56.PacketSize&&payload[payload.Length-1]==CorridorTraffic56.PacketTag;
                    if(traffic)tail-=CorridorTraffic56.PacketSize;
                    bool duty=tail==3||tail==7||tail==17||tail==Crossing38.Bytes+4||tail==Crossing38.Bytes+8||tail==Crossing38.Bytes+18;
                    if(duty)tail-=3;bool cross=tail>=Crossing38.Bytes+1;if(cross)tail-=Crossing38.Bytes+1;
                    if(tail==14&&k==FleetJourney35.Freight){
                        x.shuntAt37=r.ReadInt32();if(x.shuntAt37< -1||x.shuntAt37>x.ticks||r.ReadByte()!=38)return false;
                        x.aux38=r.ReadSingle();x.auxCylinder38=r.ReadSingle();x.rearDuty38=r.ReadBoolean();
                        if(!Range(x.aux38,0,1)||!Range(x.auxCylinder38,0,1))return false;
                    }else if(tail==4){x.shuntAt37=r.ReadInt32();if(x.shuntAt37<0||x.shuntAt37>x.ticks)return false;}
                    bool previousRoad=false;if(cross){byte tag=r.ReadByte();previousRoad=tag==92;if(!previousRoad&&tag!=93)return false;x.CrossingState38=Crossing38.Read(r);if(!x.CrossingState38.Started)return false;}
                    if(duty){
                        if(r.ReadByte()!=0x39||r.ReadByte()!=1)return false;
                        byte f=r.ReadByte();
                        if(f<1||(!x.Ed&&f>3))return false;
                        x.edValve=((f>>3)&7)-1;
                        if(x.edValve>5||(x.edValve>=0&&(x.emergency||(f&2)!=0)))return false;
                        x.EdBreaker=(f&64)==0;x.EdEpt=(f&128)==0;
                        x.Return39=(f&1)!=0;x.Observer39=(f&2)!=0;x.EdRearCab=(f&4)!=0;
                    }
                    if(traffic){
                        x.CorridorTraffic=CorridorTraffic56.Create(x.Return39);
                        if(!x.CorridorTraffic.Read(r)||r.ReadByte()!=CorridorTraffic56.PacketTag||x.CorridorTraffic.Tick>x.ticks)return false;
                    }
                    if(r.BaseStream.Position!=r.BaseStream.Length||!x.Valid())return false;
                    // Reject all noncanonical encodings, including bool bytes >1.
                    var exact=x.Capture();if(exact.Length!=payload.Length)return false;
                    if(previousRoad)exact[exact.Length-Crossing38.Bytes-1-(duty?3:0)-(traffic?CorridorTraffic56.PacketSize:0)]=92;for(int i=0;i<exact.Length;i++)if(exact[i]!=payload[i])return false;
                    if(previousRoad){x.RoadInputs38(out bool wants,out bool inside);x.CrossingState38.UpgradeR2(wants||inside);}
                    drive=x;return true;
                }
            }catch(ArgumentException){return false;}catch(IOException){return false;}
        }
    }
}
