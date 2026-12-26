using System;using System.Linq;using System.IO;using System.Collections.Generic;using UnityEngine;
namespace RailSim{
 internal static partial class ProofR4 {
  internal static void ProbeCameras39(FleetHost35 h){
    var ui=h.CanvasProof;var cam=h.CameraProof;h.Pause();Tap(ui,"Настройки камеры");Tap(ui,ViewSettings39.RangeLabel(h.Owner.Ultra));Tap(ui,ViewSettings39.RangeLabel(h.Owner.Ultra));Tap(ui,ViewSettings39.RangeLabel(h.Owner.Ultra));Tap(ui,ViewSettings39.Invert?"Включена":"Выключена");Tap(ui,ViewSettings39.Invert?"Включена":"Выключена");Tap(ui,"Назад к паузе");Q(h.Page==FleetPage35.Pause,"settings back does not start train");Tap(ui,"Продолжить");
    var seen=new HashSet<FleetView35>();var positions=new List<Vector3>();int max=h.IsFreight?11:12;
    // Use real touch dispatcher and the camera button in its original top-right slot even when caption changes.
    Vector2 cameraButton=Find(ui,"Камера").Mid;
    for(int k=0;k<max;k++){
      Frame(ui,Event(91,cameraButton,TouchPhase.Began));Frame(ui,Event(91,cameraButton,TouchPhase.Ended));taps++;
      if(h.View==FleetView35.Cab)break;Q(seen.Add(h.View),"nonrepeated camera in cycle");
      var pos=cam.transform.position;Q(float.IsFinite(pos.x+pos.y+pos.z)&&cam.fieldOfView>30,"finite pose");
      if(!h.Extended39)continue;
      int mode=(int)h.View-6;Q(!h.IsFreight||h.View!=FleetView35.Passenger39,"no cargo saloon");
      if(!h.IsFreight&&layout.StartsWith("2750x1260")){
        var f=cam.transform.rotation*Vector3.forward;var up=cam.transform.rotation*Vector3.up;
        File.AppendAllText(Path.Combine(proofOut,"cam39.tsv"),string.Join("\t",RailCamera39.Name((Lens39)mode),pos.x,pos.y,pos.z,f.x,f.y,f.z,up.x,up.y,up.z,cam.fieldOfView)+"\n");
      }
      var orig=cam.transform.rotation*Vector3.forward;h.Look(new Vector2(27,8));h.PresentProof();
      var regular=cam.transform.rotation*Vector3.forward;ViewSettings39.ToggleX();h.ExactLookProof(0,0);h.Look(new Vector2(27,8));h.PresentProof();
      var inverted=cam.transform.rotation*Vector3.forward;Q((regular-inverted).sqrMagnitude>.0001f,"X reverses");ViewSettings39.ToggleX();h.ExactLookProof(0,0);
      if(h.View==FleetView35.Free39||h.View==FleetView35.Loco39){
        // Pick unobstructed physical viewport well away from every HUD region and note.
        Vector2 a=new Vector2(Screen.width*.45f,Screen.height*.48f),b=new Vector2(Screen.width*.51f,Screen.height*.48f);
        Frame(ui,Event(6,a,TouchPhase.Began),Event(8,b,TouchPhase.Began));var p0=cam.transform.position;
        a.x-=25*Scale;b.x+=25*Scale;
        Frame(ui,Event(8,b,TouchPhase.Moved),Event(6,a,TouchPhase.Moved));h.PresentProof();
        Q((p0-cam.transform.position).magnitude>1.0f,"active pair moves camera, reversed event order");
        // Lose first finger without Ended, replace both, no spurious discontinuity.
        Frame(ui,Event(8,b,TouchPhase.Stationary));Frame(ui,Event(8,b,TouchPhase.Stationary),Event(32,a,TouchPhase.Began));var p1=cam.transform.position;h.PresentProof();
        Q((p1-cam.transform.position).magnitude<.01f,"replacement pair starts from rest");
        Frame(ui,Event(8,b,TouchPhase.Ended),Event(32,a,TouchPhase.Ended));
      }
    }
    Q(h.View==FleetView35.Cab,"returns to original cab");Q(Math.Abs(RailCamera39.MenuX((float)Math.PI/(2*.225f))+9.4f)<.001f,"flyby quarter period at unchanged amplitude");Q(seen.Contains(FleetView35.Loco39)&&seen.Contains(FleetView35.Roof39)&&seen.Contains(FleetView35.Trackside39)&&seen.Contains(FleetView35.Platform39)&&seen.Contains(FleetView35.Free39)&&seen.Contains(FleetView35.Side39),"all common views available");Q(h.IsFreight!=seen.Contains(FleetView35.Passenger39),"correct passenger view availability");
    var oldX=ViewSettings39.Invert;ViewSettings39.ToggleX();ViewSettings39.Load();Q(ViewSettings39.Invert!=oldX,"inversion persists");ViewSettings39.ToggleX();
    for(int n=0;n<3;n++){ViewSettings39.CycleRange();int r=ViewSettings39.Range;var scale=ViewSettings39.Scale;ViewSettings39.Load();Q(ViewSettings39.Range==r&&ViewSettings39.Scale==scale,"range persisted");Q(ViewSettings39.Vegetation(1000)%100==0,"vegetation lattice");}
    foreach(int d in new[]{-100,0,500,1300,1500,3000,3500,5400}){Q(RailCamera39.Available(Lens39.Free,true,d,true,true),"free everywhere");Q(!RailCamera39.Available(Lens39.Passenger,false,d,true,true),"no passenger on cargo");}
    Q(!RailCamera39.Available(Lens39.Platform, true,1500,false,false),"no nonexistent halt");Q(!RailCamera39.Available(Lens39.Platform,true,640,true,true),"no fictitious platform");
  }
 }
}
