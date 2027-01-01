using System;
namespace RailSim {
    // Chainage increases towards the buffers. All seven vehicles are on
    // the east coupler, even on the westbound train (not a stock reverse run).
    internal enum YardStep77 { Tanks, PipeTanks, Coal, PipeCoal, Charge, Apply, Filling,
        Release, Draining, Secure, Separate, Park, Collect, PipeLead, Clearance, Line }
    internal enum YardCmd77 { West, Stop, East, Speed, First, Second, Permit, Work, Camera }
    internal sealed class Freight77 {
        internal readonly string Number;
        internal readonly char Code;
        internal readonly string Load;
        internal readonly float Mass,Length;
        internal bool Hose;
        internal Freight77(string number,char code,bool coupled){
            Number=number;Code=code;Hose=coupled;
            Load=code=='T'?"Мазут":"Уголь";
            Length=FleetProfile36.CarPitch(code);
            Mass=code=='T'?FleetProfile36.TankMass:FleetProfile36.GondolaTare+FleetProfile36.CoalPerCar;
        }
    }
    internal sealed class FirYard77 {
        internal const int First=9518, Second=9678, Siding=9838;
        internal const float Stand=9340, ParkCentre=9910, ParkTolerance=18;
        const float TanksAt=9902, CoalAt=9978;
        internal const float Buffer=10113.7f;
        const float Creep=.5f, Dt=FleetDrive35.StepSeconds;
        readonly FleetDrive35 r;
        // One object per vehicle for the entire job, including the run to Kamenka.
        internal readonly Freight77[] Cars={
            new Freight77("74231010",'T',false),new Freight77("74231028",'T',true),new Freight77("74231036",'T',true),
            new Freight77("60184207",'C',false),new Freight77("60184215",'C',true),new Freight77("60184223",'C',true),
            new Freight77("60184231",'C',true)
        };
        readonly float[] offsets=new float[7];
        internal readonly float CargoMass,FirstLength,TotalLength;
        internal int Hooks {get;private set;}
        internal YardStep77 Stage {get;private set;}
        internal bool Line=>Stage==YardStep77.Line;
        internal bool FirstSet {get;private set;}
        internal bool Third {get;private set;}
        internal bool Permit {get;private set;}
        internal int Road=>!FirstSet?1:Third?3:2;
        internal int Camera,CameraVersion;
        internal int Couplings {get;private set;}
        internal int Warnings {get;private set;}
        internal int Tests {get;private set;}
        internal bool Secured {get;private set;}
        internal bool HandedOver {get;private set;}
        internal float ParkedAt {get;private set;}
        internal float TieDown {get;private set;}
        internal float IncomingSpeed {get;private set;}
        internal int Move {get;private set;}
        internal int Notch {get;private set;}=2;
        internal float Selected=>Notch==0?1.8f:Notch==1?8:15;
        internal float Attached=>Hooks==0?0:Hooks==3?FirstLength:TotalLength;
        internal float Tip=>r.Position+r.LeadLength*.5f+Attached;
        internal float WestEnd=>r.Position-r.LeadLength*.5f;
        internal float WestLimit=>HandedOver?9210:Stand+Consist41.Length10*.5f+5;
        internal bool LockA=>Line||!r.Stopped||Tip>First-6;
        internal bool LockB=>Line||!r.Stopped||Tip>Second-6;
        internal bool Drive=>Stage==YardStep77.Tanks||Stage==YardStep77.Coal||
            Stage==YardStep77.Park||Stage==YardStep77.Collect;
        internal bool BrakeTest=>Stage>=YardStep77.Charge&&Stage<=YardStep77.Draining;
        internal bool Parked=>Stage==YardStep77.Park&&Road==2&&Math.Abs(ParkCentre-r.Position)<=ParkTolerance;
        internal bool Continuous {
            get {
                if(Hooks==0)return false;
                for(int i=0;i<Hooks;i++)if(!Cars[i].Hose)return false;
                return true;
            }
        }
        internal float Obstacle {
            get {
                if(Road==1)return First-7;
                if(Road==2){
                    if(HandedOver)return ParkedAt-FleetDrive35.TemLength*.5f;
                    if(Hooks==0&&Stage==YardStep77.Tanks)return TanksAt;
                }
                if(Road==3){
                    if(Secured&&Hooks==0)return TieDown;
                    if(Hooks<7)return CoalAt;
                }
                return Buffer-2;
            }
        }
        internal float Gap=>Obstacle-Tip;
        internal float Clearance=>Second-7-Tip;
        internal bool TargetRoad=>Stage==YardStep77.Tanks?Road==2:
            (Stage==YardStep77.Coal||Stage==YardStep77.Collect)&&Road==3;
        internal bool Ready=>TargetRoad&&Permit&&r.Stopped&&Move==0&&r.Brake>=.99f&&
            Gap>=-.003f&&Gap<=.14f&&approach==1&&IncomingSpeed>0&&IncomingSpeed<=.556f;
        internal string LastError {get;private set;}="";
        internal string Alert=>notice>0?LastError:"";
        internal float Charge {get;private set;}
        internal int Order {get;private set;}
        int notice,approach,testTicks;
        internal FirYard77(FleetDrive35 run){
            r=run;
            for(int i=0;i<Cars.Length;i++){
                offsets[i]=TotalLength+Cars[i].Length*.5f;
                TotalLength+=Cars[i].Length;CargoMass+=Cars[i].Mass;
                if(i==2)FirstLength=TotalLength;
            }
        }
        // Exactly the same cubic as Throat70 on the two existing turnouts.
        static float Curve(float d){
            float t=Math.Max(0,Math.Min(1,d/160));
            return -5.30f*t*t*(3-2*t);
        }
        internal static float Side(float s,int road)=>road<=1?0:Curve(s-First)+(road==3?Curve(s-Second):0);
        internal static float Wire(int s,int road)=>Side(s,road)+(s%100==0?.21f:-.21f);
        // This whole yard is on the level tangent east of Olkhovo. Project
        // the real 50 m catenary chord into the local bogie baseline.
        internal static PantographGeometry35.ContactSample Shoe(int road,float pivot,float strip,float travel){
            float x1=Side(pivot-3.788f,road),x2=Side(pivot+3.788f,road);
            float slope=(x2-x1)/7.576f;
            float cos=1/(float)Math.Sqrt(1+slope*slope),sin=slope*cos;
            int span=(int)Math.Floor((pivot+strip)/50)*50;
            for(int s=span-50;s<=span+50;s+=50){
                float dx=Wire(s,road)-(x1+x2)*.5f,dz=s-pivot;
                float drift=Wire(s+50,road)-Wire(s,road);
                float t=(strip-dz*cos-dx*sin)/(50*cos+drift*sin);
                if(t<-.0002f||t>1.0002f)continue;
                return new PantographGeometry35.ContactSample((dx+t*drift)*cos-(dz+t*50)*sin,
                    6.089f,PantographGeometry35.Gap(travel),s<=10050);
            }
            return new PantographGeometry35.ContactSample(0,0,1,false);
        }
        // M1/M2 govern eastbound entries; M3 and M4 release stationary
        // groups westwards off II/III. Occupation closes a passed head.
        internal bool White(int head){
            if(!Drive||!Permit||Road==1)return false;
            switch(head){
                case 0:return Tip<9508&&Move>=0;
                case 1:return Tip<9663&&Move>=0;
                case 2:return WestEnd>9856&&Road==2&&Move<=0;
                case 3:return WestEnd>9856&&Road==3&&Move<=0;
                default:return false;
            }
        }
        internal int VehicleRoad(int i)=>i<Hooks?Road:Secured||i>=3?3:2;
        internal float Centre(int i,float loco){
            if(i<Hooks)return loco+r.LeadLength*.5f+offsets[i]+(Line?r.Stretch76(i):0);
            return (Secured?TieDown:i<3?TanksAt:CoalAt-FirstLength)+offsets[i];
        }
        internal string Formation(char engine){
            var code=new char[Hooks+1];code[0]=engine;
            for(int i=0;i<Hooks;i++)code[i+1]=Cars[i].Code;
            return new string(code);
        }
        bool Refuse(string reason){LastError=reason;notice=165;Warnings++;return false;}
        void Go(YardStep77 next,string line){
            Stage=next;Permit=false;Move=approach=notice=testTicks=0;
            if(Drive)Notch=2;
            Order++;r.Radio76(line,8);
        }
        internal bool Command(YardCmd77 cmd){
            if(Line||r.Finished)return false;
            notice=0;
            if(cmd==YardCmd77.Camera){Camera=(Camera+1)%3;CameraVersion++;return true;}
            if(cmd==YardCmd77.Stop){Move=0;return true;}
            if(cmd==YardCmd77.Speed){
                Notch=(Notch+1)%3;return true;
            }
            if(cmd==YardCmd77.East||cmd==YardCmd77.West){
                int sign=cmd==YardCmd77.East?1:-1;
                if(!Drive)return Refuse("Сначала выполните операцию с составом.");
                if(r.Diesel&&!r.EngineRunning)return Refuse("Нет тяги: двигатель ТЭМ остановлен.");
                if(Hooks>0&&!Continuous)return Refuse("Разрыв магистрали. Проверьте рукава.");
                if(!Permit)return Refuse("Нет разрешения. Проверьте стрелки и вызовите ДСП.");
                if(!r.Stopped&&Math.Sign(r.Speed)!=sign||Move!=0&&Move!=sign)
                    return Refuse("Сначала нажмите «Стоп» и дождитесь остановки.");
                if(sign<0&&WestEnd-WestLimit<.08f)return Refuse("Граница манёвров. Двигайтесь к упорам.");
                if(sign>0&&Gap<.08f)return Refuse(TargetRoad?"У сцепки. Снимите тягу.":"Упор или занятый путь. Назад за стрелку.");
                if(sign>0&&Gap<4&&Notch!=0)return Refuse("Для сближения выберите 1,8 км/ч.");
                if(HandedOver&&!(r.ContactA||r.ContactB))return Refuse("Ждите контакта ВЛ10 с проводом.");
                Move=sign;return true;
            }
            if(!r.Stopped||Move!=0)return Refuse("Операция только после полной остановки.");
            if(cmd==YardCmd77.First||cmd==YardCmd77.Second){
                if(!Drive)return Refuse("Маршрут закреплён на время работ.");
                bool a=cmd==YardCmd77.First;
                if(a?LockA:LockB)return Refuse(a?"Стрелка 1 занята составом.":"Стрелка 2 занята. Вытяните весь состав за неё.");
                if(a)FirstSet=!FirstSet;else Third=!Third;
                Permit=false;approach=0;Order++;
                r.Radio76("ДСП • Стрелка переведена. Запросите разрешение.");
                return true;
            }
            if(cmd==YardCmd77.Permit){
                if(!Drive)return Refuse("Выполните операцию с составом.");
                if(Road==1)return Refuse("I путь оставляем пассажирским. Переведите №1.");
                if(HandedOver&&Road==2)return Refuse("На II стоит ТЭМ. Приём ВЛ10 только на III.");
                if(Permit)return Refuse("Маршрут уже открыт.");
                Permit=true;Order++;
                r.Radio76(LockB&&((Stage==YardStep77.Coal&&!Third)||(Stage==YardStep77.Park&&Third))?
                    "ДСП • Вытягивайте весь состав за стрелку №2.":Road==2?"ДСП • На II разрешаю, к вагонам тихо.":"ДСП • На III разрешаю, под контролем сцепщика.");
                return true;
            }
            if(cmd!=YardCmd77.Work)return false;
            switch(Stage){
                case YardStep77.Tanks:case YardStep77.Coal:case YardStep77.Collect:
                    if(!TargetRoad)return Refuse("Другая колея. Выйдите за №2 и смените путь.");
                    if(!Ready)return Refuse("Подход к автосцепке ≤ 2 км/ч, зазор ≤ 14 см. Остановитесь.");
                    // Take up at most 14 cm of free travel at the actual joint.
                    r.SetDatum77(r.Position+Gap);
                    Hooks=Stage==YardStep77.Tanks?3:7;Couplings++;
                    r.Bind77();
                    Go(HandedOver?YardStep77.PipeLead:Hooks==3?YardStep77.PipeTanks:YardStep77.PipeCoal,
                        "Составитель • Замки сцепились. Теперь соедините рукава.");
                    return true;
                case YardStep77.PipeTanks:
                    Cars[0].Hose=true;
                    Go(YardStep77.Coal,"ДСП • Вытяните три цистерны за №2, затем на III.");
                    return true;
                case YardStep77.PipeCoal:case YardStep77.PipeLead:
                    Cars[HandedOver?0:3].Hose=true;Charge=0;
                    Go(YardStep77.Charge,"Составитель • Рукава соединены, заряжаю магистраль.");
                    return true;
                case YardStep77.Apply:
                    if(!Continuous||Charge<.98f)return Refuse("Проверьте рукава и зарядку.");
                    Go(YardStep77.Filling,"Машинист • Даю ступень. Проверьте хвост.");
                    return true;
                case YardStep77.Release:
                    if(!Continuous||r.Line76.TailBrake<.57f)return Refuse("Хвостовой цилиндр не наполнен.");
                    Go(YardStep77.Draining,"Машинист • Отпуск. Контроль хвоста.");
                    return true;
                case YardStep77.Secure:
                    if(!Continuous||Road!=3||Tests!=1||WestEnd<Siding+10)return Refuse("Проверьте место стоянки и магистраль.");
                    TieDown=r.Position+r.LeadLength*.5f;Secured=true;
                    Go(YardStep77.Separate,"Составитель • Башмаки установлены, краны перекрыты.");
                    return true;
                case YardStep77.Separate:
                    if(!Secured||Tests!=1||!Continuous)return false;
                    Cars[0].Hose=false;Hooks=0;r.Bind77();
                    Go(YardStep77.Park,"ДСП • Отводите ТЭМ за №2 и ставьте на II.");
                    return true;
                case YardStep77.Park:
                    if(!Parked)return Refuse("ТЭМ должен стоять в пределах метки на II пути.");
                    ParkedAt=r.Position;HandedOver=true;FirstSet=Third=false;
                    r.ChangeEngine77(Stand);Camera=0;CameraVersion++;
                    Go(YardStep77.Collect,"ДСП • Принимайте ВЛ10. За своей группой на III.");
                    return true;
                case YardStep77.Clearance:
                    if(!Continuous||Tests!=2||!Secured||!HandedOver||Road!=3||Hooks!=Cars.Length)
                        return Refuse("Нет допуска: проверьте сцепки и тормоза.");
                    if(!r.ContactA&&!r.ContactB)return Refuse("На ВЛ10 нет питания.");
                    Secured=false;
                    Go(YardStep77.Line,"ДСП • Башмаки сняты, с III на Каменку. Кабина II.");
                    r.Leave77();return true;
                default:return Refuse("Дождитесь изменения давления в хвосте.");
            }
        }
        internal float TestDemand=>Stage==YardStep77.Filling||Stage==YardStep77.Release?.6f:BrakeTest?0:1;
        internal void Tick(){
            if(notice>0)notice--;
            testTicks++;
            if(!Continuous&&BrakeTest)return;
            if(Stage==YardStep77.Charge){
                Charge=Math.Min(1,Charge+Dt/6);
                if(Charge>=1&&r.Line76.TailBrake<.015f)Go(YardStep77.Apply,"Составитель • Зарядка завершена. Дайте ступень.");
            }else if(Stage==YardStep77.Filling&&testTicks>=70&&r.Line76.TailBrake>.58f)
                Go(YardStep77.Release,"Составитель • Хвост заторможен. Давайте отпуск.");
            else if(Stage==YardStep77.Draining&&testTicks>=70&&r.Line76.TailBrake<.015f){
                Tests++;
                Go(HandedOver?YardStep77.Clearance:YardStep77.Secure,
                    "Составитель • Отпуск подтверждён. Проба пройдена.");
            }
        }
        internal float Limit(float velocity){
            if(Move==0||!Permit||!Drive)return 0;
            if(HandedOver&&!r.ContactA&&!r.ContactB||r.Diesel&&!r.EngineRunning||Hooks>0&&!Continuous){
                Move=0;return 0;
            }
            float left=Move>0?Gap:WestEnd-WestLimit;
            float v=Math.Abs(velocity);
            if(left<.08f){Move=0;return 0;}
            // Anti-impact trip. A fast approach cannot complete a coupling.
            if(Move>0&&Notch!=0&&left<=3+v*v/1.36f){
                Move=0;approach=0;Notch=0;Refuse("Защита: близко к вагонам. Дотяните на 1,8 км/ч.");
                return 0;
            }
            float limit=Selected/3.6f;
            if(Move<0)limit=Math.Min(limit,(float)Math.Sqrt(1.22f*Math.Max(0,left-.24f)));
            if(Move>0&&v>.556f&&left<1+v*v/1.36f){Move=0;approach=0;return 0;}
            if(limit<.025f){Move=0;return 0;}
            return limit*Move;
        }
        internal void Moved(float dx,float speed){
            if(dx==0)return;
            approach=Math.Sign(dx);
            IncomingSpeed=Math.Abs(speed);
        }
        internal void Hold(){Move=0;}
    }
}
