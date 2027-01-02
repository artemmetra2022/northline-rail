using System;

namespace RailSim
{
    // Immutable formation shared by the depot preview, rolling stock and physics.
    // Except for fixed electric units, the first symbol is powered. All following vehicles, including engines, are hauled.
    public sealed class Consist41
    {
        public const int Limit=14;
        public readonly string Code;
        public readonly float Length,Mass,BrakeForce;
        public readonly int Coaches,Outside,Hauled;
        public int Wagons=>Count-Hauled;
        internal const float Mass10=184000f,Length10=33.542f;
        internal const float Mass62=192000f,Length62=35.008f;
        public const float MassChs=126000f,LengthChs=19.826f;
        public bool Chs=>Code[0]=='S';
        public bool Ermak=>Code[0]=='K';
        public bool Twin58=>Chs||Ermak||VL10;
        public bool VL10=>Code[0]=='L';
        public bool Ed=>Code[0]=='H';
        public int Engines=>Ed?0:1+Hauled;
        public bool HasVL=>Code.IndexOf('V')>=0;
        // The rails begin at -350 m and the driver can back up 46 m from the start mark.
        public bool TooLong=>Length-LeadLength*.5f>300f;
        public bool Fits=>Outside==0&&!TooLong;
        public static bool IsEngine(char c)=>c=='V'||c=='E';
        internal float Offset(int i)=>offsets[i];
        public int Count=>Code.Length-1;
        public bool Tem=>Code[0]=='M';
        public float LeadLength=>Chs?LengthChs:Ermak?Length62:VL10?Length10:Ed?Ed301.Head:Tem?FleetDrive35.TemLength:FleetProfile36.Lead(VL);
        public bool VL=>Code[0]=='V';
        public bool Cargo=>Wagons>Coaches;
        public int SpeedLimit=>Tem?60:Chs&&!Cargo&&!HasVL?100:Twin58||HasVL||Cargo?85:100;
        public string Engine=>Chs?"ЧС4Т-285":Ermak?"2ЭС5К-165":VL10?"ВЛ10-1773":Ed?"ЭД4М":Tem?"ТЭМ18ДМ":VL?"ВЛ85":"ЭП20";
        public string Service=>Ed?"Пригородный № 6201":Hauled>0&&Wagons==0?"Перегонка локомотивов":Coaches==0?(Count==0?"Одиночный локомотив":"Грузовой"):Cargo?"Смешанный":"Пассажирский";
        public char Car(int index)=>Code[index+1];
        internal float CarMass(int index)=>weights[index];
        readonly float[] offsets,weights,service78;
        // A loaded gondola has more brake force but less per tonne. Use the
        // actual share at each cylinder, not a rescaled fraction of train mass.
        internal float BrakeShare78(int i)=>service78[i]/BrakeForce;

        public static bool Valid(string code)
        {
            if(Ed301.Valid(code))return true;
            if(string.IsNullOrEmpty(code)||code.Length>Limit+1||(code[0]!='V'&&code[0]!='E'&&code[0]!='M'&&code[0]!='L'&&code[0]!='K'&&code[0]!='S'))return false;
            for(int i=1;i<code.Length;i++)if("DTGCEVABPFNU".IndexOf(code[i])<0)return false;
            return true;
        }

