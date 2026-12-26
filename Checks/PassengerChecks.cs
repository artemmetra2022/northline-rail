using System;
namespace RailSim
{
    internal static class PassengerChecks
    {
        static int assertions,series,ticks,crossings;
        static float fastest,leastSpacing=99;
        static void Q(bool ok,string s){assertions++;if(!ok)throw new InvalidOperationException("People: "+s);}
        internal static Trip Station(JourneyId j,PlatformStop p,float delta)
        {
            var r=new Trip(j).Snapshot();r.Position=CapePlan.MarkOf(p)+delta;
            r.Elapsed=p==PlatformStop.Sosnovaya?4:p==PlatformStop.ForestHalt?105:p==PlatformStop.Ozyornaya?240:445;
            if((j==JourneyId.Local703||j==JourneyId.Coast705) && (p==PlatformStop.Ozyornaya||p==PlatformStop.Cape))
            {r.MidServed=true;r.MidArrival=104;r.MidDeparture=129.02f;}
            if(j==JourneyId.Coast705 && p==PlatformStop.Cape){r.LakeServed=true;r.LakeArrival=244;r.LakeDeparture=262.02f;}
            r.Red=false;if(!Trip.TryRestore(r,out var t))throw new Exception("Test station fixture");return t;
        }
        static void Series(JourneyId j,PlatformStop p,float delta)
        {
            var t=Station(j,p,delta);var prev=new PassengerPose[PassengerFlow.Slots];int[] lastSide=new int[4],passes=new int[4];series++;
            for(int i=0;i<prev.Length;i++){prev[i]=PassengerFlow.Sample(t,p,i,t.Position);if(i<4)lastSide[i]=prev[i].X>=1.34f?1:-1;}
            Q(t.CanOpenDoors,"door unavailable");t.OpenDoors();
            for(int k=0;k<2600;k++)
            {
                var state=t.Snapshot();float plate=PassengerFlow.Plate(t.DoorTravel);
                var pose=new PassengerPose[8];
                for(int i=0;i<8;i++)
                {
                    var q=pose[i]=PassengerFlow.Sample(t,p,i,t.Position);var a=prev[i];
                    Q(q.Active && q.Look>=0&&q.Look<3 && q.Y>=1.055f && q.Y<1.27f,"invalid position");
                    float ds=q.S-a.S,dx=q.X-a.X,dy=q.Y-a.Y;float speed=(float)Math.Sqrt(ds*ds+dx*dx+dy*dy)/Trip.StepSeconds;
                    fastest=Math.Max(fastest,speed);Q(speed<2.1f,"visible jump "+j+"/"+p+"/"+delta+" "+i+" "+k+" "+speed);
                    for(int h=0;h<i;h++){var b=pose[h];float x=q.X-b.X,z=q.S-b.S;float dist=(float)Math.Sqrt(x*x+z*z);leastSpacing=Math.Min(leastSpacing,dist);Q(dist>.72f,"overlapping people");}
                    if(i>=4){Q(!q.Onboard && q.Walk==0,"observer crossed");continue;}
                    int side=q.X>=1.34f?1:-1;
                    if(side!=lastSide[i]){passes[i]++;crossings++;Q(t.Doors==DoorPhase.Exchange && plate==1 && t.Stopped,"crossed blocked leaf");}lastSide[i]=side;
                    if(q.X>1.10f&&q.X<2.17f)
                    {
                        Q(t.Doors==DoorPhase.Exchange && plate==1 && t.Stopped,"walking at moving bridge");
                        Q(Math.Abs(q.S-(t.Position-PassengerFlow.DoorBehind(q.Coach,q.Rear)))<.003f,"missed door aperture");
                        Q(Math.Abs(q.Y-PassengerFlow.Ramp(q.X))<.0001f,"floating on edge");
                    }
                    if(t.CanCloseDoors)Q(q.Boarder?q.Onboard:q.X>=PassengerFlow.Queue-.01f,"person still crossing at release");
                }
                prev=pose;ticks++;
                if(t.Doors==DoorPhase.Exchange && (state.DwellTicks==1||state.DwellTicks==149||state.DwellTicks==299))
                {
                    Q(Trip.TryRestore(state,out var again),"restore");
                    for(int i=0;i<8;i++)Q(PassengerFlow.Sample(again,p,i,again.Position).Equals(pose[i]),"restored crowd jump");
                }
                if(t.DoorsLocked)break;
                if(t.CanCloseDoors)t.CloseDoors();t.Step();
            }
            Q(t.DoorsLocked,"never closed");for(int i=0;i<4;i++)Q(passes[i]==1,"not exactly one crossing");
            if(p==PlatformStop.Sosnovaya)
            {
                Q(t.OriginServed,"origin history");
                var v=new RunRecord{Trip=t.Snapshot(),View=new ViewSnapshot{FrameCap=60}};var b=RunCodec.Encode(v,1,1);
                Q(RunCodec.Decode(b,1,1,out var got,out var version)==DecodeStatus.Good&&version==RunCodec.Current&&Trip.TryRestore(got.Trip,out t)&&t.OriginServed,"origin history lost");
                t.OpenDoors();for(int k=0;k<470;k++) {Q(PassengerFlow.Sample(t,p,0,t.Position).Onboard,"new people appeared at repeated service");if(t.CanCloseDoors)t.CloseDoors();t.Step();}
            }
        }
        internal static void Run()
        {
            foreach(JourneyId j in new[]{JourneyId.Clear,JourneyId.SignalHold,JourneyId.Local703,JourneyId.Coast705})
            foreach(PlatformStop p in new[]{PlatformStop.Sosnovaya,PlatformStop.ForestHalt,PlatformStop.Ozyornaya,PlatformStop.Cape})
            {
                if(p==PlatformStop.ForestHalt&&j!=JourneyId.Local703&&j!=JourneyId.Coast705 || p==PlatformStop.Cape&&j!=JourneyId.Coast705)continue;
                foreach(float d in new[]{-8,-4.25f,0,3.8f,8})Series(j,p,d);
            }
            foreach(bool quality in new[]{false,true})
            {
                Q(PassengerFlow.Alpha(0,quality)==1&&PassengerFlow.Alpha(200,quality)==0,"distance cull");
                Q(PassengerFlow.Detail(5,-1,quality)==0&&PassengerFlow.Detail(80,-1,quality)==1,"detail");
            }
            var legacy=Station(JourneyId.Clear,PlatformStop.Sosnovaya,0);Q(PassengerFlow.Nearest(legacy,1500)==PlatformStop.None && PassengerFlow.Nearest(legacy,5400)==PlatformStop.None,"phantom station");
            Console.WriteLine($"PASS: {series} passenger station/route/offset services, {ticks} crowd frames, {crossings} safe doorway crossings, {assertions} assertions; peak sampled {fastest:F2} m/s, min centre spacing {leastSpacing:F2} m. Exact poses on reload; repeated origin does not respawn passengers.");
        }
    }
}
