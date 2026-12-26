using System;using System.IO;using System.Linq;using RailSim;
static class CrossingAdversary{
 static int n,phases,pass,reroutes;static void Q(bool x,string m){n++;if(!x)throw new Exception(m);}
 static byte[] Bytes(Crossing38 c){using(var s=new MemoryStream())using(var w=new BinaryWriter(s)){c.Write(w);return s.ToArray();}}
 static Crossing38 Clone(Crossing38 c){using(var s=new MemoryStream(Bytes(c)))using(var b=new BinaryReader(s))return Crossing38.Read(b);}
 static void Scenario(float len,float speed,bool west,int offset,bool meet){
  Crossing38 c=default;for(int k=0;k<offset;k++)c.Step(false,false);bool closed=false,reopened=false,seenA=false,seenB=false;
  float t=-850f;int prevGate=188;int flagged=0;
  for(int k=0;k<14000;k++){float x=west?175-t:175+t;float lo=west?x:x-len,hi=west?x+len:x;float targ=west?-speed:speed;
   float ol=175-(t-230),oh=ol+65.2f;bool opp=meet;bool req=Crossing38.Wants(lo,hi,targ)||opp&&Crossing38.Wants(ol,oh,-speed*.9f);
   bool hit=Crossing38.Overlap(lo,hi)||opp&&Crossing38.Overlap(ol,oh);c.Step(req,hit);Q(c.Valid,"crossing state invalid");Q(Math.Abs(c.Gate-prevGate)<=1,"jumping gate");prevGate=c.Gate;
   if(c.Alert>0&&c.Gate==188)flagged++;if(c.Gate==0){closed=true;seenA|=Math.Abs(c.PosA+11f)<.015;seenB|=Math.Abs(c.PosB+11f)<.015;}
   if(hit){Q(c.Gate==0,"train arrives before full closure");Q(Math.Abs(c.PosA)>7.8f&&Math.Abs(c.PosB)>7.8f,"vehicle in conflict");Q(c.Lit,"dark while train present");}
   if(c.Gate<188)Q(Math.Abs(c.PosA)>7.0f&&Math.Abs(c.PosB)>7.0f,"gate overlaps moving car");
   if(k%43==0){var b=Clone(c);Q(Bytes(b).SequenceEqual(Bytes(c)),"snapshot differs");b.Step(req,hit);var a=c;a.Step(req,hit);Q(Bytes(a).SequenceEqual(Bytes(b)),"non-deterministic resume");phases++;}
   if(closed&&c.Alert==0&&t>len+500){reopened=true;break;}t+=speed*.02f;
  }Q(closed&&reopened&&flagged>=89,"incomplete cycle");pass++;
 }
 static void RestartGuardBoundaries(){
 var g=Crossing38.RestartGuard; Q(g<100&&g>8.5f,"bounded restart guard, does not cover start");
 foreach(bool east in new[]{true,false})foreach(float gap in new[]{8.51f,10f,32f,65.99f,66.01f,70f,120f})foreach(float v0 in new[]{0f,2.4f,11f}){
  float offset=east?-1:1,endpoint=175+offset*gap;float lo=east?endpoint-200:endpoint,hi=east?endpoint:endpoint+200;
  var c=default(Crossing38);bool stopReq=Crossing38.Wants(lo,hi,0);Q(stopReq==(gap<=g),"stationary boundaries");for(int k=0;k<2000;k++)c.Step(stopReq,false);
  Q(stopReq?c.Lit&&c.Gate==0:!c.Lit&&c.Gate==188,"stationary close and long-distance release");
  // For a physical standstill start, the vehicle accelerates from rest. For a moving approach the
  // preceding tick is already protected by the predictor, including at the boundary.
  float v=v0;if(v0>0){c=default;for(int k=0;k<600;k++)c.Step(Crossing38.Wants(lo,hi,-offset*v),false);}
  bool hit=false;for(int k=0;k<3500;k++){v=Math.Min(26,v+.92f*.02f);lo-=offset*v*.02f;hi-=offset*v*.02f;
   bool inside=Crossing38.Overlap(lo,hi);c.Step(Crossing38.Wants(lo,hi,-offset*v),inside);
   if(inside){hit=true;Q(c.Lit&&c.Gate==0,"boundary approach entered before closure");}
   if(hit&&!inside&&Math.Min(Math.Abs(lo-175),Math.Abs(hi-175))>g+175)break;}
  Q(hit,"missed simulated passage");for(int k=0;k<500;k++)c.Step(false,false);Q(!c.Lit&&c.Gate==188,"not released after full clearance");
 }
 var baseD=new FleetDrive35(FleetJourney35.Freight);baseD.SetBrake(0);baseD.SetPower(1);
 while(FleetProfile36.Front(true,baseD.Position)<150)baseD.Step(true,true);
 var oldOpen=new Crossing38();oldOpen.Seed(false);oldOpen.PosA=.1f;oldOpen.PosB=-5f;oldOpen.VelA=3;oldOpen.VelB=5;
 baseD.CrossingState38=oldOpen;byte[] former=baseD.Capture();former[former.Length-Crossing38.Bytes-1]=92;
 Q(FleetDrive35.Restore(former,baseD.Kind,out var migrated),"old R2 save invalid");var mm=migrated.VisibleCrossing38;Q(mm.Gate==0&&mm.Lit&&mm.PosA<=-11&&mm.PosB<=-11,"old R2 must normalize before rendering, without changing train");
 Q(migrated.Position==baseD.Position&&migrated.Speed==baseD.Speed,"migration changed train");var newData=migrated.Capture();Q(newData[newData.Length-Crossing38.Bytes-1]==93&&FleetDrive35.Restore(newData,baseD.Kind,out var replay)&&replay.Capture().SequenceEqual(newData),"R3 exact restore");
 var tr=new Trip(JourneyId.Clear);var rec=new RunRecord{Trip=tr.Snapshot(),View=new ViewSnapshot{FrameCap=60}};rec.Trip.Position=155;rec.Trip.Crossing=oldOpen;
 var oldRanked=RunCodec.Encode(rec,3,7,9);Q(RunCodec.Decode(oldRanked,3,7,out var decoded,out var wire)==DecodeStatus.Good&&wire==9&&decoded.Trip.Crossing.Gate==0&&decoded.Trip.Crossing.PosA<=-11,"R2 ranked near-save correction");
 }
 public static void Main(){IndependentRoad.Verify();ApproachNear.Verify();RestartGuardBoundaries();
  foreach(float len in new[]{44.8732f,76.2f,130.4f,186.95f,200.3932f})foreach(float v in new[]{8f,16.2f,27.7f,42.2f})foreach(bool west in new[]{false,true})foreach(bool meet in new[]{false,true})foreach(int p in new[]{0,117,512,977})Scenario(len,v,west,p,meet);
  var c=new Crossing38();c.Step(true,true);Q(c.Gate==0&&c.Lit,"old-save initial occupancy");for(int k=0;k<700;k++)c.Step(true,true);for(int k=0;k<100;k++)c.Step(false,false);Q(c.Gate>0&&c.Gate<188,"opening");for(int k=0;k<250;k++){c.Step(true,false);Q(c.Lit,"renewal briefly permits traffic");}Q(c.Gate==0,"renewed closure failed");
  var sudden=new Crossing38();sudden.Step(true,false);Q(sudden.Gate==0&&sudden.Lit,"old approach snapshot must show closed before first visible passage");
  var waiting=new Crossing38{Started=true,Gate=188,PosA=-11,PosB=-11,VelA=0,VelB=0};waiting.Step(true,false);Q(!waiting.CommitA&&!waiting.CommitB,"stationary cars cannot reserve on new warning");
  foreach(FleetJourney35 kind in new[]{FleetJourney35.Passenger,FleetJourney35.Freight}){
   var d=new FleetDrive35(kind);if(kind==FleetJourney35.Passenger){d.ToggleDoor();for(int i=0;i<2000;i++)d.Step(true,true);d.ToggleDoor();for(int i=0;i<400;i++)d.Step(true,true);}
   d.SetBrake(0);d.SetPower(1);int hits=0,stages=0;bool opened=false;
   for(int i=0;i<12000;i++){d.Step(true,true);var x=d.CrossingState38;float lo=FleetProfile36.Tail(kind==FleetJourney35.Freight,d.Position),hi=FleetProfile36.Front(kind==FleetJourney35.Freight,d.Position);
    if(Crossing38.Overlap(lo,hi)){Q(x.Gate==0&&x.Lit,"actual player passage");hits++;}if(i%91==27){var bytes=d.Capture();Q(FleetDrive35.Restore(bytes,kind,out var a),"actual restore");Q(Bytes(a.CrossingState38).SequenceEqual(Bytes(x)),"actual road fidelity");for(int j=0;j<20;j++){a.Step(true,true);d.Step(true,true);}Q(a.Capture().SequenceEqual(d.Capture()),"native tick replay mismatch");stages++;}
    if(hits>0&&x.Alert==0){opened=true;break;}
   }Q(hits>0&&opened,"did not traverse "+kind);reroutes+=stages;
  }
  Console.WriteLine($"PASS {n} assertions; {pass} mixed scenarios both directions, stops/re-approach, cars, alternating lamps and full gate clearance, {phases} phase restores, {reroutes} actual player restores.");
 }
}
