using System;
namespace RailSim {
    // A single track in Kamenka. Reuse the old terminal signal's chainage,
    // outside the deck and before the detachable buffer. The west exit
    // remains beyond the longest formation plus slack and stop tolerance.
    internal static class KamenkaSignals80 {
        internal const int East=Junction45.Kamenka+60,West=7272;
        internal static bool Active(FleetDrive35 r)=>
            r.Network&&r.Diverging&&r.Studio79==null&&!r.Sorting77;
        internal static int Mast(bool west)=>west?West:East;
        static bool Approach(FleetDrive35 r,bool west){
            if(!Active(r))return false;
            return west?r.Tail>West&&r.Tail<=ForestSignals72.OakWest:
                r.Front>=Junction45.Toe-36&&r.Front<East;
        }
        internal static bool AtExit(FleetDrive35 r)=>Approach(r,r.Return39)&&
            (r.Return39?r.Tail<=East+80:r.Front>=West);
        internal static Aspect Read(FleetDrive35 r,bool west){
            if(!Active(r))return Aspect.Stop;
            var freight=r.Dispatch;
            if(west!=r.Return39){
                // The westbound opposing service leaves Olkhovo after the
                // player clears the loop. Its head, not the player, closes Ч1.
                bool outbound=west&&freight!=null&&freight.Direction<0&&freight.DepartureRoad&&
                    freight.State==Dispatch76.Stage.Outbound&&freight.Head>West&&r.Tail>East;
                return outbound?Aspect.Caution:Aspect.Stop;
            }
            if(west?r.Origin45>=4||r.Tail<=West:!r.ExtendedLine||r.Front>=East)return Aspect.Stop;
            if(r.PassengerService&&r.Target==Junction45.Kamenka)return Aspect.Stop;
            // Do not mistake a train held at Olkhovo or on its parallel
            // pocket for occupation of the approach block from Kamenka.
            int at=Mast(west),next=west?ForestSignals72.JunctionWest:Dispatch76.EastEntry;
            if(freight!=null&&freight.Visible&&
               Math.Max(freight.Head,freight.Tail)>Math.Min(at,next)&&
               Math.Min(freight.Head,freight.Tail)<Math.Max(at,next))return Aspect.Stop;
            var traffic=r.CorridorTraffic;
            if(traffic!=null&&CorridorTraffic56.Occupied(traffic,at,next))return Aspect.Stop;
            bool nextRed=west?CorridorTraffic56.JunctionReserved(traffic):
                ForestSignals72.Entry76(r,false)==Aspect.Stop;
            return nextRed?Aspect.Caution:Aspect.Clear;
        }
        internal static bool Next(FleetDrive35 r,out float range,out Aspect aspect){
            bool west=r.Return39;
            range=0;aspect=Aspect.Stop;
            if(!Approach(r,west))return false;
            range=west?r.Tail-West:East-r.Front;
            aspect=Read(r,west);
            return true;
        }
        internal static bool Backing(FleetDrive35 r,int sign,out float range){
            range=0;
            if(sign!=-r.CabSign39||!Approach(r,sign<0))return false;
            range=sign<0?r.Tail-West:East-r.Front;
            return true;
        }
        internal static float Gap(FleetDrive35 r,int sign){
            if(Backing(r,sign,out float range))return range;
            if(sign==r.CabSign39&&Next(r,out range,out Aspect a)&&a==Aspect.Stop)return range;
            return float.PositiveInfinity;
        }
    }

