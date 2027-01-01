using System;
using RailSim;
public static class NorthProof {
 static int n=0,doors=0;
 static void Check(bool ok,string text){if(!ok)throw new Exception(text);}
 public static void Main(string[] args){
  if(args[0]=="identity"){RailSim.Editor.AndroidBuild.Verify();return;}
  bool extended=PackageChecks.Setup(args[0],args[1]);
  if(args.Length>2)return;
  for(int i=77500;i<=102300;i++){
   float s=i*.1f;
   var shoe=PantographGeometry35.ContactAt(JourneyId.Meet707,s,1,10250,true);
   Check(shoe.InContact,"pantograph "+s+" "+shoe.X);
   if(s>=8610)Check(Junction45.Heading(s)==0f,"not straight");
  }
  Console.WriteLine("Tangent east="+Junction45.East(10100)+" from 8610; wire PASS, 24801 samples");
  foreach(var code in new[]{"EDDDDDD","VAUBUPNFUTCGUBP","M",Ed301.Short,Ed301.Local,"LAUBUPNFUTCGUBP","KAUBUPNFUTCGUBP","SDDDDDD"})
  for(int target=0;target<(extended?4:2);target++)
  for(int origin=0;origin<4+Math.Max(0,target-1);origin++)
  foreach(bool back in new[]{false,true}){
   int e=Math.Max(0,target-1);
   var manual=new FleetHost35().ui.Start(code,origin,target,back,true);
   var r=new FleetHost35().ui.Start(code,origin,target,back,false);
   Check(manual.Position==r.Position && manual.Target==r.Target,"manual dispatch");
   Check(r.FromShed==(!back&&origin==0),"shed");
   string tag=code+" "+origin+"->"+target+" back="+back;
   Check(r.Progress45==0&&r.Observer39&&r.Network&&r.OneOff,tag);
   Check(r.StopCount==(r.PassengerService?5+e-origin:2),tag);
   if(e>0)Check(!r.Throw45()&&r.Diverging,"locked "+tag);
   int opened=0;
   for(int i=0;i<140000&&!r.Finished;i++){
    if(r.Doors==FleetDoor35.Open && r.StopIndex==opened){
     Check(r.Stopped&&Math.Abs(r.DistanceToTarget)<=3,tag+" door");
     if(r.Target>=8900){
      var walk=new FootPath44(r.Front,r.Tail,r.Position,true,true,false,r.LineEnd);
      Check(walk.OnDeck&&walk.X>1.98f&&walk.CanBoard,"walk "+tag);
      Check(r.Tail>=(r.Target==8900?8708:9842.5),"tail "+r.Tail+" "+tag);
     }
     doors++;opened++;
    }
    bool a=PantographGeometry35.ContactAt(JourneyId.Meet707,r.Position,r.PantographATravel,r.WireEnd,r.Diverging).InContact,b=true;
    if(r.Twin58){a=r.Vl10Contact(false,r.Position,r.PantographATravel).InContact;b=!r.Chs&&r.Vl10Contact(true,r.Position,r.PantographBTravel).InContact;}
    r.Step(a,b);
   }
   Check(r.Complete&&r.DoorsLocked&&Math.Abs(r.DistanceToTarget)<3.01&&opened==(r.PassengerService?r.StopCount:0),tag+" @"+r.Position+" "+r.Notice+" count "+opened+" target "+r.Target);
   n++;
  }
  Check(n==(extended?304:128),"journey count");
  Console.WriteLine("PASS "+n+" manual starts, "+n+" observer trips, "+doors+" station door calls.");
 }
}
