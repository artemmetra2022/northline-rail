using System;
namespace RailSim {
 static class ForestData70 {internal static bool Available=>true;}
 internal sealed partial class FleetHost35 {
    readonly ViewStub feel76=new ViewStub(),sound=new ViewStub();
    bool Controls,savingIssue,active=true;
    bool IsFreight=>Run.Kind==FleetJourney35.Freight;
    void SnapPrevious(){}
    void Save(bool _){}
    public void FrozenTick()=>FixedUpdate();
 }
 internal sealed partial class FleetPanel35 {
    public FleetDrive35 Book(int index,bool full,bool alternate,bool back=false,bool grove=false,bool change=false){
        Rebuild();Tap("Маршруты   ›",Height-166);
        Tap(names45[index],187);
        Tap(grove?"Берёзовая Роща · I":"Еловая",434);
        if(!full&&!grove)Tap("Каменка",311);
        if(back)Tap("Сменить направление",598);
        if(alternate)Tap(grove?"Приём: I путь":"ДНЦ: задержка",119);
        if(grove&&alternate&&!keys.ContainsKey("Берёзовая Роща · II#434"))
            throw new Exception("changed track not shown");
        if(change)Tap("Приём: II путь",119);
        Tap(full?"Полная смена":"Наблюдатель",full?522:598);
        return host.Run;
    }
    public void Push(int key){
        Rebuild();
        Tap(host.Run.CardLabel76(key),334+89*(key/3));
    }
 }
 public sealed partial class FleetDrive35 {
    // Test-side driver supplies the stock pilot's normal throttle, brake and
    // door commands. Neither teleports the train nor forces any shift stage.
    internal void AssistTest(){
        Observer39=true;Pilot39();Observer39=false;
    }
 }
 static partial class Simulation76 {
    static void Require(bool ok,string why){if(!ok)throw new Exception(why);}
    public static void Tick(FleetDrive35 r){
        bool a=PantographGeometry35.ContactAt(JourneyId.Meet707,r.Position,r.PantographATravel,r.WireEnd,r.Diverging).InContact;
        bool b=PantographGeometry35.ContactAt(JourneyId.Meet707,r.Position,r.PantographBTravel,r.WireEnd,r.Diverging).InContact;
        if(r.Twin58){
            a=r.Vl10Contact(false,r.Position,r.PantographATravel).InContact;
            b=!r.Chs&&r.Vl10Contact(true,r.Position,r.PantographBTravel).InContact;
        }
        r.Step(a,b);
    }
    static void Pause(FleetHost35 h){
        var r=h.Run;
        float time=r.Elapsed,s=r.Position,air=r.Air,gap=r.Line76.End,ai=r.Dispatch.Head;
        var stage=r.Shift;
        h.Pause();Require(h.Page==FleetPage35.Pause,"pause entry");
        for(int t=0;t<800;t++)h.FrozenTick();
        Require(r.Elapsed==time&&r.Position==s&&r.Air==air&&r.Line76.End==gap&&r.Dispatch.Head==ai&&r.Shift==stage,"pause drift");
        h.Pause();Require(h.Page==FleetPage35.Driving,"resume");
    }
    static void Shift(int type){
        var h=new FleetHost35();var r=h.ui.Book(type,true,type%2!=0);
        Require(r.Shift==Shift76.Accept&&r.GateLocked&&r.Stopped&&r.Direction==0,"depot");
        r.SetPower(1);r.SetReverser(1);r.SetObserver39(true);h.ui.Push(5);
        Require(r.Direction==0&&!r.Observer39&&r.Power==0&&r.Shift==Shift76.Accept,"interlock");
        h.ui.Push(0);Pause(h);
        h.Pause();h.RestartPaused();r=h.Run;
        Require(r.Shift==Shift76.Accept&&r.Roster76==type%2,"restart");
        bool pause=false,park=false,moving=false;
        float head=0,tail=0,peak=0;int routeTicks=0;
        for(int t=0;t<135000&&!r.Finished;t++){
            if(r.ShiftBusy76){
                Require(r.Stopped&&r.Power==0,"moving during card");
                if(!r.Surrender76)Require(r.GateLocked&&r.Position==FleetDrive35.ShedCentre,"shed lock");
                if(r.CardKey76>=0)h.ui.Push(r.CardKey76);
                if(!pause&&r.Shift==Shift76.Charge&&r.Air>.46f){Pause(h);pause=true;}
                if(r.Shift==Shift76.Build&&r.BrakeCylinder>.01f&&head==0)head=r.Elapsed;
                if(r.Shift==Shift76.Build&&r.Line76.TailBrake>.01f&&tail==0)tail=r.Elapsed;
                if(r.Shift==Shift76.Park)park=true;
                if(r.Finished)break;
            }else{
                Require(r.LinkChecked76&&r.AirChecked76&&r.Shift==Shift76.Run,"clearance");
                if(!r.GateLocked){
                    if(routeTicks++==0)Require(r.GateTime76>=6&&r.Stopped&&(r.Diesel?r.EngineRunning:r.ContactA||r.ContactB),"no feed");
                    if(!moving&&r.Kmh>4){Pause(h);moving=true;}
                    r.AssistTest();
                }
            }
            Tick(r);
            peak=Math.Max(peak,Math.Abs(r.Line76.FirstKN));
            if(r.Elapsed>60&&!moving)throw new Exception(r.Formation.Code+" jammed "+r.Shift+" "+r.Notice+" "+r.Air+" "+r.Brake);
        }
        Require(r.Complete&&r.Shift==Shift76.Done&&park&&moving&&pause&&r.Direction==0&&r.Stopped&&
            !r.EngineRunning&&!r.ContactA&&!r.ContactB&&r.DoorsLocked&&Math.Abs(r.DistanceToTarget)<3.01f,"handover "+r.Shift+" "+r.Position);
        if(type==1||type==5)Require(tail-head>.7f&&peak>=40,"heavy");
        if(r.Ed)Require(tail-head<.055f&&r.EdEpt,"EPT");
        Console.WriteLine($"PASS shift {r.Formation.Code}: service propagation {tail-head:0.00}s; peak |F| {peak:0.0} kN, {r.Line76.Knocks} impacts; park {r.Position:0.00}");
    }
    static void Meet(bool back,bool alternate){
        var h=new FleetHost35();var r=h.ui.Book(4,false,alternate,back);var f=r.Dispatch;
        Require(f.Delay==(alternate?6:27)&&f.Parallel==(alternate&&!back),"slot");
        bool inbound=false,release=false,hold=false,overlap=false,paused=false;
        float brake=0,min=10;
        for(int t=0;t<50000&&!r.Finished;t++){
            var state=f.State;
            if(state==Dispatch76.Stage.Inbound){
                inbound=true;
                if(f.Hold){
                    Require(ForestSignals72.Entry76(r,back)==Aspect.Stop,"approach clear");
                    if(r.Stopped&&f.Gap(r.Front,r.Tail,-f.Direction)<25)hold=true;
                }
                Require(ForestSignals72.Read(r,false,false)==Aspect.Stop,"out of pocket");
                if(!paused&&f.Speed>1){Pause(h);paused=true;}
            }
            if(state==Dispatch76.Stage.Secured){
                release=true;
                Require(Math.Min(f.Head,f.Tail)>=8700&&Math.Max(f.Head,f.Tail)<=8920,"foul");
            }
            float a=Math.Max(r.Tail,Math.Min(f.Head,f.Tail));
            float b=Math.Min(r.Front,Math.Max(f.Head,f.Tail));
            if(f.Visible&&b>a){
                min=Math.Min(min,Math.Min(-Dispatch76.Lateral(a),-Dispatch76.Lateral(b)));
                Require(min>=4.45f,"overlap on common rail");overlap=true;
            }
            float before=r.Speed;
            Tick(r);brake=Math.Max(brake,Math.Abs(before-r.Speed)*50);
        }
        Require(r.Complete&&inbound&&release&&overlap&&paused&&brake<2.5f&&(!f.Parallel?hold:true),"meet incomplete "+hold+" "+brake);
        Console.WriteLine($"PASS Oak {(back?"west":"east")} delay {f.Delay}s, wait {f.WaitTicks/50f:0.0}s, min separation {min:0.00}m, peak |a| {brake:0.00} m/s²");
    }
    static void Manual(){
        // A driver holding traction instead of obeying the warning must
        // still stop short; acknowledgement/restart is a separate command.
        var h=new FleetHost35();
        var r=h.ui.Start("LAUBUPNFUTCGUBP",4,3,false,true);
        float peak=0;
        r.SetBrake(0);r.SetPower(1);
        for(int i=0;i<7500&&!r.Dispatch.AtPocket;i++){
            float v=r.Speed;Tick(r);
            peak=Math.Max(peak,Math.Abs(v-r.Speed)*50);
            Require(r.Front<Dispatch76.EastEntry&&r.Speed>=0,"red bypass");
        }
        Require(r.Dispatch.AtPocket&&r.Power==0&&r.Stopped&&r.Front>8470&&peak<=1.2f,"red hold "+r.Front+" "+peak);
        Require(ForestSignals72.Entry76(r,false)==Aspect.Clear,"route not released");
        r.SetBrake(0);r.SetPower(.75f);for(int i=0;i<900;i++)Tick(r);
        Require(r.Front>Dispatch76.EastEntry,"could not depart");
        Console.WriteLine($"PASS manual VL10 enforced red stop and restart, peak |a| {peak:0.00} m/s²");
        // Same real ED4M motor set and control position, EPT vs pneumatic.
        float decel=0;
        for(int pass=0;pass<2;pass++){
            var ed=new FleetHost35().ui.Start(Ed301.Local,4,3,false,true);
            ed.ToggleDoor();for(int i=0;i<395;i++)Tick(ed);
            ed.ToggleDoor();for(int i=0;i<100;i++)Tick(ed);
            ed.EdEpt=pass==0;ed.SetBrake(0);ed.SetPower(.95f);
            for(int i=0;i<590;i++)Tick(ed);
            Require(ed.Speed>3,"did not start");
            ed.SetPower(0);ed.SetBrake(.85f);
            float before=ed.Speed;
            for(int i=0;i<22;i++)Tick(ed);
            float change=before-ed.Speed;
            if(pass==0)decel=change;
            else Require(decel>change+.03f,"brake propagation ignored");
            Console.WriteLine($"PASS manual ED4M EPT={ed.EdEpt}: dv={change:0.000} m/s at 440ms");
        }
    }
    static void Mechanics(){
        int pulses=0;
        for(int j=83000;j<=93000;j++){
            float s=j*.1f;
            bool a=Feedback76.Strike(s-.1f,s,true,2,0),b=Feedback76.Strike(s,s-.1f,true,2,0);
            Require(a==b,"asymmetric strike");
            if(a)pulses++;
        }
        Require(pulses==8&&Feedback76.Wind(80,1)>Feedback76.Wind(80,0)*5&&
            Feedback76.Bypass(1,1)>Feedback76.Bypass(1,0)*3&&Feedback76.Near(0,-20,20)==1,"feedback");
        var heavy=new Consist41("LCCCCCCCCCCCCCC");
        var line=new TrainLine76(heavy);
        for(int i=0;i<150;i++)line.Integrate(250000,0,0,1);
        Require(line.FirstKN>80&&line.End>0&&line.FirstMm<=30.01f,"tension");
        for(int i=0;i<150;i++)line.Integrate(0,0,215000,1);
        Require(line.FirstKN<0&&line.End<0&&line.FirstMm>=-30.01f,"compression");
        Console.WriteLine("PASS draft/buff, turnout axles both directions, cab window and passing mix");
    }
    static void Main(string[] args){
        if(args.Length>0&&args[0]=="kamenka80"){Kamenka80();return;}
        if(args.Length>0&&args[0]=="sort78"){SortCheck78();return;}
        if(args.Length>0&&args[0]=="yard77"){YardCheck77();return;}
        if(args.Length>0&&args[0]=="grip78"){GripTests78();return;}
        Mechanics();Manual();
        for(int i=0;i<6;i++){
            var data=AudioCheck.Build(i).data;
            Require(data.Length>=4800&&Array.TrueForAll(data,v=>Math.Abs(v)<=1)&&Array.Exists(data,v=>Math.Abs(v)>.07f),"silent/invalid clip");
        }
        Console.WriteLine("PASS 6 production PCM generators: lengths, level and finite samples");
        for(int i=0;i<8;i++)Shift(i);
        foreach(bool back in new[]{false,true})foreach(bool slot in new[]{false,true})Meet(back,slot);
        foreach(bool alternate in new[]{false,true}){
            var h=new FleetHost35();var r=h.ui.Book(1,false,alternate,false,true);
            Require(r.Yard45!=alternate&&r.Yard45==h.rail.Yard45,"receiving track");
            for(int j=0;j<100000&&!r.Finished;j++)Tick(r);
            Require(r.Complete,"Grove");
        }
        var reserve=new FleetHost35().ui.Book(5,false,true,false,true,true);
        Require(reserve.Yard45,"first assignment");
        for(int j=0;j<100000&&!reserve.Finished;j++){
            bool old=reserve.Yard45;Tick(reserve);
            if(old!=reserve.Yard45)Require(reserve.Front<Junction45.Yard-395,"late move");
        }
        Require(reserve.Complete&&reserve.Reassigned76&&!reserve.Yard45,"dispatcher reassignment");
        Console.WriteLine("PASS Grove freight I + II and dispatcher reassignment I to II before turnout");
        if(args.Length==0)NorthProof.Network(args);
    }
 }
}