        public Consist41(string code)
        {
            if(!Valid(code))throw new ArgumentException("Invalid formation",nameof(code));
            Code=code;offsets=new float[Count];weights=new float[Count];service78=new float[Count+1];
            float lead=LeadLength;
            Length=lead;
            if(Ed){
                Mass=Ed301.Mass('H'); Coaches=Count;service78[0]=Mass*.99f;
                for(int i=0;i<Count;i++){
                    float length=Car(i)=='H'?lead:Ed301.Car;
                    offsets[i]=Length+(length-lead)*.5f;
                    Length+=length;
                    Mass+=weights[i]=Ed301.Mass(Car(i));service78[i+1]=weights[i]*.99f;
                }
                BrakeForce=Mass*.99f;
                return;
            }
            Mass=Chs?MassChs:Ermak?Mass62:VL10?Mass10:Tem?FleetDrive35.TemMass:VL?FleetProfile36.VL85Mass:FleetProfile36.EP20Mass;
            BrakeForce=service78[0]=Mass*(Twin58||Tem||VL?.98f:1.04f);
            for(int i=0;i<Count;i++){
                char c=Car(i);
                char previous=Code[i];
                // Account for the EP20 coupler at each end of an engine-to-engine joint.
                if(previous=='E')Length+=FleetProfile36.PassengerGap;
                if(c=='E')Length+=FleetProfile36.PassengerGap;
                if((previous=='V'||previous=='L'||previous=='K')&&c=='D')Length+=FleetProfile36.PassengerGap;
                float pitch=IsEngine(c)?FleetProfile36.Lead(c=='V'):c=='D'?FleetProfile36.CoachPitch:FleetProfile36.CarPitch(c);
                offsets[i]=Length-lead*.5f+pitch*.5f;
                Length+=pitch;
                float weight,force;
                if(IsEngine(c)){
                    Hauled++;
                    weight=c=='V'?FleetProfile36.VL85Mass:FleetProfile36.EP20Mass;
                    force=weight*(c=='V'?.98f:1.04f);
                }else if(c=='D'){
                    Coaches++;
                    // Platform begins at -185. Keep the entrance inside it even at -3 m stop error.
                    if(Outside==0&&offsets[i]-12.42859f>180)Outside=i+1;
                    weight=FleetProfile36.CoachMass;force=weight*1.02f;
                }else if("TABPF".IndexOf(c)>=0){
                    weight=FleetProfile36.FixedMass(c);force=weight*.9f;
                }else{
                    float coal=c=='C'||c=='U'?FleetProfile36.CoalPerCar:0;
                    weight=FleetProfile36.GondolaTare+coal;
                    force=FleetProfile36.GondolaTare*.94f+coal*.74f;
                }
                weights[i]=weight;Mass+=weight;BrakeForce+=force;service78[i+1]=force;
            }
        }
        internal double Grade(float s,bool eastCoupler=false,IStudioRoute79 map=null)
        {
            float Sample(float x)=>map!=null?map.Grade(x):Line.Grade(x);
            double total=Chs?MassChs*Sample(s):Ermak?Mass62*.5*(Sample(s+8.67f)+Sample(s-8.67f)):VL10?Mass10*.5*(Sample(s+8.536f)+Sample(s-8.536f)):VL?FleetProfile36.VL85Mass*.5*(Sample(s+11.3662f)+Sample(s-11.3662f)):
                (Ed?Ed301.Mass('H'):Tem?FleetDrive35.TemMass:FleetProfile36.EP20Mass)*Sample(s);
            for(int i=0;i<Count;i++){
                float centre=eastCoupler?s+offsets[i]:s-offsets[i];
                total+=weights[i]*(Car(i)=='V'?.5*(Sample(centre+11.3662f)+Sample(centre-11.3662f)):Sample(centre));
            }
            return total/Mass;
        }
    }

    public sealed partial class FleetDrive35
    {
        public Consist41 Formation {get;private set;}
        internal bool Chs=>Formation!=null&&Formation.Chs;
        internal bool Ermak=>Formation!=null&&Formation.Ermak;
        internal bool Twin58=>Chs||Ermak||VL10;
        internal bool VL10=>Formation!=null&&Formation.VL10;
        internal PantographGeometry35.ContactSample Vl10Contact(bool rear,float centre,float lift){
            float sign=rear?-1:1;
            if(Studio79!=null){
                if(Chs)return Studio79.Contact(centre,lift,4.96233f,rear?-3.733f:3.773f);
                if(Ermak)return Studio79.Contact(centre+sign*8.67f,lift,4.26f,sign*4.22f);
                return Studio79.Contact(centre+sign*8.536f,lift,3.788f,sign*3.654f);
            }
            if(Yard77!=null&&centre>9420)return FirYard77.Shoe(Yard77.Road,centre+sign*8.536f,sign*3.654f,lift);
            if(Chs)return PantographGeometry35.ContactAt(JourneyId.Meet707,centre,lift,WireEnd,Diverging,4.96233f,rear?-3.733f:3.773f);
            if(Ermak)return PantographGeometry35.ContactAt(JourneyId.Meet707,centre+sign*8.67f,lift,WireEnd,Diverging,4.26f,sign*4.22f);
            return PantographGeometry35.ContactAt(JourneyId.Meet707,centre+sign*8.536f,lift,WireEnd,Diverging,3.788f,sign*3.654f);
        }
        public bool Built=>Formation!=null;
        public bool PassengerService=>Built?Formation.Coaches>0:!Freight;
        public float Tail=>Yard77!=null?Position-LeadLength*.5f:Built?Front-Formation.Length-(Line76?.End??0):Diesel?DieselTail:Duty==Duty40.Shunt?Position-LeadLength*.5f-FleetProfile36.Span(WagonCount40):FleetProfile36.Tail(Freight,Position);
        public static FleetDrive35 FromConsist(Consist41 plan)
        {
            if(plan==null||!plan.Fits)throw new ArgumentException("Check track and platform clearance",nameof(plan));
            var r=new FleetDrive35(plan.Twin58||plan.VL||plan.Tem?FleetJourney35.Freight:FleetJourney35.Passenger){Formation=plan};
            if(plan.Tem)r.SetDiesel();
            r.phase=r.PassengerService?FleetPhase35.Start:FleetPhase35.Running;
            r.stop=r.PassengerService?0:1;
            return r;
        }
        static readonly float[] directStops={0,CapePlan.End};
        static readonly string[] directNames={"Сосновая",CapePlan.Name};
    }
}
