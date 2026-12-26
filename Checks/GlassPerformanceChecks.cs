using System;
namespace RailSim
{
    internal static class GlassPerformanceChecks
    {
        internal static void Run()
        {
            var a=new WindGlass();var b=new ReferenceGlass();var r=new Random(3812);float phase=0;int count=0,saved=0,stages=0;
            foreach(int rate in new[]{30,60,120})foreach(int workload in new[]{0,1,2})for(int tick=0;tick<3400;tick++)
            {
                bool on=workload==1 || workload==2 && (tick/87)%3!=0;float rain=workload==1?1:(tick/175)%3==0?0:(float)r.NextDouble();
                float dt=tick%199==0?.63f:tick%163==0?0:(.93f+.14f*(float)r.NextDouble())/rate;
                if(tick%299==0)
                {string map=a.RecordMap();float drop=a.Deposit;a.Restore(map,drop);b.Restore(map,drop);}
                int rev=a.Revision,baseRev=b.Revision;
                a.Step(dt,rain,phase,on);b.Step(dt,rain,phase,on);phase=GlassKinematics.PhaseAfter(phase,on,dt);
                if(a.Visible!=b.Visible||a.Deposit!=b.Deposit)throw new InvalidOperationException("Film state diverged");
                for(int y=0;y<GlassKinematics.Rows;y++)for(int x=0;x<GlassKinematics.Cols;x++)
                {if(a.Cell(x,y)!=b.Cell(x,y))throw new InvalidOperationException("Pixel diverged");count++;}
                if(a.Revision==rev && b.Revision!=baseRev)saved++;stages++;
            }
            if(saved<1200)throw new InvalidOperationException("No-op revision tracking ineffective");
            Console.WriteLine($"PASS: {count} bit-exact real windshield texels vs immutable 0.2.7 oracle, {stages} variable-rate frames, {saved} unchanged-map revisions no longer invalidated (not a device upload/FPS claim).");
        }
    }
}
