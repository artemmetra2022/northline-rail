using System;
namespace RailSim
{
    // Bounded 12-second active rolling window. A single genuine slow frame
    // remains observable even when longer than the entire window.
    public struct TimingStats
    {
        public int Count;
        public double Mean,P95,P99,Worst;
        public double Fps=>Mean>0?1000/Mean:0;
    }
    public sealed class FrameWindow
    {
        public const int Capacity=1536;public const double Span=12;
        readonly double[] value=new double[Capacity],end=new double[Capacity],sort=new double[Capacity];
        int first,count;double sum;
        internal static bool Positive(double x)=>x>0 && !double.IsInfinity(x);
        public void Clear(){first=count=0;sum=0;}
        void Pop(){sum-=value[first];first=(first+1)%Capacity;if(--count==0)sum=0;}
        public void Trim(double now){while(count>0 && end[first]<=now-Span)Pop();}
        public void Add(double now,double ms)
        {
            if(!Positive(ms))return;
            Trim(now);if(count==Capacity)Pop();int at=(first+count)%Capacity;
            end[at]=now;value[at]=ms;sum+=ms;count++;
        }
        public TimingStats Read()
        {
            if(count==0)return default;
            int k=Math.Min(count,Capacity-first);Array.Copy(value,first,sort,0,k);
            if(k<count)Array.Copy(value,0,sort,k,count-k);
            Array.Sort(sort,0,count);
            return new TimingStats{Count=count,Mean=sum/count,P95=sort[(int)Math.Ceiling(.95*count)-1],P99=sort[(int)Math.Ceiling(.99*count)-1],Worst=sort[count-1]};
        }
    }

    public sealed class PerformanceMeter
    {
        public readonly FrameWindow Wall=new FrameWindow(),Main=new FrameWindow(),Gpu=new FrameWindow();
        double last;bool running;ulong nativeStamp;int captures;
        // Never time across suspension, resume, menu rebuild, checkpoint load or target change.
        public void Boundary(bool clear)
        {
            running=false;captures=0;
            if(clear){Wall.Clear();Main.Clear();Gpu.Clear();}
        }
        public double Frame(double now)
        {
            if(double.IsNaN(now)||double.IsInfinity(now)||now<0){Boundary(false);return 0;}
            double dt=running?now-last:0;
            if(running && now<last){Boundary(true);dt=0;}
            last=now;running=true;if(captures<10)captures++;
            if(dt<=0)return 0;
            Wall.Add(now,1000*dt);Main.Trim(now);Gpu.Trim(now);return dt;
        }
        public bool Native(ulong start,double cpuMainMs,double gpuMs)
        {
            // The API can return the same delayed capture more than once.
            // A zero stamp cannot be de-duplicated: leave these counters unknown.
            if(start==0 || start<=nativeStamp)return false;
            nativeStamp=start;
            // Do not mix delayed data from the previous segment with this one.
            if(!running||captures<=8)return false;
            Main.Add(last,cpuMainMs);Gpu.Add(last,gpuMs);
            return FrameWindow.Positive(cpuMainMs)||FrameWindow.Positive(gpuMs);
        }
    }

    public sealed class LoadGovernor
    {
        public bool Enabled{get;private set;}
        public int Pressure{get;private set;}
        public int Changes{get;private set;}
        public int Cap{get;private set;}=60;
        public double Cadence{get;private set;}=60;
        double span,active,holdUntil,probeAt=-1000;int frames,late,bad,good,penalty;
        public static float SceneScale59(bool ultra,int pressure)
        {
            float profile=ultra?1f:.76f;
            return profile*(pressure>=2?.80f:pressure==1?.90f:1f);
        }
        // Android derives achievable pacing from a divisor of the current native refresh.
        // Fractional modes such as 59.94 are nominally 60; don't divide them by two.
        public static double DisplayCadence(int cap,double hz)
        {
            cap=RenderBudget.ValidRate(cap);if(!FrameWindow.Positive(hz)||hz<10||hz>1000)return cap;
            double nominal=Math.Abs(hz-Math.Round(hz))<.2?Math.Round(hz):hz;
            return hz/Math.Max(1,Math.Ceiling(nominal/cap));
        }
        public void Configure(bool enabled,int cap,double hz)
        {
            Enabled=enabled;Cap=RenderBudget.ValidRate(cap);Cadence=DisplayCadence(Cap,hz);
            Pressure=Changes=penalty=0;holdUntil=active=0;probeAt=-1000;BreakEvidence();
        }
        public void BreakEvidence(){span=0;frames=late=bad=good=0;}
        // Non-overlapping windows; isolated stalls are retained in diagnostics
        // but never manufacture several poor windows. No managed allocations.
        public bool Frame(double seconds)
        {
            if(!Enabled || !FrameWindow.Positive(seconds))return false;
            active+=seconds;span+=seconds;frames++;if(seconds*Cadence>1.17)late++;
            if(span<2)return false;
            double ratio=span*Cadence/frames;
            bool slow=ratio>1.19 && 4L*late>=frames,steady=ratio<=1.065 && 20L*late<=frames;
            span=0;frames=late=0;
            bad=slow?bad+1:0;good=steady?good+1:0;
            if(active<holdUntil)return false;
            if(bad>=3 && Pressure<2)
            {
                if(active-probeAt<25)penalty=Math.Min(3,penalty+1);
                Pressure++;Changes++;holdUntil=active+8;probeAt=-1000;bad=good=0;return true;
            }
            // Timed quality probe, since target-limited wall time alone cannot
            // distinguish spare GPU headroom. Failed probes exponentially back off.
            if(good>=(16<<penalty) && Pressure>0)
            {Pressure--;Changes++;probeAt=active;holdUntil=active+6;bad=good=0;return true;}
            return false;
        }
    }
}
