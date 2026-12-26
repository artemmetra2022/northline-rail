using System;using RailSim;
static class IndependentRoad{
static void Go(FleetDrive35 d,int n){for(int i=0;i<n;i++)d.Step(true,true);}
static FleetDrive35 Stop(float target,float thresh){
 var d=new FleetDrive35(FleetJourney35.Freight);d.SetBrake(0);d.SetPower(1);
 for(int i=0;i<20000;i++){if(d.Position>=thresh){d.SetPower(0);d.SetBrake(1);if(d.Stopped)break;}else{d.SetPower(d.Speed<1.6f? .4f:0);}Go(d,1);}return d;}
public static void Verify(){
 foreach(bool east in new[]{true,false}){
 float endpoint=east?FleetProfile36.Front(true,0):FleetProfile36.Tail(true,0);
 float target=175+(east?-8.8f:8.8f)-endpoint;float lo=target-12,hi=target+1;
 for(int k=0;k<24;k++){float mid=(lo+hi)/2;var tmp=Stop(target,mid);if(tmp.Position<target)lo=mid;else hi=mid;}
 var d=Stop(target,lo);Go(d,600);Console.WriteLine($"Actual №801 stopped {d.Stopped} end at {d.Position+endpoint:F3} reference 175, gate {d.CrossingState38.Gate}, alert {d.CrossingState38.Alert}");
 if(!d.Stopped||d.CrossingState38.Alert<=0||d.CrossingState38.Gate!=0)throw new Exception("stopped train must keep gates closed");
 var worst=0;int unsafeArea=0,lane=0,underArm=0;
 for(int phase=0;phase<1800;phase+=3){Go(d,3);var b=d.Capture();if(!FleetDrive35.Restore(b,FleetJourney35.Freight,out var q))throw new Exception("restore");
 q.SetReverser(east?1:-1);q.SetBrake(0);q.SetPower(1);
 bool any=false,l=false,road=false;
 for(int i=0;i<1000;i++){Go(q,1);var c=q.CrossingState38;float nose=endpoint+q.Position; bool inApron=east?nose>=166.5f:nose<=183.5f;
 if(inApron&&c.Gate>0){any=true;worst=Math.Max(worst,c.Gate);}
 if((east?nose>=172.445f:nose<=177.555f)&&c.Gate>0){l=true;if((east?Math.Abs(c.PosA):Math.Abs(c.PosB))<3.6f)road=true;}
 if((east?nose>180:nose<170))break;}
 if(any)unsafeArea++;if(l)lane++;if(road)underArm++;
 }
 if(unsafeArea!=0||lane!=0||underArm!=0)throw new Exception("stopped-relaunch interlock failed");
 Console.WriteLine($"east={east} trials with not down at protected envelope={unsafeArea}/600 worst gate step={worst}, at actual near road lane edge={lane}/600 and car overlaps={underArm}");
 }
}}