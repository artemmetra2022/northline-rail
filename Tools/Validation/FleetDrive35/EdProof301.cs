using System;
using System.Linq;
using RailSim;

static class EdProof301
{
    static void Require(bool b,string msg){if(!b)throw new Exception(msg);}
    internal static void CabRestore(string dir)
    {
        var plan=new Consist41(Ed301.Short);
        var run=FleetDrive35.FromConsist(plan);
        run.SetReverser(-1);
        Require(FleetDrive35.Restore(run.Capture(),run.Kind,out var old,plan)&&
            !old.EdRearCab&&old.Direction==-1,"legacy snapshot defaults to the front cab");

        Require(run.SwitchEdCab()&&run.EdRearCab&&run.Direction==-1,"switch to rear cab");
        // The route direction may differ from the active cab's default direction.
        run.SetReverser(1);
        var journal=new FleetSave35(dir,plan);
        Require(journal.Save(run),"save rear cab");
        Require(journal.TryLoad(run.Kind,out var restored)&&restored.EdRearCab&&
            restored.Direction==1,"restore rear cab and independent reverser direction");
        Console.WriteLine("PASS ED4M rear cab, independent reverser direction and legacy snapshot");
    }

    internal static void Run(string dir)
    {
        CabRestore(System.IO.Path.Combine(dir,"ed-cab-restore"));
        Require(!Consist41.Valid("HR")&&!Consist41.Valid("HRTRRHE"),"unpaired section");
        int FromSeat(float x,float y,float z,float power=0)=>Ed301.Project(.73f,2.993f,8.933f,x-.73f,y-2.993f,z-8.933f,power);
        for(int j=0;j<10;j++)Require(FromSeat(.488f+.072f*j,2.414f,9.805f)==j,"button ray "+j);
        for(int j=0;j<6;j++)Require(FromSeat(.27f,2.522f,9.456f+j*.055f,j*.2f)==10,"controller ray "+j);
        Require(FromSeat(.123f,2.406f,9.469f)==12&&FromSeat(1.13f,2.494f,9.49f)==11,"reverser/brake rays");
        for(int j=0;j<10;j++)Require(Ed301.Hit(.488f+.072f*j,9.805f)==j,"button "+j);
        Require(Ed301.Hit(.27f,9.53f)==10&&Ed301.Hit(1.31f,9.57f)==11&&Ed301.Hit(.12f,9.56f)==12&&Ed301.Hit(.65f,10.3f)==-1,"levers");
        for(int j=0;j<6;j++)Require(Ed301.Notch(j*.2f)==j,"notch");
        foreach(string code in new[]{Ed301.Local,Ed301.Short}){
            var plan=new Consist41(code);
            var r=FleetDrive35.FromConsist(plan);
            var journal=new FleetSave35(dir,plan);
            Require(r.Ed&&r.PassengerService&&r.StopCount==4&&plan.Fits,"selection");
            var rider=new CoachPath48(false,plan.Count-1);
            for(int i=0;i<plan.Count-2;i++){
                rider.Move(0,-25);
                Require(rider.Transfer(false)&&rider.Car==i+1,"car transfer");
            }
            var exit=new FootPath44(r.Front,r.Tail,7.23f,true,true,false,r.LineEnd);
            Require(exit.CanBoard,"cab exit");
            int motors=code.Count(x=>x=='R');
            for(int i=0;i<code.Length;i++){
                bool head=code[i]=='H';
                float centre=i==0?0:-plan.Offset(i-1);
                for(int e=-1;e<=1;e+=2){
                    float z=centre+(i==plan.Count?-1:1)*Ed301.Door(head,e);
                    Require(z-3-.69f>=-185&&z+3+.69f<=18,"door outside platform");
                }
                if(i>0){
                    float joint=(i==1?0:-plan.Offset(i-2))-centre;
                    Require(Math.Abs(joint-((code[i-1]=='H'?Ed301.Head:Ed301.Car)+(head?Ed301.Head:Ed301.Car))*.5f)<.00002,"coupler pitch");
                }
            }
            r.SetReverser(-1);Require(r.Reverse,"reverse");r.SetReverser(1);
            r.TogglePantographA();for(int i=0;i<105;i++)r.Step(true,true);
            Require(!r.ContactA&&r.LiveMotors==0&&r.PantographATravel==0,"lower");
            r.TogglePantographA();r.ToggleDoor();r.SetPower(1);
            for(int i=0;i<101;i++)r.Step(false,false);
            Require(r.ContactA&&r.LiveMotors==motors&&r.Stopped&&r.EffectiveTraction==0,"door interlock");
            Require(!new FleetSave35(dir).Save(r),"separate slots");
            var klub=new Klub53();
            void StepKlub(float speed)=>klub.Step(r,true,false,false,1,r.Position,speed,60,500,40,Aspect.Clear,900,1,false,false,false);
            StepKlub(10);Require(klub.Prompt>0,"vigilance request");
            klub.Confirm();StepKlub(10);Require(klub.Prompt==0,"RB");
            for(int j=0;j<151;j++)StepKlub(70);
            Require(klub.Holding&&klub.TripReason==Klub53.Fault.Speed,"KLUB overspeed");
            int stops=0;bool moving=false,blended=false;float maxX=0;
            r.SetObserver39(true);
            for(int tick=0;tick<65000&&!r.Finished;tick++){
                r.Step(false,false);
                if(tick%500==0){
                    Require(journal.Save(r),"journal write");
                    Require(journal.TryLoad(r.Kind,out var restored)&&restored.Formation.Code==plan.Code&&r.Capture().SequenceEqual(restored.Capture()),"resume");
                    r=restored;
                }
                if(r.Doors==FleetDoor35.Open&&r.StopIndex==stops){
                    Console.WriteLine($"{code} {r.TargetName} t={r.Elapsed:F1} error={r.DistanceToTarget:F3} m");
                    Require(r.Stopped&&Math.Abs(r.DistanceToTarget)<=3,"stop");stops++;
                }
                if(r.Speed>.1f)moving=true;
                if(r.BrakeCylinder>.1f&&r.ElectricalFraction>.1f)blended=true;
                if(!r.Finished){
                    Require(r.ContactA,"loss of supply");
                    if(tick%20==0)for(int i=0;i<plan.Count;i++)if(plan.Car(i)=='R'){
                        var h=r.Shoe301(i,r.Position,1);
                        Require(h.InContact,"strip off wire");maxX=Math.Max(maxX,Math.Abs(h.X));
                    }
                }
            }
            Require(moving&&blended&&stops==4&&r.Complete,"journey "+r.Position+" "+r.Notice);
            Console.WriteLine($"PASS ED4M {code}, {plan.Length:F3} m, {motors} motor cars, max wire offset {maxX:F3} m, {r.Elapsed:F1} s");
        }
    }
}
