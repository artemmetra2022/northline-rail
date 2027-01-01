using System;
namespace RailSim {
 internal sealed partial class FleetPanel35 {
    internal void Open77(){
        Rebuild(); Tap("Маршруты   ›",Height-166);Tap("Манёвры • Еловая",39);
    }
    internal void Click77(YardCmd77 c){
        Rebuild();
        switch(c){
            case YardCmd77.First:Tap("Стрелка 1",560);break;
            case YardCmd77.Second:Tap("Стрелка 2",560);break;
            case YardCmd77.Permit:Tap("Запрос ДСП",560);break;
            case YardCmd77.Camera:Tap("Камера",560);break;
            case YardCmd77.Work:Tap(Work77(host.Run.Yard77),560);break;
            case YardCmd77.East:Tap("К упорам  →",633);break;
            case YardCmd77.West:Tap("←  К Каменке",633);break;
            case YardCmd77.Stop:Tap("СТОП",633);break;
            case YardCmd77.Speed:Tap("Скорость",633);break;
            default:throw new Exception();
        }
    }
 }
 static partial class Simulation76 {
    static void YardCheck77(){
        float maxOffset=0;
        for(int j=94200;j<=99270;j++)for(int sign=-1;sign<=1;sign+=2){
            var p=FirYard77.Shoe(3,j/10f+sign*8.536f,sign*3.654f,1);
            Require(p.InContact&&!FirYard77.Shoe(3,j/10f+sign*8.536f,sign*3.654f,0).InContact,"yard wire span "+j);
            maxOffset=Math.Max(maxOffset,Math.Abs(p.X));
        }
        Console.WriteLine($"PASS 10,142 extended and 10,142 folded wire samples across both turnouts; maximum offset {maxOffset:0.000} m");
        var host=new FleetHost35();
        host.ui.Open77();
        var r=host.Run;var y=r.Yard77;
        Require(r.Diesel&&r.Sorting77&&r.CargoHandled==false&&y.Hooks==0,"start");
        int taps=0;
        void Press(YardCmd77 cmd){taps++;host.ui.Click77(cmd);}
        void Act()=>Press(YardCmd77.Work);
        void Test(Func<bool> condition,string reason){
            if(!condition())throw new Exception(reason+" at "+r.Position+" "+y.Stage+" "+y.Road+" gap "+y.Gap+" speed "+r.Kmh+" "+y.LastError);
        }
        void Until(Func<bool> done,int limit=16000){
            int t=0;
            while(!done()&&++t<limit){
                Tick(r);
                Test(()=>y.Gap>=-.003f&&y.WestLimit<=y.WestEnd+.02f,"contact or west boundary");
                for(int i=1;i<7;i++)
                    Require(y.Centre(i,r.Position)>y.Centre(i-1,r.Position)||y.VehicleRoad(i)!=y.VehicleRoad(i-1),"car order");
            }
            Test(done,"timeout");
        }
        void PauseHere(){
            var at=r.Position;var stage=y.Stage;var air=y.Charge;var time=r.Elapsed;
            host.Pause();
            for(int j=0;j<800;j++)host.FrozenTick();
            Require(r.Position==at&&stage==y.Stage&&air==y.Charge&&r.Elapsed==time,"pause progress");
            host.Pause();
        }
        void Sp(int n){for(int i=0;i<3&&y.Notch!=n;i++)Press(YardCmd77.Speed);}
        void Brake(){Press(YardCmd77.Stop);Until(()=>r.Stopped);}
        void Permit(){Press(YardCmd77.Permit);Test(()=>y.Permit,"authority");}
        void East(){Press(YardCmd77.East);Test(()=>y.Move==1,"east");}
        void Couple(){
            Until(()=>y.Move==0&&r.Stopped);
            Test(()=>y.Gap>.5f&&!y.Ready,"high speed hold");
            int old=y.Hooks;
            Act();Require(y.Hooks==old,"coupled too early");
            Sp(0);East();Until(()=>y.Ready,1600);
            Test(()=>r.Stopped&&y.Gap<=.14f&&y.IncomingSpeed<=.556f,"low speed");
            Act();Test(()=>y.Hooks>old,"contact");
            Console.WriteLine($"PASS coupling {y.Couplings} on {y.Road}, hook count {y.Hooks}, {r.MassKg/1000:0} t total, contact {y.IncomingSpeed*3.6f:0.00} km/h");
        }
        void ClearB(){
            Permit();Sp(2);Press(YardCmd77.West);
            Until(()=>y.Clearance>10);
            Brake();
            Test(()=>!y.LockB&&y.Clearance>10,"entire group clear");
            Press(YardCmd77.Second);Test(()=>!y.Permit,"authority cancelled");
        }
        void TryAir(){
            Require(!y.Continuous,"new joint should be closed");
            Press(YardCmd77.Permit);Press(YardCmd77.East);
            Require(!y.Permit&&y.Move==0,"motion without connected line");
            Act();
            Test(()=>y.Stage==YardStep77.Charge&&y.Continuous,"connect");
            Until(()=>y.Charge>.2f);PauseHere();
            Act();Test(()=>y.Stage==YardStep77.Charge,"early test");
            Until(()=>y.Stage==YardStep77.Apply);Act();
            Until(()=>y.Stage==YardStep77.Release);
            Require(r.Line76.TailBrake>=.58f,"tail valve");
            Act();Until(()=>!y.BrakeTest);
            Require(r.Line76.TailBrake<.02f,"release");
        }
        // Restart from pause must restore the job, not a single light engine route.
        host.Pause();host.RestartPaused();r=host.Run;y=r.Yard77;
        var original=(Freight77[])y.Cars.Clone();
        Require(r.Diesel&&y.Road==1&&!y.Permit&&r.Position==9468,"restart");
        Press(YardCmd77.Camera);Require(y.Camera==1,"camera");
        Press(YardCmd77.Permit);Press(YardCmd77.East);
        Require(y.Move==0&&!y.Permit,"passenger road");
        Press(YardCmd77.First);Press(YardCmd77.Second);
        Permit();Require(y.White(0)&&y.White(1)&&!y.White(2)&&!y.White(3),"shunt clear");
        r.SwitchEngine();Press(YardCmd77.East);Require(y.Move==0,"unpowered movement");r.SwitchEngine();
        East();Until(()=>y.Tip>9884);Sp(0);Until(()=>y.Tip>9901.79f);
        Require(!y.White(0)&&!y.White(1),"passed shunt heads");
        Brake();Require(Math.Abs(y.Tip-9902)<.14f,"adjacent longitudinal overlap");
        Act();Require(y.Road==3&&y.Hooks==0,"picked up neighboring tank");
        Press(YardCmd77.Second);Require(y.Road==3&&y.LockB,"occupied switch");
        Console.WriteLine("PASS adjacent-track false coupling, occupied switch lock, passenger platform protected");
        ClearB();Permit();East();Until(()=>r.Kmh>5);PauseHere();
        Press(YardCmd77.West);Require(y.Move==1,"instant reverse");
        Couple();Press(YardCmd77.Permit);Require(!y.Permit,"without first hose");
        Act();Require(y.Continuous,"first hose");
        float oldCentre=y.Centre(0,r.Position);
        ClearB();Require(y.Centre(0,r.Position)<oldCentre-160,"car did not follow");
        Permit();East();Couple();TryAir();Act();Act();
        Require(y.Secured&&y.Hooks==0&&!y.Cars[0].Hose&&y.Cars[3].Hose,"parked group");
        float[] stopped=new float[7];
        for(int i=0;i<7;i++)stopped[i]=y.Centre(i,r.Position);
        Act();Require(r.Diesel,"early transfer");
        ClearB();Permit();East();Until(()=>r.Position>9896);Brake();Act();
        Require(r.VL10&&r.Position==FirYard77.Stand&&y.HandedOver&&y.Road==1,"receive VL10");
        for(int i=0;i<7;i++)Require(stopped[i]==y.Centre(i,r.Position),"teleported group");
        Press(YardCmd77.First);Press(YardCmd77.Permit);Require(!y.Permit,"occupied TEM track");
        Press(YardCmd77.Second);Permit();Until(()=>r.ContactA);East();Couple();TryAir();
        Require(y.Tests==2&&y.Stage==YardStep77.Clearance,"second brake test");
        for(int i=0;i<7;i++)Require(Math.Abs(stopped[i]-y.Centre(i,r.Position))<.003,"jump at transfer");
        y.Cars[3].Hose=false;
        Act();Require(!y.Line&&y.Secured,"departure on disconnected pipe");
        y.Cars[3].Hose=true;
        Act();Require(y.Line&&r.VL10&&r.RearDuty38&&r.Direction==-1&&r.Target==7600&&r.Dispatch!=null,"departure");
        Console.WriteLine("PASS two timed tests, three connected joints, TEM parked II, VL10 received III, car positions retained");
        Require(VlDirection38.Local(r.RearDuty38,r.Direction)==1,"cab II must lead");
        r.SetObserver39(true);Require(!r.Observer39,"manual job");
        bool meet=false,held=false;int prompts=0;
        host.Klub77();
        for(int step=0;step<65000&&!r.Finished;step++){
            double limit=Math.Min(Math.Min(54,r.AdvisoryKmh),Math.Max(0,host.Safety.Allowed-2))/3.6;
            double error=limit+r.Speed;
            if(limit<=0||error<-.08)host.ui.Drag77(0,limit<=0?1:(float)Math.Min(.88,.16-error*.5));
            else host.ui.Drag77(error>.03?(float)Math.Min(.85,.09+error*.55):0,0);
            if(host.Safety.Prompt>0){host.Safety.Confirm();prompts++;}
            host.Klub77();
            Test(()=>!host.Safety.Holding&&host.Safety.Active,"KLUB "+host.Safety.TripReason);
            Tick(r);
            if(r.Dispatch.State==Dispatch76.Stage.Secured)meet=true;
            if(r.Stopped&&r.Tail>9140&&r.Tail<9160)held=true;
            if(r.Dispatch.Visible&&r.Tail<r.Dispatch.Head&&r.Front>r.Dispatch.Tail){
                float a=Math.Max(r.Tail,r.Dispatch.Tail),b=Math.Min(r.Front,r.Dispatch.Head);
                Require(Dispatch76.Lateral(a)<-4.5f&&Dispatch76.Lateral(b)<-4.5f,"AI conflict");
            }
            for(int i=0;i<7;i++)
                Require(y.Centre(i,r.Position)>r.Position&&y.Centre(i,r.Position)<r.Front,"car on wrong side");
            if(step==660)PauseHere();
        }
        Test(()=>r.Complete&&r.Stopped&&Math.Abs(r.Position-7600)<=3&&held&&meet,"delivery");
        Require(prompts>0&&host.Safety.Events==0,"KLUB vigilance");
        Console.WriteLine($"PASS VL10 cab II forward, {prompts} KLUB acknowledgements without trip, observer locked");
        Require(r.MassKg==826000&&y.CargoMass==642000&&y.Continuous,"cargo");
        for(int i=0;i<7;i++)Require(ReferenceEquals(original[i],y.Cars[i])&&y.Cars[i].Hose&&
            y.Cars[i].Code==r.Formation.Car(i)&&r.Formation.CarMass(i)==y.Cars[i].Mass,"manifest");
        Console.WriteLine($"PASS {taps} menu/HUD taps; manual lever drag callbacks to Kamenka {r.Position:0.00}; held west entrance + met AI in Olkhovo");
        Console.WriteLine("PASS same 7 wagon objects, IDs, order, cargo, 642 t, connected hoses; no saved-game migration");
    }
 }
}
