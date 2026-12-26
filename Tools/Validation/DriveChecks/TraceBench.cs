using System;
using System.IO;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
namespace RailSim
{
    // Real elapsed and thread CPU clocks for this host-only workload. No GPU,
    // rendering, frame pacing, present wait, Unity native engine or Android.
    static class TraceBench
    {
        [StructLayout(LayoutKind.Sequential)]struct Spec{public long Sec,Nsec;}
        [DllImport("libc",EntryPoint="clock_gettime")]static extern int Clock(int kind,out Spec value);
        static bool threadClock;static long Cpu(){if(!threadClock)return 0;return Clock(3,out var t)==0?t.Sec*1000000000+t.Nsec:-1;}
        static void Pilot(Trip t,int n)
        {
            if(t.CanCloseDoors){t.CloseDoors();return;}if(t.State!=RunState.Driving)return;if(t.CanServeGoal){t.OpenDoors();return;}if(n%10!=0)return;
            t.NextTarget(out float range,out int limit);double k=Math.Max(0,limit-3)/3.6;
            double v=Math.Min(Math.Sqrt(k*k+2*.58*Math.Max(0,range-2)),(t.Limit-3)/3.6);float e=(float)v-t.Speed;
            t.SetBrake(v==0?.8f:Math.Max(0f,-e*.75f));t.SetPower(Math.Max(0,e*.7f));
        }
        static readonly double[] wall=new double[90000],cpu=new double[90000];static double sink;
        static string Num(double n)=>n.ToString("0.000",CultureInfo.InvariantCulture);
        static string Quantiles(double[] data,int n,double total)
        {Array.Sort(data,0,n);return Num(total/n)+","+Num(data[(int)Math.Ceiling(.95*n)-1])+","+Num(data[(int)Math.Ceiling(.99*n)-1]);}
        static string Sim(int hz,bool stress,JourneyId j,int repetition,bool empty=false,bool warm=false,bool baseline=false)
        {
            var t=new Trip(j);var a=new Atmosphere();var original=new ReferenceAtmosphere();var weather=new WeatherChoice{Sky=stress?WeatherKind.Rain:WeatherKind.Clear,Hour=stress?DayPart.Night:DayPart.Day};a.Set(weather,true);original.Set(weather,true);
            var governor=new LoadGovernor();governor.Configure(true,hz,120);var meter=new PerformanceMeter();double now=1;int n=0,f=0,phase600=0,dt600=600/hz;float wipe=0,dt=1f/hz;
            long allocated=0;double sum=0,cSum=0;
            while(!t.Finished && (empty||warm?f<5000:f<wall.Length))
            {
                double d=dt;long mem=GC.GetAllocatedBytesForCurrentThread(),c=Cpu(),w=Stopwatch.GetTimestamp();
                if(!empty){
                    phase600+=dt600;while(phase600>=12 && !t.Finished){phase600-=12;Pilot(t,n++);t.Step();}
                    if(baseline)original.Step(dt,dt,wipe,stress);else a.Step(dt,dt,wipe,stress);wipe=GlassKinematics.PhaseAfter(wipe,stress,dt);
                    var stop=PassengerFlow.Nearest(t,t.Position);if(stop!=PlatformStop.None && Math.Abs(t.Position-CapePlan.MarkOf(stop))<374){
                        for(int i=0;i<PassengerFlow.Slots;i++){var p=PassengerFlow.Sample(t,stop,i,t.Position,phase600/12f);sink+=p.X+p.S*.00001;}}
                    now+=d;governor.Frame(meter.Frame(now));sink+=baseline?original.Glass.Cell(4,4)+original.Frame.Wet:a.Glass.Cell(4,4)+a.Frame.Wet;
                }
                long we=Stopwatch.GetTimestamp(),ce=Cpu();allocated+=GC.GetAllocatedBytesForCurrentThread()-mem;
                wall[f]=(we-w)*(1000000.0/Stopwatch.Frequency);cpu[f]=threadClock?(ce-c)/1000d:0;
                sum+=wall[f];cSum+=cpu[f];f++;
            }
            if(!empty&&!warm&&t.State!=RunState.Complete)throw new InvalidOperationException("Profiling route failed: "+j);
            return $"{repetition},{j},{hz},"+(empty?"timer-control":stress?"rain-night-wipers":"clear-day")+","+f+","+n+","+t.Score+","+Quantiles(wall,f,sum)+","+(threadClock?Quantiles(cpu,f,cSum):",,")+","+allocated;
        }
        internal static void Run(string path)
        {
            threadClock=RuntimeInformation.IsOSPlatform(OSPlatform.Linux)&&IntPtr.Size==8&&CpuAvailable();
            Sim(120,true,JourneyId.Meet707,0,false,true);Sim(60,false,JourneyId.Clear,0,false,true);
            Sim(120,true,JourneyId.Meet707,0,false,true,true);
            using(var output=File.CreateText(path))
            using(var prior=File.CreateText(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path)),Path.GetFileNameWithoutExtension(path)+"-v027.csv")))
            {
                string header="repeat,journey,scheduled_hz,scene,work_items,physics_steps,score,wall_mean_us,wall_p95_us,wall_p99_us,thread_mean_us,thread_p95_us,thread_p99_us,managed_bytes";
                output.WriteLine(header);prior.WriteLine(header);output.WriteLine(Sim(60,false,JourneyId.Clear,0,true));prior.WriteLine(Sim(60,false,JourneyId.Clear,0,true));
                for(int rep=0;rep<3;rep++)for(int k=0;k<3;k++)foreach(bool wet in new[]{false,true})for(int j=0;j<5;j++)
                {
                    int hz=new[]{30,60,120}[(k+rep)%3];var route=(JourneyId)((j+rep)%5);
                    for(int v=0;v<2;v++){bool baseline=((v+rep+k+j)&1)!=0;
                        (baseline?prior:output).WriteLine(Sim(hz,wet,route,rep+1,false,false,baseline));}
                }
            }
            Console.WriteLine("PASS: real managed host elapsed/thread CPU workloads written to "+path+"; consumed checksum "+Num(sink)+". Not Android/Unity FPS.");
        }
        static bool CpuAvailable(){try{return Clock(3,out _) == 0;}catch(EntryPointNotFoundException){return false;}catch(DllNotFoundException){return false;}}
    }
}
