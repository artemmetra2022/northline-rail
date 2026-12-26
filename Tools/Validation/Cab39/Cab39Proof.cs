using System;
using System.Linq;
using UnityEngine;
namespace RailSim{
 // Scene boundary stub only: the integrated build uses the actual supplied extinguisher.
 internal static class Extinguisher39 {internal static Transform Put(Transform p,Vector3 foot,Quaternion q,float height=.64f){var n=new GameObject("Extinguisher QA boundary").transform;n.SetParent(p,false);n.localPosition=foot;return n;}}
 public sealed partial class NorthLine{internal void CabWhistle39(){Calls.Add("whistle39");}}
 internal sealed partial class FleetHost35{internal int whistles39;internal void CabWhistle39(){if(Page==FleetPage35.Driving&&Owner.Sound)whistles39++;}}
 internal static partial class ProofR4{
 static int idx39;
 static void CabCapture39(FleetHost35 h,NorthLine owner){
    if(layout!="2750x1260:89/50/0/40"||idx39!=0)return;
    var now=owner.Conditions;bool wipe=owner.WipersActive;
    owner.Conditions.Sky=WeatherKind.Snow;if(wipe)owner.ToggleWeatherWipers();
    float oldDt=Time.unscaledDeltaTime;Time.unscaledDeltaTime=.05f;
    for(int k=0;k<200;k++)h.PresentProof();
    Capture39(h,"frost");
    owner.ToggleWeatherWipers();for(int k=0;k<43;k++)h.PresentProof();
    Capture39(h,"swept");
    owner.Conditions=now;if(owner.WipersActive!=wipe)owner.ToggleWeatherWipers();Time.unscaledDeltaTime=oldDt;
 }
 static void Capture39(FleetHost35 h,string file){
    var rootCab=h.RigProof.CabTransform38;var cam=h.CameraProof;var rows=new System.Collections.Generic.List<float[]>();var names=new System.Collections.Generic.List<string>();
    foreach(var t in Tree(rootCab)){
       var rd=t.GetComponent<MeshRenderer>();var f=t.GetComponent<MeshFilter>();
       if(rd==null||!rd.enabled||f==null||f.sharedMesh==null)continue;var m=f.sharedMesh;
       if(m.name=="Плоскость стеклоочистителя"){
          var tex=rd.sharedMaterial.tex["_Map"];
          string corners=string.Join(";",m.vertices.Select(v=>{var a=cam.WorldToScreenPoint(t.TransformPoint(v));return string.Join(",",a.x,a.y,a.z);}));
          string film=Convert.ToBase64String(tex.pixels.Select(c=>c.r).ToArray());names.Add(corners+"|"+film);
          continue;
       }
       var vertices=m.vertices.Select(v=>cam.transform.InverseTransformPoint(t.TransformPoint(v))).ToArray();
       for(int l=0;l<m.subMeshCount;l++){var mat=rd.sharedMaterials[l];var c=mat.color;var idx=m.GetTriangles(l);for(int i=0;i<idx.Length;i+=3){var a=vertices[idx[i]];var b=vertices[idx[i+1]];var v=vertices[idx[i+2]];rows.Add(new[]{a.x,a.y,a.z,b.x,b.y,b.z,v.x,v.y,v.z,c.r,c.g,c.b,0f});}}
    }
    using(var w=new System.IO.BinaryWriter(System.IO.File.Create(System.IO.Path.Combine(proofOut,file+".mesh")))){w.Write(rows.Count);w.Write(cam.fieldOfView);foreach(var row in rows)foreach(float a in row)w.Write(a);}
    System.IO.File.WriteAllLines(System.IO.Path.Combine(proofOut,file+".mask"),names);Q(names.Count==2,"2 physical glass sheets captured");
 }
 static void Trace39(){
    int assertions=0;int cases=0;
    void Check(bool yes,string s){if(!yes)throw new Exception("wet pane: "+s);assertions++;}
    foreach(bool snow in new[]{false,true}) foreach(int fps in new[]{24,30,60,120})foreach(int variant in new[]{0,1}){
       float w=variant==0?1.325f:1.153f,h=variant==0?.783f:.683f,dt=1f/fps;var s=new WipeTrace39(w,h);
       for(int i=0;i<fps*10;i++)s.Step(dt,1,snow,false);Check(s.Film.All(x=>x==255),"fully deposited");
       float[] dist=new float[WipeTrace39.W*WipeTrace39.H];Array.Fill(dist,99f);
       for(int k=0;k<2000;k++){
          float ph=k/2000f;s.Segment(ph,out float ax,out float ay,out float bx,out float by);
          // Independent endpoint reconstruction from the rendered local transforms.
          float a=s.ArmDegrees(ph)*Mathf.Deg2Rad,b=s.EdgeDegrees(ph)*Mathf.Deg2Rad;
          float mx=s.PivotX+s.Arm*Mathf.Cos(a),my=s.PivotY+s.Arm*Mathf.Sin(a);
          Check(Math.Abs(ax-(mx-s.HalfBlade*Mathf.Cos(b)))<.000002f&&Math.Abs(by-(my+s.HalfBlade*Mathf.Sin(b)))<.000002f,"render endpoint mismatch");
          for(int y=0;y<WipeTrace39.H;y++)for(int x=0;x<WipeTrace39.W;x++){int id=y*WipeTrace39.W+x;float px=(x+.5f)*w/WipeTrace39.W-ax,py=(y+.5f)*h/WipeTrace39.H-ay,dx=bx-ax,dy=by-ay;float t=Math.Max(0,Math.Min(1,(px*dx+py*dy)/(dx*dx+dy*dy)));px-=dx*t;py-=dy*t;dist[id]=Math.Min(dist[id],(float)Math.Sqrt(px*px+py*py));}
       }
       for(int i=0;i<Math.Ceiling(fps/.66);i++)s.Step(dt,1,snow,true);
       int cleared=0,outside=0;for(int i=0;i<dist.Length;i++){
          if(dist[i]<.013f){Check(s.Film[i]<110,"actual swept texel not cleared");cleared++;}
          if(dist[i]>.022f){Check(s.Film[i]==255,"outside area cleared");outside++;}}
       Check(cleared>340&&outside>350,"partially wiped, not entire windshield");
       var orig=(byte[])s.Film.Clone();float phase=s.Phase;s.Step(0,1,snow,true);Check(orig.SequenceEqual(s.Film)&&s.Phase==phase,"pause");
       for(int i=0;i<fps*10;i++)s.Step(dt,1,snow,false);Check(s.Phase==0&&s.Film.All(x=>x==255),"park + rewet");
       for(int i=0;i<fps*54;i++)s.Step(dt,0,snow,false);Check(s.Film.All(x=>x==0)&&!s.Visible,"dry + hide");cases++;
    }
    Console.WriteLine("PASS 39 windshield physics: "+assertions+" checks, "+cases+" rain/snow, FPS and pane geometry combinations");
 }
 }
}
