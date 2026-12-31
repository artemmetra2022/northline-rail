using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using RailSim;

internal static class FleetDriveProof35
{
    static int checks,restores;
    static readonly byte[] legacy={4,2,1,7,8};
    static void Q(bool pass,string why){checks++;if(!pass)throw new Exception(why);}
    static void Eq(FleetDrive35 a,FleetDrive35 b,string reason)
    {Q(a.Capture().SequenceEqual(b.Capture()),reason);}
    static void Step(FleetDrive35 d,int n,bool a=true,bool b=true){for(int i=0;i<n;i++)d.Step(a,b);}
    static void Epoch(string dir,ref FleetDrive35 d,string label)
    {
        var s=new FleetSave35(dir);
        Q(s.Save(d),"save "+label);Q(s.TryLoad(d.Kind,out var re),"reload "+label);Eq(d,re,"snapshot exact "+label);
        d=re;restores++;
    }
    static void CabMigrate38(string dir){
        string oldDir=Path.Combine(dir,"previous"),newDir=Path.Combine(dir,"next");
        var old=new FleetSave35(oldDir);var d=new FleetDrive35(FleetJourney35.Freight);Step(d,4);Q(d.RequestShunt37(),"RC3 shunt baseline");Q(old.Save(d),"old duty saved");
        var oldBytes=Directory.GetFiles(oldDir).ToDictionary(x=>x,x=>File.ReadAllBytes(x));var fresh=new FleetSave35(newDir);fresh.ImportPrevious37(oldDir);
        Q(fresh.TryLoad(FleetJourney35.Freight,out var x)&&x.ShuntRequested37&&x.Capture().SequenceEqual(d.Capture()),"exact older shunt bytes migrated");
        x.SetRearDuty38(true);x.SetAux38(.7f);Step(x,30);Q(!x.RearDuty38&&x.AuxCylinder38>.6f,"cab locked before terminal, separate brake response");
        Q(fresh.Save(x),"save aux");Q(fresh.TryLoad(x.Kind,out var y)&&y.Capture().SequenceEqual(x.Capture()),"new cab+aux sector restore");
        var exact=y.Capture();fresh.ImportPrevious37(oldDir);Q(fresh.TryLoad(x.Kind,out var z)&&z.Capture().SequenceEqual(exact),"rerunning migration cannot revert newer drive");
        foreach(var p in oldBytes)Q(File.ReadAllBytes(p.Key).SequenceEqual(p.Value),"previous release file untouched");
        var psg=new FleetDrive35(FleetJourney35.Passenger);var oldP=psg.Capture();psg.SetAux38(1);psg.SetRearDuty38(true);Q(psg.Capture().SequenceEqual(oldP),"passenger save and controls unaffected");
        var empty=new FleetDrive35(FleetJourney35.Freight);var en=empty.Capture().Concat(new byte[]{255,255,255,255,38,0,0,0,0,0,0,0,0,0}).ToArray();
        Q(!FleetDrive35.Restore(en,FleetJourney35.Freight,out _),"noncanonical all-zero new extension is rejected");
        var tombOld=new FleetSave35(Path.Combine(dir,"tombold"));Q(tombOld.Save(psg)&&tombOld.TryClear(psg.Kind),"previous cleared slot");var tombNew=new FleetSave35(Path.Combine(dir,"tombnew"));tombNew.ImportPrevious37(Path.Combine(dir,"tombold"));Q(!tombNew.TryLoad(psg.Kind,out _),"cleared slot not resurrected");
        Console.WriteLine("PASS 038: optional aux/section state, exact legacy snapshot, preserved 037/tombstone migration and independent locomotive brake.");
    }
    static void Probe(string dir)
    {
        CabMigrate38(Path.Combine(dir,"cab038"));
        var d=new FleetDrive35(FleetJourney35.Freight);
        Q(!d.Loaded&&d.MassKg==1132000&&d.Direction==1&&d.Phase==FleetPhase35.Running,"freight initial");
        d.SetLoaded(true);Q(!d.Loaded,"off-stop load ignored");
        Step(d,100,true,false);Q(d.ContactA&&!d.ContactB,"A feedback");
        Step(d,1,false,true);Q(!d.ContactA&&d.ContactB,"B feedback");
        d.TogglePantographA();Step(d,34,true,true);Q(d.PantographATravel<.7f&&d.PantographATravel>.6f&&d.ContactB&&!d.ContactA,"independent panto travel");
        Epoch(dir,ref d,"partial pantograph");
        d.TogglePantographB();Q(!d.TractionAvailable,"both commands down immediate");Step(d,100,true,true);
        Q(d.PantographATravel==0&&d.PantographBTravel==0&&!d.ContactA&&!d.ContactB,"visual feedback cannot bypass commands");
        d.SetBrake(0);d.SetPower(1);Step(d,100,true,true);Q(d.Speed==0,"no contacts no force");
        d.SetPower(0);d.TogglePantographA();Step(d,100,true,false);Q(d.ContactA&&!d.ContactB,"A recontact");
        d.SetReverser(-1);d.SetPower(1);Step(d,360,true,false);
        Q(d.Position<-2&&d.Speed<-1,"reverse actual motion");
        d.SetReverser(1);Q(d.Direction==-1,"reject moving reverse");
        d.ToggleDoor();Q(d.DoorsLocked,"freight no door");
        var old=d.Speed;double oldpos=d.Position;d.TogglePantographA();d.Step(true,true);
        Q(!d.ContactA&&!d.TractionAvailable&&d.Speed<old+.08&&d.Speed>old-.08&&d.Position<oldpos,"contact loss coast not instant stop");
        Epoch(dir,ref d,"reversing coasting");
        d.ToggleEmergency();Q(d.Emergency&&d.Power==0,"emergency trip");
        d.ToggleEmergency();Q(d.Emergency,"emergency cannot reset moving");
        Step(d,500,false,false);Q(d.Stopped,"emergency stops reverse");
        d.ToggleEmergency();Q(!d.Emergency&&d.Brake==1,"emergency stationary reset");
        var p=new FleetDrive35(FleetJourney35.Passenger);p.TogglePantographB();Step(p,100,false,true);
        Q(!p.PantographBCommand&&p.PantographBTravel==0&&!p.ContactB,"B absent passenger");
        p.SetPower(1);p.SetBrake(0);Step(p,130,true,true);Q(p.Position==0&&p.Power==0&&!p.TractionAvailable,"origin service compulsory");
        p.ToggleDoor();Step(p,21);Q(p.Doors==FleetDoor35.Opening&&p.DoorTravel>.2f,"origin transition");
        Epoch(dir,ref p,"partial door opening");
        Step(p,FleetDrive35.OpenTicks-21);Q(p.Doors==FleetDoor35.Open&&p.DoorTravel==1,"origin open");
        p.ToggleDoor();Q(p.Doors==FleetDoor35.Open,"cannot close before dwell");
        Step(p,FleetDrive35.BoardTicks);Q(p.DoorCommandAvailable&&p.ServiceProgress==1,"full dwell");
        p.ToggleDoor();Step(p,40);Q(p.Doors==FleetDoor35.Closing,"closing");
        Epoch(dir,ref p,"closing door");
        Step(p,FleetDrive35.CloseTicks-40);
        Q(p.Phase==FleetPhase35.Running&&p.DoorsLocked&&p.StopIndex==1,"ready after full closure");
        var bOnly=new FleetDrive35(FleetJourney35.Freight);
        bOnly.TogglePantographA();bOnly.SetBrake(0);Step(bOnly,100,false,true);bOnly.SetPower(1);Step(bOnly,95,false,true);
        Q(bOnly.Speed>.5f&&bOnly.ContactB&&!bOnly.ContactA&&bOnly.EffectiveTraction==1,"B alone supplies traction");
        bOnly.TogglePantographB();Q(!bOnly.TractionAvailable,"toggle removes contact before tick");
        Epoch(dir,ref bOnly,"between command and next visual sample");
        var snap=bOnly.Capture();var pause=new FleetSave35(dir);
        Q(pause.Save(bOnly)&&pause.TryLoad(bOnly.Kind,out var paused)&&paused.Capture().SequenceEqual(snap),"pause without a Step freezes exact state");
        var boundary=new FleetDrive35(FleetJourney35.Freight);boundary.SetReverser(-1);boundary.SetBrake(0);boundary.SetPower(1);Step(boundary,1800);
        Q(boundary.Failed&&boundary.Finished&&!boundary.Complete&&boundary.Position<-46&&boundary.Stopped,"physical game boundary");
        Epoch(dir,ref boundary,"failed boundary");
        Console.WriteLine("PASS controls: 2 independent collector commands + separate contact feedback, B alone powers freight; no B for EP20; real reverse and coasting, emergency/reset, compulsory doors, paused snapshot, game boundary.");
    }
    static float EmptyAcceleration()
    {
        var d=new FleetDrive35(FleetJourney35.Freight);d.SetBrake(0);Step(d,100);
        d.SetPower(1);Step(d,95);Q(d.Speed>0&&d.Acceleration>0,"empty cargo acceleration");
        return d.Acceleration;
    }
    static readonly int[] marks={360,1180,1610,2220,2650,3160,4540,5030};
    static readonly int[] limits={100,50,100,60,40,85,65,40};
    static void Drive(FleetDrive35 d)
    {
        if(d.Direction!=1){d.SetPower(0);d.SetReverser(1);}
        double remaining=d.DistanceToTarget;
        double want=Math.Min((d.MaxKmh-1.6f)/3.6,Math.Sqrt(2*.32*Math.Max(0,remaining-1.15)));
        for(int i=0;i<marks.Length;i++)
            if(marks[i]>d.Position&&marks[i]<d.Target)
                want=Math.Min(want,Math.Sqrt(Math.Pow((limits[i]-2.0)/3.6,2)+2*.44*Math.Max(0,marks[i]-d.Position-12)));
        if(remaining<90)want=Math.Min(want,Math.Max(.64,.075*(remaining-1.75)));
        if(remaining<=2.1)want=0;
        double error=want-d.Speed;
        if(want==0||error<-.20)
        {d.SetPower(0);d.SetBrake(want==0?1f:(float)Math.Min(.93,Math.Max(.14,-error*.43)));}
        else if(error>.16)
        {d.SetBrake(0);d.SetPower((float)Math.Min(1,Math.Max(.09,error*.45)));}
        else{d.SetPower(0);d.SetBrake(0);}
        d.Step(true,true);
    }
    static void Serve(FleetDrive35 d)
    {
        d.SetPower(0);
        if(d.Kind==FleetJourney35.Passenger)
        {if(d.DoorCommandAvailable)d.ToggleDoor();}
        else if(d.CargoCommandAvailable)
        {bool desired=d.Phase==FleetPhase35.Stop;d.SetLoaded(!desired);Q(d.CargoCommandAvailable&&d.Loaded!=desired,"wrong load direction ignored");d.SetLoaded(desired);}
        d.Step(true,true);
    }
    static void Trip(string dir,FleetJourney35 kind,float emptyAcc)
    {
        var d=new FleetDrive35(kind);
        int priorStop=-1,passes=0,exchanges=0;float max=0,loadedAcc=0,minSeparation=10000,prevArc=d.OpposingDistance;
        bool met=false,hadLoaded=false,wasServing=false;int movingSnapshot=0,serviceSnapshot=0,pivotSnapshot=0,loadedTicks=-1;
        int watchdog=0;float priorEnergy=0;var seenStops=new System.Collections.Generic.List<string>();
        double previousOppChain=d.OpposingChain;
        while(!d.Finished&&watchdog++<55000)
        {
            bool serving=d.Phase!=FleetPhase35.Running;
            if(serving&&!wasServing)
            {
                Q(d.Stopped&&Math.Abs(d.DistanceToTarget)<=FleetDrive35.StopTolerance,"station datum");
                Q(d.StopIndex>priorStop,"stop order");priorStop=d.StopIndex;
                seenStops.Add($"{d.StopIndex}:{d.TargetName}, stop {d.Position:F3}m, err {d.DistanceToTarget:F3}m");
            }
            wasServing=serving;
            if(serving)
            {
                var old=d.Position;bool beforeLoaded=d.Loaded;float beforeMass=d.MassKg, beforeFill=d.CargoFill01;
                bool loading=d.Phase==FleetPhase35.Stop;
                Serve(d);
                if(kind==FleetJourney35.Freight){
                    Q(d.CargoFill01>=0&&d.CargoFill01<=1,"visual fill bounded");
                    Q(loading?d.CargoFill01>=beforeFill:d.CargoFill01<=beforeFill,"visual fill monotonic");
                    if(d.Phase==FleetPhase35.Stop||d.Phase==FleetPhase35.Final){
                        Q(d.Loaded==beforeLoaded&&d.MassKg==beforeMass,"mass held until operation completed");
                        Q(d.Power==0&&d.EffectiveTraction==0&&d.Acceleration==0,"stationary cargo transfer");
                    }else{
                        Q(d.Loaded==loading&&d.MassKg==(loading?1552000:1132000)&&d.CargoFill01==(loading?1:0),"last tick commits mass/fill");
                    }
                }
                Q(d.Speed==0&&Math.Abs(d.Position-old)<.00001f,"immobile service");
                if(d.Kind==FleetJourney35.Passenger&&d.Doors!=FleetDoor35.Locked){d.SetPower(1);Q(d.Power==0&&d.EffectiveTraction==0,"blocked open traction");}
                if(serviceSnapshot!=priorStop+1&&(d.DoorTravel>.25f||d.Kind==FleetJourney35.Freight&&d.ServiceProgress>=.5f))
                {
                    if(kind==FleetJourney35.Freight){
                        Q(d.ServiceProgress==.5f&&d.CargoFill01==.5f,"half transfer at 2 sec");
                        Q(d.Loaded!=loading&&d.MassKg==(loading?1132000:1552000),"half transfer committed mass unchanged");
                        var forged=d.Capture();forged[96]=(byte)(loading?1:0);
                        Q(!FleetDrive35.Restore(forged,kind,out _),"premature mass commit rejected");
                    }
                    Epoch(dir,ref d,$"service-{priorStop}");serviceSnapshot=priorStop+1;
                    if(kind==FleetJourney35.Freight){
                        Q(d.CargoFill01==.5f&&d.Loaded!=loading,"half transfer recovered exactly");
                        d.ToggleEmergency();var frozen=d.CargoFill01;Step(d,20);Q(d.CargoFill01==frozen,"emergency pauses transfer");
                        d.ToggleEmergency();
                        Console.WriteLine($"PASS {(loading?"load":"unload")}: 2s disk restore, fill {d.CargoFill01:F2}, committed mass {d.MassKg/1000:F0}t; emergency pauses transfer.");
                    }
                }
                if(d.Phase==FleetPhase35.Running){exchanges++;if(kind==FleetJourney35.Freight&&d.Loaded)loadedTicks=0;}
            }
            else
            {
                if(loadedTicks>=0&&loadedTicks<195)
                {
                    d.SetBrake(0);d.SetPower(loadedTicks<100?0:1);d.Step(true,true);loadedTicks++;
                    if(loadedTicks==195){loadedAcc=d.Acceleration;Q(loadedAcc<emptyAcc*.91&&loadedAcc>0,"loaded acceleration lower");}
                }
                else Drive(d);
                if(movingSnapshot<2&&d.Position>(movingSnapshot==0?630:3150)&&d.SpeedKmh>12)
                {Epoch(dir,ref d,$"moving-{movingSnapshot++}");}
            }
            max=Math.Max(max,d.SpeedKmh);
            Q(d.Air>=0&&d.Air<=1&&d.EnergyKwh>=priorEnergy,"reservoir/energy");
            Q(d.AdvisoryKmh>=0&&d.AdvisoryKmh<=d.MaxKmh+.001,"advisory speed inside limits, even while serving");priorEnergy=d.EnergyKwh;
            Q(d.OpposingChain-23>=MeetPlan.LowParallel+.1&&d.OpposingChain+23<=MeetPlan.HighParallel-.1,"parallel whole pair");
            Q(d.OpposingDistance+.0001>=prevArc&&d.OpposingChain<=previousOppChain+.001,"oncoming monotonic");prevArc=d.OpposingDistance;previousOppChain=d.OpposingChain;
            if(d.OpposingStarted&&Math.Abs(d.OpposingChain-d.Position)<48)
            {met=true;float sep=MeetPlan.Offset(d.OpposingChain);minSeparation=Math.Min(minSeparation,sep);Q(sep>=7.19f,"meeting physical branch");passes++;}
            if(d.OpposingStarted&&d.OpposingSpeed>3&&pivotSnapshot++==0)
            {
                Epoch(dir,ref d,"moving encounter");
                var replay=new FleetSave35(dir);Q(replay.TryLoad(kind,out var a),"encounter reload");
                var b=new FleetDrive35(kind);Q(FleetDrive35.Restore(d.Capture(),kind,out b),"encounter clone");
                Step(a,200);Step(b,200);Eq(a,b,"resumed meeting same pose");
            }
            if(d.Loaded)hadLoaded=true;
            if(d.Complete){exchanges++;}
        }
        Q(d.Complete&&!d.Failed&&d.StopIndex==d.StopCount-1,"end "+kind+" "+d.Position+" "+d.Speed+" "+d.Notice+" loop "+watchdog);
        Q(d.EnergyKwh>1&&d.Score>65,"reasonable driving "+d.Score);
        Q(met&&passes>0&&minSeparation>=7.19f,"actual passing event");
        Q(exchanges==(kind==FleetJourney35.Freight?2:4),"every service "+exchanges);
        if(kind==FleetJourney35.Freight)Q(hadLoaded&&!d.Loaded&&d.CargoHandled&&loadedAcc>0,"loaded hauled and delivered");
        Epoch(dir,ref d,"completed");
        Console.WriteLine($"{kind}: complete {d.Position:F3}m, {d.Elapsed:F2}s, {d.Score}/100, max {max:F2} km/h, {d.EnergyKwh:F2} kWh; {passes} overlapping encounter ticks, sep {minSeparation:F3}m, {d.OpposingDistance:F2}m sidetrack traversal.");
        Console.WriteLine(string.Join("\n",seenStops));
        if(kind==FleetJourney35.Freight)Console.WriteLine($"Empty/loaded matched traction acceleration: {emptyAcc:F4} → {loadedAcc:F4} m/s²; 1132 → 1552 game tonnes.");
    }
    static void Journal(string dir)
    {
        var d=new FleetDrive35(FleetJourney35.Freight);var p=new FleetDrive35(FleetJourney35.Passenger);
        var s=new FleetSave35(dir);string old=Path.Combine(dir,"northline_ranked.save");File.WriteAllBytes(old,legacy);
        Q(s.Save(d)&&s.Save(p),"independent slots");
        Step(d,20);var first=d.Capture();Q(s.Save(d),"first");
        Step(d,20);Q(s.Save(d),"second");string a=Path.Combine(dir,"north-fleet36-freight.a"),b=Path.Combine(dir,"north-fleet36-freight.b");
        byte[] rawA=File.Exists(a)?File.ReadAllBytes(a):null,rawB=File.Exists(b)?File.ReadAllBytes(b):null;
        Q(s.Save(d)&&File.ReadAllBytes(a).SequenceEqual(rawA)&&File.ReadAllBytes(b).SequenceEqual(rawB),
            "unchanged pause or exit must preserve both recovery generations");
        string newest=BitConverter.ToInt64(rawA,9)>BitConverter.ToInt64(rawB,9)?a:b;
        var newestBytes=File.ReadAllBytes(newest);File.WriteAllBytes(newest,new byte[]{1,2,3});
        Q(s.TryLoad(d.Kind,out var f)&&f.Capture().SequenceEqual(first),"truncated newest fallback");
        var malicious=(byte[])newestBytes.Clone();malicious[22+1]=222;using(var sha=SHA256.Create()){var h=sha.ComputeHash(malicious,0,malicious.Length-32);Buffer.BlockCopy(h,0,malicious,malicious.Length-32,32);}
        File.WriteAllBytes(newest,malicious);Q(s.TryLoad(d.Kind,out f)&&f.Capture().SequenceEqual(first),"invalid enum checksum fallback");
        Q(s.TryLoad(p.Kind,out var p2),"passenger unaffected");Eq(p,p2,"exact independent passenger");
        Q(File.ReadAllBytes(old).SequenceEqual(legacy),"legacy untouched");
        Q(s.TryClear(d.Kind)&&!s.TryLoad(d.Kind,out _),"tombstone prevents old resume");Q(s.TryLoad(p.Kind,out _),"clear other journey unaffected");
        Q(s.Save(d)&&s.TryLoad(d.Kind,out f),"new run after clear");Eq(d,f,"exact new save");
        var bad=d.Capture();bad[3]=0;bad[4]=0;bad[5]=0;bad[6]=0;bad[7]=0;bad[8]=0;bad[9]=248;bad[10]=127;Q(!FleetDrive35.Restore(bad,d.Kind,out _),"NaN rejected");
        var forged=new FleetDrive35(FleetJourney35.Freight).Capture();forged[67]=2;forged[97]=1;
        Q(!FleetDrive35.Restore(forged,FleetJourney35.Freight,out _),"impossible unloaded haul rejected");
        forged[1]=(byte)FleetPhase35.Complete;forged[96]=0;
        Q(!FleetDrive35.Restore(forged,FleetJourney35.Freight,out _),"forged completion away from final rejected");
        var inaccessible=new FleetSave35(old);Q(!inaccessible.Save(d)&&File.ReadAllBytes(old).SequenceEqual(legacy),"storage blocked by file handled without damage");
        Console.WriteLine("PASS journal: independent atomic two generations, corruption/truncation/semantic fallback, impossible loading/completion, tombstone, unavailable storage, legacy bytes unchanged.");
    }
    static void Profiles(){
        int[] signals={48,1940,3050,4020};int[] next={1940,3050,4020,5450};
        foreach(bool freight in new[]{true,false}){
            float lead=freight?44.8732f:22f,trail=freight?234.4692f:186.95f;
            Q(Math.Abs(FleetProfile36.Length(freight)-trail)<.001f&&Math.Abs(FleetProfile36.Lead(freight)-lead)<.001f,"real full length");
            for(int i=0;i<signals.Length;i++){
                for(float s=signals[i]-lead*.5f-3;s<=next[i]+trail+5;s+=2.75f){
                    float front=s+lead*.5f,tail=front-trail;
                    bool occupied=front>=signals[i]&&tail<=next[i];
                    Q((FleetProfile36.ForwardAspect(signals[i],front,tail)==Aspect.Stop)==occupied,"occupied block and release after actual consist tail, "+signals[i]);
                }
                float hi=next[i];Q(FleetProfile36.ForwardAspect(signals[i],hi+trail-.25f,hi-.25f)==Aspect.Stop,"rear still in section");
                Q(FleetProfile36.ForwardAspect(signals[i],hi+trail+.25f,hi+.25f)==Aspect.Clear,"rear clears section");
            }
            Q(FleetProfile36.ForwardAspect(CapePlan.Exit,6000,5500)==Aspect.Stop,"end buffer stays stop");
            float p=4020f;Q(FleetProfile36.ForwardAspect(CapePlan.Distant,p,p-trail)==Aspect.Caution,"distant caution");
            Q(FleetProfile36.Occupies(MeetPlan.HighClear+trail-.25f,MeetPlan.HighClear-.25f,MeetPlan.LowClear,MeetPlan.HighClear),"siding still occupied by tail");
            Q(!FleetProfile36.Occupies(MeetPlan.HighClear+trail+.25f,MeetPlan.HighClear+.25f,MeetPlan.LowClear,MeetPlan.HighClear),"siding clear");
        }
        Q(FleetProfile36.Mass(false,false)==522000f&&FleetProfile36.Mass(true,false)==1132000f&&FleetProfile36.Mass(true,true)==1552000f,"profile mass independently specified");
        Console.WriteLine("PASS 2 full geometry profiles, 4 block signals each, rear boundary on either side, permanent buffer stop and siding tail clearance.");
    }
    public static int Main(string[] args)
    {
        TrafficProof56.Run();
        TrafficProof56.FleetCorridor(args[0]);
        MissionProof40.Run(args[0]);
        EdProof301.Run(args[0]);
        string dir=Path.Combine(args[0],"fleet-proof-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);
        Console.WriteLine("FleetDrive35 actual C# deterministic route proof (managed, not Unity Player).");
        Profiles();Probe(dir);float empty=EmptyAcceleration();Trip(dir,FleetJourney35.Freight,empty);Trip(dir,FleetJourney35.Passenger,empty);Journal(dir);
        Console.WriteLine($"PASS {checks} assertions, {restores} real disk restores; both services, independent mirrored contact, cargo load/unload, all doors and dwell, crossing, deterministic persistence.");
        return 0;
    }
}
