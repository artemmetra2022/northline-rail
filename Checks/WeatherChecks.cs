using System;
using System.IO;
namespace RailSim
{
    internal static class WeatherChecks
    {
        static int assertions;
        static void C(bool good,string why){assertions++;if(!good)throw new InvalidOperationException("Environment: "+why);}
        static float Distance(float px,float py,float a)
        {GlassKinematics.Blade(a,out float x,out float y,out float u,out float v);float dx=u-x,dy=v-y,t=Atmosphere.Unit(((px-x)*dx+(py-y)*dy)/(dx*dx+dy*dy));dx=px-x-t*dx;dy=py-y-t*dy;return (float)Math.Sqrt(dx*dx+dy*dy);}
        static int Sum(WindGlass map){int n=0;for(int y=0;y<GlassKinematics.Rows;y++)for(int x=0;x<GlassKinematics.Cols;x++)n+=map.Cell(x,y);return n;}
        static WeatherChoice Choice(WeatherKind sky,DayPart hour)=>new WeatherChoice{Sky=sky,Hour=hour};
        static Atmosphere Start(WeatherChoice c){var a=new Atmosphere();a.Set(c,true);return a;}
        static void Transitions()
        {
            foreach(WeatherKind sk in Enum.GetValues(typeof(WeatherKind)))foreach(DayPart t in Enum.GetValues(typeof(DayPart)))foreach(LampMode lamp in Enum.GetValues(typeof(LampMode)))
            foreach(bool head in new[]{false,true})foreach(bool cab in new[]{false,true})
            {
                var c=Choice(sk,t);c.Stations=lamp;c.HeadOff=head;c.CabOn=cab;C(WeatherChoice.TryUnpack(c.Packed,out var v)&&v.Equals(c),"preference round trip");
                var f=Atmosphere.Target(c);C(f.Valid && f.FogNear(false)<f.FogFar(false) && f.FogNear(true)<f.FogFar(true) && f.SunPower>0,"invalid preset");
                C(f.LampPower(lamp)>=0&&f.LampPower(lamp)<=1,"lamp level");
            }
            C(!WeatherChoice.TryUnpack(259,out _)&&WeatherChoice.TryUnpack(3,out var snow39)&&snow39.Sky==WeatherKind.Snow&&!WeatherChoice.TryUnpack(12,out _),"bad settings accepted");
            C(WeatherChoice.NextSky(WeatherKind.Snow)==WeatherKind.Fog &&
                WeatherChoice.NextSky(WeatherKind.Fog)==WeatherKind.Clear,"fog selector cycle");
            for(int packed=0;packed<256;packed++)
            {
                bool oldValid=((packed>>2)&3)<3 && ((packed>>4)&3)<3;
                bool valid=WeatherChoice.TryUnpack(packed,out var item);
                if(oldValid)C(valid && (int)item.Sky==(packed&3) && item.Packed==packed,"legacy weather byte");
                if(valid)C(item.Packed==packed,"weather byte alias");
            }
            var end=Choice(WeatherKind.Rain,DayPart.Night);float[] values=new float[3];int i=0;
            foreach(int fps in new[]{30,60,120})
            {
                var a=new Atmosphere();a.Set(end);var baseFrame=a.Frame;
                C(baseFrame.Equals(default(WeatherFrame)),"choice snapped instead of blending");
                float last=1.55f;for(int tick=0;tick<fps*5;tick++)
                {a.Step(1f/fps,1f/fps,0,false);var f=a.Frame;C(f.Valid&&f.SunPower<=last+.00001f&&f.SunPower>.08f,"sun discontinuity");last=f.SunPower;}
                values[i++]=a.Frame.Rain;C(a.Frame.Rain>.93f&&a.Frame.Wet<a.Frame.Rain,"wet surface response");
                var b=a.Snapshot();a.Set(Choice(WeatherKind.Cloud,DayPart.Dusk));C(a.Frame.Equals(b.Frame),"mid-transition jump");
                for(int s=0;s<fps*30;s++)a.Step(1f/fps,0,0,false);C(a.Frame.Cloud>.75f&&a.Frame.Rain<.001f&&a.Frame.Dusk>.99f&&a.Frame.Night<.001f,"overcast dusk");
                var before=a.Snapshot();a.Step(0,0,0,true);C(before.Equals(a.Snapshot()),"paused rain moved");
            }
            C(Math.Abs(values[0]-values[2])<.00002f,"display rate changed transition");
        }
        static void Glass()
        {
            int finalWet=0,finalClean=0,border=0;
            foreach(int fps in new[]{30,60,120})
            {
                var a=Start(Choice(WeatherKind.Rain,DayPart.Night));float dt=1f/fps;
                for(int i=0;i<fps*6;i++)a.Step(dt,dt,0,false);
                C(Sum(a.Glass)==255*WindGlass.Cells,"windshield did not get wet");
                float phase=0;int samples=(int)Math.Ceiling(fps/GlassKinematics.Rate);
                for(int i=0;i<samples;i++){a.Step(dt,dt,phase,true);phase=GlassKinematics.PhaseAfter(phase,true,dt);}
                int wet=0,clean=0,edge=0;
                for(int y=0;y<GlassKinematics.Rows;y++)for(int x=0;x<GlassKinematics.Cols;x++)
                {
                    float gx=(x+.5f)*2*GlassKinematics.HalfWidth/GlassKinematics.Cols-GlassKinematics.HalfWidth,gy=(y+.5f)*GlassKinematics.Height/GlassKinematics.Rows;
                    float dist=9;for(int k=0;k<=500;k++)dist=Math.Min(dist,Distance(gx,gy,k*.1f));
                    byte w=a.Glass.Cell(x,y);
                    if(dist>.037f){C(w==255,"unswept area cleared");wet++;}
                    else if(dist<.026f){C(w<100,"swept area remained opaque");clean++;}
                    else edge++;
                }
                C(wet>54&&clean>60,"whole windscreen secretly cleared");finalWet=wet;finalClean=clean;border=edge;
                var before=a.Snapshot();var t=new Trip(JourneyId.Coast705);var r=new RunRecord{Trip=t.Snapshot(),View=new ViewSnapshot{FrameCap=60,Wipers=true,Sweep=phase,Weather=before}};
                var bytes=RunCodec.Encode(r,2,7);C(bytes.Length<RunCodec.MaxBytes&&bytes.Length>WindGlass.Cells,"wet map byte budget");
                C(RunCodec.Decode(bytes,2,7,out var v,out var ver)==DecodeStatus.Good&&ver==RunCodec.Current&&v.View.Equals(r.View),"weather snapshot");var replay=new Atmosphere();replay.Restore(v.View.Weather);
                for(int i=0;i<fps*3;i++){a.Step(dt,dt,phase,true);replay.Step(dt,dt,phase,true);phase=GlassKinematics.PhaseAfter(phase,true,dt);}
                C(a.Snapshot().Equals(replay.Snapshot()),"resumed wipe diverged");
                // Switching off mid-stroke parks the blade, not an instant reset.
                for(int i=0;i<fps*2 && phase>0;i++){a.Step(dt,dt,phase,false);phase=GlassKinematics.PhaseAfter(phase,false,dt);}
                C(phase==0,"did not park");int old=Sum(a.Glass);for(int i=0;i<fps*6;i++)a.Step(dt,dt,0,false);
                C(Sum(a.Glass)>old && Sum(a.Glass)==255*WindGlass.Cells,"parked wiper kept wiping");
                a.Set(default,true);for(int i=0;i<fps*22;i++)a.Step(dt,dt,0,false);C(!a.Glass.Visible&&a.Snapshot().Glass==null,"dry geometry stayed active");
                var invalid=before;invalid.Glass="corrupt";C(!invalid.Valid,"invalid wipe saved");invalid=before;invalid.Frame.Wet=float.NaN;C(!invalid.Valid,"invalid wetness");
            }
            var h=Start(Choice(WeatherKind.Rain,DayPart.Day));h.Step(7,7,0,false);h.Step(0,1.8f,0,true);C(Sum(h.Glass)<255*WindGlass.Cells && Sum(h.Glass)>8000,"long frame stalled wipe");
            Console.WriteLine($"PASS: physical blade history, 30/60/120 display FPS; per 384-cell mirrored pane {finalWet} definitely unswept, {finalClean} definitely wiped, {border} boundary samples. Clear strip rewets, dry glass culled.");
        }
        static void Pilot(Trip t,int step)
        {
            if(t.CanCloseDoors){t.CloseDoors();return;}if(t.State!=RunState.Driving)return;
            if(t.CanServeGoal){t.OpenDoors();return;}if(step%10!=0)return;
            t.NextTarget(out float range,out int limit);double k=Math.Max(0,limit-3)/3.6;
            double v=Math.Min(Math.Sqrt(k*k+2*.58*Math.Max(0,range-2)),(t.Limit-3)/3.6);float error=(float)v-t.Speed;
            t.SetBrake(v==0?.8f:Math.Max(0f,-error*.75f));t.SetPower(Math.Max(0f,error*.7f));
        }
        static void JourneyIsolation()
        {
            int steps=0;foreach(JourneyId j in Enum.GetValues(typeof(JourneyId)))
            {
                var t=new Trip(j);var baseline=new Trip(j);var a=new Atmosphere();float phase=0;
                for(int n=0;n<36000&&!t.Finished;n++)
                {
                    if(n%317==0){int k=n/317;a.Set(new WeatherChoice{Sky=(WeatherKind)(k%5),Hour=(DayPart)((k/5)%3),Stations=(LampMode)((k+1)%3),HeadOff=(k%2==0),CabOn=(k%3==0)});}
                    Pilot(t,n);Pilot(baseline,n);bool wipe=n/383%2==0;
                    a.Step(Trip.StepSeconds,Trip.StepSeconds,phase,wipe);phase=GlassKinematics.PhaseAfter(phase,wipe,Trip.StepSeconds);
                    t.Step();baseline.Step();C(t.Snapshot().Equals(baseline.Snapshot()),"weather changed route "+j);
                    if(n%937==0 && !t.Finished)
                    {
                        var r=new RunRecord{Trip=t.Snapshot(),View=new ViewSnapshot{FrameCap=120,Weather=a.Snapshot(),Wipers=wipe,Sweep=phase}};
                        var b=RunCodec.Encode(r,3,n+1);C(RunCodec.Decode(b,3,n+1,out var got,out _)==DecodeStatus.Good&&got.View.Equals(r.View),"weather-bearing route restore");
                        C(Trip.TryRestore(got.Trip,out t),"route lost");var restored=new Atmosphere();restored.Restore(got.View.Weather);a=restored;
                    }
                    steps++;
                }
                C(t.State==RunState.Complete&&t.Score==baseline.Score,"route incomplete "+j);
            }
            Console.WriteLine($"PASS: all services driven under rotating fifteen weather/time selections; {steps} exact physics steps against a no-weather baseline, with weather-bearing checkpoint reloads. Same schedules and scores.");
        }
        internal static void Run(){assertions=0;Transitions();Glass();JourneyIsolation();Console.WriteLine($"PASS: {assertions} weather/visibility/save assertions, 15 sky/time combinations, independent switches and full wet-map resume.");}
    }
}
