using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace RailSim
{
    internal static class CabRayProof33
    {
        static void Q(bool ok,string s){if(!ok)throw new InvalidOperationException("Physical key ray: "+s);}
        static IEnumerable<Transform> Tree(Transform n){yield return n;foreach(var c in n.children)foreach(var x in Tree(c))yield return x;}
        // Independent segment-triangle intersection using the actual generated mesh,
        // not hit bounds or the production polygon inequalities.
        static bool MeshFront(Transform cap,Camera cam,Vector2 point,out Vector3 hit)
        {
            hit=default;
            var ray=cam.ScreenPointToRay(new Vector3(point.x,point.y,0));
            var mesh=cap.GetComponent<MeshFilter>().sharedMesh;
            var vertices=mesh.positions;
            // The first mesh material is the body (before the aluminium trim).
            float z=vertices[0].z;
            var idx=mesh.submeshes[0];for(int k=0;k<idx.Length;k+=3)
            {
                var a=vertices[idx[k]];var b=vertices[idx[k+1]];var c=vertices[idx[k+2]];
                if(Math.Abs(a.z-z)>1e-6f||Math.Abs(b.z-z)>1e-6f||Math.Abs(c.z-z)>1e-6f)continue;
                a=cap.TransformPoint(a);b=cap.TransformPoint(b);c=cap.TransformPoint(c);
                if(Vector3.Dot(Vector3.Cross(b-a,c-a),ray.direction)>=0)continue;
                if(HaltChecks.Ray(ray.origin,ray.direction,a,b,c,out float d)&&d>0)
                {hit=ray.origin+d*ray.direction;return true;}
            }
            return false;
        }
        static Vector2 ScreenPoint(Camera cam,Vector3 world)
        {var s=cam.WorldToScreenPoint(world);return new Vector2(s.x,s.y);}
        static bool Safe(Vector2 p)
        {var s=Screen.safeArea;return p.x>=s.xMin&&p.x<=s.xMax&&p.y>=s.yMin&&p.y<=s.yMax;}
        internal static void Run()
        {
            var cab=new GameObject("Ray key fixture").AddComponent<DriverCab>();cab.Initialize();
            var eye=new GameObject("Ray eye fixture").AddComponent<Camera>();eye.nearClipPlane=.052f;eye.fieldOfView=70;
            eye.transform.position=new Vector3(-.02f,.10f,-.20f);
            string[] names={"ОТКР.","ЗАКР.","РЕВЕРС","ЭКСТР.","ГУДОК","ЩЁТКИ","ФАРЫ","СВЕТ","ПАНТОГРАФ"};
            var caps=names.Select(n=>Tree(cab.transform).Single(t=>t.gameObject.name==n&&t.GetComponent<MeshFilter>()?.sharedMesh!=null)).ToArray();
            Q(cab.DeskCount==11,"desk count");
            var view=new[]{(2750,1260,0,0,0,0),(2750,1260,89,50,0,40),(1920,1080,75,0,0,32),(2340,1080,48,48,0,0),
                (1600,900,0,0,0,0),(1280,960,0,0,0,0),(1280,1024,0,0,0,0),(1280,800,0,0,0,16),(1180,720,0,0,0,0)};
            int comparisons=0,positive=0,negative=0,partial=0,swipes=0,pressed=0,backfaces=0;float maxError=0;
            foreach(var (w,h,l,r,t,b) in view)
            {
                Screen.width=w;Screen.height=h;Screen.safeArea=new SafeRect30(l,b,w-r,h-t);eye.pixelHeight=h;
                float scale=Math.Min((h-t-b)/720f,(w-l-r)/1180f);
                var seen=new HashSet<int>();
                foreach(float yaw in new[]{-5f,7f,-17f,-29f,20f,-43f})
                foreach(float pitch in new[]{27f,34f,20f})
                foreach(float roll in new[]{0f,9f})
                {
                    eye.transform.rotation=Quaternion.Euler(pitch,yaw,roll);
                    for(int i=0;i<caps.Length;i++)
                    {
                        var cap=caps[i];var mesh=cap.GetComponent<MeshFilter>().sharedMesh;
                        float z=mesh.positions[0].z,half=mesh.positions.Take(16).Max(p=>p.x);
                        Q(Math.Abs(z+.0075f)<1e-6f,"unexpected physical plane");
                        foreach(float x in new[]{0f,-.8f,.8f,-.99f,.99f,1.10f,-1.10f})
                        foreach(float y in new[]{0f,-.015f,.015f,-.0235f,.0235f,.028f})
                        {
                            var p=eye.WorldToScreenPoint(cap.TransformPoint(new Vector3(half*x,y,z)));
                            var pt=new Vector2(p.x,p.y);
                            bool expected=Safe(pt)&&MeshFront(cap,eye,pt,out _);
                            bool found=cab.RayDeskKey(i+2,eye,pt,out var actual,out float d);
                            Q(found==expected,"mesh/ray mismatch "+names[i]+" at "+w+" / "+yaw+" / "+pitch+" / "+roll+" / "+x+" / "+y);
                            comparisons++;
                            if(!found){negative++;continue;}
                            Q(d>0,"nonpositive distance");MeshFront(cap,eye,pt,out var hit);
                            maxError=Math.Max(maxError,(hit-actual).magnitude);Q((hit-actual).magnitude<.00005f,"world point mismatch");
                            seen.Add(i);positive++;
                        }
                        var centre=ScreenPoint(eye,cap.TransformPoint(new Vector3(0,0,z)));
                        var off=ScreenPoint(eye,cap.TransformPoint(new Vector3(half*.65f,0,z)));
                        if(Safe(centre)&&Safe(off)&&off.x>centre.x+2f)
                        {
                            var save=Screen.safeArea;
                            Screen.safeArea=new SafeRect30((centre.x+off.x)*.5f,b,w-r,h-t);
                            Q(!cab.ProjectDeskTarget(i+2,eye,scale,out _,out _),"partial fixture centre remains accessible");
                            Q(cab.RayDeskKey(i+2,eye,off,out _,out _),"partially visible cap lost");
                            Q(!cab.RayDeskKey(i+2,eye,centre,out _,out _),"outside safe area accepted");
                            Screen.safeArea=save;partial++;
                        }
                    }
                }
                Q(seen.Count==caps.Length,"not all nine caps visible in "+w);
                eye.transform.rotation=Quaternion.Euler(27,-5,0);
                for(int i=2;i<cab.DeskCount;i++)if(cab.ProjectDeskTarget(i,eye,scale,out _,out var patch))
                {
                    var game=new NorthLine();cab.ClearDirectInput();
                    var start=new Vector2(patch.X,patch.Y);Time.realtimeSinceStartupAsDouble=10;
                    if(cab.DirectPointer(game,eye,7,start,TouchPhase.Began,scale))
                    {
                        var cap=caps[i-2];var original=cap.localPosition;
                        cab.AdvancePanel(game.Run,0); // 0.3.3: moves the captured key by +7 mm
                        if(Math.Abs((cap.localPosition-original).magnitude-.007f)<.00001f)
                        {
                            var current=ScreenPoint(eye,cap.TransformPoint(new Vector3(0,0,-.0075f)));
                            Q(cab.RayDeskKey(i,eye,current,out var activeHit,out _),"pressed key ray lost");
                            Q((activeHit-cap.TransformPoint(new Vector3(0,0,-.0075f))).magnitude<.00005f,"stale hit on pressed key");
                            pressed++;
                        }
                        var end=new Vector2(start.x+20*scale,start.y);
                        Q(cab.DirectPointer(game,eye,7,end,TouchPhase.Moved,scale),"lost swipe capture");
                        Q(cab.DirectPointer(game,eye,7,start,TouchPhase.Ended,scale),"lost swipe release");
                        Q(game.Last==null,"swipe activated key");swipes++;
                        cab.AdvancePanel(game.Run,0);
                    }
                }
                // Rotate camera back-to-front and ensure rays do not pick behind camera.
                eye.transform.rotation=Quaternion.Euler(-27,175,0);
                foreach(var (cap,i) in caps.Select((c,i)=>(c,i))){
                    var p=ScreenPoint(eye,cap.TransformPoint(new Vector3(0,0,-.0075f)));
                    Q(!cab.RayDeskKey(i+2,eye,p,out _,out _),"accepted reverse camera");
                }
            }
            // A camera directly behind each cap sees its projected center in
            // the safe area, but it must not activate the front face.
            Screen.safeArea=new SafeRect30(0,0,Screen.width,Screen.height);
            for(int i=0;i<caps.Length;i++)
            {
                var cap=caps[i];
                eye.transform.position=cap.TransformPoint(new Vector3(0,0,.4f));
                eye.transform.rotation=cap.rotation*Quaternion.AngleAxis(180f,Vector3.up);
                var center=cap.TransformPoint(new Vector3(0,0,-.0075f));
                var p=eye.WorldToScreenPoint(center);
                Q(p.z>eye.nearClipPlane&&Safe(new Vector2(p.x,p.y)),"invalid back-face fixture");
                Q(!cab.RayDeskKey(i+2,eye,new Vector2(p.x,p.y),out _,out _),"back face hit");
                backfaces++;
            }
            Q(positive>0&&negative>0&&partial>0&&swipes>0&&pressed>0&&backfaces==caps.Length,"incomplete ray coverage");
            Screen.width=1280;Screen.height=720;Screen.safeArea=new SafeRect30(0,0,1280,720);
            Time.realtimeSinceStartupAsDouble=0;
            Console.WriteLine($"PASS physical front-cap rays: {comparisons} mesh comparisons, {positive} physical hits, {negative} rejected, {partial} safe-area partials, {swipes} non-activating swipes, {pressed} moving-cap hits, {backfaces} rejected backfaces, maximum world hit error {maxError:E2} m.");
        }
    }
}
