using System;using System.Linq;using System.IO;using System.Collections.Generic;using UnityEngine;
namespace RailSim{internal static class CrossGeo38 {
 static int n;
 static void Q(bool t,string m){n++;if(!t)throw new System.Exception(m);}
 static IEnumerable<Transform> Tree(Transform x){yield return x;foreach(var c in x.children)foreach(var e in Tree(c))yield return e;}
 static void Export(string dest,Transform frame,Transform root){
  using(var w=new BinaryWriter(File.Create(dest))){
   var vis=Tree(root).Where(x=>x.gameObject.activeInHierarchy&&x.GetComponent<MeshFilter>()?.sharedMesh!=null).ToArray();w.Write(vis.Length);
   foreach(var x in vis){var mf=x.GetComponent<MeshFilter>();var m=mf.sharedMesh;w.Write(x.gameObject.name);int nv=m.positions.Length;w.Write(nv);
    for(int i=0;i<nv;i++){var p=frame.InverseTransformPoint(x.TransformPoint(m.positions[i]));var norm=Quaternion.Inverse(frame.rotation)*x.rotation*m.normals[i];var uv=m.uv!=null&&m.uv.Length==nv?m.uv[i]:new Vector2(0,0);var col=m.colors!=null&&m.colors.Length==nv?m.colors[i]:new Color32(255,255,255,255);
     w.Write(p.x);w.Write(p.y);w.Write(p.z);w.Write(norm.x);w.Write(norm.y);w.Write(norm.z);w.Write(uv.x);w.Write(uv.y);w.Write(col.r);w.Write(col.g);w.Write(col.b);}
    w.Write(m.subMeshCount);var ms=x.GetComponent<MeshRenderer>().sharedMaterials;for(int j=0;j<m.subMeshCount;j++){
     var mat=ms[j];w.Write(mat.name??"");var c=mat.color;w.Write(c.r);w.Write(c.g);w.Write(c.b);w.Write(mat.emission.r);w.Write(mat.mainTexture?.name??"");var f=m.GetTriangles(j);w.Write(f.Length);foreach(var k in f)w.Write(k);}
   }
  }
 }
 public static void Main(string[] args){
  string P=args[0],O=args[1];Directory.CreateDirectory(O);var r=new RailRoute();Resources.Directory=Path.Combine(P,"Assets/Rail/World/Resources");
  var root=new GameObject("preview").transform;var mlist=new List<Mesh>();var terrain=new Material{name="Территория",color=Color.white};var pv=CrossVisual38.Create(r,root,terrain,mlist);Q(pv!=null,"real crossing pack not loaded");
  var grp=root.children[0];var a=grp.children.Single(x=>x.gameObject.name=="ArmA");var b=grp.children.Single(x=>x.gameObject.name=="ArmB");
  var lens=grp.children.Where(x=>x.gameObject.name.StartsWith("Left")||x.gameObject.name.StartsWith("Right")).OrderBy(x=>x.gameObject.name).ToArray();Q(lens.Length==4,"lenses count");
  var sc=new SceneryMesh(mlist);foreach(int ch in new[]{50,150,250}){TrackWorks.Line(sc,r,ch);TrackWorks.CloseDetails(sc,r,ch);sc.Flush(root,"Действующий путь "+ch,terrain);Countryside.Section(sc,r,ch,replaceTrees:true);sc.Flush(root,"Рельеф "+ch,terrain);}
  var s=default(Crossing38);s.Step(false,false);pv.Present(s);var eye=grp.position+new Vector3(17,8,19);pv.Update(eye,true,0);
  Vector3 Tip(Transform t,int dir)=>grp.InverseTransformPoint(t.TransformPoint(new Vector3(0,0,-dir*5.935f)));
  Q(Tip(a,1).y>6.8f&&Tip(b,-1).y>6.8f,"open arm angle sign");Export(Path.Combine(O,"open.bin"),grp,root);
  for(int i=0;i<2000;i++)s.Step(true,false);pv.Present(s);Q(Math.Abs(Tip(a,1).y-1.0725f)<.01f&&Math.Abs(Tip(b,-1).y-1.0725f)<.01f,"closed angle");
  for(int j=0;j<120;j++){s.Step(true,true);pv.Present(s);int on=lens.Count(x=>x.GetComponent<MeshRenderer>().sharedMaterial.emission.r>2);Q(on==2,"two alternating lamps");
   foreach(var t in lens)Q((t.GetComponent<MeshRenderer>().sharedMaterial.emission.r>2)==(t.gameObject.name.StartsWith("Left")==s.LeftLit),"wrong lens assignment");}
  Export(Path.Combine(O,"closed.bin"),grp,root);var near=a.GetComponent<MeshFilter>().sharedMesh;pv.Update(eye+Vector3.forward*135,true,0);Q(near!=a.GetComponent<MeshFilter>().sharedMesh,"actual LOD");pv.Update(eye+Vector3.forward*1400,false,2);Q(!grp.gameObject.activeSelf,"distance culling");
  Console.WriteLine($"PASS {n} renderer assertions, 2 original arms and 4 lenses, open/closed geometry, active traffic, original-asset LOD and cull, real Unity source traversed with managed geometry adapters.");
 }
}}
