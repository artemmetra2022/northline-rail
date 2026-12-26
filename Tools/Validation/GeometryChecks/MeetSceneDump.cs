using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
namespace RailSim
{
    internal static class MeetSceneDump
    {
        internal static void Write(BinaryWriter f,string tag,Transform world,Transform traffic,Transform player,RailRoute rail,Trip trip,Vector3 eye)
        {
            void V(Vector3 p){f.Write(p.x);f.Write(p.y);f.Write(p.z);}
            void Axes(Transform tr){V(tr.position);V(tr.TransformPoint(Vector3.right)-tr.position);V(tr.TransformPoint(Vector3.up)-tr.position);V(tr.TransformPoint(Vector3.forward)-tr.position);}
            f.Write(tag);f.Write(trip.Elapsed);f.Write(trip.Position);f.Write(trip.Kmh);f.Write(trip.Traffic.Arc);f.Write(trip.OppCentre);f.Write(trip.OppTail);f.Write(trip.Traffic.Speed*3.6f);f.Write(trip.Red);f.Write(trip.Traffic.EastThrow);f.Write(trip.Traffic.WestThrow);f.Write(trip.DispatchWaitSeconds);V(eye);
            foreach(string k in new[]{"_NLOppOrigin","_NLOppDir"}){var g=Shader.G[k];f.Write(g.x);f.Write(g.y);f.Write(g.z);f.Write(g.w);}
            int start=(int)Math.Floor((Math.Min(trip.Position,trip.OppCentre)-158)/100)*100;
            int end=(int)Math.Ceiling((Math.Max(trip.Position,trip.OppTail)+139)/100)*100;
            f.Write(start);f.Write(end);for(int s=start;s<=end;s++){var p=rail.At(s);V(p.Position);V(p.Rotation*Vector3.right);V(p.Rotation*Vector3.up);V(p.Rotation*Vector3.forward);}
            bool Within(Transform tr)
            {
                for(var t=tr;t!=null;t=t.parent)
                {string n=t.gameObject.name;if(n.StartsWith("Line ") && int.TryParse(n.Substring(5),out var d))return d+100>=start&&d<=end;
                 if(n.StartsWith("Siding ")&&int.TryParse(n.Substring(7),out d))return d+100>=start&&d<=end;}
                var mf=tr.GetComponent<MeshFilter>();var m=mf!=null?mf.sharedMesh:null;if(m!=null&&m.positions.Length>0)return (m.positions[0]-rail.At((start+end)/2).Position).magnitude<(end-start)/2+100;
                return (tr.position-rail.At((start+end)/2).Position).magnitude<(end-start)/2+100;
            }
            var estate=MeetSceneChecks.Tree(world).Where(t=>t.gameObject.activeInHierarchy&&Within(t)).ToArray();
            var mesh=estate.Where(t=>t.GetComponent<MeshFilter>()!=null&&t.GetComponent<MeshRenderer>().enabled).ToList();
            var vehicles=MeetSceneChecks.Tree(traffic).Concat(MeetSceneChecks.Tree(player)).Where(t=>t.gameObject.activeInHierarchy&&t.GetComponent<MeshFilter>()!=null&&t.GetComponent<MeshRenderer>().enabled).ToArray();
            var detailed=vehicles.Where(t=>t.GetComponent<MeshFilter>().sharedMesh.sourceKey!=null).ToArray();
            mesh.AddRange(vehicles.Where(t=>t.GetComponent<MeshFilter>().sharedMesh.sourceKey==null));
            f.Write(mesh.Count);
            foreach(var t in mesh)
            {
                var m=t.GetComponent<MeshFilter>().sharedMesh;var mat=t.GetComponent<MeshRenderer>().sharedMaterial;string material=mat!=null?mat.name??"":"";
                f.Write(t.gameObject.name);f.Write(material);f.Write(m.positions.Length);f.Write(m.triangles.Length);
                for(int i=0;i<m.positions.Length;i++)
                {
                    V(t.TransformPoint(m.positions[i]));var n=m.normals.Length==m.positions.Length?m.normals[i]:Vector3.up;V(t.rotation*n);
                    var col=m.colors.Length==m.positions.Length?m.colors[i]:new Color32(68,73,71,150);
                    f.Write(col.r);f.Write(col.g);f.Write(col.b);f.Write(col.a);
                }
                foreach(int j in m.triangles)f.Write(j);
            }
            f.Write(detailed.Length);foreach(var t in detailed){var m=t.GetComponent<MeshFilter>().sharedMesh;f.Write(m.sourceKey);f.Write(m.name);bool opponent=false;for(var n=t;n!=null;n=n.parent)if(n==traffic)opponent=true;f.Write(opponent);Axes(t);}
            var labels=estate.Where(t=>t.GetComponent<TextMesh>()!=null).ToArray();f.Write(labels.Length);
            foreach(var t in labels){var label=t.GetComponent<TextMesh>();f.Write(label.text);f.Write(label.characterSize);Axes(t);}
        }
    }
}
