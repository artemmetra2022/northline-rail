using System;using System.Linq;using System.IO;using UnityEngine;
namespace RailSim{internal static partial class ProofR4 {
public static void Main(string[] args){
 proofOut=args[0];int nf=0,distanceChecks=0,classic=0,vlGreen=0,vlRed=0,rspeed=0,gear=0;foreach(var res in new[]{(2750,1260,89,50,12,24),(1180,720,0,0,0,0),(800,480,43,22,12,16)}){
  var(w,h,l,r,t,b)=res;Screen.width=w;Screen.height=h;Screen.safeArea=new Rect(l,b,w-l-r,h-t-b);layout=w+"x"+h;
  foreach(bool freight in new[]{false,true}){
   Application.persistentDataPath=Path.Combine(args[1],layout+(freight?"f":"p"));Directory.CreateDirectory(Application.persistentDataPath);
   var cab=new GameObject("cab").AddComponent<DriverCab>();cab.Initialize();var eye=new GameObject("eye").AddComponent<Camera>();eye.pixelHeight=h;
   var owner=new NorthLine{cab=cab,eye=eye};var host=new GameObject("depot").AddComponent<FleetHost35>();
   var audio=new GameObject("sound").AddComponent<RailAudio>();audio.Initialize();host.Bind(owner,new RailRoute(),new RailWorld(),new GameObject("loco").AddComponent<RollingStock>(),cab,eye,audio);host.OpenHub();
   var ui=host.CanvasProof;ScreenProof(host,"depot");if(!freight){bool old=cab.NewCab39;Tap(ui,"Кабина:");Q(cab.NewCab39!=old,"cab selector did not alter model");}Tap(ui,"Наблюдать",freight?0:1);Q(host.Run.Observer39,"button did not enable auto");
   int count=0;for(int leg=0;leg<2;leg++){
    Q(!Seen(ui,"Сменить кабину"),"cab-change button on line or origin");
    bool seenStop=false,pauseChecked=false;while(host.Page==FleetPage35.Driving&&count++<120000){
     host.FixedProof();if(count%793==0){host.PresentProof();ui.Refresh();
      if(!freight&&cab.NewCab39&&host.CabR4&&host.Run.Return39&&host.Run.Phase==FleetPhase35.Running&&Math.Abs(host.Run.Target-host.Run.Position)>40){
       var text=Tree(cab.transform).Select(node=>node.GetComponent<UnityEngine.UI.Text>()).Single(v=>v!=null&&v.text!=null&&v.text.StartsWith("ЦЕЛЬ   "));
       string wanted="ЦЕЛЬ   "+Mathf.RoundToInt(Math.Abs(host.Run.Target-host.Run.Position))+" м";
       Q(text.text==wanted,"reverse physical EP20 distance: actual="+text.text+" expected="+wanted);distanceChecks++;
      }
     }
     if(leg==1&&host.Run.Phase==FleetPhase35.Running){
      float sw=host.Run.Position;
      if(!freight&&sw>3299&&sw<3301){
       host.PresentProof();host.NextTargetR4(out float range39,out int limit39);
       Q(limit39==40&&Math.Abs(range39-(sw-3160))<.02f,"reverse nearest restriction: range="+range39+" limit="+limit39+" expected="+(sw-3160)+"/40 @ "+sw);rspeed++;
       if(!cab.NewCab39){var labels=Tree(cab.transform).Select(node=>node.GetComponent<UnityEngine.UI.Text>()).Where(v=>v!=null).Select(x=>x.text).ToArray();
        Q(labels.Contains("ДАЛЕЕ")&&labels.Contains("40")&&labels.Contains(Mathf.RoundToInt(sw-3160)+" м"),"classic actual EP20 cab next limit/distance");classic++;}
      }
      if(count%793==0&&freight&&host.IsCab38&&host.LocalGear38==1){
       host.PresentProof();var lamps=Tree(host.RigProof.CabTransform38).Where(v=>v.name.StartsWith("Lamp")).ToArray();Q(lamps.Length==5,"VL85 lens count");
       bool Lit(Transform v){var prop=v.GetComponent<MeshRenderer>().block;return prop!=null&&prop.cols.TryGetValue("_EmissionColor",out var rgb)&&rgb.r+rgb.g+rgb.b>.001f;}
       var expected=host.NextSignalR4(out _);string name=expected==Aspect.Stop?"Lamp3":expected==Aspect.Caution?"Lamp1":"Lamp0";
       var active=lamps.Where(Lit).Select(v=>v.name).ToArray();Q(active.Length==1&&active[0]==name,"VL85 opposite cab optical reading: saw "+string.Join(",",active)+" expected "+name);
       if(expected==Aspect.Clear)vlGreen++;if(expected==Aspect.Stop)vlRed++;
      }
      if(count%793==0&&!freight&&host.CabR4){host.PresentProof();var texts=Tree(cab.transform).Select(v=>v.GetComponent<UnityEngine.UI.Text>()).Where(v=>v!=null).Select(v=>v.text).ToArray();
       Q(cab.NewCab39?texts.Contains("ЭП20  •  ВПЕРЁД"):texts.Contains("РЕВЕРС +")&&texts.Contains("ВПЕРЁД"),"return local reverser does not show forward");gear++;}
     }
     if(!pauseChecked&&host.Run.Position>100&&host.Run.Position<3000){
      host.CameraNext();host.PresentProof();Q(host.Run.Observer39,"switching camera lost pilot");host.Pause();
      var snap=host.Run.Capture();Tick(host,40);Q(host.Run.Capture().SequenceEqual(snap),"pause moved");
      ScreenProof(host,"pause");Tap(ui,"Наблюдатель · вкл");Q(!host.Run.Observer39,"stop viewing");Tap(ui,"Наблюдатель · выкл");Tap(ui,"Продолжить");for(int k=0;k<22&&(freight?!host.IsCab38:!host.CabR4);k++)host.CameraNext();host.PresentProof();pauseChecked=true;
     }
     if(host.Run.Phase==FleetPhase35.Stop){seenStop=true;Q(!Seen(ui,"Сменить кабину"),"intermediate cab-change visible");}
    }
    Q(host.Page==FleetPage35.Result&&host.Run.Complete&&(!(!freight||leg==0)||seenStop),"actual UI trip did not finish");
    ScreenProof(host,"terminal");float endpoint=host.Run.Position;
    Tap(ui,"Сменить кабину и вернуться");Q(host.Page==FleetPage35.Driving&&host.Run.Position==endpoint&&host.Run.Return39==(leg==0),"UI turn missing");
    Q(host.Run.Direction*host.Run.CabSign39==1,"wrong local gear");
    if(freight)Q(host.Rear38==host.Run.Return39,"wrong actual VL85 cab");else{
     float dz=Vector3.Dot(eye.transform.forward,Vector3.forward);
     Q(leg==0?dz<-.90:dz>.90,"wrong EP20 camera orientation "+dz);
    }
    Q(host.Run.Observer39,"hand-over lost pilot");nf++;
   }
  }
 }
 foreach(var s in findings)Console.WriteLine("ISSUE "+s);
 Console.WriteLine("reverse limits="+rspeed+" classic desk="+classic+" local gear="+gear+" VL85 green/red="+vlGreen+"/"+vlRed);Q(issues==0&&distanceChecks>0&&rspeed>0&&classic>0&&gear>0&&vlGreen>0&&vlRed>0,"geometry and return cabin target");Q(AudioSource.Starts.ContainsKey("roll")&&AudioSource.Starts.ContainsKey("drive_vl")&&AudioSource.Starts.ContainsKey("drive_ep"),"production source audio did not start");Console.WriteLine("Actual cab direction readouts: "+distanceChecks+"; resource voices: "+string.Join(",",AudioSource.Starts.Keys));Console.WriteLine("Actual FleetHost/UI: "+nf+" terminal handovers, "+taps+" pointer taps; "+assertions+" checks, "+rects+" bounds, 0 overlaps; min target "+minimum+" px; resized safe areas and pause/menu/camera/signed directions. Not Unity Player.");
}}}

