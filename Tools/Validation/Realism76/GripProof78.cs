using System;

namespace RailSim
{
    static partial class Simulation76
    {
        const string Ten78="LAUBUPNFUTCGUBP";
        static RailClimate Sky78(Season season,WeatherKind sky){
            var choice=new WeatherChoice{Sky=sky};
            return new RailClimate(season,choice,Atmosphere.Target(choice));
        }
        static readonly RailClimate
            dry78=Sky78(Season.Summer,WeatherKind.Clear),
            rain78=Sky78(Season.Summer,WeatherKind.Rain),
            leaves78=Sky78(Season.Autumn,WeatherKind.Rain),
            snow78=Sky78(Season.Winter,WeatherKind.Snow);

        static float Start78(string code,RailClimate climate,bool sand,bool gentle=false){
            var host=new FleetHost35();
            var r=host.ui.Start(code,4,3,false,true);
            r.Climate=climate;
            host.ui.Drag77(gentle?.25f:1,0);
            float peak=0,protection=0,jerk=0;
            for(int i=0;i<75;i++){
                if(i==15&&sand)r.Sand78();
                float old=r.Acceleration;
                Tick(r);
                peak=Math.Max(peak,r.Grip78.Spin);
                protection=Math.Max(protection,r.Grip78.PowerCut);
                if(i>0)jerk=Math.Max(jerk,Math.Abs(r.Acceleration-old));
                Require(r.Speed>=0&&r.Speed<4&&!r.Emergency,"speed jump");
            }
            Require(jerk<.20f,"abrupt change "+jerk);
            if(gentle||climate.Slip==0)Require(protection==0&&peak==0,"false slip");
            if(!gentle&&climate.Slip>=snow78.Slip)
                Require(peak>.1f&&protection>.1f&&r.WheelPower78<1,"no protection "+code);
            float v=r.Speed;
            host.ui.Drag77(0,0);Tick(r);
            Require(r.Speed<=v&&r.Grip78.PowerCut==0&&r.Grip78.Spin==0&&r.WheelPower78==0,"coast");
            if(sand){
                float pulse=r.EdSand;
                Pause(host);
                Require(pulse==r.EdSand&&pulse>4&&pulse<5,"pulse on pause");
                for(int t=0;t<260;t++)Tick(r);
                Require(r.EdSand==0,"end of pulse");
            }
            Console.WriteLine($"PASS {code} rail loss {climate.Slip:0.000} sand={sand}, gentle={gentle}: 1.5 s v={v:0.000} m/s; peak rim excess {peak:0.00}; trim {protection:0%}; max step |Δa| {jerk:0.000}");
            return v;
        }
        static float Stop78(RailClimate climate,bool sand,bool emergency){
            var r=FleetDrive35.FreeRide(0);
            r.SetBrake(0);r.SetPower(1);
            for(int i=0;i<5000&&r.Kmh<40;i++)r.Step(false,false);
            Require(r.Kmh>=40,"stop setup");
            float start=r.Position,peak=0,trim=0;
            r.SetPower(0);r.Climate=climate;
            if(emergency)r.ToggleEmergency();else r.SetBrake(1);
            for(int i=0;i<3000&&!r.Stopped;i++){
                if(sand&&i==60)r.Sand78();
                float v=r.Speed;
                r.Step(false,false);
                peak=Math.Max(peak,r.Grip78.Slide);trim=Math.Max(trim,r.Grip78.BrakeCut);
                Require(r.Speed>=0&&r.Speed<=v&&v-r.Speed<.035f,"brake reversal or jump");
            }
            Require(r.Stopped&&r.Position<270&&r.Emergency==emergency,"full stop");
            if(climate.Slip==0)Require(peak==0&&trim==0,"dry skid");
            if(emergency&&climate.Slip>=leaves78.Slip)Require(peak>.01&&trim>.03,"no slide");
            if(emergency)r.ToggleEmergency();
            r.SetBrake(0);
            for(int i=0;i<80;i++)r.Step(false,false);
            Require(r.Stopped&&r.Grip78.BrakeCut==0&&r.BrakeCylinder==0,"brake release");
            Console.WriteLine($"PASS diesel 40 km/h rail loss {climate.Slip:0.000} sand={sand} emergency={emergency}: {r.Position-start:0.00} m; skid {peak:0.00} m/s, trim {trim:0%}");
            return r.Position-start;
        }
        static void Response78(){
            float Pull(float speed,int axles,bool quick){
                var g=new Adhesion78(1);
                float trim=0,v=0;
                for(int i=0;i<140;i++){
                    g.Begin(snow78,speed,quick,false);
                    v=g.Pull(300000,184000,axles,975000);
                    if(i==8)trim=g.PowerCut;
                }
                Require(g.Spin<.001f&&g.PowerCut>.4f,"wheel speed did not converge");
                for(int i=0;i<180;i++){
                    g.Begin(snow78,speed,quick,false);
                    g.Pull(75000,184000,axles,975000);
                }
                Require(g.PowerCut==0&&g.PullRatio==1,"did not restore after reduction");
                return quick?trim:v;
            }
            float baseForce=Pull(4,8,false);
            Require(Pull(22,8,false)<baseForce&&Pull(4,12,false)<baseForce,"speed or axle load ignored");
            Require(Pull(4,8,true)>.40f,"fast protection");
            Console.WriteLine("PASS axle load, speed, protection and recovery on partial lever");
        }
        static void Groups78(){
            float empty=0,full=0;
            foreach(string code in new[]{"LNNNNNNNNNNNNNN","LUUUUUUUUUUUUUU"}){
                var r=FleetDrive35.FromConsist(new Consist41(code));
                r.Climate=snow78;r.SetBrake(0);r.SetPower(.6f);
                for(int t=0;t<250;t++)Tick(r);
                Require(r.DrivenAxles78==8&&r.Speed>0,"axles");
                if(code[1]=='N')empty=r.Speed;else full=r.Speed;
                r.TogglePantographA();r.TogglePantographB();Tick(r);
                Require(r.WheelPower78==0&&r.Acceleration<=0,"loss of wire");
            }
            Require(empty>full*2,"trailer carrying tractive effort");
            foreach(string code in new[]{Ed301.Local,Ed301.Short,"SDDDDDD","EDDDDDD"}){
                var h=new FleetHost35();var r=h.ui.Start(code,4,3,false,true);
                r.Climate=snow78;
                for(int t=0;t<500&&r.Phase==FleetPhase35.Start;t++){
                    if(r.DoorCommandAvailable)r.ToggleDoor();Tick(r);
                }
                r.SetBrake(0);r.SetPower(1);
                for(int t=0;t<90;t++)Tick(r);
                Require(r.DrivenAxles78==(r.Ed?4*(code.Length/2):6)&&r.Grip78.PowerCut>0,"powered groups "+code);
                float trim=r.Grip78.PowerCut;
                r.Sand78();
                for(int t=0;t<130;t++)Tick(r);
                Require(r.Grip78.PowerCut<trim&&r.Speed>0,"sander "+code);
                r.SetPower(0);r.SetBrake(1);
                for(int t=0;t<450&&!r.Stopped;t++)Tick(r);
                Require(r.Stopped&&r.Line76.TailBrake>.1,"tail brake");
            }
            Console.WriteLine($"PASS powered axles, contact loss, ED4M/ChS4T/EP20 sanding, 14-car VL10 empty/loaded 5 s: {empty:0.000}/{full:0.000} m/s");
        }
        static void Legacy78(){
            foreach(var j in new[]{JourneyId.Clear,JourneyId.Meet707}){
                var t=new Trip(j){Climate=snow78};
                t.SetPower(1);
                for(int i=0;i<80;i++)t.Step();
                float cut=t.Grip78.PowerCut;
                Require(cut>.3&&t.Speed>0,"legacy slip");
                t.Sand78();for(int i=0;i<80;i++)t.Step();
                Require(t.Grip78.PowerCut<cut&&t.Speed>0,"legacy sand");
                t.SetPower(0);t.EmergencyButton();
                for(int i=0;i<600&&!t.Stopped;i++)t.Step();
                Require(t.Stopped&&t.Emergency,"legacy emergency");
            }
            var grip=new Adhesion78(2);
            long start=GC.GetAllocatedBytesForCurrentThread();
            for(int i=0;i<50000;i++){
                grip.Begin(snow78,10,true,false);
                if(i%1000==0)grip.Sand();
                grip.Pull(310000,126000,6,342000);
                grip.Brake(0,130000,126000,6,true);
                grip.Brake(1,280000,216000,16,false);
            }
            long bytes=GC.GetAllocatedBytesForCurrentThread()-start;
            Require(bytes==0,"contact allocations "+bytes);
            Console.WriteLine("PASS 701/707 and 50,000 adhesion cycles without managed allocation");
        }

