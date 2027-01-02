using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// Minimal non-rendering boundary. Production TouchCanvas, RideMotion48,
// SignalOptics34 and SosnovayaPack37 are compiled unmodified.
namespace UnityEngine {
 public static class PlayerPrefs{public static int GetInt(string k,int v)=>v;public static void SetInt(string k,int v){}public static void Save(){}}
 public struct Matrix4x4{public Matrix4x4 inverse=>this;public Matrix4x4 transpose=>this;public Vector3 MultiplyVector(Vector3 v)=>v;public Vector3 MultiplyPoint3x4(Vector3 v)=>v;}
}
namespace RailSim{
 public class DriverCab:MonoBehaviour{ public int FocusPoint69(Camera c,Vector2 p,float scale,out Vector3 hit,out bool low)=>throw new Exception("unexpected cab tap"); }
 public class FleetHost35:MonoBehaviour{
 public FleetDrive35 Run; public int FocusPoint69(Vector2 p,out Vector3 hit,out bool low)=>throw new Exception("unexpected cab tap");
 public bool VentTap58(Vector2 p)=>false;
 }
 static class SideVent72{public static bool Tap(Transform t,Ray r,out bool hint){hint=false;return false;}}
 internal static class Countryside{internal static Vector3 Surface(RailRoute main,float x,float s)=>main.At(s).Position+new Vector3(x,-.64f,0);}
 public partial class RailWorld {
  class Site70 {public SignalOptics34 east72,west72,inEast76,inWest76,secondEast78,secondWest78;public bool ready=true;public int stop=8900;}
  Site70[] sites70={new Site70()};
  RailRoute route=new RailRoute{Terrain45=true},spur45=new RailRoute{Branch45=true};
  readonly List<Mesh> meshes=new List<Mesh>();
  Transform yard=new GameObject("Ольхово").transform;
  Material corridor=new Material();
  SignalOptics34.Palette signalPalette=new SignalOptics34.Palette(new Material());
  SosnovayaPack37 pack37=SosnovayaPack37.Open();
  List<string> plates=new List<string>();
  static Vector3 Local45(TrackPose f,float x,float y)=>f.Position+f.Rotation*new Vector3(x,y,0);
  TextMesh Label(Transform t,TrackPose p,float x,float y,float z,string s,float size,Color c){plates.Add(s);return null;}
  void FitBoard39(TextMesh t,float x,float y){}
  void Signals77(FleetDrive35 r){}
  static void Q(bool c,string m){if(!c)throw new Exception(m);}
  void Kamenka80(){
    var group=new GameObject("Каменка").transform;
    plates.Clear();
    KamenkaHeads80(new SceneryMesh(meshes),group,spur45);
    var items=group.children.Where(t=>t.gameObject.name=="Светофор · Mast").ToList();
    var lenses=group.children.Where(t=>t.gameObject.name=="Lens").ToList();
    Q(items.Count==2&&lenses.Count==8&&plates.SequenceEqual(new[]{"Н1","Ч1"}),"Kamenka duplicate");
    foreach(bool west in new[]{false,true}){
      int sign=west?-1:1;
      int mark=KamenkaSignals80.Mast(west);
      var p=spur45.At(mark);
      var loc=Local45(p,sign*SignalOptics34.X,0);
      var mast=items.Single(t=>(t.position-loc).magnitude<.003f);
      var lens=lenses.Where(t=>(t.position-loc).magnitude<7).ToList();
      Q(lens.Count==4&&lens[1].position.y>lens[0].position.y&&lens[0].position.y>lens[2].position.y&&
        lens[2].position.y>lens[3].position.y,"original aperture order");
      void Aspect80(int i){
        Q(lens[i].GetComponent<MeshRenderer>().enabled&&lens.Count(t=>t.GetComponent<MeshRenderer>().enabled)==1,"incorrect light");
      }
      foreach(var code in new[]{Ed301.Local,Ed301.Short,"K"}){
        var r=FleetDrive35.RouteRun(new Consist41(code),west?3:4,true,west,false,west?0:1);
        var origin=spur45.At(r.Position-(west&&r.Ed?r.Formation.Offset(r.Formation.Count-1):0));
        var camera=origin.Rotation*Quaternion.Euler(0,west?180:0,0);
        var eye=origin.Position+camera*(r.Ed?new Vector3(.735f,Ed301.Floor+1.565f,Ed301.DeskZ-.51f):new Vector3(.815f,3.33f,8.67f+6.86f));
        pack37.Update(eye,false,2);
        Q(mast.GetComponent<MeshRenderer>().enabled&&Vector3.Dot(mast.forward,eye-mast.position)<0,"inactive/backwards mast");
        var mid=lens[1].position;
        var local=Quaternion.Inverse(camera)*(mid-eye);
        float yaw=MathF.Atan2(Math.Abs(local.x),local.z)*57.296f;
        float pitch=MathF.Atan2(local.y,local.z)*57.296f;
        Q(yaw<30&&pitch<17&&local.z>15,"cab frustum");
        float clearance=999;
        for(int s=7300;s<=7650;s+=50){
          var q=spur45.At(s);
          Vector3 post=Local45(q,-3.45f,0),ray=mid-eye;
          float t=Vector3.Dot(post-eye,q.Rotation*Vector3.forward)/Vector3.Dot(ray,q.Rotation*Vector3.forward);
          if(t>0&&t<1)clearance=Math.Min(clearance,Math.Abs(Vector3.Dot(eye+t*ray-post,q.Rotation*Vector3.right)));
        }
        Console.WriteLine($"PASS {code} {(west?"Ч1":"Н1")} {mark} m depth {local.z:0.0} yaw {yaw:0.0}° pitch {pitch:0.0}°; post centre {clearance:0.00} m");
        Q(clearance>.27f,"contact pole");
        KamenkaLights80(r);
        if(r.Ed)Aspect80(2);
        for(int i=0;i<620;i++){
            if(r.DoorCommandAvailable)r.ToggleDoor();
            r.Step(true,true);KamenkaLights80(r);
        }
        Aspect80(0);
        r.SetBrake(0);r.SetPower(.8f);
        for(int i=0;i<8500&&KamenkaSignals80.AtExit(r);i++){
          r.Step(true,true);KamenkaLights80(r);
          if(r.Kmh>35)r.SetPower(0);
        }
        Aspect80(2);
      }
      var caution=FleetDrive35.RouteRun(new Consist41("K"),4,true,false,false,2);
      for(int i=0;i<12;i++){caution.Step(true,true);KamenkaLights80(caution);}
      Aspect80(west?2:1);
    }
    Console.WriteLine("PASS 2 native Kamenka masts, 8 lenses, original order, both directions, red/yellow/green");
  }
  public void Probe(){
    Q(pack37!=null,"native pack");
    Kamenka80();plates.Clear();
    Fit();
    var items=yard.children.Where(t=>t.gameObject.name=="Светофор · Mast").ToList();
    var lenses=yard.children.Where(t=>t.gameObject.name=="Lens").ToList();
    Q(items.Count==6&&lenses.Count==24&&plates.Distinct().Count()==4,"duplicates");
    foreach(bool west in new[]{true,false}){
     var r=FleetDrive35.RouteRun(new Consist41(Ed301.Local),west?4:5,true,west,false,west?1:2);
     var a=spur45.At(8900);
     var eye=a.Position+a.Rotation*new Vector3(west?-.80f:.8f,3.2f,west?-121:10);
     pack37.Update(eye,false,2);
     foreach(bool second in new[]{true,false}){
       var mark=ForestSignals72.ExitMark(west,second);
       var frame=spur45.At(mark);
       var loc=Local45(frame,ForestSignals72.ExitX(west,second),0);
       var mast=items.Single(x=>(x.position-loc).magnitude<.003f);
       Q(mast.GetComponent<MeshRenderer>().enabled,"native LOD off");
       Q(Vector3.Dot(mast.forward,eye-mast.position)<0,"aspect back to driver");
       var lens=lenses.Where(x=>Math.Abs(x.position.z-loc.z)<1).ToList();
       Q(lens.Count==4,"lamp misalignment");
       var mid=lens[1].position;
       float depth=(mid.z-eye.z)*(west?-1:1);
       float yaw=MathF.Atan2(Math.Abs(mid.x-eye.x),depth)*57.296f;
       float pitch=MathF.Atan2(mid.y-eye.y,depth)*57.296f;
       Q(yaw<30&&pitch<17,"outside cab frustum");
       Console.WriteLine($"PASS {ForestSignals72.ExitName(west,second)} {mark} m, depth={depth:0.0}, yaw={yaw:0.0}°, elevation={pitch:0.0}°, native low detail on");
       if(second)continue;
       ForestLights72(r);Q(lens[2].GetComponent<MeshRenderer>().enabled,"missing red");
       for(int i=0;i<600;i++){
         if(r.DoorCommandAvailable)r.ToggleDoor();
         r.Step(true,true);ForestLights72(r);
         if(i>485)Q(lens[1].GetComponent<MeshRenderer>().enabled&&lens.Count(x=>x.GetComponent<MeshRenderer>().enabled)==1,"yellow blink");
       }
       r.SetBrake(0);r.SetPower(.8f);
       for(int i=0;i<5000&&ForestSignals72.AtExit(r);i++){r.Step(true,true);ForestLights72(r);}
       Q(lens[2].GetComponent<MeshRenderer>().enabled,"did not close");
     }
    }
    var clear=FleetDrive35.RouteRun(new Consist41("M"),3,true,true,false,1);
    for(int i=0;i<8;i++){clear.Step(false,false);ForestLights72(clear);}
    var green=lenses.Single(t=>Math.Abs(t.position.z-spur45.At(ForestSignals72.OakWest).Position.z)<1&&
        t.GetComponent<MeshRenderer>().enabled);
    Q(green.GetComponent<MeshRenderer>().sharedMaterial==signalPalette.For(Aspect.Clear),"native west green");
    Console.WriteLine("PASS 6 native heads, 4 distinct nameplates, 24 lens objects, red/yellow/green, ForestLights72 and Animate39");
  }
 }
 public class Surface78:DriveCanvas {
  FleetDrive35 r;
  bool cargo;
  protected override void Draw(RectTransform page){ BuildGrip78(page,r.Sand78,cargo); }
  protected override void Pan(Vector2 d){throw new Exception("touch escaped");}
  void Check(bool c,string msg){if(!c)throw new Exception(msg);}
  void Refresh(){ShowGrip78(r.Grip78,r.Phase==FleetPhase35.Running,r.Observer39);}
  void Tap(TouchPhase end){
    float scale=CanvasUnit30();
    float x=(cargo?219:103),y=Height-(cargo?322:489);
    Vector2 point=new Vector2(Screen.safeArea.x+x*scale,Screen.safeArea.yMax-y*scale);
    foreach(var phase in new[]{TouchPhase.Began,end}){
      Input.Frame=new[]{new Touch{fingerId=8,position=point,phase=phase}};
      ReadInput();
    }
    Input.Frame=Array.Empty<Touch>();Refresh();
  }
  static IEnumerable<Transform> Tree(Transform root){
    yield return root;
    foreach(var c in root.children)foreach(var x in Tree(c))yield return x;
  }
  bool Text(string key)=>Tree(transform).Any(x=>(x.GetComponent<Text>()?.text??"").Contains(key));
  void Case(bool freight,int w,int h){
    Screen.width=w;Screen.height=h;Screen.safeArea=new Rect(18,12,w-36,h-24);
    cargo=freight;
    r=FleetDrive35.RouteRun(new Consist41(freight?"M":"EDDDDDD"),4,true,false,false,2);
    var sky=new WeatherChoice{Sky=WeatherKind.Snow};
    r.Climate=new RailClimate(Season.Winter,sky,Atmosphere.Target(sky));
    Setup();Refresh();
    for(int t=0;t<560;t++){
       if(r.DoorCommandAvailable)r.ToggleDoor();
       r.Step(true,true);
    }
    Refresh();Tap(TouchPhase.Canceled);Check(r.EdSand==0,"cancel");
    r.SetPower(1);r.SetBrake(0);
    for(int i=0;i<35;i++){r.Step(true,true);Refresh();}
    Check(Text("Бокс"),"trim missing");
    Tap(TouchPhase.Ended);Check(r.EdSand>5.99f&&Text("Песок · 6 с"),"nozzle");
    for(int i=0;i<460;i++){r.Step(true,true);Refresh();}
    Check(r.EdSand==0,"timer");
    r.ToggleEmergency();
    bool slide=false;
    for(int i=0;i<80;i++){r.Step(true,true);Refresh();slide|=Text("Юз");}
    Check(slide,"skid missing");
    Console.WriteLine($"PASS TouchCanvas cancel/tap + warning→sand→skid, freight={freight} {w}×{h}");
  }
  static float Ride(bool inside,bool focus){
    var t=new RideMotion48();var path=new RailRoute();
    var eye=new GameObject("Eye").AddComponent<Camera>();
    float sum=0;
    for(int i=0;i<250;i++){
      Time.frameCount++;
      eye.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
      t.Apply(eye,path,681.2f+i*.4f,20,false,focus,true,false,false,false,inside);
      sum+=eye.transform.position.magnitude;
    }
    return sum;
  }
  static void Compression79(){
    var eye=new GameObject("cab").AddComponent<Camera>();
    var path=new RailRoute{Branch45=true};
    var look=Quaternion.Euler(12,75,0);
    eye.fieldOfView=52;
    foreach(string code in new[]{"KCTCTCTCTCTCT","K","M","VCTCTCTCTCTCT","LCTCTCTCTCTCT","EDDDDDD","SDDDD",Ed301.Local})
    foreach(bool reverse in new[]{false,true}){
      var run=FleetDrive35.NetworkRun(new Consist41(code),3,true,reverse,true);
      var motion=new RideMotion48();
      bool moved=false,reset=false,compressed=false;
      float max=0;
      float Pose(bool focus){
        eye.transform.SetPositionAndRotation(Vector3.zero,look);
        motion.Coupling79(eye,path,run.Position,1,focus,false);
        if(eye.fieldOfView!=52)throw new Exception("zoom");
        return eye.transform.position.magnitude;
      }
      while(run.Elapsed<1100&&!run.Finished){
        run.Step(true,true);Time.frameCount++;motion.Capture79(run);
        if(!run.Line76.AppliedBrake79)compressed=false;
        if(run.Line76.AppliedBrake79&&run.Line76.Compression79(run.Ed&&run.EdRearCab)>0)compressed=true;
        float delta=Pose(false);
        if(delta==0)continue;
        if(!compressed||run.Stopped||run.Acceleration*run.Speed>=0||code.Length==1||delta>.011f)
          throw new Exception("false coupling motion: "+code);
        if(Math.Abs(Pose(true)/delta-.14f)>.001f)throw new Exception("focus gain");
        moved=true;max=Math.Max(delta,max);
        if(!reset&&delta>.0002f){
          motion.Rest79();
          if(Pose(false)!=0)throw new Exception("pause");
          motion.Capture79(run);
          if(Pose(false)!=0)throw new Exception("resumed impact");
          reset=true;
        }
      }
      if(!run.Complete||(!reverse&&code.StartsWith("KC")&&(!moved||!reset)))throw new Exception("not exercised: "+code);
      Console.WriteLine($"PASS coupling {code} reverse={reverse}: peak {max*1000:F3} mm at {run.Elapsed:F2} s duration");
    }
  }
  static void Reverse79(){
   var map=StudioLine.New();
   var first=map.Sections[0];
   first.Signal=StudioSignal.Hold;first.Facing=-1;
   var session=new StudioRun(map);
   var path=new RailRoute(map);
   foreach(bool wait in new[]{false,true}){
    var r=session.Start79(new Consist41("M"),path,true);
    for(int i=0;i<20000&&r.Position<300&&!r.Finished;i++)r.Step(false,false);
    r.SetObserver39(false);r.SetBrake(1);
    for(int i=0;i<4000&&!r.Stopped;i++)r.Step(false,false);
    if(!r.Stopped||r.Finished||r.Tail<300)throw new Exception("drive to reverse");
    r.SetReverser(-1);r.SetBrake(0);r.SetPower(.4f);
    if(session.Signal79(r,out float metres)!=Aspect.Stop||Math.Abs(metres-(r.Tail-first.Post))>.1f)
     throw new Exception("reverse-facing signal");
    int n=0;
    for(int i=0;i<18000&&!r.Finished&&r.Tail>first.Post-8;i++){
     if(wait&&r.Tail<=first.Post+88&&n==0){r.SetPower(0);r.SetBrake(1);n=1;}
     if(wait&&r.Stopped&&n>=1){
      n++;
      if(session.Signal79(r,out _)!=Aspect.Stop){
       if(n<Trip.SignalTicks)throw new Exception("early reverse green");
       r.SetBrake(0);r.SetPower(.4f);
      }
     }
     r.Step(false,false);
    }
    if(!wait&&!r.Failed||wait&&(r.Failed||r.Tail>first.Post-7))throw new Exception("reverse red/green "+wait+" "+r.Tail+" "+r.Notice);
   }
   Console.WriteLine("PASS reverse TEM: rear clearance, directional red, 400-step wait, green, SPAD");
  }
  static void Map79(){
   Reverse79();
   int passed=0;
   var demo=StudioLine.Demo();var shortest=StudioLine.New();
   var line=StudioLine.New();
   var turn=new StudioSection{Metres=1000,Turn=-21,Rise=-8,Speed=110,Signal=StudioSignal.Hold,Facing=0,Post=550};
   line.Sections.Insert(0,turn);
   var loop=new StudioBook(StudioLine.New(),0);
   if(loop.Edit((_,s)=>s.Passing=true)==null)throw new Exception("short loop");
   loop.Insert();loop.Insert();loop.Select(0);
   if(loop.Edit((_,s)=>s.Passing=true)!=null)throw new Exception("missing loop");
   if(loop.Edit((_,s)=>s.Turn=3)==null||loop.Edit((_,s)=>s.Signal=StudioSignal.Hold)==null)
    throw new Exception("unsafe placement");
   byte[] legacy=StudioStore.Encode(demo,1),revised=StudioStore.Encode(loop.Line,2);
   var loop2=StudioStore.Decode(revised).Line;
   if(legacy[4]!=1||revised[4]!=2||loop2.Loop79!=0||StudioStore.Decode(legacy).Line.Stops!=demo.Stops)
    throw new Exception("schema");
   var anchored=loop2.Copy();
   anchored.Sections.Insert(0,new StudioSection{Signal=StudioSignal.Clear,Facing=0});
   anchored=StudioStore.Decode(StudioStore.Encode(anchored,3)).Line;
   if(anchored.Loop79!=600||anchored.Sections[0].Facing!=0)throw new Exception("shift");
   foreach(var map in new[]{demo,shortest,line,loop2,anchored}){
    var session=new StudioRun(map);
    var path=new RailRoute(map);
    foreach(bool reverse in new[]{false,true})
    foreach(var code in new[]{"EDDDDDD","VAUBUPNFUTCGUBP","M",Ed301.Short,Ed301.Local,"LAUBUPNFUTCGUBP","KAUBUPNFUTCGUBP","SDDDDDD"}){
     var train=new Consist41(code);
     if(reverse&&map.Loop79>=0){
      bool rejected=false;
      try{session.Start79(train,path,true,true);}catch(ArgumentException){rejected=true;}
      if(!rejected)throw new Exception("spawn under AI route");
      continue;
     }
     var r=session.Start79(train,path,map.Loop79!=0,reverse);
     var layout=(IStudioRoute79)session;
     if(r.Return39!=reverse||r.Position!=(reverse?map.Length:0)||r.CabSign39!=(reverse?-1:1))throw new Exception("departure end");
     if(layout.CrossingSound79(3309,3311,0)||
         layout.CrossingSound79(map.Loop79+309,map.Loop79+311,0)!=(map.Loop79>=0))throw new Exception("turnout sound");
     int east=0,west=0;
     if(map.Loop79==0){
      for(int tick=0;tick<8000;tick++){
       r.Step(true,true);
       if(session.Traffic79.EastThrow>0&&!session.Traffic79.EastProved)east++;
      }
      if(!session.Holding79||session.Traffic79.WestThrow!=0||r.Position!=0)
       throw new Exception("opposing train failed to wait");
      if(session.ClearForWalk(MeetPlan.WestHold+session.Shift79,MeetPlan.Spacing))
       throw new Exception("walking through held train");
      r.SetObserver39(true);
     }
     bool electric=!r.Ed&&!r.Diesel;
     float peak=0;int misses=0;
     bool closed=false,reopened=false,held=false;
     var first=session.Blocks79.FirstOrDefault(h=>h.Direction>0&&h.Section>=0);
     for(int i=0;i<50*800&&!r.Finished;i++){
      bool a=false,b=false;
      if(r.Twin58){
       a=r.Vl10Contact(false,r.Position,r.PantographATravel).InContact;
       b=r.Vl10Contact(true,r.Position,r.PantographBTravel).InContact;
      }else if(train.VL){
       a=session.Contact(r.Position+11.3662f,r.PantographATravel,6.75748f,7.1797f).InContact;
       b=session.Contact(r.Position-11.3662f,r.PantographBTravel,6.75748f,-7.1797f).InContact;
      }else if(electric)a=session.Contact(r.Position,r.PantographATravel,6.765f,PantographGeometry35.StripZ).InContact;
      if(electric&&!a&&r.PantographATravel>=1)misses++;
      r.Step(a,b);peak=Math.Max(peak,r.Kmh);
      if(first!=null&&first.Next!=null){
       if(r.Front>first.At&&r.Tail<first.Next.At){
        if(session.Authority79(first)!=Aspect.Stop)throw new Exception("open occupied");
        closed=true;
       }
       if(closed&&r.Tail>first.Next.At&&session.Authority79(first)!=Aspect.Stop)reopened=true;
      }
      if(map.Loop79>=0){
       var ai=session.Traffic79;
       if(ai.WestGranted&&r.Tail-session.Shift79<MeetPlan.LowClear)
        throw new Exception("switch under player");
       if(ai.EastClear&&MeetPlan.FlatTail79(ai)>MeetPlan.HighClear)throw new Exception("switch under AI");
       if(!ai.EastProved&&r.Front-session.Shift79>MeetPlan.HighClear-40)
        throw new Exception("entry onto locked track");
       if(!ai.WestProved&&MeetPlan.FlatChain79(ai.Arc)<MeetPlan.WestHold-.1f)
        throw new Exception("AI overrun");
       held|=session.Holding79;
       float aiFront=MeetPlan.FlatChain79(ai.Arc)-11+session.Shift79;
       float aiTail=MeetPlan.FlatTail79(ai)+session.Shift79;
       if(!ai.Exited&&aiTail>=r.Tail&&aiFront<=r.Front){
        float from=Math.Max(aiFront,r.Tail),to=Math.Min(aiTail,r.Front);
        if(Math.Min(MeetPlan.Offset(from-session.Shift79),MeetPlan.Offset(to-session.Shift79))<4.2f)
         throw new Exception("fouling");
       }
       if(ai.EastThrow>0&&!ai.EastProved)east++;
       if(ai.WestThrow>0&&!ai.WestProved)west++;
      }
     }
     Console.WriteLine($"{(r.Complete?"PASS":"FAIL")} {map.Length} {code} at {r.Position:0.00} m, peak {peak:0.0}, {r.Elapsed:0}s, {misses} misses: {r.Notice} {r.Phase}");
     if(map==demo&&!reverse&&(!closed||!reopened))throw new Exception("release");
     if(map.Loop79>=0&&(east!=59||west!=59||map.Loop79==0&&!held||!session.Traffic79.WestProved))
        throw new Exception($"did not exercise interlocking E={east} W={west} hold={held}");
     if(r.Complete&&misses==0&&Math.Abs(r.Position-(reverse?0:map.Length))<=8)passed++;
     if(r.Complete&&map==line&&!session.Blocks79.Any(h=>h.Direction==r.CabSign39&&h.Released))throw new Exception("missed timed stop");
    }
   }
   if(passed!=64)throw new Exception("passed: "+passed);
  }
  public static void Main(string[] args){
   foreach(var w in new[]{2048,1920,1280,1024})
      new GameObject("Keys").AddComponent<Keys80>().Test(w,w==2048?936:w==1920?1080:w==1280?720:768);
   new Brake80().Test(args[1]);
   Map79();
    Resources.Directory=args[0];
    foreach(var width in new[]{1280,1024,1920})
      foreach(bool cargo in new[]{true,false})new GameObject("Panel").AddComponent<Surface78>().Case(cargo,width,width==1920?1080:width==1024?768:720);
    float cab=Ride(false,false),coach=Ride(true,false),focus=Ride(false,true);
    if(cab!=0||focus!=0||coach<=0)throw new Exception("cab sway");
    Compression79();
    RideMotion48.Cycle();RideMotion48.Cycle();
    if(Ride(false,false)!=0)throw new Exception("off");
    Console.WriteLine("PASS zero cab sway, unchanged passenger path, off=0");
    new RailWorld().Probe();
  }
 }
}
