#!/usr/bin/env python3
"""Exercise menu callbacks and actual game logic in .NET; no Unity, builds or APK."""
from pathlib import Path
import sys,tempfile,subprocess
root=Path(__file__).resolve().parent;src=root.parents[2]/'Assets/Rail';fleet=src/'Fleet35'
exe=Path(sys.argv[1]).resolve();sdk=exe.parent
sources=[s for d in [src/'Drive',fleet/'Drive',root] for s in d.glob('*.cs') if s.name!='RailRoute.cs']
sources.extend([fleet/'Host/NetworkMenu45.cs',fleet/'Host/ShiftDesk76.cs',fleet/'Host/YardDesk77.cs',fleet/'Host/SortDesk78.cs'])
with tempfile.TemporaryDirectory() as td:
 d=Path(td)
 # Feed production depot, card, pause, restart and tick guard into the
 # pre-existing no-renderer test adapter. No modifications to game sources.
 ui=(root.parent/'Forest70/MenuHarness.cs').read_text()
 ui=ui.replace('public struct Color {','public static class Time { public static float unscaledTime; }\n public struct Color {public static implicit operator int(Color c)=>0;')
 ui=ui.replace('class Text {}','class Text { public bool raycastTarget;public int color; }').replace('class Image {','class Image {public bool raycastTarget;')
 ui=ui.replace('FleetPage35 {Depot,Pause}','FleetPage35 {Depot,Pause,Driving,Result}')
 ui=ui.replace('Page=>FleetPage35.Depot;', 'Page{get;private set;}=FleetPage35.Depot;')
 ui=ui.replace('if(!world.Active||world.Extension','if(world.Active!=Run.Network||world.Extension')
 ui=ui.replace('void SetActive(bool value){}','bool activeSelf=true;public void SetActive(bool value){activeSelf=value;}')
 ui=ui.replace('class Text { public bool raycastTarget;', 'class Text { public string text;public bool raycastTarget;')
 ui=ui.replace('void Set(UnityEngine.UI.Text t,string s){}','void Set(UnityEngine.UI.Text t,string s){t.text=s;}')
 ui=ui.replace('Run=fresh;','Page=FleetPage35.Driving;Run=fresh;')
 ui=ui.replace('public void Reset(){}','public void Reset(){} public void FleetBoundary35(){} public void Silence(){} public void ResetSound(){} public bool Background64;')
 ui=ui.replace('void Key35(', 'UnityEngine.UI.Text Key35(').replace(']=tap;',']=tap;return new UnityEngine.UI.Text();')
 ui=ui.replace('keys.Clear();','keys.Clear();if(host.Page==FleetPage35.Driving&&host.Run.Sort78!=null){SortDesk78(new RectTransform());return;}if(host.Page==FleetPage35.Driving&&host.Run.Sorting77){YardDesk77(new RectTransform());return;}if(host.Page==FleetPage35.Driving&&host.Run.ShiftBusy76){ShiftDesk76(new RectTransform());return;}')
 (d/'Menu.cs').write_text(ui)
 logic=(fleet/'Host/FleetHost35.cs').read_text()
 def cut(a,b):
  i=logic.index(a);return logic[i:logic.index(b,i)]
 callbacks=cut('        internal void Pause(){','        internal void ToDepot(')
 callbacks+=cut('        internal void RestartPaused()','        void Begin(')
 callbacks+=cut('        void FixedUpdate(){','            SnapPrevious();if(head')
 callbacks+='            Simulation76.Tick(Run);\n        }\n'
 # Unity's one-shot AudioSource is absent in the no-renderer host.
 callbacks=callbacks.replace('if(link77)link77.Stop();','')
 (d/'Pause.cs').write_text('namespace RailSim { internal sealed partial class FleetHost35 {\n'+callbacks+'}}\n')
 # Capture real drag delegates for the two freight controls, including their
 # notches. Use production cab direction, signal code, speed targets and KLUB.
 logic=(fleet/'Host/FreightHud38.cs').read_text()
 lever=cut('    RectTransform Lever38','    void Driving80138')
 logic=(fleet/'Host/FleetPassengerDeskR4.cs').read_text()
 readings=cut('        internal void NextTargetR4','    }\n    public sealed partial class NorthLine')
 logic=(src/'KlubPanel53.cs').read_text()
 safety=cut('        internal readonly Klub53 Safety=new Klub53();\n        void CheckKlub(){\n            var r=Run;\n            int sign=r.Speed','    }\n\n    public abstract partial class DriveCanvas')
 logic=(src/'World/RailWorld.cs').read_text()
 ways=cut('        internal const int ForkApproach69','        SignalOptics34 loopExit')
 logic=(fleet/'Host/FleetCabInput38.cs').read_text()
 direction=cut('    internal static class VlDirection38','    internal enum VlKey38')
 (d/'Dispatch.cs').write_text("""using System;
 using UnityEngine;
 using UnityEngine.UI;
 namespace RailSim {
 static class DriveCanvas { internal static bool KlubOn=>true; }
 static class RailWorld {
 """+ways+"""
 }
 """+direction+"""
 internal sealed partial class FleetHost35 {
   bool map79=>false; void RestartMap79()=>throw new Exception("map callback on ordinary drive");
   public void Klub77()=>CheckKlub();
 """+safety+readings+"""
 }
 internal sealed partial class FleetPanel35 {
   const int Enamel38=1,Cream38=2,Mint38=3,Brass38=4;
   struct Touch{public float y;}
   Action<Touch> handle,power,brake;
   void Drag(RectTransform _,Action<Touch> receive){handle=receive;}
   void Refresh(){}
   public void Drag77(float p,float b){
     if(power==null){
         Lever38(new RectTransform(),true,out _);power=handle;
         Lever38(new RectTransform(),false,out _);brake=handle;
     }
     power(new Touch{y=211-p*130});brake(new Touch{y=211-b*130});
   }
 """+lever+"}}")
 # Execute the original PCM synthesizer with a float-buffer sink.
 synth=(fleet/'Host/CabFeel76.cs').read_text()
 synth=synth[synth.index('        static AudioClip Build'):synth.index('        static AudioSource Voice')]
 (d/'Sound.cs').write_text("""using System;
 namespace RailSim {
 internal sealed class AudioClip {
  internal float[] data;
  public static AudioClip Create(string k,int n,int c,int rate,bool stream)=>new AudioClip();
  public void SetData(float[] samples,int start){data=samples;}
 }
 static class Mathf {
  public static float Round(float x)=>MathF.Round(x);
  public static int RoundToInt(float x)=>(int)MathF.Round(x);
  public static float Clamp01(float x)=>MathF.Max(0,MathF.Min(1,x));
  public static float Max(float x,float y)=>MathF.Max(x,y);
  public const float PI=MathF.PI;
  public static float Sin(float x)=>MathF.Sin(x);
  public static float Exp(float x)=>MathF.Exp(x);
  public static float Min(float x,float y)=>MathF.Min(x,y);
  public static float Clamp(float x,float a,float b)=>MathF.Min(b,MathF.Max(a,x));
 }
 static class AudioCheck {const int Rate=22050;
 """+synth.replace('static AudioClip Build','internal static AudioClip Build')+'}}')
 gallery=(fleet/'Host/DepotGallery.cs').read_text()
 (d/'Depot.cs').write_text(gallery[:gallery.index('namespace RailSim',gallery.index('namespace RailSim')+1)])
 # Reuse route regression without the historical build-package assertions.
 test=(root.parent/'Forest70/Proof.cs').read_text()
 test=test[:test.index('  if(args[0]')]+'  bool extended=true;\n'.replace(chr(10),' ')+test[test.index('  for(int i=77500;'):]
 test=test.replace('public static void Main','public static void Network')
 (d/'Routes.cs').write_text(test)
 refs=['-r:'+str(p) for p in sdk.glob('packs/NETStandard.Library.Ref/*/ref/netstandard2.1/*.dll')]
 subprocess.run([exe,next(sdk.glob('sdk/8.*/Roslyn/bincore/csc.dll')),'-nologo','-nostdlib+','-warnaserror+','-nowarn:0414,0649','-target:exe','-out:Test76.dll','-langversion:9','-define:UNITY_ANDROID','-optimize+',*refs,*sources,*d.glob('*.cs')],check=True,cwd=d)
 (d/'Test76.runtimeconfig.json').write_text('{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}')
 subprocess.run([exe,'Test76.dll',*sys.argv[2:]],check=True,cwd=d)
