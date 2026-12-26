using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RailSim
{
    internal static class DeskMechanicsProof30
    {
        static void Q(bool ok,string reason)
        {
            if(!ok) throw new InvalidOperationException("Desk mechanics 30: "+reason);
        }

        static IEnumerable<Transform> Tree(Transform node)
        {
            yield return node;
            foreach(var child in node.children)
                foreach(var leaf in Tree(child)) yield return leaf;
        }

        // All extents come from vertices built by actual CabGeometry,
        // transformed through the same DriverCab used by the game.
        internal static void Run()
        {
            var obj=new GameObject("Desk proof");
            var cab=obj.AddComponent<DriverCab>();cab.Initialize();
            var nodes=Tree(obj.transform).ToArray();
            Transform power=nodes.Single(t=>t.gameObject.name=="Traction controller");
            Transform brake=nodes.Single(t=>t.gameObject.name=="Train brake controller");
            var pverts=power.GetComponent<MeshFilter>().sharedMesh.positions;
            var bverts=brake.GetComponent<MeshFilter>().sharedMesh.positions;
            // Sample the actual shell triangles through the opening from the
            // driver's side. A decorative pedestal box across the knee bay
            // would fail these checks. All distances are cockpit-local metres.
            var shell=nodes.Single(t=>t.gameObject.name=="Cab shell");
            var shellMesh=shell.GetComponent<MeshFilter>().sharedMesh;
            var shellVertices=shellMesh.positions;
            float FirstForward(float x,float y)
            {
                float nearest=float.PositiveInfinity;
                var triangles=shellMesh.triangles;
                for(int t=0;t<triangles.Length;t+=3)
                {
                    var a=shellVertices[triangles[t]];var b=shellVertices[triangles[t+1]];var c=shellVertices[triangles[t+2]];
                    float det=(b.x-a.x)*(c.y-a.y)-(b.y-a.y)*(c.x-a.x);
                    if(Math.Abs(det)<1e-8f)continue;
                    float u=((x-a.x)*(c.y-a.y)-(y-a.y)*(c.x-a.x))/det;
                    float v=((b.x-a.x)*(y-a.y)-(b.y-a.y)*(x-a.x))/det;
                    if(u<-.00001f || v<-.00001f || u+v>1.00001f)continue;
                    float z=a.z+u*(b.z-a.z)+v*(c.z-a.z);
                    if(z>.01f) nearest=Math.Min(nearest,z);
                }
                return nearest;
            }
            float kneeNear=float.PositiveInfinity,kneeFar=0;
            for(int i=0;i<7;++i)for(int j=0;j<5;++j)
            {
                float hit=FirstForward(-.30f+i*.1f,-1.23f+j*.115f);
                Q(hit>.84f&&hit<1.02f,"knee bay obstructed or its rear bulkhead absent");
                kneeNear=Math.Min(kneeNear,hit);kneeFar=Math.Max(kneeFar,hit);
            }
            float driverFront=FirstForward(0,-.636f), middleFront=FirstForward(-1.125f,-.631f), assistantFront=FirstForward(-1.88f,-.646f);
            Q(driverFront>.29f&&driverFront<.41f&&middleFront-driverFront>.05f&&assistantFront-middleFront>.05f,
              "front apron no longer follows stepped desk depths");
            // The camera is not a screen-space hit test: intersect each
            // complete 3-D segment with the solid shell triangles, using
            // production day, desk and close-up eye offsets. Screen sample
            // targets are the real glass plane; key points come from the
            // physical caps and their dimensions. No front apron may hide them.
            var fascia=nodes.Single(t=>t.gameObject.name=="Driver's desk");
            var targets=new List<Vector3>();
            var shellIndices=shellMesh.triangles;
            bool Occluded(Vector3 eyePos,Vector3 target)
            {
                var delta=target-eyePos;
                for(int t=0;t<shellIndices.Length;t+=3)
                {
                    var a=shellVertices[shellIndices[t]];var e1=shellVertices[shellIndices[t+1]]-a;var e2=shellVertices[shellIndices[t+2]]-a;
                    var h=Vector3.Cross(delta,e2);float det=Vector3.Dot(e1,h);
                    if(Math.Abs(det)<1e-8f)continue;
                    float inv=1f/det;var d=eyePos-a;float u=Vector3.Dot(d,h)*inv;
                    if(u<0 || u>1)continue;
                    var q=Vector3.Cross(d,e1);float v=Vector3.Dot(delta,q)*inv;
                    if(v<0 || u+v>1)continue;
                    float fraction=Vector3.Dot(e2,q)*inv;
                    if(fraction>.035f && fraction<.999f)return true;
                }
                return false;
            }
            foreach(float x in new[]{-.43f,0f})
            {
                targets.Add(fascia.TransformPoint(new Vector3(x,.014f,-.020f)));
                targets.Add(fascia.TransformPoint(new Vector3(x-.17f,-.075f,-.020f)));
                targets.Add(fascia.TransformPoint(new Vector3(x+.17f,-.075f,-.020f)));
            }
            foreach(float x in new[]{.333f,.531f})
            {
                targets.Add(fascia.TransformPoint(new Vector3(x,.008f,-.028f)));
                targets.Add(fascia.TransformPoint(new Vector3(x-.044f,-.042f,-.028f)));
                targets.Add(fascia.TransformPoint(new Vector3(x+.044f,-.042f,-.028f)));
            }
            foreach(string title in new[]{"ОТКР.","ЗАКР.","РЕВЕРС","ЭКСТР.","ГУДОК","ЩЁТКИ","ФАРЫ","СВЕТ"})
            {
                var cap=nodes.Single(t=>t.gameObject.name==title && t.GetComponent<MeshFilter>()!=null);
                var vv=cap.GetComponent<MeshFilter>().sharedMesh.positions;
                var hw=Math.Min(Math.Abs(vv.Min(v=>v.x)),vv.Max(v=>v.x));
                targets.Add(cap.TransformPoint(new Vector3(0,0,-.008f)));
                targets.Add(cap.TransformPoint(new Vector3(-hw*.75f,-.018f,-.008f)));
                targets.Add(cap.TransformPoint(new Vector3(hw*.75f,-.018f,-.008f)));
            }
            int rays=0;
            foreach(var head in new[]{Vector3.zero,new Vector3(.18f,.14f,-.07f),new Vector3(.31f,-.09f,.16f),new Vector3(-.03f,.12f,-.02f),new Vector3(-.02f,.10f,-.20f),new Vector3(-.09f,.025f,-.075f)})
            foreach(var target in targets)
            {
                Q(!Occluded(head,target),$"shell blocking instrument/button at ({target.x:F3},{target.y:F3},{target.z:F3}) from eye ({head.x:F3},{head.y:F3},{head.z:F3})");
                rays++;
            }
            Console.WriteLine($"PASS: {rays} actual solid-shell sight segments to the monitor glass, gauge faces and all button cap centres and lower corners.");
            Q((power.localPosition-DeskMechanics30.PowerPivot).magnitude<.00001f &&
              (brake.localPosition-DeskMechanics30.BrakePivot).magnitude<.00001f,"wrong physical hinge coordinates");
            Q(pverts.Length!=bverts.Length,"two controllers unexpectedly share shape");
            Q(pverts.Max(v=>v.y)-bverts.Max(v=>v.y)>.025f,"traction grip not taller than train brake");
            Q(pverts.Max(v=>v.x)-pverts.Min(v=>v.x) < bverts.Max(v=>v.x)-bverts.Min(v=>v.x)-.02f,"brake grasp not wider");

            float pmin=float.PositiveInfinity,pmax=float.NegativeInfinity;
            float bmin=float.PositiveInfinity,bmax=float.NegativeInfinity;
            float ptop=float.NegativeInfinity,btop=float.NegativeInfinity;
            float worst=0,axisWorst=0;
            var p0=DeskMechanics30.PowerPivot;var b0=DeskMechanics30.BrakePivot;
            for(int i=0;i<=200;++i)
            {
                float f=i/200f;
                cab.SetInstruments(0,f,f,1,80,false,50,Aspect.Clear,.2f);
                var pgrip=power.TransformPoint(DeskMechanics30.PowerGripLocal);
                var bgrip=brake.TransformPoint(DeskMechanics30.BrakeGripLocal);
                // Independent explicit expected angle in radians, not helper under test.
                Vector3 Expected(Vector3 pivot,Vector3 grip,float theta)
                {
                    float a=theta*Mathf.Deg2Rad;
                    return pivot+new Vector3(grip.x,grip.y*Mathf.Cos(a)-grip.z*Mathf.Sin(a),
                        grip.y*Mathf.Sin(a)+grip.z*Mathf.Cos(a));
                }
                worst=Math.Max(worst,(pgrip-Expected(p0,DeskMechanics30.PowerGripLocal,-12f+46f*f)).magnitude);
                worst=Math.Max(worst,(bgrip-Expected(b0,DeskMechanics30.BrakeGripLocal,26f-48f*f)).magnitude);
                axisWorst=Math.Max(axisWorst,(power.TransformPoint(Vector3.right*.025f)-(p0+Vector3.right*.025f)).magnitude);
                axisWorst=Math.Max(axisWorst,(brake.TransformPoint(Vector3.right*.025f)-(b0+Vector3.right*.025f)).magnitude);
                foreach(var v in pverts)
                {
                    var q=power.TransformPoint(v);pmin=Math.Min(pmin,q.x);pmax=Math.Max(pmax,q.x);ptop=Math.Max(ptop,q.y);
                    Q(q.z>.37f && q.z<.81f,"power controller leaves work surface");
                }
                foreach(var v in bverts)
                {
                    var q=brake.TransformPoint(v);bmin=Math.Min(bmin,q.x);bmax=Math.Max(bmax,q.x);btop=Math.Max(btop,q.y);
                    Q(q.z>.37f && q.z<.81f,"brake controller leaves work surface");
                }
            }
            Q(worst<.00002f && axisWorst<.00002f,"controller rotation mismatched commanded Trip value");
            // Disjoint X spans for all angles (hinges rotate only about X).
            Q(bmin-pmax>.65f,"controller swept volumes can touch");
            Q(Math.Max(ptop,btop)<-.30f,"controller encroaches on windscreen");
            cab.SetInstruments(0,0,0,1,80,true,50,Aspect.Stop,.5f);
            var expectedEmergency=b0+DeskMechanics30.BrakeRotation(1)*DeskMechanics30.BrakeGripLocal;
            Q((brake.TransformPoint(DeskMechanics30.BrakeGripLocal)-expectedEmergency).magnitude<.00002f,"emergency does not drive brake to full");

            // Supply actual screen-projected grip centres to the input path;
            // both drags must set the intended Trip control, not a neighbour.
            var game=new NorthLine();var eye=new GameObject("Grip camera").AddComponent<Camera>();
            foreach(var lever in new[]{power,brake})
            {
                var grip=lever==power?DeskMechanics30.PowerGripLocal:DeskMechanics30.BrakeGripLocal;
                game.Run.SetPower(0);game.Run.SetBrake(0);
                cab.SetInstruments(0,game.Run.Power,game.Run.Brake,1,80,false,50,Aspect.Clear,0);
                var target=lever.TransformPoint(grip);
                eye.transform.rotation=Quaternion.LookRotation(target-eye.transform.position);
                var p=eye.WorldToScreenPoint(target);
                Q(cab.DirectPointer(game,eye,17,new Vector2(p.x,p.y),TouchPhase.Began,1),"grip not directly pickable");
                Q(cab.DirectPointer(game,eye,17,new Vector2(p.x,p.y+72.5f),TouchPhase.Ended,1),"grip lost capture");
                Q(lever==power?Math.Abs(game.Run.Power-.5f)<.001f&&game.Run.Brake==0:
                    Math.Abs(game.Run.Brake-.5f)<.001f&&game.Run.Power==0,"drag affects wrong command");
            }
            Console.WriteLine($"PASS: shell knee bay {kneeNear:F3}–{kneeFar:F3} m ahead on 35 rays, stepped apron depths {driverFront:F3}/{middleFront:F3}/{assistantFront:F3} m.");
            Console.WriteLine($"PASS: desk actual meshes ({pverts.Length}/{bverts.Length} vertices), 201 positions per handle; grip pose error {worst*1000:F4} mm, hinge error {axisWorst*1000:F4} mm; swept X [{pmin:F3},{pmax:F3}] / [{bmin:F3},{bmax:F3}], gap {bmin-pmax:F3} m; max Y {ptop:F3}/{btop:F3}; emergency and two projected grip drags verified.");
        }
    }
}
