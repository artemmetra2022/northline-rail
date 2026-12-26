using System;
using System.Collections.Generic;
using UnityEngine;
namespace RailSim
{
    internal static class TouchProof33
    {
        static int frames, assertions, actions;
        static void Q(bool ok,string s){assertions++;if(!ok)throw new InvalidOperationException(s);}
        static bool Near(float a,float b)=>Math.Abs(a-b)<.002f;
        sealed class Probe:TouchCanvas
        {
            public NorthLine Game;public DriverCab Cab;public Camera Eye;
            public bool Running {get=>Game.Page==ScreenMode.Running;set=>Game.Page=value?ScreenMode.Running:ScreenMode.Paused;}public int UiTaps,WorldCalls,ClearCalls;public Vector2 LastDrag;public int Drags;
            public RectTransform TapRect,DragRect,BlockRect,Hidden;
            public void Start(NorthLine game,DriverCab cab,Camera eye){Game=game;Cab=cab;Eye=eye;Game.cab=cab;Game.eye=eye;Setup();}
            protected override void Draw(RectTransform page)
            {
                TapRect=Box(page,20,20,180,60,Color.white).rectTransform;
                Button(TapRect,()=>UiTaps++);
                DragRect=Box(page,20,100,100,300,Color.white).rectTransform;
                Drag(DragRect,v=>{Drags++;LastDrag=v;});
                BlockRect=Box(page,Width/2-180,20,360,90,Color.black).rectTransform;
                OpaqueHUD(BlockRect);
                Hidden=Box(page,Width/2-100,Height/2-100,200,200,Color.black).rectTransform;
                Button(Hidden,()=>throw new InvalidOperationException("inactive button captured"));
                OpaqueHUD(Hidden);Hidden.gameObject.SetActive(false);
            }
            protected override void Pan(Vector2 d)=>Game.Look(d);
            protected override bool WorldPointer(int id,Vector2 point,TouchPhase phase,float scale)
            {WorldCalls++;return Game.DirectPointer(id,point,phase,scale);}
            protected override void CancelWorldInputs(){ClearCalls++;if(Game!=null)Game.ClearDeskTouches();}
            public float Scale=>CanvasUnit30();
            public bool Uncovered(Vector2 p)=>GuideWorldUncovered30(p);
            public Vector2 Units(Vector2 p)=>GuideCanvasPoint30(p);
            public void Pause(){Running=false;CancelCaptures();}
            public Vector2 MoveBlock(Vector2 point)
            {
                var old=BlockRect.anchoredPosition;var q=Units(point);
                BlockRect.anchoredPosition=new Vector2(q.x-20,-q.y+20);return old;
            }
        }
        static Touch Event(int id,Vector2 p,TouchPhase phase)=>new Touch{fingerId=id,position=p,phase=phase};
        static void Frame(Probe p,double now,params Touch[] t)
        {Time.realtimeSinceStartupAsDouble=now;Time.unscaledTime=(float)now;Input.Frame=t;p.ReadInput();frames++;}
        static Vector2 P(RectTransform r,float x,float y)=>RectTransformUtility.ScreenPoint(r,new Vector2(x,-y));
        static Vector2 Shift(Vector2 p,float dx,float dy,float scale)=>new Vector2(p.x+dx*scale,p.y+dy*scale);
        static void Reset(Probe p){p.CancelCaptures();p.Game.Run=new Trip(false);p.Game.Run.SetBrake(0);p.Game.Run.SetPower(0);p.Game.Calls.Clear();p.Game.PanSum=new Vector2();p.Running=true;}
        static (Vector2, float, float) Target(Probe p,CabControl wanted)
        {
            foreach(float yaw in new[]{-5f,7f,-17f,-29f,20f,-43f})foreach(float pitch in new[]{27f,34f,20f})
            {
                p.Eye.transform.rotation=Quaternion.Euler(pitch,yaw,0);
                for(int i=0;i<p.Cab.DeskCount;i++)if(p.Cab.ProjectDeskTarget(i,p.Eye,p.Scale,out CabControl k,out var m)&&k==wanted)
                {
                    var q=new Vector2(m.X,m.Y);if(p.Uncovered(q))return(q,yaw,pitch);
                }
            }
            throw new InvalidOperationException("no accessible physical target "+wanted);
        }
        static void Hud(Probe p)
        {
            Reset(p);int calls=p.WorldCalls,taps=p.UiTaps,drags=p.Drags;
            var q=P(p.TapRect,30,30);var uv=p.Units(q);
            Q(Near(uv.x,50)&&Near(uv.y,50),"safe area conversion");
            Q(!p.Uncovered(q),"button not covering world");
            Frame(p,1,Event(1,q,TouchPhase.Began),Event(2,q,TouchPhase.Began));
            Frame(p,1.1,Event(2,q,TouchPhase.Ended));
            Frame(p,1.2,Event(1,q,TouchPhase.Ended));
            Q(p.UiTaps==taps+1&&p.WorldCalls==calls+1,"HUD second finger or owner failure"); // ignored duplicate release may consult world, never activates
            var outside=Shift(q,0,-80,p.Scale);
            Frame(p,2,Event(1,q,TouchPhase.Began));Frame(p,2.1,Event(1,outside,TouchPhase.Ended));
            Q(p.UiTaps==taps+1,"release outside triggered HUD tap");
            var d=P(p.DragRect,20,120);var d2=P(p.DragRect,34,237);
            Frame(p,3,Event(3,d,TouchPhase.Began));
            Q(p.Drags==drags+1&&Near(p.LastDrag.x,20)&&Near(p.LastDrag.y,120),"scaled initial drag");
            Frame(p,3.2,Event(3,d2,TouchPhase.Stationary));Q(p.Drags==drags+1,"stationary drag");
            Frame(p,3.3,Event(3,d2,TouchPhase.Ended));Q(p.Drags==drags+2&&Near(p.LastDrag.x,34)&&Near(p.LastDrag.y,237),"scaled final drag");
            var b=P(p.BlockRect,20,25);calls=p.WorldCalls;
            Frame(p,4,Event(4,b,TouchPhase.Began));Q(p.WorldCalls==calls,"opaque HUD began reached world");
            Frame(p,4.1,Event(4,Shift(b,16,-7,p.Scale),TouchPhase.Moved));
            Q(Near(p.Game.PanSum.x,16)&&Near(p.Game.PanSum.y,-7),"scaled pan under blocker");
            Frame(p,4.2,Event(4,b,TouchPhase.Canceled));
            Q(p.Uncovered(P(p.Hidden,8,8)),"inactive HUD blocked viewed world");
            Frame(p,5,Event(1,q,TouchPhase.Began));p.Pause();Frame(p,5.1,Event(1,q,TouchPhase.Ended));
            Q(p.UiTaps==taps+1,"pause released stale HUD button");
            p.Running=true;
        }
        static void Physical(Probe p)
        {
            var expect=new Dictionary<CabControl,string>{{CabControl.Horn,"horn"},{CabControl.Wipers,"wipe"},{CabControl.Headlamps,"head"},{CabControl.CabLamp,"cab"},{CabControl.Pantograph,"collector"},{CabControl.Direction,"direction"},{CabControl.Emergency,"emergency"},{CabControl.DoorOpen,"open"},{CabControl.DoorClose,"close"}};
            foreach(var pair in expect)
            {
                Reset(p);var(q,_,_2)=Target(p,pair.Key);
                Frame(p,10,Event(1,q,TouchPhase.Began));Frame(p,10.65,Event(1,q,TouchPhase.Stationary));Frame(p,10.7,Event(1,q,TouchPhase.Ended));
                Q(p.Game.Calls.FindAll(c=>c==pair.Value).Count==1,"action missing/duplicate "+pair.Key+" got "+string.Join(",",p.Game.Calls));
                if(pair.Key==CabControl.Horn)Q(p.Game.Calls.Contains("sustain")&&p.Game.Calls.Contains("horn-release"),"held horn start/release");
                if(pair.Key==CabControl.Emergency)Q(p.Game.Run.Emergency && p.Game.Calls.FindAll(c=>c=="emergency-dispatch").Count==1,"held emergency not activated exactly once");
                actions++;
                Reset(p);(q,_,_2)=Target(p,pair.Key);
                Frame(p,11,Event(1,q,TouchPhase.Began));Frame(p,11.1,Event(1,Shift(q,24,-3,p.Scale),TouchPhase.Moved));Frame(p,11.2,Event(1,Shift(q,25,-5,p.Scale),TouchPhase.Ended));
                Q(!p.Game.Calls.Contains(pair.Value),"swipe fired "+pair.Key);
                Q(Near(p.Game.PanSum.x,25)&&Near(p.Game.PanSum.y,-5),"swipe pan "+pair.Key);
                Reset(p);(q,_,_2)=Target(p,pair.Key);
                Frame(p,12,Event(1,q,TouchPhase.Began),Event(2,q,TouchPhase.Began));
                Frame(p,12.7,Event(2,q,TouchPhase.Ended),Event(1,q,TouchPhase.Ended));
                Q(p.Game.Calls.FindAll(c=>c==pair.Value).Count==1,"same-key multi-touch duplicate "+pair.Key);
                Reset(p);(q,_,_2)=Target(p,pair.Key);
                Frame(p,13,Event(1,q,TouchPhase.Began));p.Pause();Frame(p,13.7,Event(1,q,TouchPhase.Ended));
                Q(!p.Game.Calls.Contains(pair.Value),"paused stale key "+pair.Key);
            }
            foreach(var k in new[]{CabControl.Power,CabControl.Brake})
            {
                Reset(p);var(q,_,_2)=Target(p,k);
                Frame(p,14,Event(1,q,TouchPhase.Began));Frame(p,14.1,Event(1,Shift(q,0,72.5f,p.Scale),TouchPhase.Ended));
                Q(Near(k==CabControl.Power?p.Game.Run.Power:p.Game.Run.Brake,.5f),"physical lever scaled drag "+k);actions++;
            }
            Reset(p);var (e,_,_2e)=Target(p,CabControl.Emergency);
            Frame(p,15,Event(1,e,TouchPhase.Began));Frame(p,15.2,Event(1,e,TouchPhase.Ended));Q(p.Game.Run.Emergency,"short emergency failed to activate");
            Frame(p,16,Event(1,e,TouchPhase.Began));Frame(p,16.2,Event(1,e,TouchPhase.Ended));Q(p.Game.Run.Emergency,"short reset activated");
            Frame(p,17,Event(1,e,TouchPhase.Began));Frame(p,17.7,Event(1,e,TouchPhase.Stationary));Q(!p.Game.Run.Emergency,"held emergency did not reset");
            Frame(p,17.8,Event(1,e,TouchPhase.Ended));Q(!p.Game.Run.Emergency,"release repeated reset");
            Reset(p);var(h,_,_2h)=Target(p,CabControl.Horn);
            p.Game.IsCab=false;Frame(p,17,Event(1,h,TouchPhase.Began));Frame(p,17.05,Event(1,h,TouchPhase.Ended));
            Q(p.Game.Calls.Count==0,"external camera accepted cab key");
            p.Game.IsCab=true;p.Game.CabFocus=false;Frame(p,17.1,Event(1,h,TouchPhase.Began));Frame(p,17.15,Event(1,h,TouchPhase.Ended));
            Q(p.Game.Calls.Count==1&&p.Game.Calls[0]=="horn","ordinary cab gate refused a physical control");
            p.Game.CabFocus=true;Frame(p,17.2,Event(1,h,TouchPhase.Began));Frame(p,17.25,Event(1,h,TouchPhase.Ended));
            Q(p.Game.Calls.Count==2,"focused desk gate refused physical key");
            p.Game.CabFocus=false;Reset(p);(h,_,_2h)=Target(p,CabControl.Horn);

            Frame(p,18,Event(1,h,TouchPhase.Began));Frame(p,18.1,Event(1,h,TouchPhase.Ended));
            Frame(p,18.2,Event(1,h,TouchPhase.Began));Frame(p,18.3,Event(1,h,TouchPhase.Ended));
            Q(p.Game.Calls.Count==2&&p.Game.Calls[0]=="horn"&&p.Game.Calls[1]=="horn","double tap horn must be two attacks");
            Reset(p);(h,_,_2h)=Target(p,CabControl.Horn);
            Frame(p,19,Event(1,h,TouchPhase.Began));Frame(p,19.2,Event(1,h,TouchPhase.Stationary));
            Q(p.Game.Calls.Contains("sustain"),"stationary hold missed");
            Frame(p,19.3,Event(1,h,TouchPhase.Stationary));Q(p.Game.Calls.FindAll(c=>c=="horn").Count==1,"hold repeated attack");
            p.Pause();Frame(p,19.4,Event(1,h,TouchPhase.Ended));
            Q(p.Game.Calls.FindAll(c=>c=="horn-cancel").Count==1&&!p.Game.Calls.Contains("horn-release"),"pause did not cancel sustain");
            Reset(p);(h,_,_2h)=Target(p,CabControl.Horn);
            Frame(p,20,Event(1,h,TouchPhase.Began));Frame(p,20.2,Event(1,h,TouchPhase.Stationary));
            Frame(p,20.3,Event(1,Shift(h,25,-5,p.Scale),TouchPhase.Moved));Frame(p,20.4,Event(1,Shift(h,25,-5,p.Scale),TouchPhase.Ended));
            Q(p.Game.Calls.FindAll(c=>c=="horn-cancel").Count==1&&!p.Game.Calls.Contains("horn-release"),"swipe did not cancel sustain");
            Reset(p);(h,_,_2h)=Target(p,CabControl.Horn);
            var prior=p.MoveBlock(h);Q(!p.Uncovered(h),"block not over projected horn");
            Frame(p,21,Event(1,h,TouchPhase.Began));Frame(p,21.1,Event(1,h,TouchPhase.Ended));
            Q(p.Game.Calls.Count==0,"opaque HUD allowed world horn");
            p.BlockRect.anchoredPosition=prior;
            Reset(p);(h,_,_2h)=Target(p,CabControl.Horn);
            Input.Frame=Array.Empty<Touch>();Input.mousePosition=h;Time.realtimeSinceStartupAsDouble=22;Input.MouseDown=true;p.ReadInput();frames++;
            Input.MouseDown=false;Input.MouseUp=true;Time.realtimeSinceStartupAsDouble=22.1;p.ReadInput();frames++;Input.MouseUp=false;
            Q(p.Game.Calls.Count==1&&p.Game.Calls[0]=="horn","mouse tap not forwarded");
            // Independent HUD and physical ownership across simultaneous fingers.
            Reset(p);(h,_,_2h)=Target(p,CabControl.Horn);
            var button=P(p.TapRect,30,30);int originalTaps=p.UiTaps;
            Frame(p,23,Event(1,h,TouchPhase.Began),Event(2,button,TouchPhase.Began));
            Frame(p,23.1,Event(2,button,TouchPhase.Ended),Event(1,h,TouchPhase.Ended));
            Q(p.UiTaps==originalTaps+1&&p.Game.Calls.Count==1&&p.Game.Calls[0]=="horn","independent HUD and physical finger ownership");
            // Native canceled event and safe-area change mid-contact.
            Reset(p);(h,_,_2h)=Target(p,CabControl.Horn);
            Frame(p,24,Event(1,h,TouchPhase.Began));Frame(p,24.2,Event(1,h,TouchPhase.Stationary));Frame(p,24.3,Event(1,h,TouchPhase.Canceled));
            Q(p.Game.Calls.FindAll(c=>c=="horn-cancel").Count==1,"native cancel stuck horn");
            Reset(p);(h,_,_2h)=Target(p,CabControl.Horn);
            Frame(p,25,Event(1,h,TouchPhase.Began));Frame(p,25.2,Event(1,h,TouchPhase.Stationary));
            var safe=Screen.safeArea;Screen.safeArea=new Rect(safe.x+1,safe.y,safe.width-1,safe.height);
            int clear=p.ClearCalls;Frame(p,25.3,Event(1,h,TouchPhase.Ended));
            Q(p.ClearCalls==clear+1&&p.Game.Calls.FindAll(c=>c=="horn-cancel").Count==1,"safe area rebuild failed to cancel active capture");
            Screen.safeArea=safe;Frame(p,25.4);
        }
        public static void Main()
        {
            var sizes=new[]{(2750,1260,0,0,0,0),(2750,1260,89,50,0,40),(1920,1080,75,0,0,32),(2340,1080,48,48,0,0),
                (1600,900,0,0,0,0),(1280,960,0,0,0,0),(1280,1024,0,0,0,0),(1280,800,0,0,0,16),(1180,720,0,0,0,0)};
            var cab=new GameObject("cab").AddComponent<DriverCab>();cab.Initialize();
            var eye=new GameObject("eye").AddComponent<Camera>();eye.nearClipPlane=.052f;eye.fieldOfView=70;
            eye.transform.position=new Vector3(-.02f,.10f,-.20f);
            var p=new GameObject("probe").AddComponent<Probe>();p.Start(new NorthLine(),cab,eye);
            foreach(var(w,h,l,r,t,b) in sizes)
            {
                Screen.width=w;Screen.height=h;Screen.safeArea=new Rect(l,b,w-l-r,h-t-b);eye.pixelHeight=h;
                Frame(p,0);Hud(p);Physical(p);
                Console.WriteLine($"PASS {w}x{h} safe {l}/{r}/{t}/{b} scale={p.Scale:F3}: 11 projected physical actions + HUD");
            }
            Console.WriteLine($"PASS {sizes.Length} layouts; {actions} physical action paths; {frames} engine input frames; {assertions} assertions. Real TouchCanvas.ReadInput, NorthLine.DirectPointer gate, DriverCab, CabGestures, Trip, projected targets; synthetic overlay and instrumented NorthLine boundary; no Unity native rendering/touch claim.");
        }
    }
}