    // Chainage grows towards Yelovaya. The same departure route feeds the
    // lineside mast, speed supervision, cab repeater and movement limit.
    internal static class ForestSignals72 {
        // The westbound leading end is the LAST vehicle in formation order.
        // Leave room for a 300 m custom rake, stop tolerance and draft travel.
        // Neither main departure coincides with the opposite entrance.
        internal const int OakEast=Junction45.Olkhovo+40, FirEast=Junction45.Yelovaya+38;
        internal const int OakWest=8580, FirWest=9674, JunctionWest=Junction45.Toe+228;
        internal const int SecondEast=8930, SecondWest=8690;
        internal static int Mast(bool fir,bool west)=>west?(fir?FirWest:OakWest):(fir?FirEast:OakEast);
        internal static int ExitMark(bool west,bool second)=>second?(west?SecondWest:SecondEast):Mast(false,west);
        internal static string ExitName(bool west,bool second)=>west?(second?"Ч2":"Ч1"):(second?"Н2":"Н1");
        // Mount the original, unmirrored mast (including its 1.6 m side
        // cabinet) outside the swept envelopes, clear of the 50 m portals.
        internal static float ExitX(bool west,bool second)=>second?(west?-8.50f:-9.10f):(west?-4.80f:3.20f);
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
            if(r.Sorting77||!r.ExtendedLine)return Aspect.Stop;
            if(west!=r.Return39){
                var f=r.Dispatch;
                bool inbound=f!=null&&f.State==Dispatch76.Stage.Inbound&&west==(f.Direction<0);
                return inbound&&(west?f.Head>Dispatch76.WestEntry:f.Head<Dispatch76.EastEntry)?Aspect.Caution:Aspect.Stop;
            }
            if(west?r.ExtensionStops<2||r.Tail<=Dispatch76.WestEntry:r.Front>=Dispatch76.EastEntry)return Aspect.Stop;
            if(r.Dispatch!=null&&r.Dispatch.Hold)return Aspect.Stop;
            return Read(r,false,west)==Aspect.Stop?Aspect.Caution:Aspect.Clear;
        }
        internal static Aspect Read(FleetDrive35 run,bool fir,bool west){
            if(run.Sorting77)return Aspect.Stop;
            if(west!=run.Return39){
                var f=run.Dispatch;
                return fir&&west&&f!=null&&f.State==Dispatch76.Stage.Inbound&&f.Head>FirWest?Aspect.Caution:Aspect.Stop;
            }
            // Do not open the departure road under an inbound opposing train.
            // A passenger call releases only after the actual door cycle.
            bool conflict=run.Dispatch!=null&&!run.Dispatch.AtPocket;
            if(!fir&&(conflict||run.PassengerService&&run.Target==Junction45.Olkhovo))return Aspect.Stop;
            int at=Mast(fir,west),next=west?(fir?Dispatch76.WestEntry:JunctionWest):FirEast;
            int after=west?(fir?OakWest:CapePlan.Exit):FirEast;
            var traffic=run.CorridorTraffic;
            return Decide(run.ExtendedLine&&run.Diverging?run.ExtensionStops:0,run.Origin45,west,fir,
                !run.Return39,run.Front,run.Tail,
                traffic!=null&&CorridorTraffic56.Occupied(traffic,at,next),
                conflict||traffic!=null&&CorridorTraffic56.Occupied(traffic,next,after));
        }
        internal static Aspect Second(FleetDrive35 run,bool west){
            var f=run.Dispatch;
            if(run.Sorting77||f==null||west!=(f.Direction<0)||!f.DepartureRoad)return Aspect.Stop;
            if(west?f.Head<=SecondWest:f.Head>=SecondEast)return Aspect.Stop;
            // The pocket always leaves over a diverging turnout.
            return Aspect.Caution;
        }
        // A short correction after missing a marker does not grant the
        // opposite route. Supervise the other end up to its own red head.
        internal static bool BackingExit(FleetDrive35 r,int sign,out float range){
            range=0;
            if(KamenkaSignals80.Backing(r,sign,out range))return true;
            if(!r.ExtendedLine||r.Sorting77||sign!=-r.CabSign39)return false;
            float nose=sign>0?r.Front:r.Tail;
            if(sign>0?nose<Dispatch76.EastEntry:nose>Dispatch76.WestEntry)return false;
            range=(Mast(false,sign<0)-nose)*sign;
            return range>=0;
        }
        internal static float DepartureGap(FleetDrive35 r,int sign){
            if(!r.ExtendedLine||r.Sorting77)return float.PositiveInfinity;
            if(sign!=r.CabSign39)return BackingExit(r,sign,out float range)?range:float.PositiveInfinity;
            float d=sign>0?OakEast-r.Front:r.Tail-OakWest;
            if(d<0||Read(r,false,r.Return39)!=Aspect.Stop)return float.PositiveInfinity;
            return d;
        }
        internal static bool AtExit(FleetDrive35 r)=>r.ExtendedLine&&!r.Sorting77&&
            (r.Return39?r.Tail>OakWest&&r.Tail<=Dispatch76.WestEntry:r.Front>=Dispatch76.EastEntry&&r.Front<OakEast);
        internal static bool Next(FleetDrive35 run,out float range,out Aspect aspect){
            range=0;aspect=Aspect.Stop;
            if(KamenkaSignals80.Next(run,out range,out aspect))return true;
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
