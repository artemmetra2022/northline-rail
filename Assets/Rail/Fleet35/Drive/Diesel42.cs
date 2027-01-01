using System;

namespace RailSim
{
    // Game tuning. Positions refer to the centre of the frame, hitch markers at +/-8.45 m.
    public sealed partial class FleetDrive35
    {
        public const float TemLength=16.9f,TemMass=126000f;
        public int FreeStart {get;private set;}=-1;
        public bool FreeTem=>FreeStart>=0;
        public static string StationName(int index)=>passengerNames[index];
        public static FleetDrive35 FreeRide(int station){
            if(station<0||station>=passengerStops.Length)throw new ArgumentOutOfRangeException(nameof(station));
            var r=FromConsist(new Consist41("M"));
            r.FreeStart=station;r.position=passengerStops[station];
            r.direction=station==passengerStops.Length-1?-1:1;
            return r;
        }
        int FreeStation(){
            int i=0;
            while(i<passengerStops.Length-1&&position>passengerStops[i]+StopTolerance)i++;
            if(direction<0&&position<passengerStops[i]-StopTolerance&&i>0)i--;
            return i;
        }
        void FreeStep(){
            if(position>0&&position<CapePlan.End)return;
            position=Math.Max(0,Math.Min(CapePlan.End,position));
            if(position==0&&direction>=0||position==CapePlan.End&&direction<=0)return;
            speed=acceleration=power=0;brake=1;
        }
        public bool Diesel {get;private set;}
        public bool EngineRunning {get;private set;}
        public bool TowVL {get;private set;}
        public float PickupMark=>TowVL?3210:RescuePoint;
        public float LeadLength=>Chs?Consist41.LengthChs:Ermak?Consist41.Length62:VL10?Consist41.Length10:Ed?Ed301.Head:Diesel?TemLength:FleetProfile36.Lead(Freight);
        public float Front=>Position+LeadLength*.5f+
            (Yard77==null?0:Yard77.Attached+(Yard77.Line?Line76.End:0));
        float LeadMass=>Chs?Consist41.MassChs:Ermak?Consist41.Mass62:VL10?Consist41.Mass10:Diesel?TemMass:FleetProfile36.VL85Mass;
        public bool CanSwitchEngine=>Diesel&&!Finished&&Stopped&&power==0;
        public void SwitchEngine(){if(CanSwitchEngine)EngineRunning=!EngineRunning;}
        void SetDiesel(){
            Diesel=EngineRunning=true;
            raiseA=raiseB=contactA=contactB=false;pantoA=pantoB=0;
        }
        public static FleetDrive35 TemJob(Duty40 job,bool vl=false){
            if(job!=Duty40.Assist&&job!=Duty40.Shunt&&job!=Duty40.Regular||vl&&job!=Duty40.Assist)
                throw new ArgumentOutOfRangeException(nameof(job));
            var r=job==Duty40.Regular?Recovery():Mission(job);
            r.SetDiesel();r.TowVL=vl;
            if(vl)r.position=r.PickupMark+135;
            return r;
        }
        public string TemTitle=>Rescue?"Буксировка Чижика":TowVL?"Буксировка ВЛ85":Duty==Duty40.Shunt?"Сбор вагонов":"ЭП20 на буксире";
        float DieselTail {
            get {
                float rear=Position-TemLength*.5f;
                if(Rescue)return rear-(Coupled?34.2f:0);
                if(Duty==Duty40.Shunt)return rear-FleetProfile36.Span(WagonCount40);
                return rear-(Hooked40?(TowVL?FleetProfile36.FreightLead:FleetProfile36.PassengerGap+Line.LocoLength+4*27.1f):0);
            }
        }
    }
}
