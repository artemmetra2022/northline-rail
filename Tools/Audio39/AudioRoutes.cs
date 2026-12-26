using System;using System.Linq;using System.Collections.Generic;using UnityEngine;
namespace RailSim{
 internal static class AudioRoutes{
  static int checks,frames,maxvoices;static RailAudio audio;
  static void Q(bool ok,string reason){checks++;if(!ok)throw new Exception(reason);}
  static AudioSource Horn=>AudioSource.All[7];
  static void Render(TrainSound39 s,Heard39 h,bool live=true,float dt=.02f){
    Time.unscaledDeltaTime=Time.deltaTime=dt;Q(audio.Play39(s,h,live),"production Foley bank active (no fallback)");
    int voices=0;foreach(var a in AudioSource.All){
     if(a.isPlaying){Q(a.volume>=0&&a.volume<=1&&a.panStereo>=-1&&a.panStereo<=1&&a.pitch>0&&a.clip!=null,"source parameters");voices++;}
     a.Advance(dt);
    }maxvoices=Math.Max(maxvoices,voices);Q(voices<=12&& (live||voices==0),"bounded voices/quiet pause");frames++;
  }
  static void Controls(){
    Q(Resources.loads==18&&AudioSource.All.Count==12,"one bank/12 reusable sources");
    foreach(var hz in new[]{30,60,120}){
      var dt=1f/hz;var s=new TrainSound39{LiveA=true,RaiseA=true,Freight=hz==30};var h=Heard39.Cab;
      Render(s,h,true,dt);int starts=Horn.starts;audio.DeskHornBegin33();audio.DeskHornBegin33();audio.Horn();
      for(int i=0;i<8*hz;i++){s.Elapsed+=dt;Render(s,h,true,dt);Q(Horn.isPlaying&&Horn.starts==starts+1&&Horn.clip.name==(s.Freight?"horn_vl":"horn_ep"),"8 sec hold/identity");}
      audio.DeskHornEnd33(false);for(int i=0;i<Math.Ceiling(.13*hz);i++)Render(s,h,true,dt);Q(!Horn.isPlaying,"bounded release");
      audio.DeskHornBegin33();audio.DeskHornEnd33(true);Q(!Horn.isPlaying,"immediate cancellation");audio.Horn();Q(Horn.isPlaying,"HUD tap");
      Render(s,h,true,dt);audio.Horn();Q(Horn.clip.name=="whistle","double tap on existing button selects whistle");
      audio.Whistle39();Q(Horn.clip.name=="whistle","cab whistle pressed");Input.N=true;Render(s,h,true,dt);Input.N=false;
      Render(s,h,false);Q(!Horn.isPlaying&&AudioSource.All.All(v=>!v.isPlaying&&v.volume==0),"mute flush");
      Render(s,h,true,dt);Q(!Horn.isPlaying,"no stale horn on resume");audio.ResetSound();
    }
    var m=new RailMixCore39();var tr=new TrainSound39{Kmh=70,Power=.82f,LiveA=true,RaiseA=true};var c=Heard39.Cab;
    var ext=new Heard39{EnginePan=1,DoorPan=-.5f,BodyPan=.25f};var front=m.Tick(tr,ext,true,.02f,1);var cab=m.Tick(tr,c,true,.02f,1);Q(front.Horn>cab.Horn&&front.Motor>cab.Motor&&front.HornHz>cab.HornHz,"cab insulation");
    ext.EngineDist=320;ext.BodyDist=7;ext.DoorDist=6;var far=m.Tick(tr,ext,true,.02f,1);
    Q(far.Horn<front.Horn*.03f&&far.Motor<front.Motor*.03f&&far.Roll>front.Roll*.98f,"free camera attenuates engine not nearby wheels");
    var near=m.Tick(tr,c,true,.02f,.25f);Q(Math.Abs(near.Horn-cab.Horn*.25f)<.00001,"gain quarter");
    Q(RailSoundLevel39.Percent==100,"default level");
    foreach(int k in new[]{25,50,75,100}){RailSoundLevel39.Next();Q(RailSoundLevel39.Percent==k,"volume level");}
    tr.RaiseA=false;tr.LiveA=false;tr.Elapsed+=.1f;var a=m.Tick(tr,c,true,.1f,1);Q(a.Motor==0&&a.Hits.HasFlag(Trans39.Down),"panto drops motor");tr.RaiseA=true;tr.LiveA=true;tr.Elapsed+=.2f;
    a=m.Tick(tr,c,true,.15f,1);Q(a.Hits.HasFlag(Trans39.Up),"panto up");tr.Emergency=true;tr.Elapsed+=.02f;a=m.Tick(tr,c,true,.02f,1);Q(a.Hits.HasFlag(Trans39.Dump),"dump event");
    tr.Pos=2000;tr.Elapsed+=.02f;a=m.Tick(tr,c,true,.02f,1);Q(a.Hits==0,"teleport suppressed");m.Tick(tr,c,false,.02f,1);tr.Door=1;tr.Elapsed+=.02f;a=m.Tick(tr,c,true,.02f,1);Q(a.Hits==0,"resume not fake door opening");
  }
  static void LegacyPilot(Trip t,int i){if(t.CanCloseDoors){t.CloseDoors();return;}if(t.State!=RunState.Driving)return;
   if(t.CanServeGoal){t.OpenDoors();return;}if(i%10!=0)return;
   t.NextTarget(out float range,out int limit);double k=Math.Max(0,limit-3)/3.6;
   double v=Math.Min(Math.Sqrt(k*k+2*.58*Math.Max(0,range-2)),(t.Limit-3)/3.6);float e=(float)v-t.Speed;
   t.SetBrake(v==0?.8f:Math.Max(0f,-e*.75f));t.SetPower(Math.Max(0f,e*.7f));
  }
  // Existing scenario-driving setpoints; only tests telemetry -> audio, not an auto-driver for players.
  static readonly int[] marks={360,1180,1610,2220,2650,3160,4540,5030},limits={100,50,100,60,40,85,65,40};
  static void FleetPilot(FleetDrive35 d){
   if(d.Phase!=FleetPhase35.Running){d.SetPower(0);if(d.Kind==FleetJourney35.Passenger){if(d.DoorCommandAvailable)d.ToggleDoor();}else if(d.CargoCommandAvailable)d.SetLoaded(d.Phase==FleetPhase35.Stop);d.Step(true,true);return;}
   double remaining=d.DistanceToTarget,want=Math.Min((d.MaxKmh-1.6f)/3.6,Math.Sqrt(2*.32*Math.Max(0,remaining-1.15)));
   for(int i=0;i<marks.Length;i++)if(marks[i]>d.Position&&marks[i]<d.Target)want=Math.Min(want,Math.Sqrt(Math.Pow((limits[i]-2.0)/3.6,2)+2*.44*Math.Max(0,marks[i]-d.Position-12)));
   if(remaining<90)want=Math.Min(want,Math.Max(.64,.075*(remaining-1.75)));if(remaining<=2.1)want=0;
   double error=want-d.Speed;if(want==0||error<-.20){d.SetPower(0);d.SetBrake(want==0?1f:(float)Math.Min(.93,Math.Max(.14,-error*.43)));}
   else if(error>.16){d.SetBrake(0);d.SetPower((float)Math.Min(1,Math.Max(.09,error*.45)));}else{d.SetPower(0);d.SetBrake(0);}d.Step(true,true);
  }
  static void AssertRoute(string name,bool freight){
    var x=AudioSource.Starts;bool Yes(string s)=>x.TryGetValue(s,out var n)&&n>0;
    foreach(var s in new[]{"wind","rain","roll","pipe_vent","pipe_charge","joint","joint_b",freight?"drive_vl":"drive_ep","compressor"})Q(Yes(s),"route missing "+s+" "+name);
    Q(Yes("door_open")==!freight&&Yes("door_close")==!freight,"passenger doors only "+name);
    Console.WriteLine(name+" OK "+string.Join(" ",x.OrderBy(k=>k.Key).Select(k=>k.Key+":"+k.Value)));
  }
  public static int Main(string[] args){
    Resources.PathRoot=args[0];audio=new RailAudio();audio.Initialize();Controls();
    var h=Heard39.Cab;h.Rain=1;h.Cloud=1;
    foreach(JourneyId j in Enum.GetValues(typeof(JourneyId))){
     audio.ResetSound();AudioSource.Starts.Clear();var t=new Trip(j);Render(TrainSound39.From(t),h);
     for(int i=0;i<60000&&!t.Finished;i++){LegacyPilot(t,i);t.Step();Render(TrainSound39.From(t),h);}
     Q(t.State==RunState.Complete,"incomplete "+j+" "+t.State);AssertRoute(j.ToString(),false);
    }
    foreach(FleetJourney35 j in Enum.GetValues(typeof(FleetJourney35))){
     audio.ResetSound();AudioSource.Starts.Clear();var d=new FleetDrive35(j);Render(TrainSound39.From(d,d.Position),h);
     for(int i=0;i<60000&&!d.Finished;i++){FleetPilot(d);Render(TrainSound39.From(d,d.Position),h);}
     Q(d.Complete,"incomplete "+j);AssertRoute(j.ToString(),j==FleetJourney35.Freight);
    }
    Console.WriteLine($"PASS 7 complete trips, {checks} assertions, {frames} frames, {maxvoices}/12 peak playing sources in tested traces; real 18 WAV lengths, clocked AudioSource boundary, no native hardware.");return 0;
  }
 }
}
