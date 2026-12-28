using System;

namespace RailSim
{
    // Immutable formation shared by the depot preview, rolling stock and physics.
    // First symbol is the engine, the remaining symbols are ordered front to back.
    public sealed class Consist41
    {
        public const int Limit=12;
        public readonly string Code;
        public readonly float Length,Mass,BrakeForce,Gap;
        public readonly int Coaches,Outside;
        public int Count=>Code.Length-1;
        public bool VL=>Code[0]=='V';
        public bool Cargo=>Count>Coaches;
        public int SpeedLimit=>VL||Cargo?85:100;
        public string Engine=>VL?"ВЛ85":"ЭП20";
        public string Service=>Coaches==0?(Count==0?"Одиночный локомотив":"Грузовой"):Cargo?"Смешанный":"Пассажирский";
        public char Car(int index)=>Code[index+1];
        internal float CarMass(int index)=>weights[index];
        readonly float[] offsets,weights;

        public static bool Valid(string code)
        {
            if(string.IsNullOrEmpty(code)||code.Length>Limit+1||(code[0]!='V'&&code[0]!='E'))return false;
            for(int i=1;i<code.Length;i++)if("DTGC".IndexOf(code[i])<0)return false;
            return true;
        }

        public Consist41(string code)
        {
            if(!Valid(code))throw new ArgumentException("Invalid formation",nameof(code));
            Code=code;offsets=new float[Count];weights=new float[Count];
            float lead=FleetProfile36.Lead(VL);
            Gap=Count>0&&(!VL||Car(0)=='D')?FleetProfile36.PassengerGap:0;
            Length=lead+Gap;
            Mass=VL?FleetProfile36.VL85Mass:FleetProfile36.EP20Mass;
            BrakeForce=Mass*(VL?.98f:1.04f);
            for(int i=0;i<Count;i++){
                char c=Car(i);
                float pitch=FleetProfile36.Pitch(c!='D',c=='T'?0:1);
                offsets[i]=Length-lead*.5f+pitch*.5f;
                Length+=pitch;
                float weight,force;
                if(c=='D'){
                    Coaches++;
                    // Platform begins at -185. Keep the entrance inside it even at -3 m stop error.
                    if(Outside==0&&offsets[i]-12.42859f>180)Outside=i+1;
                    weight=FleetProfile36.CoachMass;force=weight*1.02f;
                }else if(c=='T'){
                    weight=FleetProfile36.TankMass;force=weight*.9f;
                }else{
                    float coal=c=='C'?FleetProfile36.CoalPerCar:0;
                    weight=FleetProfile36.GondolaTare+coal;
                    force=FleetProfile36.GondolaTare*.94f+coal*.74f;
                }
                weights[i]=weight;Mass+=weight;BrakeForce+=force;
            }
        }
        internal double Grade(float s)
        {
            double total=VL?FleetProfile36.VL85Mass*.5*(Line.Grade(s+11.3662f)+Line.Grade(s-11.3662f)):
                FleetProfile36.EP20Mass*Line.Grade(s);
            for(int i=0;i<Count;i++)total+=weights[i]*Line.Grade(s-offsets[i]);
            return total/Mass;
        }
    }

    public sealed partial class FleetDrive35
    {
        public Consist41 Formation {get;private set;}
        public bool Built=>Formation!=null;
        public bool PassengerService=>Built?Formation.Coaches>0:!Freight;
        public float Tail=>Built?FleetProfile36.Front(Freight,Position)-Formation.Length:FleetProfile36.Tail(Freight,Position);
        public static FleetDrive35 FromConsist(Consist41 plan)
        {
            if(plan==null||plan.Outside!=0)throw new ArgumentException("Check platform clearance",nameof(plan));
            var r=new FleetDrive35(plan.VL?FleetJourney35.Freight:FleetJourney35.Passenger){Formation=plan};
            r.phase=r.PassengerService?FleetPhase35.Start:FleetPhase35.Running;
            r.stop=r.PassengerService?0:1;
            return r;
        }
        static readonly float[] directStops={0,CapePlan.End};
        static readonly string[] directNames={"Сосновая",CapePlan.Name};
    }
}
