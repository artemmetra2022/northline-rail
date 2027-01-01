using System;
namespace RailSim {
    internal enum SortCmd78 { Pull,Push,Stop,Work,Clock,View }
    internal sealed class SortCar78 {
        internal readonly int Serial;
        internal readonly char Code;
        internal readonly float Length,Mass;
        internal int Lane;
        internal float Arc;
        internal bool Pipe=true;
        internal SortCar78(int index,char code,float at){
            Serial=78001+index;Code=code;Length=FleetProfile36.CarPitch(code);
            Mass=code=='C'?FleetProfile36.GondolaTare+FleetProfile36.CoalPerCar:FleetProfile36.FixedMass(code);
            Lane=2;Arc=at;
        }
    }
    internal sealed class SortDuty78 {
        // The fixed waybill specifies destinations, never car positions.
        static readonly int[] plan={2,8,6,4,8,13,6,13,13,4,12,0};
        static readonly string[] cargo={"принять шесть вагонов","оставить крытые","оставить полувагоны","оставить цистерны",
            "забрать крытые","поставить крытые","забрать полувагоны","сцепить с крытыми","закрепить четыре вагона",
            "забрать цистерны","закрепить цистерны","освободить горловину"};
        internal readonly SortCar78[] Cars=new SortCar78[6];
        readonly SortCar78[] hook=new SortCar78[6];
        readonly FleetDrive35 r;
        internal float Elapsed=>r.Elapsed;
        internal int Lane{get;private set;}=2;
        internal int Stage{get;private set;}
        internal int Count{get;private set;}
        internal int Travel{get;private set;}
        internal int Camera,Clock=1;
        internal float Attached{get;private set;}
        internal int Rejects{get;private set;}
        internal bool Permit{get;private set;}
        internal bool Withdraw{get;private set;}
        internal float SpeedIn{get;private set;}
        internal int Need=>plan[Stage];
        internal string Task=>cargo[Stage];
        internal bool Pick=>Stage==0||Stage==4||Stage==6||Stage==7||Stage==9;
        internal bool AtMark=>Permit&&!Withdraw&&r.Stopped&&Travel==0&&Ahead>=-.003f&&Ahead<=.14f&&lastDir==1&&SpeedIn>0&&SpeedIn<=.556f;
        internal bool Ready=>Stage==11&&Free&&r.Stopped&&Travel==0;
        internal float Datum=>SortPlan78.Arc(Lane,r.Position);
        internal float Tip=>Datum+FleetDrive35.TemLength*.5f+Attached;
        internal float Clear=>SortPlan78.Arc(Lane,SortPlan78.Toe-6)-Tip;
        internal bool Free=>Clear>=0;
        internal bool Locked=>!Free||!r.Stopped||Travel!=0;
        internal bool Green=>Permit&&Travel>0&&Tip<SortPlan78.Arc(Lane,SortPlan78.Toe-4);
        internal float Ahead=>StopArc()-Tip;
        internal bool Back=>Stage==11||Lane!=Need&&!Free;
        internal string Issue=>flash>0?error:"";
        int flash,lastDir;
        string error="";
        internal SortDuty78(FleetDrive35 driver){
            r=driver;
            float x=SortPlan78.Arc(2,SortPlan78.Berth);
            for(int i=0;i<Cars.Length;i++){
                var c=Cars[i]=new SortCar78(i,"TTCCBB"[i],x);x+=c.Length;
            }
            Cars[0].Pipe=false;
        }
        internal int Held(int lane){
            int n=0;
            foreach(var c in Cars)if(c.Lane==lane)n++;
            return n;
        }
        internal bool Reserved(int lane)=>SortPlan78.Static(lane)||lane==10;
        internal int Track(int i)=>Cars[i].Lane==0?Lane:Cars[i].Lane;
        internal float Centre(int i,float origin){
            var c=Cars[i];
            return (c.Lane==0?origin:c.Arc)+c.Length*.5f+(c.Lane==0?c.Arc:0);
        }
        float StopArc(){
            float x=SortPlan78.Arc(Lane,SortPlan78.Berth);
            if(Stage==8)return x;
            float first=float.MaxValue;
            foreach(var c in Cars)if(c.Lane==Lane)first=Math.Min(first,c.Arc);
            if(first<float.MaxValue)return first;
            return x;
        }
        bool Reject(string why){error=why;flash=Clock*150;Rejects++;return false;}
        internal bool Select(int lane){
            if(r.Finished)return false;
            flash=0;
            if(Locked)return Reject("Сначала вытяните хвост за М1 и полностью остановитесь.");
            if(lane<1||lane>14)return Reject("Главный ход оставляем поездам.");
            if(Reserved(lane))return Reject(lane==10?"С7 занят восточной бригадой.":"Занят отстоем. Выберите путь из задания.");
            if(Held(lane)>0&&Need!=lane)return Reject("На этом пути стоят вагоны другой группы.");
            Lane=lane;Permit=false;lastDir=0;
            return true;
        }
        internal bool Command(SortCmd78 c){
            if(r.Finished)return false;
            flash=0;
            if(c==SortCmd78.View){Camera=(Camera+1)%3;return true;}
            if(c==SortCmd78.Clock){Clock=Clock==1?3:Clock==3?6:1;return true;}
            if(c==SortCmd78.Stop){if(Travel!=0&&(Ahead>.16f||Withdraw))Permit=false;Travel=0;return true;}
            if(!r.Stopped||Travel!=0)return Reject("Дождитесь остановки. Для досрочной остановки нажмите «Стоп».");
            if(c==SortCmd78.Pull||c==SortCmd78.Push){
                bool back=c==SortCmd78.Pull;
                if(Stage==8)return Reject("Сначала закрепите четыре вагона на О2.");
                if(back&&r.Position<=SortPlan78.Leads+.20f)return Reject("Вы уже на вытяжке. Выберите путь.");
                if(!back){
                    if(Lane!=Need||Stage==11)return Reject("Маршрут не соответствует ведомости. Сверьте номер пути.");
                    if(Reserved(Lane)||Stage==8)return Reject("Путь занят. Выполните работу с группой.");
                    if(Pick&&Held(Lane)==0||!Pick&&Held(Lane)>0)return Reject("Не совпадает занятость пути.");
                    if(Ahead<.06f)return Reject("На месте. Выполните работу с группой.");
                }
                Permit=true;Withdraw=back;Travel=back?-1:1;lastDir=0;
                return true;
            }
            if(c!=SortCmd78.Work)return false;
            if(Stage==11){
                if(!Ready||Count!=0||Held(12)!=2||Held(13)!=4)return Reject("Выведите ТЭМ на вытяжку.");
                return r.End78();
            }
            if(Need!=Lane)return Reject("Нет разрешения на этом пути.");
            if(Stage==8){
                if(Count!=4||Math.Abs(Ahead)>.14f)return Reject("Проверьте объединённую группу у метки.");
                Drop(4);
            }else{
                if(!AtMark||r.Brake<.99f)
                    return Reject("Подайте к метке. Работа только после сближения и остановки.");
                if(Pick){
                    int taking=Held(Lane);
                    if(taking!=(Stage==0?6:2)||Count+taking>6)return Reject("Неверная группа.");
                    // Real free travel is taken up at the coupler, not by moving parked cars.
                    r.SetDatum77(SortPlan78.Chain(Lane,Datum+Ahead));
                    for(int i=0;i<taking;i++){
                        SortCar78 first=null;
                        foreach(var q in Cars)if(q.Lane==Lane&&(first==null||q.Arc<first.Arc))first=q;
                        hook[Count++]=first;first.Arc=FleetDrive35.TemLength*.5f+Attached;
                        first.Lane=0;first.Pipe=true;Attached+=first.Length;
                    }
                }else{
                    if(Count<2||Held(Lane)!=0)return Reject("Проверьте занятость.");
                    Drop(2);
                }
            }
            string code="M";for(int j=0;j<Count;j++)code+=hook[j].Code;
            r.Bind78(code);Stage++;Permit=false;lastDir=0;
            return true;
        }
        void Drop(int n){
            int left=Count-n;
            hook[left].Pipe=false;
            for(int i=left;i<Count;i++){
                var c=hook[i];c.Arc+=Datum;c.Lane=Lane;hook[i]=null;
            }
            Count=left;Attached=0;
            for(int j=0;j<Count;j++)Attached+=hook[j].Length;
        }
        internal float Shift(float speed){
            if(flash>0)flash--;
            if(!Permit||Travel==0)return 0;
            float d=Travel>0?Ahead:Datum-SortPlan78.Arc(Lane,SortPlan78.Leads);
            if(d<=.065f){Travel=0;return 0;}
            float v=Math.Min(6.0f,(float)Math.Sqrt(1.10f*Math.Max(0,d-1.5f)));
            if(Travel>0&&d<2)v=.47f;
            if(Travel<0&&d<2)v=.62f;
            return Travel*v;
        }
        internal void Advance(float dx,float prior){
            if(dx==0)return;
            SpeedIn=Math.Abs(prior);lastDir=Math.Sign(dx);
        }
    }
    public sealed partial class FleetDrive35 {
        internal SortDuty78 Sort78 {get;private set;}
        internal static FleetDrive35 Marshall78(){
            var r=FromConsist(new Consist41("M"));r.SetDatum77(SortPlan78.Leads);
            r.power=0;r.brake=r.cylinder=1;r.direction=0;r.Sort78=new SortDuty78(r);
            return r;
        }
        internal void Bind78(string code){Formation=new Consist41(code);}
        internal bool End78(){phase=FleetPhase35.Complete;return true;}
        void Step78(){
            var job=Sort78;
            for(int step=0;step<job.Clock;step++){
                if(ticks<int.MaxValue)ticks++;
                // The desk owns only the western ladder. Main and passing
                // road remain under the regular traffic dispatcher's control.
                CorridorTraffic?.Step();
                double prior=speed;
                float goal=job.Shift(Speed);
                bool effort=Math.Abs(goal)>Math.Abs(speed);
                float rate=effort?Math.Min(.55f,105000/MassKg):.76f;
                speed=Approach(Speed,goal,StepSeconds*rate);
                double dx=.5*(prior+speed)*StepSeconds;
                float local=SortPlan78.Rate(Position,job.Lane),g=SortPlan78.Slope(Position,job.Lane);
                double delta=dx/(local*Math.Sqrt(1+g*g));
                if(dx<0&&position+delta<SortPlan78.Leads||dx>0&&delta>Math.Max(0,job.Ahead-.022f)/(local*Math.Sqrt(1+g*g))){
                    delta=dx<0?SortPlan78.Leads-position:Math.Max(0,job.Ahead-.022f)/(local*Math.Sqrt(1+g*g));
                    speed=0;
                }
                job.Advance((float)delta,(float)(Math.Abs(prior)>Math.Abs(speed)?prior:speed));
                position+=delta;direction=Math.Sign(speed);power=effort?1:goal==0?0:.12f;
                brake=goal==0?1:effort?0:.45f;
                cylinder=Approach(cylinder,brake,StepSeconds*.98f);
                acceleration=(float)((speed-prior)/StepSeconds);
                energy+=Math.Abs(dx)*power*105000/3600000;
            }
        }
    }
}
