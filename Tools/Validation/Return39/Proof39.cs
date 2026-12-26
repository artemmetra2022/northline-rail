using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
namespace RailSim{
class Proof39{
 static int n,saves,road,ticks;static void Q(bool ok,string why){n++;if(!ok)throw new Exception(why);}
 static void CheckCross(Crossing38 c,float lo,float hi){if(Crossing38.Overlap(lo,hi)){Q(c.Gate==0&&c.Alert>0,"crossing open under stock");road++;}}
 static void Legacy(JourneyId j){
  var d=new Trip(j);d.SetObserver39(true);int repeat=0;
  for(int leg=0;leg<3;leg++){
   string last="";var seen=new List<string>();float start=d.Position;int i=0;bool sawRed=false;
   for(;!d.Finished&&i<130000;i++){
    var s=d.Snapshot();float x=d.Position;Q(!d.CanTurn39,"nonterminal allowed");
    if(i%513==0||d.State==RunState.Boarding&&d.DoorSeconds==.02f){
     var rec=new RunRecord{Trip=s,View=new ViewSnapshot{FrameCap=60}};Q(rec.Valid,"save invalid "+j+"/"+leg+"/"+i+" "+d.Goal+" "+d.State+" "+x+" doors="+d.Doors+" mid="+s.MidServed+" lake="+s.LakeServed);
     var a=RunCodec.Encode(rec,3,7);Q(RunCodec.Decode(a,3,7,out var v,out _)==DecodeStatus.Good,"decode");Q(Trip.TryRestore(v.Trip,out d),"restore");saves++;
    }
    if(d.State==RunState.Boarding&&last!=d.ServiceStop.ToString()){last=d.ServiceStop.ToString();seen.Add(last);}
    if(d.Red&&d.Stopped&&Line.InWaitWindow(d.SignalDistance))sawRed=true;
    d.Step();ticks++;Q(Math.Abs(d.Position-x)<=Math.Abs(d.Speed)*.0203f+.007f,"teleport");
    Q(d.DoorsLocked||d.Stopped,"doors moved");CheckCross(d.VisibleCrossing38,d.Position-MeetPlan.PlayerTail,d.Front);
    if(i==129999)Console.WriteLine("TIMEOUT "+d.Position+" v"+d.Speed+" dir"+d.Direction+" goal"+d.Goal+" doors"+d.Doors+" red"+d.Red+" origin "+d.OriginServed+" hold "+d.HoldForSignal39(out var g)+" gap "+g);
   }
   Console.WriteLine(j+" leg "+leg+" ticks "+i+" end "+d.Position+" "+d.State+" stops "+string.Join(",",seen)+" redwait="+sawRed);
   Q(d.State==RunState.Complete&&d.Stopped&&d.CanTurn39,"legacy finish "+j+" leg "+leg);
   Q(seen.Count==(d.Coastal?4:d.Local?3:2),"legacy stops count");Q(seen[0]==d.StartStop39.ToString()&&seen.Last()==d.Terminal.ToString(),"stop order");
   if(j==JourneyId.SignalHold&&!d.Return39)Q(sawRed,"observer missing wait");
   if(leg<2){float x=d.Position;Q(d.Turn39()&&d.Position==x&&!d.CanTurn39,"turn in place");Q(d.Observer39&&d.Direction==d.CabSign39,"crew handover");repeat++;}
  }Q(repeat==2,"loops");
 }
 static void Fleet(FleetJourney35 k,string folder){
  var d=new FleetDrive35(k);d.SetObserver39(true);var slot=new FleetSave35(folder);bool f=k==FleetJourney35.Freight;
  for(int leg=0;leg<3;leg++){
   int ops=0,i=0;float first=d.Position;FleetPhase35 prev=d.Phase;var seen=new List<string>();
   for(;!d.Finished&&i<140000;i++){
    float x=d.Position;var data=d.Capture();Q(!d.CanTurn39,"early fleet turn");bool was=d.Loaded;
    if(i%797==0||d.ServiceProgress>.48&&d.ServiceProgress<.49){
      Q(slot.Save(d)&&slot.TryLoad(k,out d)&&d.Capture().SequenceEqual(data),"fleet save "+k+" "+leg+" "+i+" "+d.TargetName+" "+d.Phase);
      saves++;
    }
    bool at=d.Phase!=FleetPhase35.Running;if(at&&(seen.Count==0||seen.Last()!=d.TargetName))seen.Add(d.TargetName);
    d.Step(true,true);ticks++;if(d.Loaded!=was)ops++;
    Q(Math.Abs(d.Position-x)<=Math.Abs(d.Speed)*.0203f+.007f,"teleport fleet");Q(d.DoorsLocked||d.Stopped,"fleet doors moved");CheckCross(d.VisibleCrossing38,FleetProfile36.Tail(f,d.Position),FleetProfile36.Front(f,d.Position));
    if(i==139999)Console.WriteLine("F TIMEOUT "+d.Position+" v"+d.Speed+" tar "+d.Target+" adv "+d.AdvisoryKmh+" phase "+d.Phase);
   }
   Console.WriteLine(k+" leg "+leg+" ticks "+i+" end "+d.Position+" service "+string.Join(",",seen)+" cargo "+ops);
   Q(d.Complete&&d.CanTurn39&&Math.Abs(d.Position-d.Target)<=3,"fleet complete");
   if(!f)Q(seen.Count==4,"fleet passenger stops");else Q(ops==(d.Return39?0:2),"cargo count");
   if(leg<2){float x=d.Position;Q(d.Turn39()&&x==d.Position,"fleet turn");Q(d.Observer39&&d.Direction==d.CabSign39,"fleet reverser");}
  }
 }
 static void SignalBoundaries(){
  int count=0;foreach(int dir in new[]{-1,1})foreach(bool coast in new[]{false,true}){
    for(int m=GameBlock39.Next(dir==1?-300:5500,dir,coast);m!=int.MinValue;m=GameBlock39.Next(m,dir,coast)){
      int end=GameBlock39.Next(m,dir,coast);if(end==int.MinValue)continue;
      foreach(float length in new[]{130.4f,186.95f,200.3932f}){
       float n=m-dir*.2f,tail=n-dir*length;
       Aspect A()=>GameBlock39.Head(m,dir,coast,Aspect.Clear,Math.Min(tail,n),Math.Max(tail,n),true,false,0,0);
       Q(A()!=Aspect.Stop,"premature red");n=m;tail=n-dir*length;Q(A()==Aspect.Stop,"first body enters: must immediately be red");
       for(float x=0;x<=Math.Abs(end-m)+length;x+=.57f){n=m+dir*x;tail=n-dir*length;Q(A()==Aspect.Stop,"not held over full protected block");count++;}
       tail=end+dir*.2f;n=tail+dir*length;Q(A()!=Aspect.Stop,"failed to release after tail");
      }
    }
  }
  Q(GameBlock39.Head(Line.Departure,1,true,Aspect.Clear,0,0,false,true,600,670)==Aspect.Stop,"AI on shared main");
  Q(GameBlock39.Head(CapePlan.Distant,1,true,Aspect.Clear,0,0,false,true,3700,3760)==Aspect.Clear,"parallel track wrongly blocks main");
  Q(GameBlock39.Blink(Aspect.Caution,Line.Distant)&&!GameBlock39.Blink(Aspect.Stop,Line.Signal),"blinking");
  Console.WriteLine("PASS complete-envelope optical restrictions "+count+" boundary samples, opposite/parallel traffic.");
 }
 static void Override(){
   var r=new Trip(JourneyId.Clear);r.SetObserver39(true);int i=0;while(r.Speed<5&&i++<10000)r.Step();
   r.SetPower(.95f);r.SetBrake(1);Q(r.Observer39&&r.Brake!=1,"locked manual controls");r.EmergencyButton();Q(r.Emergency&&!r.Observer39&&r.Assisted39,"driver emergency overrides observer");
   var h=new Trip(JourneyId.Clear);h.SetObserver39(true);while(!h.Finished)h.Step();h.Turn39();var v=h.Snapshot();v.Position=221;v.State=RunState.Boarding;v.ServiceStop=PlatformStop.Cape;Q(!Trip.ValidSnapshot(v),"invalid return platform save");
   foreach(var kind in new[]{FleetJourney35.Freight,FleetJourney35.Passenger}){var f=new FleetDrive35(kind);f.SetObserver39(true);f.ToggleEmergency();Q(!f.Observer39&&f.Emergency,"fleet override");}
 }
 static int Main(string[] a){try{SignalBoundaries();Override();var dir=Path.Combine(Path.GetTempPath(),"nl039-"+Guid.NewGuid());foreach(JourneyId j in Enum.GetValues(typeof(JourneyId)))Legacy(j);foreach(FleetJourney35 k in Enum.GetValues(typeof(FleetJourney35)))Fleet(k,dir);
 Console.WriteLine("PASS ticks="+ticks+" assertions="+n+" serialized_restores="+saves+" road_occupied_ticks="+road);return 0;}catch(Exception e){Console.WriteLine(e);return 1;}}
}}

