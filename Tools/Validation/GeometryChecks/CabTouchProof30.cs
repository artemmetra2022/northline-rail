using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
namespace RailSim
{
    internal static class CabTouchProof30
    {
        static void Q(bool ok,string s){if(!ok)throw new InvalidOperationException("Projected desk: "+s);}
        static IEnumerable<Transform> Tree(Transform n){yield return n;foreach(var c in n.children)foreach(var x in Tree(c))yield return x;}
        static bool Blocked(float x,float y,float width,float height)
        {
            bool In(float l,float t,float w,float h)=>x>=l&&x<=l+w&&y>=t&&y<=t+h;
            // Worst-case №707 top controls, timetable and cue; stopped platform actions.
            return In(20,20,262,93)||In(20,123,136,49)||In(width/2-237,20,474,151)||In(width/2-273,184,546,47)
                ||In(width-350,20,93,68)||In(width-248,20,142,68)||In(width-90,20,70,68)
                ||In(width-350,98,93,48)||In(164,123,110,49)||In(width-248,98,107,48)||In(width-132,98,112,48)
                ||In(width-248,153,228,45)||In(20,height-88,136,68)||In(166,height-88,121,68)
                ||In(width-206,height-88,186,68)||In(width/2-224,height-93,258,72)||In(width/2+45,height-93,179,72)
                ||In(20,height-159,276,59); // optional diagnostics ON
        }
        static void Sight(Transform cab)
        {
            var faces=new List<(Vector3 a,Vector3 b,Vector3 c,string name)>();
            foreach(var t in Tree(cab))if(t.gameObject.activeInHierarchy && t.GetComponent<MeshFilter>()!=null)
            {
                if(t.gameObject.name.Contains("Wiper"))continue; // moving blades can briefly cross the window
                var m=t.GetComponent<MeshFilter>().sharedMesh;var v=m.positions.Select(t.TransformPoint).ToArray();
                for(int i=0;i<m.triangles.Length;i+=3)faces.Add((v[m.triangles[i]],v[m.triangles[i+1]],v[m.triangles[i+2]],t.gameObject.name));
            }
            var rail=new RailRoute();int count=0;var bad=new Dictionary<string,int>();
            foreach(JourneyId j in Enum.GetValues(typeof(JourneyId)))foreach(int s in new[]{Line.Departure,Line.Distant,Line.Signal,Line.Exit,CapePlan.Distant,CapePlan.Signal,CapePlan.Exit})
            {
                if(!CapePlan.Coastal(j)&&s>Line.Exit)continue;
                foreach(float d in new[]{25,45,65,90,120,150,180})foreach(float y in new[]{4.37f,4.91f,5.45f})
                {
                    var r=rail.At(s-d);var target=rail.At(s);
                    var world=target.Position+target.Rotation*new Vector3(3.2f,y,-.29f);
                    var local=Quaternion.Inverse(r.Rotation)*(world-r.Position)-new Vector3(.75f,3.59f,9.35f);
                    var dir=local.normalized;count++;
                    foreach(var tri in faces)if(HaltChecks.Ray(Vector3.zero,dir,tri.a,tri.b,tri.c,out float t)&&t<local.magnitude)
                    {bad.TryGetValue(tri.name,out int n);bad[tri.name]=n+1;break;}
                }
            }
            Q(!bad.Any(),"nominal sight obstructed: "+string.Join(",",bad.Select(p=>p.Key+"="+p.Value)));
            Console.WriteLine($"PASS: {count} rays from the actual default driver's eye through assembled cab to forward signal lenses along all five services, clear of static cab geometry. Parked/sweeping blades tested independently, not claimed invisible.");
        }
        internal static void Run()
        {
            var cab=new GameObject("Physical desk input / bounds").AddComponent<DriverCab>();cab.Initialize();
            var eye=new GameObject("Actual desk perspective").AddComponent<Camera>();eye.nearClipPlane=.052f;eye.fieldOfView=70;
            eye.transform.position=new Vector3(-.02f,.10f,-.20f);
            var view=new[]{(2750,1260,0,0,0,0),(2750,1260,89,50,0,40),(1920,1080,75,0,0,32),(2340,1080,48,48,0,0),
                (1600,900,0,0,0,0),(1280,960,0,0,0,0),(1280,1024,0,0,0,0),(1280,800,0,0,0,16),(1180,720,0,0,0,0)};
            float smallest=1e9f,minSpeed=1e9f,minLimit=1e9f;int taps=0,minCentre=20;var labels=Tree(cab.transform).Select(t=>t.GetComponent<Text>()).Where(t=>t!=null).ToArray();
            foreach(var (w,h,l,r,t,b) in view)
            {
                Screen.width=w;Screen.height=h;Screen.safeArea=new SafeRect30(l,b,w-r,h-t);eye.pixelHeight=h;
                float scale=Math.Min((h-t-b)/720f,(w-l-r)/1180f),W=(w-l-r)/scale,H=(h-t-b)/scale;
                var all=new HashSet<CabControl>();int centered=0;
                foreach(float yaw in new[]{-5f,7f,-17f,-29f,20f,-43f})foreach(float pitch in new[]{27f,34f,20f})
                {
                    eye.transform.rotation=Quaternion.Euler(pitch,yaw,0);
                    var game=new NorthLine();cab.SetInstruments(47,.0f,0,1,80,false,930,Aspect.Caution,.22f,DoorPhase.Locked,false,137,65);
                    if(yaw==-5&&pitch==27)
                    {
                        foreach(var text in labels.Where(q=>q.text=="47"||q.text=="80")){
                            var tr=text.rectTransform;var hi=eye.WorldToScreenPoint(tr.TransformPoint(Vector3.up*(text.fontSize*.5f)));
                            var lo=eye.WorldToScreenPoint(tr.TransformPoint(Vector3.up*(-text.fontSize*.5f)));
                            float px=Math.Abs(hi.y-lo.y)/scale;
                            if(text.text=="47")minSpeed=Math.Min(minSpeed,px);else minLimit=Math.Min(minLimit,px);}
                    }
                    for(int i=0;i<cab.DeskCount;i++)
                    {
                        if(!cab.ProjectDeskTarget(i,eye,scale,out var k,out var m))continue;
                        float x=(m.X-l)/scale,y=(h-t-m.Y)/scale;if(Blocked(x,y,W,H))continue;
                        if(yaw==-5&&pitch==27)centered++;
                        smallest=Math.Min(smallest,m.MinSpan);if(all.Contains(k))continue;
                        game.Last=null;game.Run=new Trip(false);game.Run.SetBrake(0);game.Run.SetPower(0);cab.ClearDirectInput();
                        var pt=new Vector2(m.X,m.Y);Time.realtimeSinceStartupAsDouble=10;
                        Q(cab.DirectPointer(game,eye,3,pt,TouchPhase.Began,scale),"missed visible hit "+k+" at "+w);
                        if(k==CabControl.Emergency)Time.realtimeSinceStartupAsDouble+=.7;
                        bool lever=k==CabControl.Power||k==CabControl.Brake;
                        var end=lever?new Vector2(pt.x,pt.y+72.5f*scale):pt;
                        Q(cab.DirectPointer(game,eye,3,end,TouchPhase.Ended,scale),"selection lost "+k);
                        bool match=k==CabControl.Power?game.Run.Power==.5f:k==CabControl.Brake?game.Run.Brake==.5f:k==CabControl.Direction?game.Last=="direction":
                            k==CabControl.Emergency?game.Last=="emergency":k==CabControl.Headlamps?game.Last=="head":k==CabControl.CabLamp?game.Last=="cab":
                            k==CabControl.Pantograph?game.Last=="collector"&&!game.Run.PantographRaisedCommand:k==CabControl.Wipers?game.Last=="wipe":k==CabControl.Horn?game.Last=="horn":k==CabControl.DoorOpen?game.Last=="open":game.Last=="close";
                        Q(match,"nearest target routed to "+game.Last+" instead of "+k);all.Add(k);taps++;
                    }
                }
                Q(all.Count==11,"only "+all.Count+" physical controls reachable at "+w+"x"+h+": "+string.Join(",",all));
                minCentre=Math.Min(minCentre,centered);
                Q(!cab.DirectPointer(new NorthLine(),eye,93,new Vector2(l-2,b-2),TouchPhase.Began,scale),"notch/outside frame captured");
            }
            Q(smallest>=43.99f&&minSpeed>15&&minSpeed<100&&minLimit>14&&minLimit<100,"hit/primary type too small "+smallest+" / "+minSpeed+" / "+minLimit);
            Screen.width=1280;Screen.height=720;Screen.safeArea=new SafeRect30(0,0,1280,720);Time.realtimeSinceStartupAsDouble=0;
            Sight(cab.transform);
            Console.WriteLine($"PASS: {view.Length} different safe areas, {taps} actual pointer actions across 11 physical controls; minimum {minCentre}/11 centres immediately exposed in strictest overlap mask, remainder accessible by look. Min projected patch span {smallest:F1} design units; speed/limit projected em heights {minSpeed:F1}/{minLimit:F1} units in the centred desk view.");
        }
    }
}
