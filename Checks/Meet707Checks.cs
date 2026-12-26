using System;
using System.IO;
using System.Collections.Generic;
namespace RailSim
{
    internal static class Meet707Checks
    {
        static int checks;static void C(bool good,string why){checks++;if(!good)throw new InvalidOperationException("№707: "+why);}
        static void Pilot(Trip t,int step,int delay)
        {
            if(t.CanCloseDoors){t.CloseDoors();return;}if(t.State!=RunState.Driving)return;
            if(t.CanServeGoal){t.OpenDoors();return;}if(t.Elapsed<delay||step%10!=0)return;
            t.NextTarget(out float range,out int limit);double k=Math.Max(0,limit-3)/3.6;
            double v=Math.Min(Math.Sqrt(k*k+2*.58*Math.Max(0,range-2)),(t.Limit-3)/3.6);float e=(float)v-t.Speed;
            t.SetBrake(v==0?.8f:Math.Max(0f,-e*.75f));t.SetPower(Math.Max(0f,e*.7f));
        }
        static RunRecord Save(Trip t,Atmosphere a)=>new RunRecord{Trip=t.Snapshot(),View=new ViewSnapshot{FrameCap=60,Weather=a.Snapshot()}};
        static string Mark(Trip t)
        {
            var a=t.Traffic;
            if(t.State==RunState.Boarding)return t.ServiceStop+"-"+t.Doors;
            if(a.EastClear&&!a.EastProved)return a.EastThrow==0||a.EastThrow==17||a.EastThrow==59?"east-throw-"+a.EastThrow:null;
            if(a.WestGranted&&!a.WestProved)return a.WestThrow==1||a.WestThrow==59?"west-throw-"+a.WestThrow:null;
            if(a.Holding)return "opposing-hold";
            if(t.Red&&t.Stopped&&Line.InWaitWindow(t.SignalDistance))return a.WaitTicks==0||a.WaitTicks==1||a.WaitTicks==173?"wait-"+a.WaitTicks:"waiting";
            if(a.Began)return a.EastProved?"granted-"+(int)(t.OppCentre/240):"incoming-"+(int)(t.OppCentre/220);
            return t.Speed>1?"moving-before-departure":"origin";
        }
        static TripSnapshot reverseFixture;
        static int Drive(int delay)
        {
            string root=Path.Combine(Path.GetTempPath(),"Northline-meet-"+Guid.NewGuid().ToString("N"));
            try
            {
                var store=new RunStore(root);var t=new Trip(JourneyId.Meet707);var baseline=new Trip(JourneyId.Meet707);var env=new Atmosphere();env.Set(new WeatherChoice{Sky=WeatherKind.Rain,Hour=DayPart.Dusk},true);env.Step(8,8,0,false);
                C(store.Begin(0,Save(t,env),out var slot)==WriteStatus.Saved,"begin");long seq=2;
                var seen=new HashSet<string>();bool held=false,wasHold=false,passed=false,noDouble=false,unlatched=false;float minLateral=100;
                float release=0,tailWhenRelease=9999,firstSeenAt=0;TripSnapshot incoming=default;double last=t.Traffic.ArcPrecise;
                for(int step=0;step<50000&&!t.Finished;step++)
                {
                    var q=t.Traffic;string key=Mark(t);if(key!=null&&seen.Add(key))
                    {
                        C(store.Save(slot.Epoch,++seq,Save(t,env))==WriteStatus.Saved,"disk write "+key);var read=new RunStore(root).Read();
                        C(read.Usable&&read.Format==RunCodec.Current&&read.Record.Trip.Journey==JourneyId.Meet707,"identity "+key);
                        C(Trip.TryRestore(read.Record.Trip,out t)&&t.Snapshot().Equals(baseline.Snapshot()),"disk continuation "+key);
                    }
                    if(t.Red&&t.Stopped&&Line.InWaitWindow(t.SignalDistance)){held=true;if(t.Traffic.WaitTicks==1)incoming=t.Snapshot();}
                    if(q.Holding)wasHold=true;
                    if(q.EastProved&&release==0){release=t.Elapsed;tailWhenRelease=t.OppTail;}
                    if(q.EastClear&&!q.EastProved && t.LakeServed)C(t.Red,"green during point motor");
                    if(t.LakeServed)C(t.Red==!q.EastProved,"signal mismatched tail/proof");
                    if(q.WestGranted && !unlatched){C(t.Position-MeetPlan.PlayerTail>=MeetPlan.LowClear-.01f,"opponent released before player's tail");unlatched=true;}
                    if(t.Front>t.OppCentre-11.28f && t.Position-MeetPlan.PlayerTail<t.OppTail && q.Began)
                    {
                        float lo=Math.Max(t.Position-MeetPlan.PlayerTail,t.OppCentre-11.28f),hi=Math.Min(t.Front,t.OppTail);
                        for(float s=lo;s<=hi;s+=.9f){float x=MeetPlan.Offset(s);minLateral=Math.Min(minLateral,x);C(x>6.8f,"physical overlap on shared line "+s);}
                        passed=true;
                    }
                    if(q.Began && Math.Abs(t.Position-t.OppCentre)<400 && firstSeenAt==0)firstSeenAt=t.Elapsed;
                    if(t.WestGuard&&q.WestProved && t.Position>3650 && !noDouble){reverseFixture=t.Snapshot();noDouble=true;}
                    Pilot(t,step,delay);Pilot(baseline,step,delay);
                    t.Step();baseline.Step();
                    C(t.Snapshot().Equals(baseline.Snapshot()),"continuous/resumed mismatch");
                    C(t.Traffic.ArcPrecise<=last+.00001&&last-t.Traffic.ArcPrecise<.33,"opposing train jumped");last=t.Traffic.ArcPrecise;
                    C(!t.Speeding && t.SpeedingTime==0,"pilot overspeed");
                }
                C(t.State==RunState.Complete&&t.MidServed&&t.LakeServed&&passed&&release>=MeetPlan.Depart&&tailWhenRelease<MeetPlan.HighClear,"failed itinerary/meet");
                C(firstSeenAt>0&&minLateral>7f,"meeting not visually near");
                C(seen.Contains("east-throw-0")&&seen.Contains("east-throw-59"),"missing interlocking restore");
                if(delay==0)
                {
                    C(held&&t.DispatchWaitSeconds>8&&seen.Contains("wait-173"),"fixed eight-second timer or no halt");
                    var r=incoming;r.Position=CapePlan.Signal-Line.LocoLength*.5f-.02f;r.Speed=1;r.Peak=Math.Max(r.Peak,4f);r.HeldTicks=0;r.Brake=0;r.Power=1;r.Cylinder=0;
                    C(Trip.TryRestore(r,out var bad),"red violation fixture");bad.Step();bad.Step();C(bad.State==RunState.SignalPassed,"red passed");
                }
                else C(wasHold&&!held&&t.DispatchWaitSeconds==0,"late player forced into dummy wait");
                Console.WriteLine($"PASS: №707 delay {delay}s, east route proved at {release:F2}s (tail {tailWhenRelease:F2} m), player held {t.DispatchWaitSeconds:F2}s, opposing held {wasHold}, min occupied-track separation {minLateral:F2} m, score {t.Score}, {seen.Count} real file restores.");
                return t.Score;
            }finally{if(Directory.Exists(root))Directory.Delete(root,true);}
        }
        internal static void Run()
        {
            checks=0;C(Drive(0)>Drive(160),"lateness did not affect score");
            var r=reverseFixture;r.Position=MeetPlan.LowClear+MeetPlan.PlayerTail+.01f;r.Speed=-1;r.Direction=-1;r.Power=1;r.Brake=r.Cylinder=0;r.Peak=Math.Max(r.Peak,4);
            C(Trip.TryRestore(r,out var t),"reverse guard fixture");t.NextTarget(out float guardRange,out int guardSpeed);C(guardRange==0&&guardSpeed==0,"no reverse warning target");for(int i=0;i<5&&!t.Finished;i++)t.Step();
            C(t.State==RunState.ReverseBlockPassed,"reverse move invaded western section");
            var intrude=reverseFixture;intrude.Position=3420;C(!Trip.ValidSnapshot(intrude),"invalid shared-block save accepted");
            var parking=reverseFixture;parking.Power=0;parking.Speed=0;parking.Brake=parking.Cylinder=1;
            C(Trip.TryRestore(parking,out var parked),"long hold fixture");for(int k=0;k<33000&&!parked.Traffic.Exited;k++)parked.Step();
            C(parked.Traffic.Exited&&parked.OppTail<-350 && !parked.WestGuard && Trip.TryRestore(parked.Snapshot(),out var retired)&&retired.Traffic.Exited,"opponent did not leave via tunnel and remain retired");
            var forged=new Trip(JourneyId.Meet707).Snapshot();forged.Traffic.EastClear=true;C(!Trip.ValidSnapshot(forged),"forged clearance");
            forged=new Trip(JourneyId.Meet707).Snapshot();forged.Traffic.ArcPrecise=double.NaN;C(!Trip.ValidSnapshot(forged),"NaN ignored");
            forged=new Trip(JourneyId.Meet707).Snapshot();forged.Journey=JourneyId.Coast705;C(!Trip.ValidSnapshot(forged),"traffic entered old scenario");
            bool blocked=false;try{RunCodec.Encode(Save(new Trip(JourneyId.Meet707),new Atmosphere()),1,1,6);}catch(ArgumentException){blocked=true;}C(blocked,"new ID stored in old schema");
            float worst=0,prev=-999;for(float s=-100;s<5500;s+=.25f){float a=MeetPlan.Arc(s);C(a>prev,"arc folds");prev=a;worst=Math.Max(worst,Math.Abs(s-MeetPlan.Chain(a)));}
            C(worst<.001,"bad coordinate inverse");
            Console.WriteLine($"PASS: {checks} dispatch route assertions, inverse arc error {worst*1000:F3} mm.");
        }
    }
}
