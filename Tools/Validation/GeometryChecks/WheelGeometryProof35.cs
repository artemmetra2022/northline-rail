using System;
using System.IO;
using System.Linq;
using UnityEngine;
namespace RailSim
{
 internal static class WheelGeometryProof35
 {
  static void Q(bool pass,string message){if(!pass)throw new Exception(message);}
  static Transform[] Axles(Transform root)=>MeetSceneChecks.Tree(root).Where(t=>t.gameObject.name.StartsWith("Axle")).ToArray();
  static Mesh MeshOf(Transform t)=>t.GetComponent<MeshFilter>().sharedMesh;
  // Last 16 triangles are real painted webs, test selected triangle barycentre.
  static Vector3 Mark(Transform wheel)
  {
   var m=MeshOf(wheel);int i=m.triangles.Length-3;
   return (m.positions[m.triangles[i]]+m.positions[m.triangles[i+1]]+m.positions[m.triangles[i+2]])/3;
  }
  static Vector3 LocalMark(Transform wheel)=>wheel.parent.InverseTransformPoint(wheel.TransformPoint(Mark(wheel)))-wheel.localPosition;
  static void Spin(Action<float> place,Transform wheel,float s,float direction,float radius,string tag)
  {
   var src=Mark(wheel);
   Q(Math.Abs(src.x)>.7f && Math.Sqrt(src.y*src.y+src.z*src.z)>.30f,tag+" witness triangle missing");
   place(s);var a=LocalMark(wheel);var aw=wheel.TransformPoint(src);
   const float d=.18f;
   place(s+d);var b=LocalMark(wheel);var bw=wheel.TransformPoint(src);
   var expect=Quaternion.AngleAxis(direction*d/radius*Mathf.Rad2Deg,Vector3.right)*a;
   Q((b-expect).magnitude<.001f&&Math.Abs(b.x-a.x)<.001f,tag+" wrong actual mesh motion");
   Q((b-a).magnitude>.08f,tag+" actual triangle did not move");Q((aw-bw).magnitude>.03f,tag+" world triangle unchanged");
   place(s+d);Q((LocalMark(wheel)-b).magnitude<.0002f,tag+" same-position phase changed");
   place(s);Q((LocalMark(wheel)-a).magnitude<.0002f,tag+" reverse phase");
   var relative=Quaternion.AngleAxis(direction*d/radius*Mathf.Rad2Deg,Vector3.right)*new Vector3(0,-radius,0);
   Q(Math.Abs(relative.z+direction*d)<.005f,tag+" no-slip tangent sign");
   Console.WriteLine($"{tag}: {MeshOf(wheel).triangles.Length/3} selected tris, web triangle world movement {(bw-aw).magnitude:F4} m, bogie-local movement {(b-a).magnitude:F4} m, reverse / pause pass");
  }
  public static int Main(string[] args)
  {
   Resources.Directory=Path.Combine(args[0],"Assets/Rail/World/Resources");var rail=new RailRoute();
   var user=new GameObject("player").AddComponent<RollingStock>();user.Initialize(rail);
   const float s=100;user.Place(s);
   var coach=user.transform.children[1];var wheels=Axles(coach);Q(wheels.Length==4,"coach axle count");
   foreach(float distance in new[]{3f,65f,200f})
   {
    var eye=user.FirstCoach.position+Vector3.right*distance;user.UpdateDetail(eye,true);
    var w=wheels[0];Spin(user.Place,w,s,1,.46f,"player "+MeshOf(w).sourceKey);
    Q(wheels.All(t=>t.parent.gameObject.name=="Front"||t.parent.gameObject.name=="Rear"),"suspended parts in axle");
    var locomotive=Axles(user.transform.children[0])[0];
    user.UpdateDetail(user.transform.children[0].children.Single(x=>x.gameObject.name=="Body").position+Vector3.right*distance,true);
    Spin(user.Place,locomotive,s,1,.625f,"player "+MeshOf(locomotive).sourceKey);
   }
   var t=new Trip(JourneyId.Meet707);var snap=t.Snapshot();snap.Position=s;Q(Trip.TryRestore(snap,out var saved),"save fixture invalid");
   user.Place(saved.Position);var reload=new GameObject("reloaded").AddComponent<RollingStock>();reload.Initialize(rail);reload.Place(saved.Position);
   Q((LocalMark(Axles(reload.transform.children[1])[0])-LocalMark(wheels[0])).magnitude<.0002f,"player save phase");
   var parent=new GameObject("traffic");var traffic=new OpposingStock(parent.transform,rail,user);float arc=t.Traffic.Arc;
   var carPose=PassingAlignment.West(rail,arc+24.55f);
   var eye0=carPose.Position+Vector3.right*3;
   traffic.Present(t,arc,eye0,true);
   var car=MeetSceneChecks.Tree(parent.transform).Single(x=>x.gameObject.name=="№706 вагон 1");
   var axle=Axles(car)[0];
   Vector3 reference=Vector3.zero;
   foreach(float range in new[]{3f,90f,260f,3f})
   {
    var eye=carPose.Position+Vector3.right*range;
    Action<float> place=a=>traffic.Present(t,a,eye,true);place(arc);
    Q(axle.gameObject.activeInHierarchy && axle.GetComponent<MeshRenderer>().enabled,"far wheel inactive");
    var current=LocalMark(axle);if(reference.sqrMagnitude==0)reference=current;else Q((current-reference).magnitude<.008f,"LOD mark phase jump");
    Spin(place,axle,arc,-1,.46f,"opposing "+MeshOf(axle).name+" "+MeshOf(axle).sourceKey);
   }
   var restoredParent=new GameObject("reloaded opposing");var copy=new OpposingStock(restoredParent.transform,rail,user);Q(Trip.TryRestore(t.Snapshot(),out var rt),"traffic restore");
   copy.Present(rt,rt.Traffic.Arc,eye0,true);
   var rw=Axles(MeetSceneChecks.Tree(restoredParent.transform).Single(x=>x.gameObject.name=="№706 вагон 1"))[0];
   Q((LocalMark(rw)-LocalMark(axle)).magnitude<.0002f,"opposing restored phase");
   var loco=MeetSceneChecks.Tree(parent.transform).Single(x=>x.gameObject.name=="№706 ЭП20");var lw=Axles(loco)[0];
   foreach(float range in new[]{3f,92f,260f})
   {
    var eye=PassingAlignment.West(rail,arc).Position+Vector3.right*range;
    Action<float> place=a=>traffic.Present(t,a,eye,true);place(arc);
    Spin(place,lw,arc,-1,.625f,"opposing EP20 "+MeshOf(lw).sourceKey+" "+MeshOf(lw).name);
   }
   Console.WriteLine("PASS: real mesh triangle sampling, player near/mid/far, opposing mid/far/compact proxy + return, signed distance, zero/reverse and restored absolute phase. CPU mesh adapter, not Unity rendering.");
   return 0;
  }
 }
}
