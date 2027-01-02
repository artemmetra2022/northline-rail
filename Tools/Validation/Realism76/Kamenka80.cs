using System;
namespace RailSim {
    static partial class Simulation76 {
        const string Ermak80="KAUBUPNFUTCGUBP";
        static void Kamenka80(){
            foreach(var code in new[]{Ermak80,"M","EDDDDDD",Ed301.Local,"SDDDDDD"}){
                foreach(bool west in new[]{false,true}){
                    var host=new FleetHost35();
                    var r=host.ui.Start(code,west?3:4,west?1:2,west,true);
                    int sign=r.CabSign39;
                    float nose=west?r.Tail:r.Front;
                    float initial=sign*(KamenkaSignals80.Mast(west)-nose);
                    Require(initial>14&&initial<330,"exit behind leading end");
                    bool service=r.PassengerService;
                    for(int i=0;i<600&&r.Phase==FleetPhase35.Start;i++){
                        Require(host.NextSignalR4(out float range)==Aspect.Stop&&Math.Abs(range-initial)<.2f,"boarding red");
                        if(r.DoorCommandAvailable)r.ToggleDoor();
                        host.Klub77();Tick(r);
                    }
                    Require(r.Phase==FleetPhase35.Running&&KamenkaSignals80.AtExit(r),"door release");
                    Require(host.NextSignalR4(out _)==Aspect.Clear,"clear exit");
                    if(r.Diesel&&!r.EngineRunning&&r.CanSwitchEngine)r.SwitchEngine();
                    r.SetBrake(0);r.SetPower(.72f);
                    for(int t=0;t<12000&&KamenkaSignals80.AtExit(r);t++){
                        if(r.Kmh>23)r.SetPower(0);
                        if(host.Safety.Prompt>0)host.Safety.Confirm();
                        host.Klub77();
                        var a=host.NextSignalR4(out float distance);
                        Require(!host.Safety.Holding&&a==Aspect.Clear&&host.Safety.Code==a&&host.Safety.SignalMetres==(int)distance,"manual KLUB");
                        Tick(r);
                    }
                    Require(!KamenkaSignals80.AtExit(r)&&!r.Emergency&&r.Speed*sign>0,"did not depart "+code);
                    Require(KamenkaSignals80.Read(r,west)==Aspect.Stop,"did not reset");
                    var next=host.NextSignalR4(out float after);
                    Require(after>700&&after<1450,"next distance");
                    Console.WriteLine($"PASS manual {code} {(west?"west":"east")} initial {initial:0.0} m, boarding={service}, clear → red; next {next} {after:0.0} m");
                }
            }
            foreach(var code in new[]{Ermak80,Ed301.Local}){
                foreach(bool west in new[]{false,true})foreach(int target in new[]{2,3}){
                    var h=new FleetHost35();
                    var r=h.ui.Start(code,3,target,west,false);
                    bool pass=false,stop=false,ai=false,protectedAi=false,after=false;
                    float peak=0;
                    for(int i=0;i<100000&&!r.Finished;i++){
                        var a=KamenkaSignals80.Read(r,west);
                        if(KamenkaSignals80.AtExit(r)){
                            Require(h.NextSignalR4(out _)==a,"inconsistent");
                            pass|=a!=Aspect.Stop;stop|=a==Aspect.Stop;
                            if(r.Target==Junction45.Kamenka&&r.PassengerService)Require(a==Aspect.Stop,"unserved");
                        }else if(pass){Require(a==Aspect.Stop,"did not close");after=true;}
                        if(r.Dispatch!=null&&r.Dispatch.State==Dispatch76.Stage.Outbound&&!west){
                            if(r.Dispatch.Head>KamenkaSignals80.West){
                                Require(KamenkaSignals80.Read(r,true)==Aspect.Caution,"opposing route");ai=true;
                            }else{
                                Require(KamenkaSignals80.Read(r,true)==Aspect.Stop,"opposing reset");protectedAi=true;
                            }
                        }
                        float before=r.Position,v=r.Speed;
                        Tick(r);
                        Require(Math.Abs(r.Position-before)<.68f,"jump");
                        if(Math.Abs(before-Junction45.Kamenka)<420)peak=Math.Max(peak,Math.Abs(r.Speed-v)*50);
                    }
                    Require(pass&&after&&r.Complete&&(!r.PassengerService||stop)&&peak<2,"through road");
                    Console.WriteLine($"PASS through {code} west={west} target={target} AI={ai}/{protectedAi}, peak {peak:0.00} m/s²");
                }
            }
            foreach(bool west in new[]{false,true}){
                var h=new FleetHost35();
                var r=h.ui.Start("M",west?3:4,west?1:2,west,true);
                r.SetReverser(-r.CabSign39);
                h.Klub77();
                Require(h.Safety.Code==Aspect.Stop&&h.Safety.SignalMetres==(int)r.TrafficGap76(-r.CabSign39),"correction authority");
                r.SwitchEngine();r.SetBrake(0);r.SetPower(.74f);
                for(int i=0;i<10000;i++){Tick(r);Require((west?r.Front<KamenkaSignals80.East:r.Tail>KamenkaSignals80.West),"correction beyond red");}
                Require(r.Stopped,"stop at red");
            }
            var terminal=new FleetHost35().ui.Start(Ermak80,3,1,false,false);
            while(!terminal.Finished&&terminal.Elapsed<700){
                Require(KamenkaSignals80.Read(terminal,false)==Aspect.Stop,"buffer open");
                Tick(terminal);
            }
            Require(terminal.Complete,"terminal");
            var grove=new FleetHost35().ui.Start(Ed301.Local,3,0,false,false);
            Require(!KamenkaSignals80.Next(grove,out _,out _),"wrong branch");
            for(int i=0;i<=5;i++){
                var plan=new Consist41(Ermak80);
                var r=FleetDrive35.FromConsist(plan);
                r.SetAux38(i*.2f);
                for(int j=0;j<=6;j++){
                    r.EdValve(j);
                    Require(Math.Abs(r.Aux38-i*.2f)<1e-4&&r.EdStep==j,"independent controls");
                }
                r.EdValve(0);
                Require(FleetDrive35.Restore(r.Capture(),r.Kind,out var copy,plan)&&copy.Aux38==r.Aux38,"aux restore");
            }
            foreach(bool back in new[]{false,true}){
                float prior=-100;
                foreach(float level in new[]{0f,.2f,.4f,.5f,.6f,.8f,1f}){
                    var r=FleetDrive35.RouteRun(new Consist41("K"),back?3:4,true,back,false,back?0:1);
                    r.SetBrake(0);r.SetPower(.8f);
                    for(int j=0;j<6000&&r.Kmh<20;j++)Tick(r);
                    Require(r.Kmh>=20,"traction");
                    r.SetPower(0);r.SetAux38(level);
                    for(int j=0;j<50;j++)Tick(r);
                    float decel=-r.Acceleration*r.CabSign39;
                    Require(Math.Abs(r.AuxCylinder38-level)<.0001f&&decel>prior,"215 polarity");
                    prior=decel;
                    if(level==0||level==.5f||level==1)
                        Console.WriteLine($"PASS 215 rear={back} level={level:0.0} deceleration={decel:0.000} m/s²");
                }
            }
            Console.WriteLine("PASS terminal, Grove isolation, both wrong-way red stops, 6×7 independent controls + 6 stock saves");
        }
    }
}
