using System;
namespace RailSim {
    // All limits are the lower ends of 100 metre landscape cells.
    internal readonly struct StandWindow72 {
        internal readonly int Centre,Low,High;
        internal StandWindow72(float s,int reach,int first,int end,int stride){
            int at=first+(int)Math.Floor((s-first)/stride)*stride;
            Centre=Math.Max(first,Math.Min(at,end-stride));
            Low=Math.Max(first,Centre-reach);High=Math.Min(end-stride,Centre+reach);
        }
    }
}
