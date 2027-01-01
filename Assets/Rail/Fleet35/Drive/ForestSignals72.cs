using System;
namespace RailSim {
    // Chainage grows towards Yelovaya. Calc is shared by the lineside lights
    // and the cab repeater, including the two westbound approach signals.
    internal static class ForestSignals72 {
        internal const int OakEast=Junction45.Olkhovo+60, FirEast=Junction45.Yelovaya+38;
        internal const int OakWest=8480, FirWest=9674, JunctionWest=Junction45.Toe+228;
        internal static int Mast(bool fir,bool west)=>west?(fir?FirWest:OakWest):(fir?FirEast:OakEast);
        internal static Aspect Decide(int extension,int origin,bool west,bool fir,bool eastbound,
                                      float front,float tail,bool blocked,bool caution){
            if(extension<(fir?2:1)||eastbound==west)return Aspect.Stop;
            int at=Mast(fir,west);
            if((west?tail<=at:front>=at)||blocked)return Aspect.Stop;
            if(!west){
                if(fir||extension==1)return Aspect.Stop;
                // Through Olkhovo to the terminal; its next eastbound head is red.
                return Aspect.Caution;
            }
            if(origin>=(fir?6:5))return Aspect.Stop;
            if(caution||origin==(fir?5:4))return Aspect.Caution;
            return Aspect.Clear;
        }
        internal static Aspect Entry76(FleetDrive35 r,bool west){
            if(!r.ExtendedLine||west!=r.Return39)return Aspect.Stop;
            if(west?r.ExtensionStops<2||r.Tail<=Dispatch76.WestEntry:r.Front>=Dispatch76.EastEntry)return Aspect.Stop;
            if(r.Dispatch!=null&&r.Dispatch.Hold)return Aspect.Stop;
            if(west&&r.Origin45==5||!west&&(r.ExtensionStops<2||r.Dispatch!=null&&!r.Dispatch.AtPocket))return Aspect.Caution;
            return Aspect.Clear;
        }
        internal static Aspect Read(FleetDrive35 run,bool fir,bool west){
            if(run.Dispatch!=null&&!run.Dispatch.AtPocket){
                if(!fir&&!west)return Aspect.Stop;
                if(fir&&west&&run.Return39&&run.Tail>FirWest)return Aspect.Caution;
            }
            int at=Mast(fir,west),next=west?(fir?OakWest:JunctionWest):FirEast;
            int after=west?(fir?JunctionWest:CapePlan.Exit):FirEast;
            var traffic=run.CorridorTraffic;
            return Decide(run.ExtendedLine&&run.Diverging?run.ExtensionStops:0,run.Origin45,west,fir,
                !run.Return39,run.Front,run.Tail,
                traffic!=null&&CorridorTraffic56.Occupied(traffic,at,next),
                traffic!=null&&CorridorTraffic56.Occupied(traffic,next,after));
        }
        internal static bool Next(FleetDrive35 run,out float range,out Aspect aspect){
            range=0;aspect=Aspect.Stop;
            if(!run.ExtendedLine)return false;
            bool west=run.Return39;
            float nose=west?run.Tail:run.Front;
            if(west?nose<=OakWest:nose<Junction45.Toe)return false;
            if(!west&&nose<Dispatch76.EastEntry||west&&nose>Dispatch76.WestEntry&&nose<=FirWest){
                range=Math.Abs(nose-(west?Dispatch76.WestEntry:Dispatch76.EastEntry));
                aspect=Entry76(run,west);return true;
            }
            bool fir=west?run.ExtensionStops==2&&nose>FirWest:nose>=OakEast;
            range=Math.Max(0,(Mast(fir,west)-nose)*(west?-1:1));
            aspect=Read(run,fir,west);return true;
        }
    }
}
