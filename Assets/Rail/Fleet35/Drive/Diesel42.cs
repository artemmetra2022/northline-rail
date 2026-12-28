using System;

namespace RailSim
{
    // Game tuning. Positions refer to the centre of the frame, hitch markers at +/-8.45 m.
    public sealed partial class FleetDrive35
    {
        public const float TemLength=16.9f,TemMass=126000f;
        public bool Diesel {get;private set;}
        public bool EngineRunning {get;private set;}
        public bool TowVL {get;private set;}
        public float PickupMark=>TowVL?3210:RescuePoint;
        public float LeadLength=>Diesel?TemLength:FleetProfile36.Lead(Freight);
        public float Front=>Position+LeadLength*.5f;
        float LeadMass=>Diesel?TemMass:FleetProfile36.VL85Mass;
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
                if(Duty==Duty40.Shunt)return rear-WagonCount40/2*(FleetProfile36.TankPitch+FleetProfile36.GondolaPitch);
                return rear-(Hooked40?(TowVL?FleetProfile36.FreightLead:FleetProfile36.PassengerGap+Line.LocoLength+4*27.1f):0);
            }
        }
    }
}
