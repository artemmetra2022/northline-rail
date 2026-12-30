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
        int FromSeat(float x,float y,float z,float power=0,float brake=0)=>
            Ed301.Project(.69f,Ed301.Floor+1.56f,Ed301.DeskZ-.65f,x-.69f,y-1.56f,z+.65f,power,brake);
        Require(FromSeat(.944f,.886f,-.019f)==0&&FromSeat(.899f,.886f,-.014f)==1,"door controls");
        Require(FromSeat(.818f,.898f,.185f)==2&&FromSeat(.855f,.898f,.182f)==13,"raise/lower");
        Require(FromSeat(1.075f,.898f,.158f)==3&&FromSeat(1.002f,.898f,.166f)==4,"lights");
        Require(FromSeat(.533f,.964f,.277f)==5&&FromSeat(.800f,.964f,.277f)==9,"LCD actions");
        Require(FromSeat(.141f,.979f,.227f)==6&&FromSeat(.807f,.886f,-.004f)==7,"vigilance and horn");
        Require(FromSeat(.183f,1.054f,.265f)==8&&FromSeat(.853f,.886f,-.009f)==14,"stop and whistle");
        for(int j=0;j<6;j++){
            float v=j*.2f,z=Ed301.GripZ(v);
            Require(FromSeat(.482f,.948f,z,v)==10,"controller "+j);
            if(j>0)Require(z>Ed301.GripZ(v-.2f),"power handle moves away");
        }
        for(int j=0;j<=6;j++){
            float v=j/6f;
            double a=(Ed301.BrakeAngle(v)-13)*Math.PI/180;
            Require(FromSeat(1.325f-.19f*(float)Math.Cos(a),.985f,-.103f+.19f*(float)Math.Sin(a),0,v)==11,"brake grip "+j);
            if(j>0)Require(Math.Sin(a)<Math.Sin((Ed301.BrakeAngle(v-1f/6)-13)*Math.PI/180),"brake handle moves toward driver");
        }
        Require(FromSeat(.3f,.9f,.066f)==12&&FromSeat(1.325f,.985f,-.103f)==11,"reverser and brake");
        Require(FromSeat(.75f,1.6f,.63f)==-1,"windscreen");
        Require(Ed301.Shoe==4.25f&&Ed301.Door(true,1)==5.604f,"0431 model anchors");
        for(int j=0;j<6;j++)Require(Ed301.Notch(j*.2f)==j,"notch");
        foreach(string code in new[]{Ed301.Local,Ed301.Short}){
            var plan=new Consist41(code);
            var r=FleetDrive35.FromConsist(plan);
            foreach(var key in Ed301.Keys)
                Require(FromSeat(key.X,key.Top,key.Z)==key.Action,"desk mesh "+key.Mesh);
            var manual=FleetDrive35.FromConsist(plan);
            for(int j=0;j<=6;j++){
                manual.EdValve(j);
                Require(manual.EdStep==j&&manual.Emergency==(j==6),"valve "+j);
                Require(FleetDrive35.Restore(manual.Capture(),manual.Kind,out var restored,plan)&&restored.EdStep==j,"valve save "+j);
            }
            manual.EdValve(1);manual.EdValve(4);
            for(int i=0;i<50;i++)manual.Step(false,false);
            Require(manual.Brake>.29f&&manual.Brake<.35f,"graduated application");
            manual.EdValve(3);float held=manual.Brake;
            for(int i=0;i<50;i++)manual.Step(false,false);
            Require(manual.Brake==held,"lap");
            var walk=new CoachPath48(false,code.Length,null,true);
            for(int i=1;i<code.Length;i++){walk.Move(.06f,-22.06f);Require(walk.Car==i&&Math.Abs(walk.Z)<.1f,"gangway rear");}
            for(int i=code.Length-2;i>=0;i--){walk.Move(0,22.06f);Require(walk.Car==i&&Math.Abs(walk.Z)<.1f,"gangway front");}
            for(int origin=0;origin<4;origin++)foreach(bool via in new[]{false,true})foreach(bool back in new[]{false,true}){
                var route=FleetDrive35.NetworkRun(plan,origin,via,back,true);
                route.EnableCorridorTraffic();
                Require(route.EdRearCab==back&&route.StopCount==5-origin,"network ED cab");
                int visited=0;
                for(int n=0;n<80000&&!route.Finished;n++){
                    route.Step(false,false);
                    if(route.Doors==FleetDoor35.Open&&route.StopIndex==visited)visited++;
                    if(!route.Finished)Require(route.ContactA,"network supply "+route.Position);
                }
                Require(route.Complete&&visited==5-origin,"network ED "+origin+" "+code+" "+via+" "+back+" "+route.Position+" "+route.Notice);
                Console.WriteLine($"PASS {code} origin={origin} branch={via} reverse={back} stops={visited}");
            }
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
