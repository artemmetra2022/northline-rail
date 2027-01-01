using RailSim;
using System;
using System.IO;

static class MissionProof40
{
    static void Check(bool value,string label){if(!value)throw new Exception(label);}
    static void Tick(FleetDrive35 r)
    {
        if(r.JobReady)r.JobAction();
        else if(r.DoorCommandAvailable)r.ToggleDoor();
        else if(r.CargoCommandAvailable)r.SetLoaded(!r.Loaded);
        else if(r.Phase==FleetPhase35.Running){
            float remaining=r.DistanceToTarget*r.Direction;
            if(r.Duty==Duty40.Shunt&&r.Stage40==1)remaining+=12;
            float target=Math.Min(r.MaxKmh-2,r.AdvisoryKmh)/3.6f;
            if(r.Duty==Duty40.Late&&remaining>90)target=Math.Max(0,target-.5f);
            if(r.PickingUp&&remaining<15)target=.52f;
            if(r.Duty==Duty40.Shunt&&r.Stage40==1&&remaining<24)target=remaining<3?0:1.4f;
            float err=target-r.Speed*r.Direction;
            r.SetPower(0);
            r.SetBrake(target==0?1:err<-.06f?Math.Min(1,.17f-err*1.35f):0);
            if(err>.04f)r.SetPower(Math.Min(1,.15f+err));
        }
        r.SetHelperContact(true);
        r.Step(!r.Diesel,!r.Diesel);
    }
    static void Drive(Duty40 job,FleetSave35 saves)
    {
        var r=FleetDrive35.Mission(job);
        if(job==Duty40.Late)Check(r.DelaySeconds==45,"initial delay");
        Check(r.OneOff&&!saves.Save(r)&&!r.RequestShunt37(),"slot isolation");
        r.SetObserver39(true);Check(!r.Observer39,"manual only");
        int seen=0;
        for(int i=0;i<50000&&!r.Finished;i++){
            seen|=1<<r.Stage40;
            Tick(r);
            if(r.OnSiding)Check(!r.OpposingActive,"occupied siding");
        }
        Console.WriteLine($"{job} {r.Elapsed:F1}s / {r.Position:F2} m / {r.Score} pts / {r.Notice}");
        Check(r.Complete&&!r.CanTurn39&&!saves.Save(r),job+" completion, stage "+r.Stage40);
        if(job==Duty40.Shunt)Check(seen==15&&r.WagonCount40==6,"collect both groups");
        if(job==Duty40.Crossing)Check(seen==7&&r.RoadClear01==1,"evacuation");
        if(job==Duty40.Late)Check(r.StopIndex==3&&r.DoorsLocked&&r.Elapsed<=FleetDrive35.LateBudget&&r.DelaySeconds<=0,"timetable");
        if(job==Duty40.Storm)Check(r.CargoHandled&&!r.Loaded,"night delivery");
    }
    static void Diesel(FleetSave35 saves)
    {
        foreach(var run in new[]{FleetDrive35.TemJob(Duty40.Assist,true),FleetDrive35.TemJob(Duty40.Assist),
            FleetDrive35.TemJob(Duty40.Shunt),FleetDrive35.TemJob(Duty40.Regular)}){
            Check(run.Diesel&&run.MassKg==126000&&!saves.Save(run),"TEM isolated");
            run.TogglePantographA();run.TogglePantographB();run.SwitchEngine();
            run.Step(true,true);
            Check(!run.EngineRunning&&!run.ContactA&&!run.ContactB&&!run.TractionAvailable,"no overhead power");
            run.SwitchEngine();run.Step(false,false);Check(run.TractionAvailable,"diesel running off wire");
            if(run.Rescue){
                for(int i=0;i<2000&&!run.TowReady;i++){
                    run.SetBrake(0);run.SetPower(run.Kmh<3?.12f:0);run.Step(false,false);
                }
                run.TowAction();Check(run.Coupled&&run.MassKg==171000,"tram attached");
            }
            float peak=0;
            for(int i=0;i<60000&&!run.Finished;i++){
                if(run.Rescue&&run.TowReady)run.TowAction();
                else if(run.Rescue){
                    float t=(float)Math.Min(10,Math.Sqrt(.42*Math.Max(0,run.TowGap-1.6f)));
                    float e=t-run.Speed;
                    run.SetPower(0);run.SetBrake(t==0?1:e<-.16f?Math.Min(1,.16f-e*1.35f):0);
                    if(e>.08f)run.SetPower(Math.Min(.55f,.08f+e*.6f));
                    run.Step(false,false);
                }else Tick(run);
                peak=Math.Max(peak,run.MassKg);
            }
            Console.WriteLine($"TEM {run.TemTitle} {run.Position:F1} m {peak/1000} t / {run.Notice}");
            Check(run.Complete&&!saves.Save(run)&&peak>FleetDrive35.TemMass,"diesel completion "+run.TemTitle);
            if(run.TowVL)Check(peak==414000,"VL attached");
        }
        var crash=FleetDrive35.TemJob(Duty40.Assist,true);
        crash.SetBrake(0);crash.SetPower(1);
        for(int i=0;i<5000&&!crash.Finished;i++)crash.Step(false,false);
        Check(crash.Failed,"hard coupling");
    }
    static void Builder(FleetSave35 saves)
    {
        foreach(var bad in new[]{null,"","D","VX","ETTTTTTTTTTTTTTT"})
            Check(!Consist41.Valid(bad),"invalid saved layout");
        var cold=FleetDrive35.NetworkRun(new Consist41("KCTCTCTCTCTCT"),0,true,false,false);
        cold.Prepare62();
        for(int i=1;i<=3;i++){cold.CycleScreen62();Check(cold.Screen62==i%3,"MSUD page");}
        Check(cold.Cold62&&!cold.PantographACommand&&!cold.PantographBCommand&&!cold.EdBreaker&&!cold.EdCompressor,"cold start");
        cold.TogglePantographB();
        for(int i=0;i<110;i++)cold.Step(false,true);
        Check(cold.ContactB&&cold.Stopped&&cold.Cold62,"cold waiting for breaker");
        cold.EdBreaker=cold.EdCompressor=true;
        for(int i=0;i<330;i++)cold.Step(false,true);
        Check(cold.Air>.75f&&cold.Cold62,"charge air");
        cold.EdValve(1);cold.Step(false,true);
        Check(!cold.Cold62,"ready to depart");
        var k62=FleetDrive35.FromConsist(new Consist41("K"));
        Check(k62.Ermak&&k62.MassKg==192000&&k62.LeadLength==Consist41.Length62,"Ermak mass and length");
        for(int valve=0;valve<=6;valve++){
            k62.EdValve(valve);
            Check(k62.EdStep==valve,"395 position "+valve);
        }
        Check(k62.Emergency,"395 VI");
        k62.EdValve(1);k62.SetAux38(.75f);
        Check(!k62.Emergency&&k62.Brake==0&&k62.Aux38==.75f,"215 independent brake");
        k62.SetAux38(0);k62.SetPower(1);
        k62.TogglePantographA();k62.TogglePantographB();
        for(int i=0;i<130;i++)k62.Step(false,false);
        Check(k62.Stopped&&k62.EffectiveTraction==0,"Ermak no wire");
        k62.TogglePantographA();k62.EdBreaker=false;
        for(int i=0;i<130;i++)k62.Step(true,false);
        Check(k62.ContactA&&k62.Stopped&&k62.EffectiveTraction==0,"Ermak breaker");
        k62.EdBreaker=true;
        for(int i=0;i<150;i++)k62.Step(true,false);
        Check(k62.Speed>0&&k62.Peak62>0,"Ermak front collector");
        var chs=FleetDrive35.FromConsist(new Consist41("S"));
        Check(chs.Chs&&chs.MassKg==126000&&chs.LeadLength==Consist41.LengthChs,"CHS4T dimensions");
        Check(new Consist41("SDDD").Coaches==3,"CHS4T passenger consist");
        chs.EdValve(1);chs.SetPower(1);chs.EdBreaker=false;
        for(int i=0;i<130;i++)chs.Step(true,true);
        Check(chs.Stopped&&chs.EffectiveTraction==0,"CHS4T main breaker");
        chs.EdBreaker=true;chs.SetPower(1);
        for(int i=0;i<150;i++)chs.Step(chs.Vl10Contact(false,chs.Position,chs.PantographATravel).InContact,
            chs.Vl10Contact(true,chs.Position,chs.PantographBTravel).InContact);
        Check(chs.ContactA&&chs.ContactB&&chs.Speed>0,"CHS4T collectors");
        chs.EdValve(6);
        Check(chs.Emergency,"CHS4T emergency");
        var ten=FleetDrive35.FromConsist(new Consist41("L"));
        Check(ten.VL10&&ten.Kind==FleetJourney35.Freight&&ten.LeadLength==Consist41.Length10&&ten.MassKg==184000,"VL10 dimensions");
        ten.SetBrake(0);ten.SetPower(1);
        ten.TogglePantographA();ten.TogglePantographB();
        for(int i=0;i<130;i++)ten.Step(false,false);
        Check(ten.EffectiveTraction==0&&ten.Stopped,"VL10 no contact");
        ten.TogglePantographB();
        for(int i=0;i<140;i++)ten.Step(false,ten.Vl10Contact(true,ten.Position,ten.PantographBTravel).InContact);
        Check(ten.ContactB&&ten.Speed>0,"VL10 rear collector");
        var tooLong=new Consist41("VDDDDDDDD");
        Check(tooLong.Outside>0,"platform edge");
        try{FleetDrive35.FromConsist(tooLong);throw new Exception("platform clearance");}
        catch(ArgumentException){}
        Check(Math.Abs(new Consist41("EDDDDDD").Length-FleetProfile36.Length(false))<.001f,"standard coach pitch");
        var mixed=new Consist41("VDCTG");
        Check(mixed.CarMass(1)==96000&&mixed.CarMass(2)==86000&&mixed.CarMass(3)==26000,"ordered weights");
        var empty=new Consist41("EG");var full=new Consist41("EC");
        Check(full.Mass-empty.Mass==70000&&full.BrakeForce>empty.BrakeForce,"load physics");
        var engines=new Consist41("VEVE");
        Check(engines.Wagons==0&&engines.Engines==4&&!engines.Cargo&&engines.Mass==828000,"transfer mass and count");
        Check(engines.BrakeForce>new Consist41("VEV").BrakeForce&&new Consist41("EV").SpeedLimit==85,"passive loco brakes and limit");
        Check(new Consist41("VVVVD").Fits&&!new Consist41("VVVVVD").Fits,"locomotive offsets at platform");
        var single=FleetDrive35.FromConsist(new Consist41("E"));
        var hauled=FleetDrive35.FromConsist(new Consist41("EE"));
        foreach(var train in new[]{single,hauled}){
            train.SetBrake(0);train.SetPower(1);
            for(int t=0;t<250;t++){train.SetHelperContact(true);train.Step(true,true);}
        }
        Check(!hauled.HelperLive&&hauled.Speed>0&&hauled.Speed<single.Speed,"only lead supplies traction");
        var oversize=new Consist41("VVVVVVVV");
        Check(oversize.TooLong&&!oversize.Fits,"track end");
        try{FleetDrive35.FromConsist(oversize);throw new Exception("too long accepted");}
        catch(ArgumentException){}
        foreach(string code in new[]{"KAUBUPNFUTCGUBP","VAUBUPNFUTCGUBP","LAUBUPNFUTCGUBP","EDDBPNU","K","KDDD","KCTCTCTCTCTCT","L","LCTCTCTCTCTCT","LDDD","LVE","M","MVE","MDTG","MCCCCCC","VEVE","EE","EV","VV","VE","EDEVCTD","VETDVE","VVVVVVV","EEEEEEEEEEEEE","E","V","EDDDDDD","VDTDC","VCTCTCTCTCTCT","EDTG","EG","VC","VDDDDDD","ETCCCCCCCCCCC"}){
            var plan=new Consist41(code);
            var r=FleetDrive35.FromConsist(plan);
            Check(r.OneOff&&!saves.Save(r)&&r.MassKg==plan.Mass&&r.MaxKmh==Math.Min(plan.SpeedLimit,CapePlan.Limit(r.Position)),"formation physics");
            int wagons=0;
            for(int i=0;i<plan.Count;i++){
                if("EV".IndexOf(plan.Car(i))<0)wagons++;
                Check(plan.Offset(i)>(i==0?0:plan.Offset(i-1)),"vehicle order");
            }
            Check(plan.Engines+wagons==code.Length&&r.Tail-46>=-350,"train fits at origin");
            Check(r.WagonCount40==wagons&&Math.Abs(r.Front-r.Tail-plan.Length)<.001f,"train bounds");
            Check(!r.CargoCommandAvailable&&r.DoorCommandAvailable==code.Contains("D"),"departure controls");
            Check(r.StopCount==(plan.Coaches==0?2:4),"station count");
            for(int i=0;i<60000&&!r.Finished;i++)Tick(r);
            Console.WriteLine($"Builder {code} {r.Elapsed:F1}s / {r.Position:F2} m / {r.Notice}");
            Check(r.Complete&&r.DoorsLocked&&!saves.Save(r),"custom journey "+code);
        }
    }
    static RailClimate Weather(Season season,WeatherKind sky)
    {
        var c=new WeatherChoice{Sky=sky};
        return new RailClimate(season,c,Atmosphere.Target(c));
    }
    static float Braking(RailClimate climate)
    {
        // Reach 40 km/h on the same flat approach, then demand full service braking.
        var t=new Trip(false);
        t.SetPower(1);
        for(int i=0;i<2000 && t.Kmh<40;i++)t.Step();
        Check(t.Kmh>=40,"brake test setup");
        float start=t.Position;
        t.Climate=climate;t.SetBrake(1);
        for(int i=0;i<3000&&!t.Stopped;i++)t.Step();
        Check(t.Stopped && t.Position<240,"braking on flat section");
        return t.Position-start;
    }
    static void CoachWalk(){
        foreach(bool two in new[]{true,false}){
            int count=two?6:4;
            var p=new CoachPath48(two,count);
            Check(!p.AtDoor&&!p.Transfer(false)&&!p.Transfer(true),"no transfers in the aisle");
            for(int direction=-1;direction<=1;direction+=2){
                for(int i=0;i<count;i++){
                    int car=direction<0?i:count-i-1;
                    Check(p.Car==car&&p.Slot==car,"car ordering");
                    p.Move(5,direction*30);
                    Check(p.Z==direction*p.End&&p.AtDoor,"closed end door");
                    if(two){
                        Check(p.Lateral<-.75f&&p.Eye>2.6f,"lower landing");
                        Check(p.Transfer(true)&&p.Upper&&p.Lateral>.76f&&p.Eye>4,"upper corridor");
                        p.Move(-10,-p.Z);
                        Check(!p.Transfer(true)&&!p.Transfer(false),"stay upstairs");
                        p.Move(-5,30*direction);
                        Check(p.Transfer(true)&&!p.Upper,"return downstairs");
                    }else Check(!p.Transfer(true)&&Math.Abs(p.Lateral)<.15f,"single aisle");
                    Check(p.Transfer(false)==(i<count-1),"bounded gangway");
                    if(i<count-1)Check(Math.Sign(p.Z)==-direction,"arrival by opposite end");
                }
            }
        }
        var separated=new CoachPath48(true,3,new[]{0,1,3});
        separated.Move(0,-50);Check(separated.Transfer(false),"coupled coaches");
        separated.Move(0,-50);Check(!separated.Transfer(false),"no passage through freight");
        foreach(string code in new[]{"EDDDDDD","VDD","MDD","EDTD"}){
            var r=FleetDrive35.FromConsist(new Consist41(code));
            r.SetObserver39(true);Check(r.Observer39,"driver takes over "+code);
            for(int tick=0;tick<80000&&!r.Finished;tick++)r.Step(true,true);
            Check(r.Complete,"passenger pilot "+code+" at "+r.Position);
        }
        Console.WriteLine("Passenger walks, landings, gangways and 4 built services passed");
    }
    static void Network()
    {
        foreach(int path in new[]{0,1,2}){
            bool yard=path==1,branch=path==2;
            double px=0,pz=0,previousS=Junction45.Toe;
            float prior=0;
            int last=branch?Junction45.Kamenka:Junction45.Grove;
            const int centre=Junction45.GroveCentre;
            double a=Junction45.Heading(centre);
            double cx=-Junction45.East(centre)-602.14*Math.Cos(a);
            double cz=centre-Junction45.Toe+Junction45.Loss(centre)-602.14*Math.Sin(a);
            for(int i=0;i<=(last+150-Junction45.Toe)*10;i++){
                float s=Junction45.Toe+i*.1f;
                Junction45.Offset(s,out var x,out var dz,out var heading,yard,branch);
                double z=(double)s-Junction45.Toe+dz;
                if(i>0)Check(Math.Abs(Math.Sqrt((x-px)*(x-px)+(z-pz)*(z-pz))-(s-previousS))<.00025,"arc length");
                Check(Math.Abs(heading-prior)<.00018,"turn continuity");
                if(branch&&s>last-210)Check(Math.Abs(heading-prior)<.000001,"straight deck");
                if(i>0)Check(branch?x>px:x<px,"roads converge");
                if(!branch&&s>=Junction45.GroveArc&&s<=Junction45.GroveArcEnd){
                    double radius=yard?598.04:602.14;
                    double dx=x-cx,shift=z-cz;
                    Check(Math.Abs(Math.Sqrt(dx*dx+shift*shift)-radius)<.003,"Grove platform radius");
                    double start=Junction45.GroveArc+(yard?Junction45.YardLoss:0);
                    double expected=-Junction45.Heading(Junction45.Yard)-Math.Max(0,s-start)/radius;
                    Check(Math.Abs(heading-expected)<.000003,"Grove tangent at "+s+" road "+path);
                    // The preceding sample at the join is on the returning turnout arc.
                    if(yard&&s==Junction45.GroveArc)
                        Check(Math.Abs(heading-prior-(s-previousS)/1372)<.000003,"yard exit tangent");
                }
                px=x;pz=z;prior=heading;previousS=s;
            }
        }
        foreach(bool inner in new[]{true,false}){
            var foot=new FootPath44(7100,6900,7100,true,true,false,Junction45.Grove,inner);
            foot.S=6828;Check(!foot.OnDeck,"before Grove ramp");
            foot.S=6836;Check(foot.OnDeck&&foot.Surface>-.1f&&foot.Surface<.3f,"Grove ramp");
            foot.S=6845;Check(foot.OnDeck&&foot.Surface==ServicePlan.DeckHeight,"level Grove deck");
        }
        var tunnel=new FootPath44(7200,7030,6600,true,true,false,Junction45.Kamenka);
        tunnel.Move(0,5);
        Check(tunnel.X<3.73f&&tunnel.Surface>0,"tunnel walkway");
        tunnel.Move(375,0);Check(tunnel.S>Junction45.TunnelEnd,"leave tunnel");
        Check(Junction45.TunnelEnd-Junction45.TunnelStart==500,"tunnel chainage");
        for(int d=Junction45.TunnelStart;d<=Junction45.TunnelEnd;d++){
            Check(Junction45.East(d)>150,"ridge clear of Grove");
            Check(PantographGeometry35.ContactAt(JourneyId.Meet707,d,1,7750,true).InContact,"tunnel collector");
        }
        Check(2*Junction45.East(6150)>140&&2*Junction45.East(6650)>580,"diverging routes");
        foreach(string stock in new[]{"EDDDDDD","SDDDDDD","VAUBUPNFUTCGUBP","LAUBUPNFUTCGUBP","KAUBUPNFUTCGUBP","M",Ed301.Short,Ed301.Local}){
            var outbound=FleetDrive35.NetworkRun(new Consist41(stock),0,false,false,true);
            Check(outbound.Position==0&&!outbound.FromShed,"platform start");
            outbound.StartInShed();
            Check(outbound.GateLocked&&outbound.Tail>FleetDrive35.ShedCentre-315&&outbound.Front<FleetDrive35.ShedCentre+32,"shed clearance "+stock);
            for(int frame=0;frame<300;frame++){
                outbound.Step(true,true);
                Check(outbound.Stopped&&outbound.Position==FleetDrive35.ShedCentre,"gate interlock");
            }
            Check(!outbound.GateLocked,"gate open");
            for(int frame=0;frame<16000&&!outbound.Finished&&outbound.Position<5;frame++){
                bool shoe=PantographGeometry35.ContactAt(JourneyId.Meet707,outbound.Position,1,outbound.WireEnd).InContact;
                Check(shoe,"shed wire");
                outbound.Step(shoe,shoe);
                if(outbound.PassengerService&&!outbound.DoorsLocked)break;
            }
            Check(outbound.PassengerService?!outbound.DoorsLocked&&Math.Abs(outbound.Position)<=3:outbound.Position>=5,
                "Sosnovaya dispatch "+stock+" "+outbound.Position+" "+outbound.Notice);
        }
        Console.WriteLine("Track separation at 6.65 km: "+(2*Junction45.East(6650))+" m");
        int count=0;
        foreach(string code in new[]{"EDDDDDD","VCTCTCTCTCTCT","M","LCTCTCTCTCTCT","KCTCTCTCTCTCT"})
        for(int origin=0;origin<4;origin++)
        foreach(bool spur in new[]{false,true})
        foreach(bool back in new[]{false,true})
        foreach(bool snow in new[]{false,true}){
            var r=FleetDrive35.NetworkRun(new Consist41(code),origin,spur,back,true);
            if(origin!=0||back){r.StartInShed();Check(!r.FromShed,"non-depot origin");}
            r.Climate=snow?Weather(Season.Winter,WeatherKind.Snow):Weather(Season.Summer,WeatherKind.Clear);
            Check(r.Observer39&&r.OneOff&&r.Progress45==0,"network launch");
            Check(r.Yard45==(!spur&&code[0]!='E'),"station track");
            Check(r.StopCount==(code[0]=='E'?5-origin:2),"service pattern");
            var deck=new FootPath44(r.LineEnd+10,r.LineEnd-200,r.LineEnd,true,true,false,r.LineEnd,r.Yard45);
            Check(deck.OnDeck&&deck.CanBoard,"station platform");
            Check(r.Throw45()!=back,"approach locking");
            if(!back)Check(r.Throw45()&&r.Diverging==spur,"route selection");
            string trip=code+" "+origin+" "+spur+" "+back+" "+snow;
            bool crossed=false;
            for(int i=0;i<80000&&!r.Finished;i++){
                if(r.Front>=Junction45.Toe-35)Check(!r.Throw45(),"switch occupied");
                if(Math.Abs(r.Position-Junction45.Toe)<1)crossed=true;
                bool power=code[0]!='E'||PantographGeometry35.ContactAt(JourneyId.Meet707,
                    r.Position,r.PantographATravel,r.WireEnd,r.Diverging).InContact;
                if(r.Twin58){
                    bool front=r.Vl10Contact(false,r.Position,r.PantographATravel).InContact;
                    bool rear=r.Vl10Contact(true,r.Position,r.PantographBTravel).InContact;
                    Check(front&&rear,"VL10 contact "+trip+" "+r.Position);
                    r.Step(front,rear);
                }else r.Step(power,true);
            }
            Check(crossed&&r.Complete&&Math.Abs(r.DistanceToTarget)<=3&&r.DoorsLocked,
                trip+" @"+r.Position+" "+r.Notice+" speed "+r.Kmh+" target "+r.Target);
            count++;
        }
        foreach(bool spur in new[]{true,false}){
            int end=spur?Junction45.Kamenka:Junction45.Grove;
            for(int i=53500;i<=end*10;i++)
                Check(PantographGeometry35.ContactAt(JourneyId.Meet707,i*.1f,1,end+150,spur).InContact,"wire "+i);
        }
        Console.WriteLine("North junction observer trips passed: "+count);
    }
    static void Seasons()
    {
        Season[] calendar={Season.Winter,Season.Spring,Season.Summer,Season.Autumn};
        for(int month=1;month<=12;month++)
            Check(RailClimate.Resolve((int)Season.Auto,month)==calendar[(month%12)/3],"calendar");
        foreach(var season in calendar){
            WeatherKind sk=WeatherKind.Clear;
            int mask=0;
            do{
                Check((mask&(1<<(int)sk))==0 && sk==RailClimate.Adapt(season,sk),"weather cycle");
                mask|=1<<(int)sk;
                foreach(DayPart hour in Enum.GetValues(typeof(DayPart))){
                    var choice=new WeatherChoice{Sky=sk,Hour=hour};
                    var climate=new RailClimate(season,choice,Atmosphere.Target(choice));
                    Check(climate.Brake>=.75 && climate.Brake<=1 && climate.Tractive(false)>.54 &&
                        climate.Tractive(true)<=1 && climate.Ice>=0 && climate.Ice<=1,"physics bounds");
                }
                sk=RailClimate.Next(season,sk);
            }while(sk!=WeatherKind.Clear);
            Check(mask==(season==Season.Winter?27:season==Season.Summer?23:31),"season weather options");
        }
        var summer=Weather(Season.Summer,WeatherKind.Clear);
        var wet=Weather(Season.Autumn,WeatherKind.Rain);
        var snow=Weather(Season.Winter,WeatherKind.Snow);
        Check(summer.Brake==1 && summer.Tractive(false)==1 && snow.Tractive(false)<snow.Tractive(true),"wire icing");
        var dryTem=FleetDrive35.FreeRide(0);
        var snowTem=FleetDrive35.FreeRide(0);
        snowTem.Climate=snow;
        foreach(var tem in new[]{dryTem,snowTem}){
            tem.SetBrake(0);tem.SetPower(1);
            for(int i=0;i<150;i++)tem.Step(false,false);
        }
        Check(dryTem.Speed>snowTem.Speed && snowTem.Speed>0,"TEM winter adhesion");
        Check(snow.Tractive(true,.25f)==.25f,"light throttle below adhesion limit");
        float a=Braking(summer),b=Braking(wet),c=Braking(snow);
        Check(a<b && b<c,"braking distances");
        Console.WriteLine($"PASS 40 km/h: summer {a:F2} m, autumn rain {b:F2} m, winter snow {c:F2} m");
        foreach(JourneyId j in Enum.GetValues(typeof(JourneyId))){
            if(!ServicePlan.Valid(j))continue;
            var t=new Trip(j){Climate=snow};t.SetObserver39(true);
            for(int i=0;i<50000&&!t.Finished;i++)t.Step();
            Console.WriteLine($"Winter {j}: {t.State} {t.Position:F1} m");
            Check(t.State==RunState.Complete,"winter "+j);
        }
        foreach(FleetJourney35 j in Enum.GetValues(typeof(FleetJourney35))){
            var r=new FleetDrive35(j){Climate=snow};r.SetObserver39(true);
            for(int i=0;i<65000&&!r.Finished;i++)r.Step(true,true);
            Console.WriteLine($"Winter {j}: {r.Phase} {r.Position:F1} m");
            Check(r.Complete,"winter "+j);
        }
        for(var job=Duty40.Assist;job<=Duty40.Late;job++){
            var r=FleetDrive35.Mission(job);
            r.Climate=job==Duty40.Storm?Weather(Season.Summer,WeatherKind.Rain):snow;
            for(int i=0;i<60000&&!r.Finished;i++)Tick(r);
            Console.WriteLine($"Seasonal {job}: {r.Elapsed:F1}s / {r.Notice}");
            Check(r.Complete,"seasonal mission "+job);
            if(job==Duty40.Late)Check(r.Elapsed<FleetDrive35.LateBudget-5,"winter timetable margin");
        }
    }
    static void TestKlub(){
        var k=new Klub53();var run=new object();
        void Tick(float speed=50,Aspect aspect=Aspect.Clear,float signal=800,bool auto=false,bool shunt=false,bool emergency=false){
            k.Step(run,true,auto,shunt,1,100,speed,80,900,60,aspect,signal,1,false,emergency,speed==0);
        }
        Tick();Check(k.Prompt==300,"KLUB departure");
        k.Confirm();Tick();Check(k.Prompt==0,"KLUB acknowledge");
        Tick(45,Aspect.Caution);Check(k.Prompt==300,"KLUB code change");
        for(int i=0;i<300;i++)Tick(45,Aspect.Caution);
        Check(k.TripReason==Klub53.Fault.Vigilance,"KLUB vigilance timeout");
        Tick(0,emergency:true);Check(k.Holding,"KLUB latched");
        Tick(0);Check(!k.Holding,"KLUB reset");
        for(int i=0;i<150;i++){Tick(90);k.Confirm();}
        Check(k.TripReason==Klub53.Fault.Speed,"KLUB overspeed despite RB");
        Tick(0);Tick(30,Aspect.Stop,50);int near=k.Allowed;
        Tick(30,Aspect.Stop,250);Check(k.Allowed>near&&k.Allowed<80,"KLUB braking curve");
        Tick(0);Tick(2,Aspect.Stop,2);Tick(2);
        Check(k.TripReason==Klub53.Fault.Signal,"KLUB red overrun");
        Tick(0);
        for(int i=0;i<3200;i++)Tick(auto:true);
        Check(!k.Holding&&k.Prompt==0,"KLUB observer");
        Tick(15,shunt:true);Check(!k.HasSignal&&k.Allowed==25,"KLUB shunt");
        Console.WriteLine("KLUB supervision checks passed");
    }
    internal static void Run(string dir)
    {
        TestKlub();
        Seasons();
        CoachWalk();
        Network();
        var view=new RunRecord{Trip=new Trip(false).Snapshot(),UtcTicks=638000000000000000L,
            View=new ViewSnapshot{ViewIndex=12,FrameCap=60}};
        Check(RunCodec.Decode(RunCodec.Encode(view,3,7),3,7,out var back,out _)==DecodeStatus.Good
            &&back.View.ViewIndex==12,"contact camera survives resume");
        view.View.ViewIndex=13;Check(!view.View.Valid,"unknown camera rejected");
        var saves=new FleetSave35(Path.Combine(dir,"mission-slots"));
        var ordinary=new FleetDrive35(FleetJourney35.Freight);
        Check(saves.Save(ordinary),"baseline slot");
        for(int i=0;i<4;i++){
            var free=FleetDrive35.FreeRide(i);
            Check(free.FreeTem&&free.Diesel&&free.StopCount==4&&free.TargetName==FleetDrive35.StationName(i),"free departure");
            Check(!saves.Save(free),"free slot isolation");
            for(int leg=0;leg<2;leg++){
                float target=free.Reverse?0:CapePlan.End;
                free.SetBrake(0);free.SetPower(.65f);
                for(int t=0;t<50000&&!free.Finished&&free.Position!=target;t++)free.Step(false,false);
                Check(!free.Finished&&free.Position==target&&free.Stopped&&free.Power==0,"free terminus");
                free.SetReverser(-free.Direction);
            }
        }
        Console.WriteLine("PASS TEM free ride, 4 starts, both directions, no forced stops");
        var path=new FootPath44(11,-119,8,true,true,false);
        Check(path.CanBoard&&path.OnDeck,"cab exit onto platform");
        path.Move(0,-10);Check(path.X>=2.08f,"train blocks crossing");
        path.Move(-135,0);Check(!path.CanBoard,"walk past tail");
        path.Move(0,-6);Check(path.X<0,"cross behind consist");
        path.Move(135,0);path.Move(0,7);Check(path.X<=-2.08f,"left body collision");
        path.Move(8,0);path.Move(0,6);Check(path.X>2,"walk around nose");
        path.Move(6000,0);Check(path.S<=CapePlan.End+38,"line bounds");
        var loop=new FootPath44(4250,4100,4240,true,true,true);
        loop.Move(0,-7);Check(loop.X>=MeetPlan.Spacing+2.08f,"siding train");
        Console.WriteLine("PASS foot route, platform, train collision, siding and bounds");
        Diesel(saves);
        Builder(saves);
        for(var job=Duty40.Assist;job<=Duty40.Late;job++)Drive(job,saves);
        Check(saves.TryLoad(ordinary.Kind,out var restored)&&!restored.OneOff&&restored.Position==0,"normal save preserved");
        var late=FleetDrive35.Mission(Duty40.Late);
        for(int i=0;i<=FleetDrive35.LateBudget*50;i++)late.Step(true,false);
        Check(late.Failed,"late with doors closed at origin");
        foreach(var job in new[]{Duty40.Assist,Duty40.Crossing,Duty40.Shunt,Duty40.Late}){
            var r=FleetDrive35.Mission(job);
            for(int i=0;i<15000&&!r.Finished;i++){
                if(r.DoorCommandAvailable)r.ToggleDoor();
                r.SetBrake(0);r.SetPower(1);r.Step(true,true);
            }
            Check(r.Failed,job+" unsafe approach");
        }
        var recovery=FleetDrive35.Recovery();
        for(int i=0;i<2000&&!recovery.TowReady;i++){
            recovery.SetBrake(0);recovery.SetPower(recovery.Kmh<3?.18f:0);recovery.Step(true,true);
        }
        Check(recovery.TowReady&&!saves.Save(recovery),"Chizhik pickup and slot isolation");
        recovery.TowAction();Check(recovery.Coupled&&recovery.Direction==1,"Chizhik attached");

        var a=FleetDrive35.Mission(Duty40.Double);var b=FleetDrive35.Mission(Duty40.Double);
        a.JobAction();b.JobAction();b.SetHelperContact(true);
        for(int i=0;i<100;i++){
            a.SetBrake(0);b.SetBrake(0);a.SetPower(1);b.SetPower(1);a.Step(true,true);b.Step(true,true);
        }
        Check(b.Kmh>a.Kmh*1.7,"second locomotive supplies force only on contact");
        Console.WriteLine("PASS 6 missions, failure cases, helper traction and slot isolation");
    }
}
