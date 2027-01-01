// This headless adapter captures taps, not pixels. Depot(), Routes45(),
// Depart45(), Align45() and FleetDrive35 come from the real game source.
using System;
using System.Collections.Generic;
using UnityEngine;
namespace UnityEngine {
 public class RectTransform {
  public RectTransform gameObject=>this;
  public void SetActive(bool value){}
  public static implicit operator bool(RectTransform x)=>x!=null;
 }
 public struct Color {public Color(float a,float b,float c,float d){}}
 public enum KeyCode { RightArrow, LeftArrow, C }
 public static class Input {public static bool GetKeyDown(KeyCode code)=>false;}
 public static class PlayerPrefs {
  static int shed=1;
  public static int GetInt(string key,int value)=>shed;
  public static void SetInt(string key,int value){shed=value;}
  public static string GetString(string key,string fallback)=>fallback;
  public static void Save(){}
 }
 namespace UI {
  public class Image {public static implicit operator bool(Image x)=>x!=null;public Color color;public RectTransform rectTransform=new RectTransform();}
  public class Text {}
 }
}
namespace RailSim {
 internal enum FleetPage35 {Depot,Pause}
 internal class Vl10Rig58 {public const string Credit="", Credit62="";}
 internal sealed class ViewStub {
  public bool Branch45,Yard45;
  public float WireEnd45;
  public bool Active {get;private set;}
  public int Extension {get;private set;}
  public void SelectNetwork45(bool on,bool diverge,bool yard,int extension){Active=on;Extension=extension;}
  public void SetWireLimits(float lo,float hi){}
  public bool ModernEp39=>false;
  public void NextEp39(){}
  public void Reset(){}
 }
 internal sealed partial class FleetHost35 {
  public FleetPage35 Page=>FleetPage35.Depot;
  internal readonly FleetPanel35 ui;
  public FleetDrive35 Run;
  public readonly ViewStub world=new ViewStub(),rail=new ViewStub(),head=new ViewStub(),cinema39=new ViewStub(),Owner=new ViewStub();
  public readonly ViewStub Walk=new ViewStub();
  internal FleetHost35(){ui=new FleetPanel35(this);}
  public string Status="";
  public bool FreightOK=>true;
  public bool PassengerOK=>true;
  public bool CanBuild(Consist41 p)=>true;
  public void Leave(){}
  public void StartRecovery(){}
  public void OpenGallery(int index,Consist41 plan,bool inside){}
  public bool HasSave(FleetJourney35 j)=>false;
  public void Choose39(FleetJourney35 j,bool a,bool b){}
  public void Choose(FleetJourney35 j,bool a){}
  void Begin(FleetDrive35 fresh){
   Run=fresh;Run.EnableCorridorTraffic();Align45();
   if(!world.Active||world.Extension!=Run.ExtensionStops||rail.Branch45!=Run.Diverging||rail.WireEnd45!=Run.WireEnd)throw new Exception("alignment");
  }
 }
 internal sealed partial class FleetPanel35 {
  readonly FleetHost35 host;
  public FleetPanel35(FleetHost35 parent){host=parent;}
  bool builder41,temMenu,missionMenu;
  const string LayoutKey41="unused";
  int slot41,selected41;
  Consist41 previous41,draft41;
  enum ShapeType {Plain}
  const int Ink=0,Slate=1,Panel=2,Light=3,Orange=4,Muted=5,Sea=6,C=7,Width=1280,Height=720;
  readonly Dictionary<string,Action> keys=new Dictionary<string,Action>();
  void Set(UnityEngine.UI.Text t,string s){}
  string title;
  void Stage(RectTransform r,string a,string b,string c){title=a;}
  void Button(RectTransform r,Action a){}
  void OpenBuilder41(){}
  public void CancelCaptures(){}
  public void Rebuild(){
   keys.Clear();
   if(routes45)Routes45(new RectTransform());else Depot(new RectTransform());
  }
  UnityEngine.UI.Image Box(RectTransform r,float x,float y,float w,float h,int color,ShapeType s=ShapeType.Plain)=>new UnityEngine.UI.Image();
  UnityEngine.UI.Text Label(RectTransform r,string t,float x,float y,float w,float h,int size,int color,bool bold=false,int align=0)=>new UnityEngine.UI.Text();
  void Key35(RectTransform p,string label,float x,float y,float w,float h,Action tap,int a,int b,int size=21){
   if(routes45&&(x<0||x+w>Width+.01f||y<0||y+h>Height+.01f))throw new Exception("off screen "+label);
   keys[label+"#"+(int)y]=tap;
  }
  void Tap(string name,int row)=>keys[name+"#"+row]();
  internal void CheckMenu(bool ready){
   Rebuild();Tap("Маршруты   ›",Height-166);
   if(!keys.ContainsKey("Каменка#434")||keys.ContainsKey("Ольхово#434")!=ready||
      keys.ContainsKey("Еловая#434")!=ready||!title.Contains(ready?"38 МАРШРУТОВ":"16 МАРШРУТОВ"))
    throw new Exception("menu availability");
  }
  internal FleetDrive35 Start(string code,int origin,int target,bool back,bool manual){
   Rebuild();
   Tap("Маршруты   ›",Height-166);
   Tap(names45[Array.IndexOf(codes45,code)],187);
   string destination=target==0?"Берёзовая Роща · "+(new Consist41(code).Coaches>0?"II":"I"):FleetDrive35.NetworkName(3+target);
   Tap(destination,434);Tap(FleetDrive35.NetworkName(origin),311);
   if(back)Tap("Сменить направление",598);
   Tap(manual?"Вести поезд":"Наблюдатель",598);
   if(host.Run==null||routes45||host.Run.Formation.Code!=code||host.Run.Observer39==manual||
      host.Run.Return39!=back||host.Run.Origin45!=origin||host.Run.Diverging!=(target>0)||
      host.Run.LineEnd!=new[]{7100,7600,8900,10100}[target])throw new Exception("bad dispatch");
   return host.Run;
  }
 }
}
