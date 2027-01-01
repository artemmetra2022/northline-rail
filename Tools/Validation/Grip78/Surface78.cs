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
  public void Probe(){
    Q(pack37!=null,"native pack");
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
  public static void Main(string[] args){
    Resources.Directory=args[0];
    foreach(var width in new[]{1280,1024,1920})
      foreach(bool cargo in new[]{true,false})new GameObject("Panel").AddComponent<Surface78>().Case(cargo,width,width==1920?1080:width==1024?768:720);
    float cab=Ride(false,false),coach=Ride(true,false),focus=Ride(false,true);
    if(Math.Abs(cab/coach-.90f)>.001||focus>=cab*.30f)throw new Exception("camera gain");
    RideMotion48.Cycle();RideMotion48.Cycle();
    if(Ride(false,false)!=0)throw new Exception("off");
    Console.WriteLine($"PASS cabin/unchanged passenger motion {cab/coach:0.00}; focus {focus/cab:0.00}, off=0");
    new RailWorld().Probe();
  }
 }
}
