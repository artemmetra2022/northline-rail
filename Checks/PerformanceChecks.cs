using System;
using System.IO;
using System.Linq;
namespace RailSim
{
    internal static class PerformanceChecks
    {
        static int count;static void C(bool good,string why){count++;if(!good)throw new InvalidOperationException("Performance: "+why);}
        static bool Near(double a,double b)=>Math.Abs(a-b)<.00001;
        static void Windows()
        {
            var w=new FrameWindow();double now=0;
            for(int i=1;i<=100;i++){now+=i/1000.0;w.Add(now,i);}
            var s=w.Read();C(s.Count==100&&s.P95==95&&s.P99==99&&s.Worst==100&&Near(s.Mean,50.5),"exact nearest rank");
            var r=new Random(287);var q=new System.Collections.Generic.Queue<(double end,double ms)>();
            w.Clear();now=0;
            for(int i=0;i<14000;i++)
            {
                double d=i%1559==0?1.8:i<4000?.002:r.NextDouble()*.031+.002;now+=d;w.Add(now,d*1000);
                while(q.Count>0 && q.Peek().end<=now-12)q.Dequeue();if(q.Count==1536)q.Dequeue();q.Enqueue((now,d*1000));
                if(i%53!=0)continue;var a=q.Select(x=>x.ms).OrderBy(x=>x).ToArray();s=w.Read();
                C(s.Count==a.Length&&Near(s.P95,a[(int)Math.Ceiling(.95*a.Length)-1])&&Near(s.P99,a[(int)Math.Ceiling(.99*a.Length)-1])&&Near(s.Mean,a.Average())&&Near(s.Worst,a[a.Length-1]),"wrapped active window");
            }
            w.Add(now+20,20000);s=w.Read();C(s.Count==1&&s.P99==20000&&Near(s.Fps,.05),"long active stall clipped");w.Add(now+20,double.NaN);w.Add(now+20,double.PositiveInfinity);C(w.Read().Count==1,"invalid samples accepted");
            var m=new PerformanceMeter();for(int i=0;i<20;i++){m.Frame(i*.02);m.Native((ulong)i,2,4);}
            C(m.Wall.Read().Count==19&&m.Main.Read().Count==12&&m.Gpu.Read().Count==12,"delayed counter guard");
            C(!m.Native(19,80,40)&&!m.Native(0,40,80),"duplicate/zero hardware timestamp");
            m.Boundary(false);m.Native(20,1000,1000);C(m.Wall.Read().Count==19&&m.Main.Read().Worst==2,"paused hardware leak");
            m.Boundary(true);m.Frame(900);C(m.Wall.Read().Count==0,"background gap");for(int i=1;i<=20;i++){m.Frame(900+i*.01);m.Native((ulong)(20+i),0,double.NaN);}
            C(m.Main.Read().Count==0&&m.Gpu.Read().Count==0,"unknown hardware reported zero");m.Frame(912.5);C(m.Wall.Read().Worst>12000,"low FPS trimmed");
            m.Frame(2);C(m.Wall.Read().Count==0,"backwards clock");m.Frame(double.NaN);m.Frame(2000);C(m.Wall.Read().Count==0,"discontinuity bridge");
            foreach(int cap in new[]{30,60,120})
            {
                m=new PerformanceMeter();double t=1;for(int i=0;i<cap*110;i++){m.Frame(t);t+=1d/cap;}s=m.Wall.Read();
                C(Near(s.Fps,cap)&&Near(s.P99,1000d/cap)&&s.Count>=12*cap-1&&s.Count<=12*cap+1,"duration fairness at "+cap);
            }
        }
        static void Hysteresis()
        {
            C(Near(LoadGovernor.DisplayCadence(60,90),45)&&Near(LoadGovernor.DisplayCadence(120,60),60)&&Near(LoadGovernor.DisplayCadence(30,59.94),29.97),"refresh divisors");
            C(LoadGovernor.DisplayCadence(120,0)==120&&LoadGovernor.DisplayCadence(60,double.NaN)==60,"unknown display");
            foreach(int cap in new[]{30,60,120})
            {
                var g=new LoadGovernor();g.Configure(false,cap,120);for(int i=0;i<12000;i++)C(!g.Frame(.1),"manual changed");C(g.Pressure==0,"manual pressure");
                C(Math.Abs(LoadGovernor.SceneScale59(true,g.Pressure)-1)<1e-5 &&
                    Math.Abs(LoadGovernor.SceneScale59(false,g.Pressure)-.76*1)<1e-5,"scene scale / manual pressure");
                g.Configure(true,cap,120);for(int i=0;i<cap*30;i++)g.Frame(i%211==0?.48:1d/cap);C(g.Changes==0,"isolated stalls or noise");
                for(int i=0;i<cap*35;i++)g.Frame(1.65/cap);C(g.Pressure==2&&g.Changes==2,"sustained overload");
                C(Math.Abs(LoadGovernor.SceneScale59(true,g.Pressure)-.8)<1e-5 &&
                    Math.Abs(LoadGovernor.SceneScale59(false,g.Pressure)-.76*.8)<1e-5,"scene scale / sustained overload");
                g.BreakEvidence();for(int i=0;i<cap*29;i++)g.Frame(1d/cap);C(g.Pressure==2,"premature upgrade");
                for(int i=0;i<cap*8;i++)g.Frame(1d/cap);C(g.Pressure==1,"no trial recovery");
                C(Math.Abs(LoadGovernor.SceneScale59(true,g.Pressure)-.9)<1e-5 &&
                    Math.Abs(LoadGovernor.SceneScale59(false,g.Pressure)-.76*.9)<1e-5,"scene scale / no trial recovery");
                for(int i=0;i<cap*9;i++)g.Frame(1.5/cap);C(g.Pressure==2,"failed trial did not retract");
                int prev=g.Changes;for(int i=0;i<cap*55;i++)g.Frame(1d/cap);C(g.Changes==prev,"failed trial repeats too soon");
                for(int i=0;i<cap*130;i++)g.Frame(1d/cap);C(g.Pressure==0,"stable quality never restored");
                C(Math.Abs(LoadGovernor.SceneScale59(true,g.Pressure)-1)<1e-5 &&
                    Math.Abs(LoadGovernor.SceneScale59(false,g.Pressure)-.76*1)<1e-5,"scene scale / stable quality never restored");g.Configure(false,cap,120);C(!g.Enabled&&g.Pressure==0,"opt out");
            }
            var mobile=new LoadGovernor();mobile.Configure(true,120,60);for(int n=0;n<12000;n++)mobile.Frame(1d/60);C(mobile.Pressure==0,"60 Hz panel chased impossible 120");
        }
        static void Pilot(Trip t,int n)
        {
            if(t.CanCloseDoors){t.CloseDoors();return;}if(t.State!=RunState.Driving)return;if(t.CanServeGoal){t.OpenDoors();return;}if(n%10!=0)return;
            t.NextTarget(out float range,out int limit);double k=Math.Max(0,limit-3)/3.6;
            double v=Math.Min(Math.Sqrt(k*k+2*.58*Math.Max(0,range-2)),(t.Limit-3)/3.6);float e=(float)v-t.Speed;
            t.SetBrake(v==0?.8f:Math.Max(0f,-e*.75f));t.SetPower(Math.Max(0,e*.7f));
        }
        static void Replays()
        {
            int steps=0,runs=0,reloads=0;foreach(JourneyId j in Enum.GetValues(typeof(JourneyId)))
            {
                var baseline=new Trip(j);int n=0;while(!baseline.Finished && n<38000){Pilot(baseline,n++);baseline.Step();}
                var gold=baseline.Snapshot();C(baseline.State==RunState.Complete,"baseline did not complete");
                foreach(int hz in new[]{30,60,90,120})foreach(bool stress in new[]{false,true})
                {
                    var t=new Trip(j);var gov=new LoadGovernor();gov.Configure(true,hz,hz);int frames=0,step=0,tick1800=0;
                    var m=new PerformanceMeter();double wall=0;bool sawAdaptive=false;int reloadAt=900;
                    while(step<n)
                    {
                        // Rational 1800 Hz timeline; no render callback is allowed to perform a simulation Step.
                        int dt1800=(1800/hz)*(stress && frames/(hz*28)%2==1?2:1);tick1800+=dt1800;
                        wall+=dt1800/1800.0;double dt=m.Frame(wall);gov.Frame(dt);sawAdaptive|=gov.Pressure>0;
                        while(tick1800>=36&&step<n)
                        {
                            tick1800-=36;Pilot(t,step++);t.Step();
                            if(step==reloadAt && !t.Finished)
                            {
                                var rec=new RunRecord{Trip=t.Snapshot(),View=new ViewSnapshot{Ultra=true,FrameCap=hz}};
                                byte[] bytes=RunCodec.Encode(rec,3,reloads+1);
                                C(RunCodec.Decode(bytes,3,reloads+1,out var got,out var version)==DecodeStatus.Good&&version==RunCodec.Current,"reload wire");
                                C(Trip.TryRestore(got.Trip,out t)&&got.Trip.Equals(t.Snapshot())&&got.View.Ultra&&got.View.FrameCap==hz,"load changed settings/physics");
                                reloadAt+=4511;reloads++;m.Boundary(false);double prev=m.Wall.Read().Worst;wall+=73;
                                C(m.Wall.Read().Worst==prev,"pause mutated last frame statistics");m.Boundary(true);gov.BreakEvidence();
                            }
                        }
                        frames++;
                    }
                    C(t.Snapshot().Equals(gold)&&t.Score==baseline.Score&&sawAdaptive==stress,"graphics coupled to physics: "+j+" / "+hz);
                    steps+=step;runs++;
                }
            }
            Console.WriteLine($"PASS: {runs} full independent 30/60/90/120 × normal/stress × five journey replays, {steps} fixed 50 Hz steps, {reloads} codec reloads with 73 s simulated pause. Exact terminal snapshots/scores against continuous drives.");
        }
        internal static void HeatChecks64()
        {
            var h=new HeatControl64();
            foreach(int selected in new[]{30,60,90,120}){
                h.Select(HeatControl64.Off);
                h.Sample(4,0);
                C(h.Drive(selected,false)==selected,"opt out preserves selected FPS");
                h.Select(HeatControl64.Saving);
                C(h.Drive(selected,false)==Math.Min(60,selected),"saving never raises a cap");
                h.Select(HeatControl64.Balanced);
                h.Sample(3,0);
                C(h.Drive(selected,false)==Math.Min(90,selected),"thermal reduction");
                C(h.Drive(selected,true)<=60,"eco graphics remains independent");
            }
            h.Sample(1,3);
            h.Sample(-1,6);
            for(int t=9;t<54;t+=3){
                h.Sample(2,t);
                C(h.Drive(120,false)==90,"missing data breaks cooling evidence");
            }
            h.Sample(2,54);
            C(h.Drive(120,false)==120,"45 seconds restores preference");
            h.Sample(4,57);
            C(h.Drive(120,false)==30,"critical cap");
            h.Sample(0,60);h.BreakSamples();h.Sample(0,180);
            C(h.Drive(120,false)==30,"background gap cannot cool by itself");
            h.Select(HeatControl64.Balanced);
            h.Sample(2,0,399);C(h.Drive(120,false)==120,"keep high cadence");
            h.Sample(2,3,400);C(h.Drive(120,false)==90&&h.Drive(60,false)==60,"warm battery");
            C(h.LightAA && h.UnityCap(120,false,120)==120,"120 Hz must not divide to 60");
            C(h.UnityCap(120,false,0)==120 && h.UnityCap(120,false,89.9)==90,"wait for display confirmation");
            C(h.UnityCap(90,false,120)==90 && h.UnityCap(120,true,120)==60,"manual and eco caps");
            h.Sample(2,6,380);h.Sample(2,9);
            for(int t=12;t<57;t+=3)h.Sample(2,t,380);
            C(h.BatteryWarm,"missing temperature interrupts recovery");
            h.Sample(2,57,380);C(h.Drive(120,false)==120,"battery recovered");
            C(!h.LightAA,"restore MSAA after cooling");
            h.Sample(3,58,410);C(h.UnityCap(120,false,120)==90,"honour severe status");
            h.Sample(4,60,410);C(h.Drive(120,false)==30,"critical wins");
            h.Select(HeatControl64.Off);h.Sample(2,63,410);
            C(h.Drive(120,false)==120,"battery opt out");
            h.Select(99);
            C(h.Mode==HeatControl64.Off,"invalid preference");
            C(HeatControl64.Presentation(120,false,false,false)==30,"menu");
            C(HeatControl64.Presentation(120,false,true,false)==10,"pause");
            C(HeatControl64.Presentation(120,true,false,true)==10,"background");
            C(HeatControl64.Presentation(120,true,false,false)==120,"resume");
        }
        internal static void Run(){HeatChecks64();Windows();Hysteresis();Replays();Console.WriteLine($"PASS: {count} performance/state assertions (prescribed pacing, NOT measured Android FPS).");}
    }
}
