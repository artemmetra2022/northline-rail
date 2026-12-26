using System;using System.Linq;using System.IO;using System.Reflection;using UnityEngine;
namespace RailSim{internal static partial class ProofR4 {
 static Vector2 FreightTarget(FleetHost35 h,VlKey38 key){foreach(float pitch in new[]{0f,9f,-8f,16f,-15f,25f,35f})foreach(float y in new[]{0f,7f,-8f,20f,-25f,32f,-44f}){
  h.ExactLookProof(y,pitch);if(h.Project38(key,out var q,out var r)&&(bool)typeof(TouchCanvas).GetMethod("GuideWorldUncovered30",flags).Invoke(h.CanvasProof,new object[]{q}))return q;}throw new Exception("inaccessible: "+key);}
 static void Press801(FleetHost35 h,VlKey38 k,double hold=0,bool cancel=false)=>At(h.CanvasProof,FreightTarget(h,k),hold,cancel);
 static void Drag801(FleetHost35 h,VlKey38 k,float amount){
  var q=FreightTarget(h,k);Frame(h.CanvasProof,Event(33,q,TouchPhase.Began));Frame(h.CanvasProof,Event(33,new Vector2(q.x,q.y+145*Scale*amount),TouchPhase.Ended));drags++;}
 static void DirectionMatrix38(){
    string previousPath=Application.persistentDataPath;Application.persistentDataPath=Path.Combine(previousPath,"matrix");Directory.CreateDirectory(Application.persistentDataPath);
    var cab=new GameObject("old cab").AddComponent<DriverCab>();cab.Initialize();var cam=new GameObject("eye").AddComponent<Camera>();cam.pixelHeight=Screen.height;
    var owner=new NorthLine{cab=cab,eye=cam};var h=new GameObject("801 cab directions").AddComponent<FleetHost35>();
    h.Bind(owner,new RailRoute(),new RailWorld(),new GameObject("stock").AddComponent<RollingStock>(),cab,cam,new GameObject("sound").AddComponent<RailAudio>());
    h.OpenHub();var ui=h.CanvasProof;Tap(ui,"Новый рейс",0);var r=h.Run;
    Color[] Lamps(){var rig=h.RigProof;return new[]{"white","red"}.SelectMany(k=>(Material[])rig.GetType().GetField(k,flags).GetValue(rig)).Select(m=>m.emission).ToArray();}
    string name(int local)=>local==1?"ВПЕРЁД":local==-1?"НАЗАД":"НЕЙТР.";
    void ConfirmLocal(int local,bool moving){h.PresentProof();ui.Refresh();
        string caption=(h.Rear38?"II":"I")+" · РЕВ: "+name(local)+" · "+(moving?"ХОД: "+name(local):"СТОЯНКА");
        Q(Seen(ui,caption),"actual local direction text "+caption);Q(h.LocalMotion38==(moving?local:0),"speed direction");
        var rev=h.RigProof.CabTransform38.children.Single(t=>t.gameObject.name=="Reverse");var vec=rev.localRotation*Vector3.forward;double beta=Math.Atan2(vec.x,vec.z)*180/Math.PI;
        Q(Math.Abs(beta-(local<0?-32:local>0?0:-16))<.001,"visible lever matches local direction "+local+" got "+beta);
    }
    if(owner.Conditions.HeadOff)Tap(ui,"Фары");
    foreach(bool rear in new[]{false,true})foreach(int local in new[]{1,-1}){
      if(h.Rear38!=rear){h.PresentProof();var lamps=Lamps();int global=r.Direction;var oldPos=r.Position;Tap(ui,"Сменить кабину");h.PresentProof();Q(r.Direction==global&&lamps.SequenceEqual(Lamps())&&r.Position==oldPos&&h.Rear38==rear,"changing seat preserves route gear, headlights and odometry");}
      string cmd=local>0?"Вперёд":"Назад";string opp=local>0?"Назад":"Вперёд";
      Tap(ui,cmd);Q(r.Direction==(rear?-local:local)&&h.LocalGear38==local,"explicit local HUD command");Tap(ui,cmd);Q(r.Direction==(rear?-local:local),"repeated selection is idempotent");
      ConfirmLocal(local,false);Press801(h,VlKey38.Reverse);Q(h.LocalGear38==-local&&r.Direction==(rear?local:-local),"same cab-local 3D reverser command");Tap(ui,cmd);
      r.SetBrake(0);r.SetPower(.8f);float start=r.Position;Tick(h,160);h.PresentProof();
      Q(Math.Sign(r.Position-start)==r.Direction&&Math.Sign(Vector3.Dot(new Vector3(0,0,r.Position-start),h.RigProof.CabTransform38.forward))==local,"observed motion relative to actual cab geometry");
      ConfirmLocal(local,true);int oldDir=r.Direction;Tap(ui,opp);Press801(h,VlKey38.Reverse);Q(r.Direction==oldDir,"locked local commands under way");
      h.Pause();Tap(ui,"В депо");Tap(ui,"Продолжить");r=h.Run;Q(r.Direction==oldDir&&h.Rear38==rear&&!r.Stopped,"moving save restores selected seat and global direction");ConfirmLocal(local,true);
      r.SetPower(0);r.SetBrake(1);Tick(h,500);Q(r.Stopped,"back to standstill");Input.Frame=Array.Empty<Touch>();Input.KeyDown38=KeyCode.R;h.FrameProof();Input.KeyDown38=null;Q(h.LocalGear38==-local&&r.Direction==(rear?local:-local),"keyboard R actual Update local toggle");
      Tap(ui,cmd);h.Pause();Tap(ui,"В депо");Tap(ui,"Продолжить");r=h.Run;Q(h.Rear38==rear&&r.Direction==oldDir,"stationary save restores cab-local sense");ConfirmLocal(local,false);
    }
    r.SetPower(0);r.SetBrake(1);r.SetReverser(0);ConfirmLocal(0,false);
    h.ToDepot();h.Leave();Application.persistentDataPath=previousPath;Console.WriteLine("PASS 4 observer pairs: selected seat x direction; actual global displacement, local HUD, global lights, 3D lever, keyboard R and saves while moving/parked "+layout);
 }
 static void Freight38(FleetHost35 h,NorthLine owner,bool full){
    DirectionMatrix38();
    var r=h.Run;var ui=h.CanvasProof;var eye=h.CameraProof;var cab=h.RigProof.CabTransform38;
    Q(h.IsFreight&&h.CarsProof==12&&h.IsCab38&&h.View==FleetView35.Cab,"VL85 depot entrance: cab I, 12 trailers");
    Q(cab!=null&&cab.children.Count(x=>x.GetComponent<MeshRenderer>()!=null)==28,"actual v3 geometry in active cab");Q((cab.InverseTransformPoint(eye.transform.position)-Vl85Cab38.Seated).magnitude<.001,"driver seated");
    Tick(h,12);h.PresentProof();ScreenProof(h,"VL85-ride");Tap(ui,"Пульт");Q(h.Focus38&&eye.fieldOfView==68,"driving desk");ScreenProof(h,"VL85-desk");
    Q((cab.InverseTransformPoint(eye.transform.position)-Vl85Cab38.DeskEye).magnitude<.001,"desk camera");
    bool old=owner.Conditions.CabOn;Press801(h,VlKey38.Dome,0,true);Q(owner.Conditions.CabOn==old,"cancelled VL85 lamp");Press801(h,VlKey38.Dome);Q(owner.Conditions.CabOn!=old,"lamp switch");
    old=owner.Conditions.HeadOff;Press801(h,VlKey38.Light);Q(owner.Conditions.HeadOff!=old,"headlights switch");
    old=owner.WipersActive;Press801(h,VlKey38.Wiper);Q(owner.WipersActive!=old,"wiper switch");
    int nh=h.SoundProof.horn;Press801(h,VlKey38.Horn);Q(h.SoundProof.horn==nh+1,"typhon tap");
    int ne=h.SoundProof.end,nb=h.SoundProof.begin;Press801(h,VlKey38.Horn,.35);Q(h.SoundProof.end==ne+1&&h.SoundProof.begin==nb+1,"sustained typhon");
    Press801(h,VlKey38.Emergency);Q(r.Emergency,"emergency applies");Press801(h,VlKey38.Emergency);Q(r.Emergency,"short reset ignored");Press801(h,VlKey38.Emergency,.72);Q(!r.Emergency,"held reset");
    Press801(h,VlKey38.PantoA);Press801(h,VlKey38.PantoB);Tick(h,120);Q(!r.ContactA&&!r.ContactB,"both collectors down");
    Press801(h,VlKey38.Reverse);Q(r.Reverse,"reverse physical");Press801(h,VlKey38.Reverse);
    Drag801(h,VlKey38.Brake,-1);Q(r.Brake==0,"separate train brake");Drag801(h,VlKey38.Aux,.6f);Q(Math.Abs(r.Aux38-.6)<.01&&r.Brake==0,"separate locomotive brake");Drag801(h,VlKey38.Aux,-1);
    Drag801(h,VlKey38.Wheel,.55f);Tick(h,100);Q(r.Power>.5&&!r.TractionAvailable&&r.Stopped,"physical wheel, power isolated");
    Press801(h,VlKey38.PantoA);Tick(h,128);Q(r.ContactA&&!r.ContactB&&r.Speed>0,"A pickup propels train");Tap(ui,"Сменить кабину");Q(!h.Rear38&&h.IsCab38,"cab switch forbidden under way");
    Drag801(h,VlKey38.Wheel,-1);Drag801(h,VlKey38.Brake,1);Tick(h,380);Q(r.Stopped,"train braked");Drag801(h,VlKey38.Aux,.4f);
    Tap(ui,"Сменить кабину");Q(h.Rear38&&h.View==FleetView35.RearCab&&ReferenceEquals(cab,h.RigProof.CabTransform38),"same mesh instance attached to opposite body");
    Q(Vector3.Dot(cab.forward,h.RigProof.RearBody.forward)<-.999f,"rear looks out, not inward");Tap(ui,"Пульт");Press801(h,VlKey38.PantoB);Tick(h,120);Q(r.ContactB,"control from rear");
    ScreenProof(h,"VL85-rear");Tap(ui,"Камера");Q(!cab.gameObject.activeSelf&&h.View==FleetView35.Train,"no cab drawn from exterior");
    bool savedDir=r.Reverse;h.Pause();Tap(ui,"В депо");Q(h.HasSave(FleetJourney35.Freight),"VL85 saved");Tap(ui,"Продолжить");Q(h.Rear38&&h.Run.Aux38>.35f&&h.Run.Reverse==savedDir&&h.Run.PantographBCommand,"rear cab and independent brake restore");
    if(full){var d=h.Run;d.SetAux38(0);int cycles=0;while(!d.Finished&&cycles++<90000){
        if(d.Phase==FleetPhase35.Running){double remain=d.DistanceToTarget,want=Math.Min(Math.Min(13.5,d.MaxKmh/3.6-.5), Math.Sqrt(.32*Math.Max(0,remain-1.65)));
            if(remain<90)want=Math.Min(want,Math.Max(.64,.075*(remain-1.75)));if(remain<=2.1)want=0;
            double e=want-d.Speed;if(want==0||e<-.2){d.SetPower(0);d.SetBrake(want==0?1f:(float)Math.Min(.93,Math.Max(.14,-e*.43)));}
            else if(e>.16){d.SetBrake(0);d.SetPower((float)Math.Min(1,Math.Max(.09,e*.45)));}else{d.SetPower(0);d.SetBrake(0);}
        }else if(d.CargoCommandAvailable){ui.Refresh();Tap(ui,d.Loaded?"Выгрузить":"Погрузить");}h.FixedProof();
    }Q(d.Complete&&d.CargoHandled&&h.Page==FleetPage35.Result,"whole 801: "+d.Position+" v="+d.Speed+" dir="+d.Direction+" aux="+d.Aux38+" phase="+d.Phase+" cycles="+cycles+" contact="+d.ContactA+"/"+d.ContactB+" p="+d.Power+" b="+d.Brake+" cargo="+d.CargoHandled+" done="+d.Complete);}
    Console.WriteLine("PASS VL85 front/rear active geometry, owner controls, route/restore "+layout);
 }
}}
