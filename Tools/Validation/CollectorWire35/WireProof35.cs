using System;
using System.Collections.Generic;
using UnityEngine;
namespace RailSim {
 internal static class WireProof35 {
 static void Q(bool ok,string s){if(!ok)throw new Exception(s);}
 static List<(Vector3 p,Vector3 q)> Build(RailRoute route,int end){
 var result=new List<(Vector3,Vector3)>();var owner=new GameObject("wire proof").transform;
 for(int d=-350;d<end;d+=100){var store=new List<Mesh>();var scenery=new SceneryMesh(store);TrackWorks.Line(scenery,route,d);scenery.Flush(owner,"track",new Material());var m=store[0];int found=0;
 for(int i=0;i+3<m.positions.Length;i+=4){var color=m.colors[i];if(color.r!=0x3b||color.g!=0x37||color.b!=0x30||m.normals[i].y>-.98f)continue;var a=m.positions[i];var b=m.positions[i+1];var c=m.positions[i+2];var e=m.positions[i+3];if((a-b).magnitude<.03f&&(b-c).magnitude>48&&(b-c).magnitude<51){result.Add(((a+b)*.5f,(c+e)*.5f));found++;}}
 Q(found==2,"failed to locate two genuine bottom faces for "+d+" count "+found);}
 return result;}
 static void Main(){
 var route=new RailRoute();var wire=Build(route,5450);Q(wire.Count==116,"span count");
 var body=new GameObject("EP20 body proof").transform;
 var models=new StockModel[3];for(int i=0;i<3;i++)models[i]=new StockModel{PlayerCollectorHead=new Mesh{name="head lod "+i}};
 var vis=new Ep20Collector35(body,models,new[]{new Material()});var head=body.children[0];var links=body.children[1].GetComponent<MeshFilter>().sharedMesh;
 float maxGapError=0,maxYError=0,maxXError=0;int samples=0;
 for(float position=-62;position<5440;position+=.5f){
 var front=route.At(position+6.765f);var rear=route.At(position-6.765f);
 body.SetPositionAndRotation((front.Position+rear.Position)*.5f,Quaternion.LookRotation(front.Position-rear.Position,front.Rotation*Vector3.up+rear.Rotation*Vector3.up));
 int span=(int)Math.Floor((position+PantographGeometry35.StripZ+350f)/50);float best=float.PositiveInfinity;Vector3 hit=Vector3.zero;
 for(int i=Math.Max(0,span-1);i<=Math.Min(wire.Count-1,span+1);i++){var pair=wire[i];var a=body.InverseTransformPoint(pair.p);var b=body.InverseTransformPoint(pair.q);float t=(PantographGeometry35.StripZ-a.z)/(b.z-a.z);float e=Math.Abs(t-Mathf.Clamp01(t));if(e<best){best=e;hit=Vector3.Lerp(a,b,t);}}
 Q(best<.0002f,"rendered wire present");
 var math=PantographGeometry35.ContactAt(JourneyId.Meet707,position,1);Q(math.InContact,"simulation contact");maxYError=Math.Max(maxYError,Math.Abs(math.Y-hit.y));maxXError=Math.Max(maxXError,Math.Abs(math.X-hit.x));
 Q(Math.Abs(hit.x)<=PantographGeometry35.ShoeHalfWidth,"wire lateral shoe coverage");
 int lod=samples%3;vis.SetDetail(lod);Q(head.GetComponent<MeshFilter>().sharedMesh==models[lod].PlayerCollectorHead,"head LOD changed");
 foreach(float t in new[]{1f,.5f,0f}){vis.Present(route,position,t,JourneyId.Meet707);float err=Math.Abs(hit.y-head.localPosition.y-PantographGeometry35.Gap(t));maxGapError=Math.Max(maxGapError,err);Q(err<.003f,"visual contact head vs generated wire surface "+position+" "+err);Q(links.positions.Length==288&&links.triangles.Length==432,"articulated mesh remains full after LOD");}samples++;}
 var final=wire[wire.Count-1];Q((final.q-route.At(5450).Position).magnitude<6.12f,"actual final endpoint");
 Q(!PantographGeometry35.HasContact(JourneyId.Meet707,5450,1)&&!PantographGeometry35.HasContact(JourneyId.Clear,3650,1),"contact beyond rendered extent");
 Q(maxYError<.003f&&maxXError<.003f,"pure/runtime route agreement");
 Console.WriteLine($"Actual TrackWorks.Line + RailRoute.At + Ep20Collector35: {wire.Count} beam bottom faces, {samples} half-m samples × 3 travel × rotating LOD; max visual gap error={maxGapError:F6}m; pure Y error={maxYError:F6}m, X error={maxXError:F6}m. Outside main wire disconnected.");
 }
 }
 internal static class StockFixture {public static StockModel Load(string dir,string key)=>throw new NotSupportedException();}
}
