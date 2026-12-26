using System;
namespace RailSim
{
    internal static class CabInteractionChecks30
    {
        static int tests;
        static void Q(bool ok,string s){tests++;if(!ok)throw new InvalidOperationException("Desk input: "+s);}
        internal static void Run()
        {
            foreach(int rate in new[]{30,60,120})
            {
                var g=new CabGestures();g.Begin(1,CabControl.Brake,10,20,.3333f,3);
                g.Advance(1,11,21,false,false,out var m,3.01);Q(!m.SetLever,"jitter changed model");
                g.Advance(1,10,20,true,false,out m,4);Q(!m.SetLever,"release rounded a stationary physical control");
                g.Begin(2,CabControl.Power,0,0,.2f);int changes=0;float last=.2f;
                for(int f=1;f<=rate*2;f++)
                {g.Advance(2,2,145f*f/(rate*2),f==rate*2,false,out m);if(m.SetLever){Q(m.LeverValue>last,"duplicate command");last=m.LeverValue;changes++;}}
                Q(last==1&&changes<=16,"different input range at "+rate);
                g.Begin(3,CabControl.Emergency,0,0,0,88);g.Advance(3,.5f,-.5f,true,false,out m,88.59);Q(m.Tap&&!m.Armed,"short press armed emergency");
                g.Begin(3,CabControl.Emergency,0,0,0,88);g.Advance(3,.5f,-.5f,true,false,out m,88.61);Q(m.Tap&&m.Armed,"deliberate hold did not arm");
                g.Begin(3,CabControl.Emergency,0,0,0,88);g.Advance(3,14,0,false,false,out m,88.23);g.Advance(3,0,0,true,false,out m,89);Q(!m.Tap,"swipe became emergency");
                g.Begin(4,CabControl.Brake,0,0,.35f);g.Begin(5,CabControl.Brake,0,0,.35f);g.Advance(5,0,100,true,false,out m);Q(!m.SetLever,"second finger stole the brake");
                g.Clear();Q(!g.Advance(4,0,100,true,false,out m),"pause/reset retained old finger");
            }
            var rnd=new Random(300);for(int i=0;i<5000;i++)
            {
                float a=(float)rnd.NextDouble()*6.28f,theta=a+.35f+(float)rnd.NextDouble()*2.38f;
                float r=2+(float)rnd.NextDouble()*128,t=2+(float)rnd.NextDouble()*100,scale=.48f+(float)rnd.NextDouble()*2.7f;
                bool ok=DeskPatch30.Create(100,200,r*(float)Math.Cos(a),r*(float)Math.Sin(a),t*(float)Math.Cos(theta),t*(float)Math.Sin(theta),scale,out var p);
                Q(ok && p.MinSpan>=43.998 && p.Cost(100,200)==0,"minimum width or orientation");
                Q(p.Cost(100+p.HX*.5f+p.VX*.5f,200+p.HY*.5f+p.VY*.5f)<.502&&p.Cost(100+2*p.VX,200+2*p.VY)>1,"oriented patch inverted");
            }
            Q(!DeskPatch30.Create(0,0,10,0,10,0,1,out _),"edge-on button clickable");
            Console.WriteLine($"PASS: {tests} desk projection, capture, brake interlock/hold and 30/60/120 input assertions; taps leave analog command unchanged.");
        }
    }
}
