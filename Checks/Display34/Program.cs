using System;
using RailSim;
using UnityEngine;
static class Program
{
    static int checks;
    static void Check(bool condition,string label){checks++;if(!condition)throw new Exception(label);Console.WriteLine("PASS "+label);}
    static DisplayMode34 M(int id,double hz,int width=1080,int height=2400)=>new DisplayMode34(id,width,height,hz);
    static void Advance(MobileDisplay d){Time.realtimeSinceStartupAsDouble+=2.1;d.Poll();FakeDevice.Flush();}
    static void Main()
    {
        var modes=new[]{M(8,144,1440,3200),M(1,60),M(2,90),M(3,119.88),M(4,144)};
        var current=modes[1];
        Check(DisplayModePolicy34.Choose(90,35,current,modes).ModeId==2,"balanced 90 Hz same-size mode");
        Check(DisplayModePolicy34.Choose(90,35,current,new[]{current,M(3,120)}).HintHz==90,"no forced 90 mode when unavailable");
        Check(DisplayModePolicy34.Choose(120,35,current,modes).ModeId==3,"same-size 119.88 Hz Android 35 vote");
        Check(DisplayModePolicy34.Choose(120,26,current,modes).ModeId==3,"Android 26 120 explicit mode");
        Check(DisplayModePolicy34.Choose(30,26,current,modes).ModeId==1,"30 cap uses lowest matching 60 Hz");
        Check(DisplayModePolicy34.Choose(60,33,current,modes).ModeId==1,"60 cap replaces high mode");
        Check(DisplayModePolicy34.Choose(30,35,current,modes).HintHz==30,"API34+ 30 preferred rate (no forced mode)");
        Check(DisplayModePolicy34.Choose(60,35,current,modes).HintHz==60,"API34+ 60 preferred rate (no forced mode)");
        var missing=new[]{modes[0],M(1,60),M(2,90),M(4,144)};
        var a=DisplayModePolicy34.Choose(120,35,current,missing);
        Check(a.ModeId==0&&a.HintHz==120&&a.BestKnownHz==90,"API34+ unseen 120 mode: valid window rate, fallback 90 cadence");
        Check(DisplayModePolicy34.Choose(120,33,current,missing).ModeId==2,"API33 best cadence is 90, not 144/2");
        Check(DisplayModePolicy34.Choose(120,33,current,new[]{modes[0]}).ModeId==0,"Never switch resolution to get high refresh");
        Check(DisplayModePolicy34.Choose(120,35,default,null).HintHz==120,"Unknown active display: rate hint only");
        Check(DisplayModePolicy34.Choose(30,35,current,new[]{M(9,double.NaN)}).HintHz==30,"Invalid reported mode safe fallback");
        Check(Math.Abs(DisplayModePolicy34.Cadence(60,119.88)-59.94)<.001,"Fractional refresh divisor");
        Check(Math.Abs(DisplayModePolicy34.Cadence(120,144)-72)<.001,"Nondivisor 144 Hz cadence");
        FakeDevice.Current=current;FakeDevice.Modes=modes;FakeDevice.ActiveHz=60;
        using(var d=new MobileDisplay())
        {
            d.Apply(120);Check(FakeDevice.WindowMode==0&&Application.targetFrameRate==120&&d.State.Status==DisplayRequestStatus34.Pending,"Unity target immediate, Android pref deferred");
            FakeDevice.Flush();Check(FakeDevice.WindowMode==3&&d.State.WindowModeId==3&&d.State.ActiveHz==60&&d.State.ModeHz==60,"window vote not proof of actual display refresh");
            int writes=FakeDevice.Sets;Advance(d);Advance(d);Advance(d);
            Check(FakeDevice.Sets==writes&&d.State.ActiveHz==60,"ignored vote never retried just for low active rate");
            FakeDevice.WindowMode=0;Advance(d);Check(FakeDevice.WindowMode==3,"bounded rewrite if attributes overwritten");
            FakeDevice.WindowMode=0;Advance(d);Check(FakeDevice.WindowMode==0&&d.State.Detail.Length>0,"no unbounded Swappy preference fight");
            FakeDevice.Rotation=1;Advance(d);Check(FakeDevice.WindowMode==3,"orientation changes reset bounded preference scope");
            d.Apply(120);d.Apply(30);d.Apply(60);Check(FakeDevice.Queue.Count==1,"rapid cap changes coalesced");FakeDevice.Flush();
            Check(d.State.Target==60&&FakeDevice.WindowMode==0&&FakeDevice.WindowRate==60,"stale 120 request cannot win");
            d.Apply(120);d.SetForeground(false);FakeDevice.Flush();Check(d.State.Status==DisplayRequestStatus34.Background&&FakeDevice.WindowMode==0&&Application.targetFrameRate==120,"background clears owned preference but preserves cap");
            d.SetForeground(true);FakeDevice.Flush();Check(d.State.WindowModeId==3&&d.State.Target==120,"resume reapplies current request");
            FakeDevice.ActiveHz=60;FakeDevice.Current=modes[3];FakeDevice.PowerSave=true;Advance(d);
            Check(d.State.ModeHz>119&&d.State.ActiveHz==60&&d.State.PowerSave==true&&d.State.ThermalStatus==3,"mode and app cadence independent; optional system status separate");
            FakeDevice.Current=M(9,60,1440,3200);Advance(d);
            Check(d.State.WindowModeId==0&&d.State.WindowRate==120,"changed resolution invalidates old mode ID");
            d.Dispose();FakeDevice.Flush();Check(d.State.Status==DisplayRequestStatus34.Background&&FakeDevice.WindowMode==0&&FakeDevice.WindowRate==0,"dispose restores owned window vote");
        }
        FakeDevice.Attached=false;
        using(var d=new MobileDisplay())
        {
            d.Apply(120);FakeDevice.Flush();Check(d.State.Status==DisplayRequestStatus34.Pending,"attachment deferred");
            FakeDevice.Attached=true;FakeDevice.Current=current;Advance(d);Check(d.State.ChosenModeId==3,"poll recovers after attachment");
        }
        FakeDevice.Flush();Console.WriteLine($"PASS {checks} synthetic policy/lifecycle checks; not device evidence");
    }
}
