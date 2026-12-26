using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace RailSim
{
    internal static class CabWipeChecks
    {
        static void Q(bool ok,string s){if(!ok)throw new InvalidOperationException("Cab weather: "+s);}
        static IEnumerable<Transform> Tree(Transform n){yield return n;foreach(var c in n.children)foreach(var a in Tree(c))yield return a;}
        internal static void Run(string dump)
        {
            var obj=new GameObject("Cab rig");var cab=obj.AddComponent<DriverCab>();cab.Initialize();
            var blades=Tree(obj.transform).Where(t=>t.gameObject.name=="Wiper blade").OrderBy(t=>t.parent.parent.localPosition.x).ToArray();Q(blades.Length==2,"missing original arms");
            float worst=0;int samples=0;var trip=new Trip(false);
            for(int i=0;i<=100;i++)
            {
                float phase=i*.00999f;cab.RestoreWipers(true,phase);cab.AdvancePanel(trip,0);float a=GlassKinematics.Degrees(phase);
                GlassKinematics.Blade(a,out float ax,out float ay,out float bx,out float by);
                for(int side=0;side<2;side++)for(int k=0;k<2;k++)
                {
                    var b=blades[side];var plane=b.parent.parent;float x=k==0?ax:bx;float y=k==0?ay:by;
                    if(side==1)x=-x;float edge=((k==0)==(side==0)?-1:1)*GlassKinematics.HalfBlade;
                    var actual=plane.InverseTransformPoint(b.TransformPoint(new Vector3(edge,GlassKinematics.BladeY,0)));
                    worst=Math.Max(worst,(actual-new Vector3(x,y,0)).magnitude);samples++;
                }
            }
            Q(worst<.0002,"blades and cleared band differ "+worst);
            var bulb=Tree(obj.transform).Select(t=>t.GetComponent<Light>()).Single(l=>l!=null);
            cab.SetLighting(false,true);Q(!bulb.enabled,"cab off ignored");cab.SetLighting(true,false);
            Q(bulb.enabled && bulb.shadows==LightShadows.None && bulb.range<3.3f,"unbounded cab light");
            var game=new NorthLine();var eye=new GameObject("Cab picking").AddComponent<Camera>();
            foreach(var pair in new[]{("ФАРЫ","head"),("СВЕТ","cab"),("ЩЁТКИ","wipe")})
            {
                var cap=Tree(obj.transform).Single(t=>t.gameObject.name==pair.Item1&&t.GetComponent<MeshFilter>()!=null);
                var target=cap.TransformPoint(Vector3.back*.008f);eye.transform.rotation=Quaternion.LookRotation(target-eye.transform.position);
                var p=eye.WorldToScreenPoint(target);var screen=new Vector2(p.x,p.y);game.Last=null;
                Q(cab.DirectPointer(game,eye,5,screen,TouchPhase.Began,1)&&cab.DirectPointer(game,eye,5,screen,TouchPhase.Ended,1)&&game.Last==pair.Item2,"physical switch mismatch "+pair.Item1);
            }
            var back39=new Trip(JourneyId.Clear);back39.SetObserver39(true);int ticks39=0;
            while(!back39.Finished&&ticks39++<30000)back39.Step();Q(back39.Turn39(),"legacy turnaround failed");back39.SetObserver39(false);
            foreach(var sign in new[]{1,-1}){if(sign<0)back39.ToggleDirection();cab.AdvancePanel(back39,0);
                var glyph=Tree(obj.transform).Select(t=>t.GetComponent<UnityEngine.UI.Text>()).Where(v=>v!=null&&v.text!=null&&v.text.StartsWith("РЕВЕРС ")).Select(v=>v.text).ToArray();
                Q(glyph.Length==1&&glyph[0]==(sign>0?"РЕВЕРС +":"РЕВЕРС −"),"legacy rear EP20 physical reverser expected local "+sign+" got "+string.Join("/",glyph));}
            if(dump!=null)
            {
                using(var b=new BinaryWriter(File.Create(dump)))
                {
                    void Vec(Vector3 v){b.Write(v.x);b.Write(v.y);b.Write(v.z);}void RGB(Color c){b.Write(c.r);b.Write(c.g);b.Write(c.b);}
                    foreach(float phase in new[]{0f,33*.02f*GlassKinematics.Rate})
                    {
                        cab.SetLighting(true,true);cab.RestoreWipers(true,phase);cab.AdvancePanel(trip,0);
                        var visible=Tree(obj.transform).Where(t=>t.gameObject.activeInHierarchy&&t.GetComponent<MeshFilter>()!=null).ToArray();
                        b.Write(visible.Length);
                        foreach(var t in visible)
                        {
                            b.Write(t.gameObject.name);var m=t.GetComponent<MeshFilter>().sharedMesh;var mats=t.GetComponent<MeshRenderer>().sharedMaterials;
                            b.Write(m.positions.Length);
                            for(int i=0;i<m.positions.Length;i++){Vec(t.TransformPoint(m.positions[i]));Vec(t.rotation*m.normals[i]);}
                            b.Write(mats.Length);for(int i=0;i<mats.Length;i++)
                            {RGB(mats[i].color);RGB(mats[i].emission);var ix=m.submeshes[i];b.Write(ix.Length);foreach(int j in ix)b.Write(j);}
                        }
                        var texts=Tree(obj.transform).Select(t=>t.GetComponent<UnityEngine.UI.Text>()).Where(t=>t!=null&&t.gameObject.activeInHierarchy).ToArray();
                        b.Write(texts.Length);foreach(var label in texts)
                        {
                            var r=label.rectTransform;var centre=r.TransformPoint(Vector3.zero);b.Write(label.text);b.Write((int)label.alignment);RGB(label.color);Vec(centre);
                            Vec(r.TransformPoint(Vector3.right*(.5f*r.sizeDelta.x))-centre);Vec(r.TransformPoint(Vector3.up*(.5f*r.sizeDelta.y))-centre);
                        }
                    }
                }
            }
            Console.WriteLine($"PASS: actual CabGeometry/DriverCab built; {samples} physical blade endpoints versus cleaning coordinates, max discrepancy {worst*1000:F4} mm. Three real projected desk taps routed correctly and cab light off/on verified.");
        }
    }
}