        static void Departure78(bool west){
            // Begin at the station through the actual menu. KLUB must show the
            // exit protecting our own road, even from the opposite driving end.
            var h=new FleetHost35();
            var r=h.ui.Start(Ed301.Local,west?4:5,west?2:3,west,true);
            int sign=r.CabSign39;
            r.Climate=snow78;
            int mark=ForestSignals72.ExitMark(west,false);
            float initial=(mark-(west?r.Tail:r.Front))*sign;
            Require(initial>10&&initial<330,"exit behind starting nose");
            for(int i=0;i<500&&r.Phase==FleetPhase35.Start;i++){
                Require(h.NextSignalR4(out float range)==Aspect.Stop&&Math.Abs(range-initial)<.2f,"boarding red");
                if(r.DoorCommandAvailable)r.ToggleDoor();
                h.Klub77();Tick(r);
            }
            Require(r.Phase==FleetPhase35.Running&&ForestSignals72.AtExit(r),"door release");
            Require(h.NextSignalR4(out _)==Aspect.Caution,"terminal approach");
            r.SetBrake(0);r.SetPower(.58f);
            int confirms=0;
            for(int t=0;t<8000&&ForestSignals72.AtExit(r);t++){
                if(r.Kmh>23)r.SetPower(0);
                if(h.Safety.Prompt>0){confirms++;h.Safety.Confirm();}
                h.Klub77();
                var a=h.NextSignalR4(out float distance);
                Require(!h.Safety.Holding&&a==Aspect.Caution&&h.Safety.Code==a&&h.Safety.SignalMetres==(int)distance,"KLUB departure");
                Tick(r);
            }
            Require(confirms>0&&!ForestSignals72.AtExit(r)&&!r.Emergency&&r.Speed*sign>0,"did not depart");
            Require(ForestSignals72.Read(r,false,west)==Aspect.Stop,"did not reset to red");
            Require(h.NextSignalR4(out float after)!=Aspect.Clear&&after>500,"next head");
            Console.WriteLine($"PASS {ForestSignals72.ExitName(west,false)} manual door cycle, red → steady yellow → red, KLUB {confirms} RB, approach {initial:0.0} m → next {after:0.0} m");
        }
        static void Pocket78(bool west,bool parallel){
            var h=new FleetHost35();
            var r=h.ui.Book(4,false,parallel,west);
            r.Climate=parallel?rain78:snow78;
            bool held=false,second=false,moved=false,passed=false,first=false;
            for(int i=0;i<50000&&!r.Finished;i++){
                var f=r.Dispatch;
                Aspect a=ForestSignals72.Read(r,false,west),b=ForestSignals72.Second(r,!west);
                Require(ForestSignals72.Read(r,false,!west)==Aspect.Stop&&ForestSignals72.Second(r,west)==Aspect.Stop,"rear aspect");
                if(!f.AtPocket){
                    if(f.State==Dispatch76.Stage.Inbound){
                        bool approaching=west?f.Head<Dispatch76.EastEntry:f.Head>Dispatch76.WestEntry;
                        Require(ForestSignals72.Entry76(r,!west)==(approaching?Aspect.Caution:Aspect.Stop),"AI entrance");
                    }
                    held=true;
                    Require(a==Aspect.Stop&&b==Aspect.Stop,"false proceed");
                }
                if(ForestSignals72.AtExit(r)&&a!=Aspect.Stop)first=true;
                if(b!=Aspect.Stop){
                    Require(b==Aspect.Caution&&f.DepartureRoad&&(west?r.Front<=8910:r.Tail>=8710),"unprotected II");
                    second=true;
                    if(f.Speed>0)moved=true;
                }
                if(f.State==Dispatch76.Stage.Outbound&&f.Direction*(f.Head-ForestSignals72.ExitMark(!west,true))>0){
                    Require(b==Aspect.Stop,"II reset");passed=true;
                }
                Tick(r);
            }
            Require(r.Complete&&held&&first&&second&&moved&&passed,"rail meet");
            Console.WriteLine($"PASS {(west?"west":"east")} slot {(parallel?1:0)}, I/II interlock, crossing, closure, arrival");
        }
        static void Correction78(bool west){
            var h=new FleetHost35();
            var r=h.ui.Start("M",west?4:5,west?2:3,west,true);
            int sign=-r.CabSign39;
            r.SetReverser(sign);h.Klub77();
            float limit=ForestSignals72.Mast(false,sign<0);
            float Nose()=>sign>0?r.Front:r.Tail;
            Require(h.Safety.Code==Aspect.Stop&&h.Safety.SignalMetres==(int)((limit-Nose())*sign),"backing KLUB");
            h.ui.Drag77(.40f,0);
            for(int t=0;t<10000;t++){
                Tick(r);
                Require((limit-Nose())*sign>0,"unauthorized reversal");
                if(t>5&&r.Stopped)break;
            }
            Require(r.Stopped&&!r.Failed&&r.Power==0&&Math.Abs(limit-Nose())<8,$"no reverse guard {r.Position} {r.Stopped} {r.Failed} {r.Power} {Nose()} {limit}");
            Console.WriteLine($"PASS direction correction: opposite exit at {limit}, stopped at {Nose():0.00}");
        }
        static void Guard78(){
            // Hold full power against a terminal departure. This also covers
            // extended services with no opposing Dispatch76.
            var h=new FleetHost35();
            var r=h.ui.Start(Ten78,4,2,false,true);
            h.ui.Drag77(1,0);
            for(int i=0;i<16000&&!r.Finished;i++){
                Tick(r);
                Require(r.Front<ForestSignals72.OakEast&&Math.Abs(r.Acceleration)<1.15,"red bypass");
                if(r.Stopped&&r.Front>8920)break;
            }
            Require(r.Stopped&&!r.Failed&&r.Front>8920&&r.Power==0,"approach guard");
            Require(ForestSignals72.Decide(2,0,true,false,false,8920,8702,false,false)==Aspect.Clear&&
                ForestSignals72.Decide(2,0,true,false,false,8920,8702,false,true)==Aspect.Caution&&
                ForestSignals72.Decide(2,0,true,false,false,8920,8702,true,false)==Aspect.Stop,"block indications");
            Console.WriteLine($"PASS terminal red: VL10 automatic guard at {r.Front:0.00} m, no signal bypass");
        }
        static void GripTests78(){
            float dry=Start78("M",dry78,false),rain=Start78("M",rain78,false),snow=Start78("M",snow78,false);
            Require(dry>rain&&rain>snow&&Start78("M",snow78,true)>snow,"snow sanding");
            Start78("M",snow78,false,true);
            Require(Start78(Ten78,snow78,true)>Start78(Ten78,snow78,false),"heavy sanding");
            float d=Stop78(dry78,false,true),r=Stop78(leaves78,false,true),s=Stop78(snow78,false,true);
            Require(d<r&&r<s&&Stop78(snow78,true,true)<s&&Stop78(snow78,false,false)>s,"stopping distance");
            Response78();Groups78();Legacy78();Guard78();
            foreach(bool w in new[]{false,true}){
                Correction78(w);Departure78(w);
                foreach(bool p in new[]{false,true})Pocket78(w,p);
            }
        }
    }
}
