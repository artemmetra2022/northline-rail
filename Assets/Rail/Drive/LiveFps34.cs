using System;
namespace RailSim
{
    // Estimates completed *game-update intervals*, never target rate or display Hz.
    // O(1) per sample, no sort/render query/allocation on this measurement path.
    public sealed class LiveFps34
    {
        public const double Window=.5d;
        int frames;double seconds;
        public bool Ready {get;private set;}
        public double Actual {get;private set;}
        public void Boundary(){frames=0;seconds=0;Ready=false;Actual=0;}
        public bool Add(double dt)
        {
            if(!(dt>0)||double.IsInfinity(dt))return false;
            frames++;seconds+=dt;
            if(seconds+1e-10<Window)return false;
            Actual=frames/seconds;Ready=true;frames=0;seconds=0;return true;
        }
    }
}
