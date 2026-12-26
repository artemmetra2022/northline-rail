using System;using RailSim;
static class ApproachNear{
 static FleetDrive35 Start(bool freight){var d=new FleetDrive35(freight?FleetJourney35.Freight:FleetJourney35.Passenger);if(!freight){d.ToggleDoor();for(int i=0;i<2000;i++)d.Step(true,true);d.ToggleDoor();for(int i=0;i<400;i++)d.Step(true,true);}d.SetBrake(0);d.SetPower(1);return d;}
 public static void Verify(){
 foreach(bool freight in new[]{true,false}){
  var orig=Start(freight);float first=0; int chosen=-1;var snap=new byte[0];
  for(int n=0;n<2000;n++){orig.Step(true,true);if(n<300)continue; FleetDrive35 q;FleetDrive35.Restore(orig.Capture(),orig.Kind,out q); q.SetPower(0);q.SetBrake(1);for(int k=0;k<2000&&!q.Stopped;k++)q.Step(true,true);float f=FleetProfile36.Front(freight,q.Position);if(f>166.5)break;if(f>165&&f>first){first=f;chosen=n;snap=q.Capture();}}
  Console.WriteLine("chosen "+freight+" braking at "+chosen+" ticks from departure, head stopped "+first);
  if(snap.Length==0)throw new Exception("failed to obtain actual near stop");var src=Start(freight);FleetDrive35 initial;FleetDrive35.Restore(snap,src.Kind,out initial);
  float worst=0;int conflict=0,poor=0;string evidence="";
  for(int wait=0;wait<2000;wait++){initial.Step(true,true);if(initial.CrossingState38.Gate!=0||!initial.CrossingState38.Lit)throw new Exception("opened during standstill");FleetDrive35 q;FleetDrive35.Restore(initial.Capture(),initial.Kind,out q);q.SetBrake(0);q.SetPower(1);
   bool firstCross=false;for(int k=0;k<650;k++){q.Step(true,true);float front=FleetProfile36.Front(freight,q.Position);var c=q.CrossingState38;
   if(front>=175-3.55&&!firstCross){firstCross=true;float angle=c.Raised;if(angle>worst){worst=angle;evidence=$"wait={wait} ticks since stop, after launch={k}, gate={c.Gate}/188, carA={c.PosA}, carB={c.PosB}";}if(angle>0)poor++;}
   // Train front in the lane occupied by each car.
   if((front>=175-1.72-.875&&Math.Abs(c.PosA)<1.70f+2.052f)||(front>=175+1.72-.875&&Math.Abs(c.PosB)<1.70f+2.052f)){conflict++;break;}
   if(front>187)break;
   }}
  if(poor!=0||conflict!=0)throw new Exception("lane conflict");Console.WriteLine("2000 retained standstill phases then launch, each after exact restore");Console.WriteLine($"full physical deck entry while gates still raised: {poor} cases, maximum raised fraction {worst}; true car/train overlap {conflict}. Worst case: "+evidence);
 }}
}
