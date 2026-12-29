"""Headless depot click test. Uses actual Depot, Builder41, DriveBuilt and FromConsist.
Only draws and PlayerPrefs are replaced; Begin stops before Unity scene creation."""
from pathlib import Path
import sys,tempfile,json,subprocess,os
sdk=Path(sys.argv[1]).resolve()
root=Path(__file__).resolve().parents[2]
rail=root/'Assets/Rail'
host=rail/'Fleet35/Host'
def method(file,start):
 s=(host/file).read_text(); i=s.index(start); k=s.index('{',i); depth=0
 for j in range(k,len(s)):
  if s[j]=='{':depth+=1
  if s[j]=='}':
   depth-=1
   if not depth:return s[i:j+1]
 raise ValueError(file)
shim="""
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace UnityEngine {
 internal class RectTransform {public RectTransform rectTransform=>this;}
 internal enum TextAnchor {MiddleRight,MiddleCenter}
 internal enum ShapeType {Plain,Circle}
 internal struct Color32 {public Color32(int a,int b,int c,int d){}public static implicit operator Color(Color32 c)=>default;}
 internal struct Color {public Color(float a,float b,float c,float d){}public static Color clear=>default;}
 internal static class Mathf {
  public static int Min(int a,int b)=>Math.Min(a,b);
  public static int Clamp(int a,int b,int c)=>Math.Clamp(a,b,c);
  public static int RoundToInt(float v)=>(int)Math.Round(v);
 }
 internal static class PlayerPrefs {
  static Dictionary<string,string> data=new Dictionary<string,string>();
  public static string GetString(string k,string d)=>data.ContainsKey(k)?data[k]:d;
  public static int GetInt(string k,int d)=>int.Parse(GetString(k,d.ToString()));
  public static void SetString(string k,string v)=>data[k]=v;
  public static void SetInt(string k,int v)=>SetString(k,v.ToString());
  public static void Save(){}
 }
}
namespace RailSim {
 enum FleetPage35 {Depot}
 sealed class Host {
  internal string Status=>"";
  internal FleetPage35 Page=>FleetPage35.Depot;
  internal void Leave(){}
  internal void StartRecovery(){}
  internal bool CanBuild(Consist41 p)=>p.Fits;
  internal FleetDrive35 EdSlot(Consist41 p)=>null;
  internal void ResumeEd(Consist41 p)=>throw new Exception();
  internal FleetDrive35 Current;
  void Begin(FleetDrive35 d)=>Current=d;
  DRIVE
 }
 internal sealed partial class FleetPanel35 {
  Host host=new Host();bool routes45,temMenu,missionMenu;
  const TextAnchor C=TextAnchor.MiddleCenter;
  static Color Sea,Ink,Slate,Orange,Light,Muted,Red,Panel;
  int Width=1180,Height=720;
  readonly Dictionary<string,Action> buttons=new Dictionary<string,Action>();
  List<(float x,float y,float w,float h)> bounds=new List<(float,float,float,float)>();
  void Key35(RectTransform p,string name,float x,float y,float w,float h,Action tap,Color b,Color t,int sz=21){
   if(x<0||y<0||x+w>Width||y+h>Height)throw new Exception("out of bounds "+name);
   foreach(var a in bounds)if(x<a.x+a.w&&x+w>a.x&&y<a.y+a.h&&y+h>a.y)throw new Exception("overlap "+name);
   bounds.Add((x,y,w,h));
   if(tap!=null)buttons.Add(name,tap);
  }
  void Button(RectTransform r,Action a){}
  RectTransform Box(params object[] args)=>new RectTransform();
  void Label(params object[] args){}
  void Stage(params object[] args){}
  void Card(params object[] args){}
  DEPOT
  void Rebuild(){
   buttons.Clear();bounds.Clear();
   if(builder41)Builder41(new RectTransform());else Depot(new RectTransform());
  }
  void Tap(string prefix)=>buttons.Single(e=>e.Key.StartsWith(prefix)).Value();
  static void Main(){
   foreach(int w in new[]{1180,1280,1600}){
    var p=new FleetPanel35{Width=w};p.Rebuild();p.Tap("ЭД4М");p.Tap("6 вагонов");p.Tap("Новый рейс");
    if(p.host.Current.Formation.Code!=Ed301.Local)throw new Exception();
    p.Rebuild();p.Tap("Конструктор");if(!p.draft41.Ed)p.Tap("ЭД4М");p.Tap("4 вагона");p.Tap("Новый рейс");
    if(p.host.Current.Formation.Code!=Ed301.Short)throw new Exception();
    p.Rebuild();p.Tap("Конструктор");p.Tap("ЭП20");p.Tap("Отправиться");
    if(p.host.Current.Formation.Code!="EDDD")throw new Exception();
    Console.WriteLine("PASS depot, builder, 6/4 cars and switch back to EP20, width "+w);
   }
  }
 }
}
""".replace('DEPOT',method('FleetPanel35.cs','void Depot(')).replace('DRIVE',method('TrainBuilder41.cs','internal void DriveBuilt('))
with tempfile.TemporaryDirectory() as d:
 d=Path(d);p=d/'menu.cs';p.write_text(shim)
 src=[p,host/'BuilderPanel41.cs',*(rail/'Fleet35/Drive').glob('*.cs'),*(f for f in (rail/'Drive').glob('*.cs') if f.name!='RailRoute.cs')]
 refs=['-r:'+str(f) for f in (sdk/'packs/NETStandard.Library.Ref/2.1.0/ref/netstandard2.1').glob('*.dll')]
 exe=sdk/'dotnet';dll=d/'menu.dll'
 subprocess.run([exe,next((sdk/'sdk').glob('*/Roslyn/bincore/csc.dll')),'-nologo','-nostdlib+','-langversion:9','-nowarn:0649,0414','-out:'+str(dll),*refs,*src],check=True)
 dll.with_suffix('.runtimeconfig.json').write_text(json.dumps({'runtimeOptions':{'tfm':'net8.0','framework':{'name':'Microsoft.NETCore.App','version':'8.0.0'}}}))
 subprocess.run([exe,dll],check=True)
