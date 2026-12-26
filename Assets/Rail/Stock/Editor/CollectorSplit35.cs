using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace RailSim.Editor {
 internal static class CollectorSplit35 {
 internal static void Build(Mesh source,string model,out Mesh body,out Mesh head,out Mesh traffic){
 var remove=model=="EP20"?CollectorMask35.RemoveNear:model=="EP20Mid"?CollectorMask35.RemoveMid:CollectorMask35.RemoveFar;
 var shoe=model=="EP20"?CollectorMask35.HeadNear:model=="EP20Mid"?CollectorMask35.HeadMid:CollectorMask35.HeadFar;
 var counts=model=="EP20"?CollectorMask35.CountsNear:model=="EP20Mid"?CollectorMask35.CountsMid:CollectorMask35.CountsFar;
 var kept=new List<int>[counts.Length]; var lifted=new List<int>[counts.Length];var raised=new List<int>[counts.Length];
 for(int i=0;i<counts.Length;i++){var old=source.GetTriangles(i);if(old.Length!=counts[i]*3)throw new InvalidOperationException("EP20 collector mask source mismatch "+model);var r=Flags(remove[i],counts[i]);var h=Flags(shoe[i],counts[i]);kept[i]=new List<int>();lifted[i]=new List<int>();raised[i]=new List<int>();for(int t=0;t<counts[i];t++){if(h[t]&&!r[t])throw new InvalidOperationException("Head not isolated");for(int j=0;j<3;j++){if(!r[t])kept[i].Add(old[t*3+j]);if(h[t])lifted[i].Add(old[t*3+j]);if(r[t])raised[i].Add(old[t*3+j]);}}}
 body=Copy(source,kept,"Body",false);head=Copy(source,lifted,"PlayerCollectorHead",true);traffic=Copy(source,raised,"TrafficCollectorRaised",false);}
 static bool[] Flags(int[] ranges,int count){bool[] result=new bool[count];for(int j=0;j<ranges.Length;j+=2)for(int t=ranges[j];t<ranges[j]+ranges[j+1];t++)result[t]=true;return result;}
 static Mesh Copy(Mesh src,List<int>[] slots,string name,bool head){var v=src.vertices;var n=src.normals;var uv=src.uv;var map=new int[v.Length];for(int i=0;i<map.Length;i++)map[i]=-1;var pos=new List<Vector3>();var norm=new List<Vector3>();var tex=new List<Vector2>();float top=float.NegativeInfinity;if(head)foreach(var list in slots)foreach(int i in list)top=Mathf.Max(top,v[i].y);var offset=head?new Vector3(0,top,PantographGeometry35.ShoeZ):Vector3.zero;foreach(var list in slots)for(int j=0;j<list.Count;j++){int i=list[j];if(map[i]<0){map[i]=pos.Count;pos.Add(v[i]-offset);norm.Add(n[i]);tex.Add(uv[i]);}list[j]=map[i];}var m=new Mesh{name=name,indexFormat=pos.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};m.SetVertices(pos);m.SetNormals(norm);m.SetUVs(0,tex);m.subMeshCount=slots.Length;for(int i=0;i<slots.Length;i++)m.SetTriangles(slots[i],i,false);m.RecalculateBounds();return m;}
 }
}
