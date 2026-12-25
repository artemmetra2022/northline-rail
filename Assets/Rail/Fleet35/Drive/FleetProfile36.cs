using System;
namespace RailSim
{
    // Private-game balancing and arc-length datums. No real-world operating model.
    internal static class FleetProfile36
    {
        internal const int Pairs=6, FreightCount=Pairs*2, CoachCount=6;
        internal const float FreightLead=44.8732f, PassengerLead=Line.LocoLength, PassengerGap=.25f;
        internal const float TankPitch=12.5f, GondolaPitch=13.42f, CoachPitch=27.45f;
        internal const float CoalPerCar=70000f, TankMass=86000f, GondolaTare=26000f, VL85Mass=288000f, EP20Mass=126000f, CoachMass=66000f;
        internal static int Count(bool freight)=>freight?FreightCount:CoachCount;
        internal static int GondolaIndex(int bay)=>2*bay+1;
        internal static bool IsGondola(int index)=>(index&1)==1;
        internal static string FreightAsset(int index)=>IsGondola(index)?"Gondola":"Tank";
        internal static float Pitch(bool freight,int i)=>!freight?CoachPitch:IsGondola(i)?GondolaPitch:TankPitch;
        internal static float Lead(bool freight)=>freight?FreightLead:PassengerLead;
        internal static float Length(bool freight)=>Lead(freight)+(freight?Pairs*(TankPitch+GondolaPitch):PassengerGap+CoachCount*CoachPitch);
        internal static float Front(bool freight,float centre)=>centre+.5f*Lead(freight);
        internal static float Tail(bool freight,float centre)=>Front(freight,centre)-Length(freight);
        internal static bool Occupies(float front,float tail,float lo,float hi)=>front>=lo&&tail<=hi;
        internal static Aspect ForwardAspect(int mark,float front,float tail){
                    Aspect aspect=mark==CapePlan.Exit?Aspect.Stop:Aspect.Clear;
                    // Entry lamps protect the following block until the last axle/body is clear.
                    // Distant repeaters stay advisory; terminal remains a fixed stop indication.
                    if(mark==Line.Departure && FleetProfile36.Occupies(front,tail,Line.Departure,Line.Signal) ||
                       mark==Line.Signal && FleetProfile36.Occupies(front,tail,Line.Signal,Line.Exit) ||
                       mark==Line.Exit && FleetProfile36.Occupies(front,tail,Line.Exit,CapePlan.Signal) ||
                       mark==CapePlan.Signal && FleetProfile36.Occupies(front,tail,CapePlan.Signal,CapePlan.Exit))aspect=Aspect.Stop;
                    if(mark==Line.Distant && FleetProfile36.Occupies(front,tail,Line.Signal,Line.Exit) ||
                       mark==CapePlan.Distant && FleetProfile36.Occupies(front,tail,CapePlan.Signal,CapePlan.Exit))aspect=Aspect.Caution;
                    return aspect;
        }
        internal static float Mass(bool freight,bool loaded)=>freight?VL85Mass+Pairs*(TankMass+GondolaTare+(loaded?CoalPerCar:0)):EP20Mass+CoachCount*CoachMass;
        internal static double Grade(bool freight,bool loaded,float centre)
        {
            double weight=freight?VL85Mass:EP20Mass;
            double sum=weight*(freight?.5*(Line.Grade(centre+11.3662f)+Line.Grade(centre-11.3662f)):Line.Grade(centre));
            float off=.5f*Lead(freight)+(freight?0:PassengerGap);
            for(int i=0;i<Count(freight);i++){float pitch=Pitch(freight,i);
                double m=!freight?CoachMass:IsGondola(i)?GondolaTare+(loaded?CoalPerCar:0):TankMass;
                sum+=m*Line.Grade(centre-off-pitch*.5f);weight+=m;off+=pitch;}
            return sum/weight;
        }
        // Per-vehicle scenario brake capacity. Loaded gondolas gain brake force but not in proportion to every extra tonne.
        internal static float ServiceForce(bool freight,bool loaded)=>freight?VL85Mass*.98f+Pairs*(TankMass*.9f+GondolaTare*.94f+(loaded?CoalPerCar*.74f:0)):EP20Mass*1.04f+CoachCount*CoachMass*1.02f;
    }
}
