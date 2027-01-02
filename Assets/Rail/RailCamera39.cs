using UnityEngine;
namespace RailSim {
    // Cinematic modes have no authority over a train. Persistent slots keep legacy indices 0..4 unchanged.
    internal enum Lens39 { Platform,Trackside,Side,Roof,Passenger,Free,Locomotive,Collector }
    internal sealed class RailCamera39 {
        int last=-1,platform=-1;
        float anchor,freeS,orbit,zoom;
        Vector3 flightPoint,gesture;
        float heading;
        int speedMode=1,flightFrame=-1;
        internal Vector2 Stick;
        internal float Climb,Drop;
        internal float Height {get;private set;}
        internal float FlightSpeed=>speedMode==0?6:speedMode==1?28:100;
        internal void CycleSpeed(){speedMode=(speedMode+1)%3;}
        internal void StopFlightInput(){Stick=Vector2.zero;Climb=Drop=0;gesture=Vector3.zero;}
        internal bool Minimal;
        bool waitForKeys;
        internal bool DrivingKeysReady(){
            if(!waitForKeys)return true;
            waitForKeys=Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.D);
            return !waitForKeys;
        }
        internal float Fov=>zoom;
        internal void ChangeLens(){zoom=zoom<40?55:zoom<70?80:30;}
        internal void Recenter(){last=-1;dragging=false;StopFlightInput();}
        Vector3 mouse;
        bool dragging;
        internal void MouseLook(ref float yaw,ref float pitch){
            waitForKeys=true;
            bool held=Input.GetMouseButton(1);
            if(held&&dragging){
                Vector3 d=Input.mousePosition-mouse;
                yaw=Mathf.DeltaAngle(0,yaw-ViewSettings39.X(d.x)*.16f);
                pitch=Mathf.Clamp(pitch+ViewSettings39.Y(d.y)*.16f,-89,89);
            }
            mouse=Input.mousePosition;dragging=held;
        }
        void Fly(RailRoute rail,float end,Quaternion aim,bool input){
            if(input&&flightFrame!=Time.frameCount){
                flightFrame=Time.frameCount;
                float Axis(KeyCode positive,KeyCode negative)=>(Input.GetKey(positive)?1:0)-(Input.GetKey(negative)?1:0);
                var stick=ViewSettings39.Axes(Stick);
                var axes=new Vector3(stick.x+Axis(KeyCode.D,KeyCode.A)+Axis(KeyCode.RightArrow,KeyCode.LeftArrow),
                    Climb-Drop+Axis(KeyCode.E,KeyCode.Q)+Axis(KeyCode.PageUp,KeyCode.PageDown),
                    stick.y+Axis(KeyCode.W,KeyCode.S)+Axis(KeyCode.UpArrow,KeyCode.DownArrow));
                float rate=Input.GetKey(KeyCode.LeftShift)?140:Input.GetKey(KeyCode.LeftControl)?3:FlightSpeed;
                Vector3 motion=Vector3.ClampMagnitude(axes,1)*rate*Mathf.Min(.08f,Time.unscaledDeltaTime)+gesture;
                gesture=Vector3.zero;
                flightPoint+=aim*new Vector3(motion.x,0,motion.z)+Vector3.up*motion.y;
            }
            // Only project onto the route to stream scenery and find the map boundary.
            // Travel and heading stay in world space, including through bends.
            for(int i=0;i<5;i++){
                var near=rail.At(freeS);
                Vector3 dir=near.Rotation*Vector3.forward;dir.y=0;
                float ds=Vector3.Dot(flightPoint-near.Position,dir.normalized);
                if(Mathf.Abs(ds)<.002f)break;
                freeS=Mathf.Clamp(freeS+ds,-300,end+220);
            }
            var frame=rail.At(freeS);
            Vector3 right=frame.Rotation*Vector3.right;
            Vector3 forward=Vector3.Cross(right,Vector3.up);
            var offset=flightPoint-frame.Position;
            float x=Vector3.Dot(offset,right),side=Mathf.Clamp(x,-300,300);
            flightPoint+=right*(side-x);
            float beyond=Vector3.Dot(offset,forward);
            if((freeS<=-300&&beyond<0)||(freeS>=end+220&&beyond>0))flightPoint-=forward*beyond;
            if(rail.Branch45&&Tunnel49.Inside(freeS)&&flightPoint.y<frame.Position.y+9){
                float confined=Mathf.Clamp(side,-3.78f,3.78f);
                flightPoint+=right*(confined-side);
                float ceiling=Tunnel49.Spring+Mathf.Sqrt(Tunnel49.R*Tunnel49.R-confined*confined);
                flightPoint.y=frame.Position.y+Mathf.Clamp(flightPoint.y-frame.Position.y,.58f,ceiling-.42f);
                Height=flightPoint.y-frame.Position.y;return;
            }
            float floor=Mathf.Max(frame.Position.y-1.6f,Countryside.Surface(rail,side,freeS).y);
            if(Mathf.Abs(side)<2)floor=Mathf.Max(floor,frame.Position.y);
            flightPoint.y=Mathf.Clamp(flightPoint.y,floor+.45f,frame.Position.y+350);
            Height=flightPoint.y-floor;
        }
        static readonly string[] Names={"Платформа","У путей","Сбоку","С крыши","Салон","Свободная","Локомотив","Контакт"};
        internal static string Name(Lens39 m)=>Names[(int)m];
        internal static int Nearest(float s,bool halt,bool cape,float end=0){
            int best=0;void Maybe(int n){if(Mathf.Abs(s-n)<Mathf.Abs(s-best))best=n;}
            if(halt)Maybe(ServicePlan.Halt);Maybe(Line.Terminus);if(cape)Maybe(CapePlan.End);if(end>=Junction45.Olkhovo){Maybe(Junction45.Kamenka);Maybe(Junction45.Olkhovo);}if(end>CapePlan.End)Maybe((int)end);return best;
        }
        internal static bool Available(Lens39 m,bool passenger,float s,bool halt,bool cape,float end=0)=>
            (m!=Lens39.Passenger||passenger)&&(m!=Lens39.Platform||Mathf.Abs(s-Nearest(s,halt,cape,end))<=240);
        internal void Reset(){last=-1;dragging=false;Minimal=false;StopFlightInput();}
        internal static float MenuX(float t)=>-10+.6f*Mathf.Sin(t*.225f); // 25% faster; unchanged path and amplitude.
        internal float StreamChain(float train,Lens39 m)=>last!=(int)m?train:m==Lens39.Free?freeS:m==Lens39.Platform||m==Lens39.Trackside?anchor:train;
        internal void Pair(Lens39 m,Vector2 pan,float spread,float yaw,float pitch){
            if(last!=(int)m)return;
            if(m==Lens39.Free){
                pan=ViewSettings39.Axes(pan);
                gesture+=new Vector3(pan.x*.055f,pan.y*.055f,spread*.14f);
            }else if(m==Lens39.Locomotive||m==Lens39.Side)orbit=Mathf.Clamp(orbit*Mathf.Exp(-spread*.008f),8,85);
            else zoom=Mathf.Clamp(zoom-spread*.09f,32,82);
        }
        internal void FreeKeyboard(Lens39 m,float yaw,float pitch,float dt){
            if(last!=(int)m||m==Lens39.Free&&flightFrame==Time.frameCount)return;
            float scroll=Input.mouseScrollDelta.y; if(m==Lens39.Free)zoom=Mathf.Clamp(zoom-scroll*35,22,90);
            else if(scroll!=0)Pair(m,Vector2.zero,scroll*8,yaw,pitch);
            if(m==Lens39.Free&&Input.GetKeyDown(KeyCode.Tab))CycleSpeed();
        }
        internal void Place(Lens39 mode,Camera eye,RailRoute rail,float s,bool backward,float end,bool halt,bool cape,
            float locoLen, Transform coach,bool doubleDeck,float yaw,float pitch,bool input,
            Transform collector,float shoeZ,int customDeck79=-1){
            bool fresh=(int)mode!=last;var p=rail.At(s);float sign=backward?-1:1;
            if(fresh){last=(int)mode;orbit=mode==Lens39.Side?34:Mathf.Max(26,locoLen*.96f);zoom=55;
                anchor=s+sign*48;platform=customDeck79>=0?customDeck79:Nearest(s,halt,cape,end);if(mode==Lens39.Free){
                    freeS=s;
                    flightPoint=collector.position+collector.rotation*new Vector3(10,8,-16*sign);
                    heading=Quaternion.LookRotation(collector.position-flightPoint).eulerAngles.y;
                }}
            if(input)FreeKeyboard(mode,yaw,pitch,Mathf.Min(.08f,Time.unscaledDeltaTime));
            Vector3 P(TrackPose frame,float x,float y,float z)=>frame.Position+frame.Rotation*new Vector3(x,y,z);
            Vector3 target=P(p,0,2.4f,0),point;Quaternion rot;
            switch(mode){
                case Lens39.Free:
                    rot=Quaternion.Euler(pitch,heading+yaw,0);
                    Fly(rail,end,rot,input);
                    point=flightPoint;
                    break;
                case Lens39.Platform:
                    anchor=platform-20;var st=rail.At(anchor);
                    point=P(st,rail.Yard45&&platform==Junction45.Grove?-4:4,2.67f,0);rot=Quaternion.LookRotation(target-point,Vector3.up)*Quaternion.Euler(pitch,yaw,0);break;
                case Lens39.Trackside:
                    if(sign*(s-anchor)>35||Mathf.Abs(s-anchor)>180)anchor=s+sign*56;
                    anchor=Mathf.Clamp(anchor,-260,end+130);
                    // Watch from the non-platform side of the main line, beyond parallel traffic.
                    point=customDeck79>=0||anchor>5450?P(rail.At(anchor),-13,2.1f,0):Countryside.Surface(rail,-13,anchor)+Vector3.up*2.35f;
                    rot=Quaternion.LookRotation(target-point,Vector3.up)*Quaternion.Euler(pitch,yaw,0);break;
                case Lens39.Collector:
                    // Frame the entire head and its travel, without following the
                    // wire's side-to-side stagger or jumping when contact is lost.
                    target=collector.TransformPoint(new Vector3(0,5.63f,shoeZ));
                    var orbitAngle=collector.rotation*Quaternion.Euler(-Mathf.Clamp(14+pitch,4,50),144+yaw,0);
                    point=target+orbitAngle*Vector3.forward*3.65f;
                    rot=Quaternion.LookRotation(target-point,collector.up);break;
                case Lens39.Roof:
                    point=P(p,.0f,locoLen>32?5.60f:5.07f,sign*(locoLen*.5f-3));
                    rot=p.Rotation*Quaternion.Euler(6+pitch,(backward?180:0)+yaw,0);break;
                case Lens39.Passenger:
                    var localEye=doubleDeck?new Vector3(.80f,4.14f,2.60f):new Vector3(.83f,2.54f,1.72f);point=coach.TransformPoint(localEye);
                    rot=coach.rotation*Quaternion.Euler(3+pitch,72+yaw,0);break;
                default: // Side tracking looks back down the consist; loco orbit targets just the engine.
                    bool side=mode==Lens39.Side;
                    var foc=side?rail.At(s-locoLen*.5f-17):p;
                    target=P(foc,0,side?2.45f:2.9f,0);
                    float az=(side?92:33)+yaw,el=Mathf.Clamp((side?5:12)+pitch,2,70);
                    point=target+foc.Rotation*Quaternion.Euler(-el,az,0)*Vector3.forward*orbit;
                    rot=Quaternion.LookRotation(target-point,Vector3.up);break;
            }
            eye.nearClipPlane=mode==Lens39.Passenger?.045f:.12f;
            eye.fieldOfView=mode==Lens39.Passenger?Mathf.Clamp(zoom+12,42,90):zoom;
            eye.transform.SetPositionAndRotation(point,rot);
        }
    }
}
