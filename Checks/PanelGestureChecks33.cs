using System;
namespace RailSim
{
    internal static class PanelGestureChecks33
    {
        internal static void Run()
        {
            int n=0;void Check(bool v,string what){n++;if(!v)throw new InvalidOperationException(what);}
            foreach(int hz in new[]{30,60,120}){
                foreach(bool stopped in new[]{false,true})foreach(bool startedEmergency in new[]{false,true}){
                    var g=new CabGestures();g.Begin(5,CabControl.Emergency,0,0,0,0,startedEmergency,stopped);
                    int fired=0;for(int i=0;i<=hz;i++){
                        double t=(double)i/hz;g.Advance(5,0,0,false,false,out var m,t);
                        if(g.FireHold33(5,CabControl.Emergency,t,out var h)){
                            fired++;Check(t>=.6&&h.EmergencyWasActive==startedEmergency,"early/incorrect arm");
                            Check(h.Armed==(!startedEmergency||stopped),"moving press may not reset when train subsequently stops");
                        }
                    }
                    Check(fired==1,"hold fired repeatedly");
                    g.Advance(5,0,0,true,false,out var released,1.05);Check(!released.Tap,"emergency hold applied and reset on same release");
                }
                var horn=new CabGestures();horn.Begin(1,CabControl.Horn,0,0,0,0);
                horn.Begin(2,CabControl.Horn,0,0,0,0);int plays=0;
                for(int i=0;i<hz*2;i++)for(int finger=1;finger<=2;finger++)
                    if(horn.FireHold33(finger,CabControl.Horn,(double)i/hz,out var m))plays++;
                Check(plays==1,"duplicate horn from hold or second finger");horn.Advance(1,0,0,true,false,out var end,2);Check(!end.Tap,"horn release double-fired");
                horn.Advance(2,0,0,true,false,out end,2);Check(!end.Tap,"second-finger click");
                horn.Begin(1,CabControl.Horn,0,0,0,0);horn.Advance(1,15,0,false,false,out var pan,.05);
                Check(pan.PanX!=0&&!horn.FireHold33(1,CabControl.Horn,.5,out _),"swipe became a horn");
                horn.Clear();Check(!horn.FireHold33(1,CabControl.Horn,.6,out _),"cleared hold remained active");
            }
            Console.WriteLine("PASS "+n+" panel33 timing/intent assertions at 30/60/120 input cadence: emergency reset requires initial stopped intent, held releases and extra fingers consume once.");
        }
    }
}
