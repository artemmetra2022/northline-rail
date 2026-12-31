using System;
using System.Collections.Generic;
namespace RailSim
{
    // Android mode dimensions are physical pixels, not Unity's render/window size.
    public struct DisplayMode34
    {
        public readonly int Id, Width, Height;
        public readonly double Hz;
        public DisplayMode34(int id,int width,int height,double hz){Id=id;Width=width;Height=height;Hz=hz;}
        public bool Valid=>Id>0&&Width>0&&Height>0&&Hz>0&&Hz<=1000&&!double.IsNaN(Hz);
        public bool SameSize(DisplayMode34 other)=>Width==other.Width&&Height==other.Height;
    }
    public struct DisplayChoice34
    {
        public readonly int ModeId;
        public readonly double HintHz, BestKnownHz;
        public DisplayChoice34(int id,double hint,double best){ModeId=id;HintHz=hint;BestKnownHz=best;}
    }
    public static class DisplayModePolicy34
    {
        public static double Cadence(int target,double hz)
        {
            if(hz<=0||hz>1000||double.IsNaN(hz))return 0;
            target=RenderBudget.ValidRate(target);
            // Near-nominal rates (59.94/119.88) should not cause spurious halving.
            return hz/Math.Max(1,Math.Ceiling(hz/(target+.25)-1e-8));
        }
        public static DisplayChoice34 Choose(int target,int sdk,DisplayMode34 current,IEnumerable<DisplayMode34> modes)
        {
            target=RenderBudget.ValidRate(target);
            DisplayMode34 best=default;
            double bestCadence=0;
            if(current.Valid&&modes!=null)foreach(var m in modes)
            {
                // Do not request a different physical resolution even if it advertises 120 Hz.
                if(!m.Valid||!m.SameSize(current))continue;
                double cadence=Cadence(target,m.Hz);
                if(!best.Valid||cadence>bestCadence+.25||Math.Abs(cadence-bestCadence)<=.25&&
                    (m.Hz<best.Hz-.25||Math.Abs(m.Hz-best.Hz)<=.25&&
                    (m.Id==current.Id||best.Id!=current.Id&&m.Id<best.Id)))
                {best=m;bestCadence=cadence;}
            }
            // On API 34+ a plain preferredRefreshRate may be any intended rate, including
            // ARR/app-override rates not enumerated as a mode. Keep a strong, exact same-size
            // 90/120 Hz mode vote when available; lower targets are cadence requests.
            if(sdk>=34 && ((target!=120&&target!=90)||!best.Valid||Math.Abs(best.Hz-target)>.25))
                return new DisplayChoice34(0,target,best.Valid?best.Hz:0);
            if(best.Valid)return new DisplayChoice34(best.Id,0,best.Hz);
            // Before 34 only enumerated rates are valid preferences. No guessed mode ID.
            return new DisplayChoice34(0,0,0);
        }
    }
}
