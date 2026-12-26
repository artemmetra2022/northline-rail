using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RailSim
{
    internal static partial class ProofR4
    {
        static int frames,assertions,taps,rects,drags,issues;
        static float minimum=10000;
        static readonly List<string> findings=new List<string>();
        static readonly List<string> labels=new List<string>{"layout\tpage\tcaption\tleft\ttop\twidth\theight\tfontsize\talign\tfont"};
        static string layout="";
        static readonly List<string> actionRows=new List<string>{"layout\tpage\tcaption\tdrag\tleft\ttop\twidth\theight"};
        static readonly List<string> graphicsRows=new List<string>{"layout\tpage\ttype\tcaption\tleft\ttop\twidth\theight\tsize\talign\tfont\tr\tg\tb\ta"};
        static BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
        static void Q(bool pass,string why){assertions++;if(!pass)throw new Exception(layout+" "+why);}
        static void Warn(string why){issues++;findings.Add(layout+" "+why);}
        struct Hit
        {
            public RectTransform Target;public string Label;public bool Drag;
            public float L,R,B,T;
            public Vector2 Mid=>new Vector2((L+R)/2,(B+T)/2);
            public bool Contains(Vector2 q)=>q.x>=L&&q.x<=R&&q.y>=B&&q.y<=T;
        }
        static readonly FieldInfo regions=typeof(TouchCanvas).GetField("controls",flags);
        static readonly FieldInfo root=typeof(TouchCanvas).GetField("root",flags);
        static readonly FieldInfo display=typeof(TouchCanvas).GetField("display",flags);
        static IEnumerable<Transform> Tree(Transform node)
        {if(node.gameObject.activeInHierarchy){yield return node;foreach(var a in node.children)foreach(var b in Tree(a))yield return b;}}
        static List<Hit> Targets(FleetPanel35 panel)
        {
            var list=new List<Hit>();
            foreach(var region in (IEnumerable)regions.GetValue(panel))
            {
                var t=(RectTransform)region.GetType().GetField("Target",flags).GetValue(region);
                if(!t.gameObject.activeInHierarchy)continue;var a=RectTransformUtility.ScreenPoint(t,new Vector2(0,0));var b=RectTransformUtility.ScreenPoint(t,new Vector2(t.sizeDelta.x,-t.sizeDelta.y));
                var label=Tree(t).Skip(1).Select(c=>c.GetComponent<Text>()).FirstOrDefault(c=>c!=null);
                list.Add(new Hit{Target=t,L=a.x,T=a.y,R=b.x,B=b.y,Label=label==null?"(no label)":label.text,Drag=region.GetType().GetField("Drag",flags).GetValue(region)!=null});
            }
            return list;
        }
        static bool Seen(FleetPanel35 p,string caption)=>Tree((Transform)root.GetValue(p)).Select(t=>t.GetComponent<Text>()).Any(t=>t!=null&&t.text.Contains(caption));
        static void ScreenProof(FleetHost35 h,string page)
        {
            var p=h.CanvasProof;var r=Screen.safeArea;var hits=Targets(p);float cscale=Math.Min(r.height/720,r.width/1180);
            for(int i=0;i<hits.Count;i++)
            {
                var a=hits[i];rects++;minimum=Math.Min(minimum,Math.Min(a.R-a.L,a.T-a.B));
                actionRows.Add(string.Join("\t",layout,page,a.Label.Replace("\t"," "),a.Drag,((a.L-r.xMin)/cscale).ToString("F3"),((r.yMax-a.T)/cscale).ToString("F3"),((a.R-a.L)/cscale).ToString("F3"),((a.T-a.B)/cscale).ToString("F3")));
                if(a.L<r.xMin-.05||a.R>r.xMax+.05||a.B<r.yMin-.05||a.T>r.yMax+.05)Warn(page+" clipped action "+a.Label);
                if(a.R-a.L<44-.01||a.T-a.B<44-.01)Warn(page+" smaller than 44 physical px "+a.Label+" "+(a.R-a.L)+"x"+(a.T-a.B));
                for(int j=i+1;j<hits.Count;j++){var b=hits[j];if(Math.Min(a.R,b.R)-Math.Max(a.L,b.L)>.05&&Math.Min(a.T,b.T)-Math.Max(a.B,b.B)>.05)Warn(page+" overlap action "+a.Label+" & "+b.Label);}
                Q(hits.Count(b=>b.Contains(a.Mid))==1,"unique action centre "+a.Label);
            }
            // Label positions exported in design units for actual-font extent estimates.
            float scale=Math.Min(r.height/720,r.width/1180);
            foreach(var t in Tree((Transform)root.GetValue(p)))
            {
                var txt=t.GetComponent<Text>();var im=t.GetComponent<Image>();
                if(im==null&&txt==null)continue;var tr=(RectTransform)t;var a=RectTransformUtility.ScreenPoint(tr,new Vector2());
                string font=txt==null?"":ReferenceEquals(txt.font,display.GetValue(p))?"Russo":"PTS";
                var color=txt==null?im.color:txt.color;
                graphicsRows.Add(string.Join("\t",layout,page,txt==null?"image":"label",txt==null?"":(txt.text??"").Replace("\n"," / ").Replace("\t"," "),((a.x-r.xMin)/scale).ToString("F3"),((r.yMax-a.y)/scale).ToString("F3"),(tr.sizeDelta.x*(im!=null?t.localScale.x:1)).ToString("F3"),tr.sizeDelta.y.ToString("F3"),txt==null?0:txt.fontSize,txt==null?"":txt.alignment.ToString(),font,color.r,color.g,color.b,color.a));
                if(txt==null||string.IsNullOrEmpty(txt.text))continue;
                labels.Add(string.Join("\t",layout,page,txt.text.Replace("\n"," / ").Replace("\t"," "),((a.x-r.xMin)/scale).ToString("F3"),((r.yMax-a.y)/scale).ToString("F3"),tr.sizeDelta.x.ToString("F3"),tr.sizeDelta.y.ToString("F3"),txt.fontSize,txt.alignment,ReferenceEquals(txt.font,display.GetValue(p))?"Russo":"PTS"));
            }
        }
        static Touch Event(int id,Vector2 p,TouchPhase phase)=>new Touch{fingerId=id,position=p,phase=phase};
        static void Frame(FleetPanel35 p,params Touch[] t){Time.unscaledTime=frames*.02f;Time.realtimeSinceStartupAsDouble=frames*.02;Input.Frame=t;p.ReadInput();frames++;}
        static Hit Find(FleetPanel35 p,string prefix,int ordinal=0)
        {var r=Targets(p).Where(a=>a.Label.StartsWith(prefix,StringComparison.Ordinal)).ToArray();Q(r.Length>ordinal,prefix+" action missing");return r[ordinal];}
        static void Tap(FleetPanel35 p,string prefix,int ordinal=0)
        {var r=Find(p,prefix,ordinal);Q(!r.Drag,"attempted tap on slider "+prefix);var q=r.Mid;Frame(p,Event(91,q,TouchPhase.Began));Frame(p,Event(91,q,TouchPhase.Ended));taps++;}
        static string proofOut;
        static float Scale=>Math.Min(Screen.safeArea.height/720,Screen.safeArea.width/1180);
        static void At(FleetPanel35 p,Vector2 q,double hold=0,bool cancel=false){
            Frame(p,Event(23,q,TouchPhase.Began));if(hold>0){frames+=(int)(hold*50);Frame(p,Event(23,q,TouchPhase.Stationary));}
            Frame(p,Event(23,q,cancel?TouchPhase.Canceled:TouchPhase.Ended));taps++;}
        static Vector2 Target(FleetHost35 h,CabControl wanted){
            foreach(float p in new[]{0f,5f,-7f,12f,-14f,20f,-20f})foreach(float y in new[]{-5f,7f,-17f,-29f,20f,-43f,36f}){
                h.ExactLookProof(y,p);var cab=h.CabProof;
                for(int i=0;i<cab.DeskCount;i++)if(cab.ProjectDeskTarget(i,h.CameraProof,Scale,out var k,out var m)&&k==wanted){
                    var q=new Vector2(m.X,m.Y);if((bool)typeof(TouchCanvas).GetMethod("GuideWorldUncovered30",flags).Invoke(h.CanvasProof,new object[]{q}))return q;
                }}
            throw new Exception(layout+" inaccessible physical "+wanted);
        }
        static void Press(FleetHost35 h,CabControl k,double hold=0,bool cancel=false)=>At(h.CanvasProof,Target(h,k),hold,cancel);
        static void Tick(FleetHost35 h,int n){for(int i=0;i<n;i++)h.FixedProof();h.CanvasProof.Refresh();}
        static void ChangePhysical(FleetHost35 h,CabControl k,float delta){var q=Target(h,k);
            Frame(h.CanvasProof,Event(5,q,TouchPhase.Began));Frame(h.CanvasProof,Event(5,new Vector2(q.x,q.y+145f*Scale*delta),TouchPhase.Ended));drags++;}
        static Vector2 Grip(Hit h,float amount)=>RectTransformUtility.ScreenPoint(h.Target,new Vector2(63,-308+212*amount));
        static void Pair(FleetHost35 h,float power,float brake){
            var p=h.CanvasProof;var a=Find(p,"ТЯГА");var b=Find(p,"ТОРМОЗ");Q(a.Drag&&b.Drag,"original vertical levers");
            foreach(var phase in new[]{TouchPhase.Began,TouchPhase.Moved,TouchPhase.Ended})
                Frame(p,Event(7,Grip(a,power),phase),Event(8,Grip(b,brake),phase));
            drags+=2;Q(Math.Abs(h.Run.Power-power)<.001&&Math.Abs(h.Run.Brake-brake)<.001,"two finger vertical input");
        }
        static void Case(string path,bool complete){
            Application.persistentDataPath=path;Directory.CreateDirectory(path);var cab=new GameObject("cab").AddComponent<DriverCab>();cab.Initialize();
            var eye=new GameObject("eye").AddComponent<Camera>();eye.pixelHeight=Screen.height;var sound=new GameObject("audio").AddComponent<RailAudio>();
            var owner=new NorthLine{cab=cab,eye=eye};var old=owner.Run;float oldBrake=old.Brake,oldPower=old.Power;
            var h=new GameObject("depot").AddComponent<FleetHost35>();h.Bind(owner,new RailRoute(),new RailWorld(),new GameObject("ep20").AddComponent<RollingStock>(),cab,eye,sound);h.OpenHub();
            var ui=h.CanvasProof;Tap(ui,"Новый рейс",1);
            Q(h.CabR4&&h.CarsProof==6&&Math.Abs(h.ConsistLength-186.95)<.01&&h.CameraProof.fieldOfView==60,"passenger entry geometry/camera");
            Tick(h,2);h.NextTargetR4(out float initialRange,out int initialLimit);Q(initialRange==0&&initialLimit==0,"parked station target 0m, not next signal");Q(h.NextSignalR4(out float signalRange)==Aspect.Clear&&Math.Abs(signalRange-(Line.Departure-11))<.001,"actual signal at nose");ScreenProof(h,"Passenger-start");
            bool capture=layout=="2750x1260:89/50/0/40";
            if(capture)DumpCab(h,"ordinary");
            Tap(ui,"Станция");h.PresentProof();ScreenProof(h,"Station-shunt");Tap(ui,"Манёвр II");Q(h.Run.ShuntRequested37,"shunt alongside the stationary six-car EP20");Tap(ui,"К составу");
            Tap(ui,"Пульт");Tap(ui,"Обзор");Q(h.CabR4&&eye.fieldOfView==60,"returned from station to passenger cab");
            Tap(ui,"Пульт");Q(h.FocusR4&&h.CameraProof.fieldOfView==70,"desk view");ScreenProof(h,"Desk-start");if(capture)DumpCab(h,"desk");
            Tap(ui,"Приборы");Q(h.ZoomR4&&eye.fieldOfView==52,"instrument magnifier");Tap(ui,"Весь пульт");
            Tap(ui,"Метки");h.ExactLookProof(-5,0);ui.Refresh();Q(h.GuideR4,"desk targets enabled");Tap(ui,"Метки");
            bool before=owner.Conditions.HeadOff;Press(h,CabControl.Headlamps,0,true);Q(owner.Conditions.HeadOff==before,"cancelled headlight");
            Press(h,CabControl.Headlamps);Q(owner.Conditions.HeadOff!=before,"headlamps");Press(h,CabControl.CabLamp);Q(owner.Conditions.CabOn,"cab lamp");
            Press(h,CabControl.Wipers);Q(owner.WipersActive,"wipers");Press(h,CabControl.Horn);Q(sound.horn==1,"one shot");
            Press(h,CabControl.Horn,.3);Q(sound.begin==1&&sound.end==1,"sustained horn");
            var point=Target(h,CabControl.Horn);Frame(ui,Event(17,point,TouchPhase.Began));frames+=20;Frame(ui,Event(17,point,TouchPhase.Stationary));h.Pause();Frame(ui,Event(17,point,TouchPhase.Ended));
            Q(sound.cancel==1&&h.Page==FleetPage35.Pause,"pause cancels held horn");Tap(ui,"Продолжить");Q(h.FocusR4,"focus restored on unpause");
            Press(h,CabControl.Direction);Q(h.Run.Reverse,"reverse physical");Press(h,CabControl.Direction);Q(!h.Run.Reverse,"forward physical");
            Press(h,CabControl.Emergency);Q(h.Run.Emergency,"emergency active");Press(h,CabControl.Emergency);Q(h.Run.Emergency,"short reset ignored");
            Press(h,CabControl.Emergency,.7);Q(!h.Run.Emergency,"deliberate held reset only once");
            Press(h,CabControl.Pantograph);Tick(h,110);Q(!h.Run.ContactA&&!h.Run.PantographACommand,"collector no feed");
            Press(h,CabControl.DoorOpen);Tick(h,81);Q(h.Run.Doors==FleetDoor35.Open,"physical open");
            Press(h,CabControl.DoorClose);Q(h.Run.Doors==FleetDoor35.Open,"premature close rejected");Tick(h,302);
            Press(h,CabControl.DoorClose);Tick(h,91);Q(h.Run.DoorsLocked&&h.Run.Phase==FleetPhase35.Running,"physical close and depart");
            ChangePhysical(h,CabControl.Brake,-1);ChangePhysical(h,CabControl.Power,.5f);Q(h.Run.Brake==0&&Math.Abs(h.Run.Power-.5)<.01,"actual 3D lever input");
            Tick(h,110);Q(h.Run.EffectiveTraction==0&&h.Run.Speed==0,"power without contact blocked");Press(h,CabControl.Pantograph);Tick(h,110);
            Q(h.Run.ContactA&&h.Run.TractionAvailable&&h.Run.EffectiveTraction>0,"power with contact");
            Tap(ui,"Обзор");Q(!h.FocusR4&&eye.fieldOfView==60,"normal driver view");
            Pair(h,.65f,.25f);Pair(h,0,1);Tap(ui,"Камера");h.PresentProof();Q(!h.CabR4&&h.View==FleetView35.Train,"outside camera");ScreenProof(h,"Passenger-exterior");
            Q(!h.Pointer709(88,new Vector2(12,12),TouchPhase.Began,Scale),"exterior doesn't operate the desk");
            Tap(ui,"Станция");h.PresentProof();Q(h.View==FleetView35.Station,"station view works");ScreenProof(h,"Passenger-station");
            h.Pause();Tap(ui,"В депо");Q(h.Page==FleetPage35.Depot&&h.HasSave(FleetJourney35.Passenger),"real slot");
            Tap(ui,"Продолжить");Q(h.CabR4&&h.CarsProof==6&&h.Run.StopIndex==1&&h.Run.DoorsLocked,"resume active 6 car trip");
            if(complete){
                for(int r=0;r<3;r++){int ticks=0;
                    while(h.Run.Phase==FleetPhase35.Running&&ticks++<40000){var d=h.Run;double remaining=d.DistanceToTarget;
                        double want=Math.Min(Math.Max(0,d.MaxKmh-1.6f)/3.6,Math.Sqrt(2*.32*Math.Max(0,remaining-1.15)));
                        if(remaining<90)want=Math.Min(want,Math.Max(.64,.075*(remaining-1.75)));if(remaining<=2.1)want=0;
                        double err=want-d.Speed;if(want==0||err<-.20){d.SetPower(0);d.SetBrake(want==0?1f:(float)Math.Min(.93,Math.Max(.14,-err*.43)));}
                        else if(err>.16){d.SetBrake(0);d.SetPower((float)Math.Min(1,Math.Max(.09,err*.45)));}else{d.SetPower(0);d.SetBrake(0);}h.FixedProof();}
                    Q(h.Run.Phase==FleetPhase35.Stop||h.Run.Phase==FleetPhase35.Final,"next stop arrived "+h.Run.Phase);ui.Refresh();Tap(ui,"Открыть двери");Tick(h,383);Tap(ui,"Закрыть двери");Tick(h,91);
                }
                Q(h.Run.Complete&&h.Page==FleetPage35.Result,"end of full passenger duty");
            }
            Q(ReferenceEquals(old,owner.Run)&&old.Brake==oldBrake&&old.Power==oldPower,"no drive inputs reached legacy journey");
            h.ToDepot();Tap(ui,"Новый рейс",0);Freight38(h,owner,complete);
        }
        static void DumpCab(FleetHost35 h,string view){
            // Camera-space triangle and text export from the real procedural cab after the real host placed the camera.
            var cam=h.CameraProof;var meshRows=new List<float[]>();var names=new List<string>();
            foreach(var t in Tree(h.CabProof.transform)){
                var filter=t.GetComponent<MeshFilter>();var mr=t.GetComponent<MeshRenderer>();var text=t.GetComponent<Text>();
                if(text!=null&&!string.IsNullOrEmpty(text.text)){
                    var mid=cam.WorldToScreenPoint(t.position);
                    var up=cam.WorldToScreenPoint(t.TransformPoint(new Vector3(0,text.fontSize,0)));var px=Math.Abs(up.y-mid.y);
                    if(mid.z>cam.nearClipPlane)names.Add(string.Join("\t",mid.x,Screen.height-mid.y,mid.z,px,text.color.r,text.color.g,text.color.b,text.text.Replace("\t"," ")));
                }
                if(filter==null||mr==null||!mr.enabled)continue;var m=filter.sharedMesh;if(m==null)continue;
                var verts=m.vertices.Select(v=>cam.transform.InverseTransformPoint(t.TransformPoint(v))).ToArray();
                for(int l=0;l<m.subMeshCount;l++){var mat=mr.sharedMaterials[l];var c=mat.color;bool glow=mat.numbers.ContainsKey("_QA_Glow");var idx=m.GetTriangles(l);for(int i=0;i<idx.Length;i+=3){
                    var a=verts[idx[i]];var b=verts[idx[i+1]];var d=verts[idx[i+2]];
                    meshRows.Add(new[]{a.x,a.y,a.z,b.x,b.y,b.z,d.x,d.y,d.z,c.r,c.g,c.b,glow?1f:0f});
                }}
            }
            using(var f=new BinaryWriter(File.Create(Path.Combine(proofOut,view+".mesh")))){f.Write(meshRows.Count);f.Write(cam.fieldOfView);
                foreach(var row in meshRows)foreach(float v in row)f.Write(v);}
            File.WriteAllLines(Path.Combine(proofOut,view+"-3d-text.tsv"),names);
        }
        public static void Main(string[] args){
            proofOut=args[0];TouchProof33.Main();
            var sizes=new[]{(2750,1260,0,0,0,0),(2750,1260,89,50,0,40),(1920,1080,75,0,0,32),(2340,1080,48,48,0,0),(1600,900,0,0,0,0),(1280,960,0,0,0,0),(1280,1024,0,0,0,0),(1280,800,0,0,0,16),(1180,720,0,0,0,0),(1024,768,0,0,0,0),(800,480,0,0,0,0),(800,480,43,22,12,16)};
            int idx=0;foreach(var (w,h,l,r,t,b) in sizes){layout=$"{w}x{h}:{l}/{r}/{t}/{b}";Screen.width=w;Screen.height=h;Screen.safeArea=new Rect(l,b,w-l-r,h-t-b);
                Case(Path.Combine(args[1],"case"+idx),idx++==0);Console.WriteLine("PASS "+layout);}
            File.WriteAllLines(Path.Combine(args[0],"graphics.tsv"),graphicsRows);File.WriteAllLines(Path.Combine(args[0],"actions.tsv"),actionRows);File.WriteAllLines(Path.Combine(args[0],"labels.tsv"),labels);
            foreach(string issue in findings)Console.WriteLine("ISSUE "+issue);
            Console.WriteLine($"{sizes.Length} layouts, {taps} taps, {drags} drag commands, {frames} input timeline ticks, {rects} bounds, {assertions} assertions; {issues} geometry issues; min target {minimum:F2}px. Actual FleetHost35, TouchCanvas, DriverCab, FleetDrive35 and FleetSave35; engine/scenery/audio boundary doubles. Not native Unity.");
            if(issues!=0)throw new Exception("Found "+issues+" layout issues");
        }
    }
}
