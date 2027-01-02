using System;
namespace RailSim {
    // Additional dispatcher for the forest section. A single 126 m freight fits
    // between the two 180 m turnouts; the player's main remains continuous.
    // No independent random clocks are read while the simulation is running.
    internal sealed class Dispatch76 {
        internal const int EastEntry=8480,WestEntry=9140;
        internal const float Length=FleetProfile36.FreightLead+11.81f*2+14.783f+13.92f*2+14.54f;
        internal enum Stage { Scheduled, Inbound, Secured, Outbound, Away }
        internal Stage State {get;private set;}
        internal readonly int Direction;
        internal readonly bool Parallel;
        internal readonly int Delay;
        internal float Head {get;private set;}
        internal float Previous {get;private set;}
        internal float Tail=>Head-Direction*Length;
        internal float Speed {get;private set;}
        internal int WaitTicks {get;private set;}
        internal bool AtPocket=>State>=Stage.Secured;
        internal bool Reserved=>State!=Stage.Away;
        internal bool DepartureRoad {get;private set;}
        internal bool Visible=>State!=Stage.Scheduled&&Reserved;
        internal bool Hold=>!AtPocket&&!Parallel;
        internal int Entry=>Direction==1?WestEntry:EastEntry;
        // In the parallel variant the eastbound may occupy platform I but must
        // not cross its departure head until the other train is clear on II.
        internal int Limit=>Parallel?ForestSignals72.OakEast:Entry;
        double position;
        int timer;
        internal Dispatch76(bool returning,int slot){
            Direction=returning?1:-1;
            Parallel=!returning&&(slot&1)!=0;
            Delay=(slot&1)!=0?6:27;
            position=Head=Previous=returning?7660:9910;
        }
        internal static float Lateral(float s){
            float t=Math.Max(0,Math.Min(1,Math.Min(s-8520,9100-s)/180));
            return -5.3f*t*t*(3-2*t);
        }
        internal float Gap(float front,float tail,int sign){
            if(sign==-Direction&&!AtPocket)
                return Math.Max(0,Direction<0?Limit-front:tail-Limit);
            // Do not back into a released throat while the freight is departing.
            if(sign==Direction&&DepartureRoad)
                return Math.Max(0,Direction<0?tail-8700:8920-front);
            return float.PositiveInfinity;
        }
        internal void Step(FleetDrive35 r){
            Previous=Head;
            if(State==Stage.Away)return;
            if(State==Stage.Scheduled){
                if(r.Position<7450)return;
                State=Stage.Inbound;
                timer=Delay*50;
                r.Radio76(Parallel?"ДНЦ • Вам первый. Встречный на второй.":"ДНЦ • Встречный задержан. Ждите входного.",11);
            }
            if(State==Stage.Inbound&&!Parallel&&Gap(r.Front,r.Tail,-Direction)<25&&r.Stopped)WaitTicks++;
            if(timer>0){timer--;return;}
            if(State==Stage.Secured){
                // Prove the player's last axle clear; light the actual departure
                // signal and lock the route before the crew starts moving.
                if(!DepartureRoad){
                    if(Direction<0?r.Tail<8710:r.Front>8910)return;
                    DepartureRoad=true;timer=75;return;
                }
                State=Stage.Outbound;
                r.Radio76("ДСП • Встречный со второго отправлен.",7);
            }
            float target=Direction>0?8877:8743;
            double gap=(target-position)*Direction;
            const float dt=FleetDrive35.StepSeconds;
            float max=Head>=8320&&Head<=9300?10.2f:17f;
            float want=State==Stage.Inbound?Math.Min(max,(float)Math.Sqrt(Math.Max(0,.85*gap))):max;
            float next=Speed+Math.Min(.44f*dt,Math.Max(-.57f*dt,want-Speed));
            double advance=(Speed+next)*.5*dt;
            if(State==Stage.Inbound&&advance>=gap){
                Speed=0;position=Head=target;
                State=Stage.Secured;timer=150;
                r.Radio76("ДСП • II путь занят. Вам открыт первый.",11);
                return;
            }
            position+=Direction*advance;Head=(float)position;Speed=next;
            if(State==Stage.Outbound&&(Direction<0?Head<7050:Head>10074)){
                // Eastbound freight ends at the terminal. It is no longer
                // visible or conflicting when the player is a kilometre away.
                State=Stage.Away;Speed=0;DepartureRoad=false;
            }
        }
    }
    public sealed partial class FleetDrive35 {
        internal Dispatch76 Dispatch {get;private set;}
        internal int Roster76 {get;private set;}
        internal int Calls76 {get;private set;}
        int radioEnds76;
        string last76="";
        internal string RadioLine76=>ticks<radioEnds76?last76:"";
        internal string LastRadio76=>last76;
        internal void Radio76(string line,int seconds=8){
            last76=line;radioEnds76=ticks+seconds*50;Calls76++;
        }
        internal void Schedule76(int roster){
            if(ticks!=0||!Network)return;
            if(Dispatch!=null&&Roster76==(roster&7))return;
            Roster76=roster&7;
            Reassigned76=false;
            if(ExtensionStops==2&&Origin45<=4)Dispatch=new Dispatch76(Return39,Roster76);
            if(!Diverging)Radio76(Yard45?"ДНЦ • Берёзовая Роща, путь I.":"ДНЦ • Берёзовая Роща, путь II.");
            else if(Dispatch!=null)Radio76("ДНЦ • Скрещение по Ольхово, путь I.");
        }
        internal bool Reassigned76 {get;private set;}
        bool announced76;
        void DispatchStep76(){
            Dispatch?.Step(this);
            if(Return39||Diverging||PassengerService||announced76||Front<5250||Front>=Junction45.Yard-400)return;
            if(CorridorTraffic56.JunctionReserved(CorridorTraffic))return;
            // Optional late yard reservation. The points are still hundreds
            // of metres ahead on common track. Never move them under a train.
            announced76=true;
            Reassigned76=(Roster76&4)!=0;
            Radio76(Reassigned76?"ДНЦ • Первый под манёвры. Приём на второй, Роща.":
                Yard45?"ДСП Рощи • Приём на первый.":"ДСП Рощи • Маршрут на второй готов.",12);
        }
        internal float TrafficGap76(int sign){
            float gap=CorridorTraffic==null?float.PositiveInfinity:CorridorTraffic56.Limit(CorridorTraffic,Tail,Front,sign);
            if(KamenkaSignals80.Active(this))gap=Math.Min(gap,KamenkaSignals80.Gap(this,sign));
            if(ExtendedLine)gap=Math.Min(gap,ForestSignals72.DepartureGap(this,sign));
            // The TEM's short nose reaches the scenario boundary a few
            // metres before the departure mast. Stop before both limits.
            if(ExtensionStops==1&&sign>0)gap=Math.Min(gap,Math.Max(0,LineEnd+26-Position));
            if(Yard77!=null&&sign>0)gap=Math.Min(gap,Math.Max(0,FirYard77.Buffer-2-Front));
            return Dispatch==null?gap:Math.Min(gap,Dispatch.Gap(Front,Tail,sign));
        }
    }
}
