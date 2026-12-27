using UnityEngine;
namespace RailSim {
    // Cinematic modes have no authority over a train. Persistent slots keep legacy indices 0..4 unchanged.
    internal enum Lens39 { Platform,Trackside,Side,Roof,Passenger,Free,Locomotive,Collector }
    internal sealed class RailCamera39 {
        int last=-1,platform=-1;
        float anchor,freeS,freeX,freeY,orbit,zoom;
        static readonly string[] Names={"Платформа","У путей","Сбоку","С крыши","Салон","Свободная","Локомотив","Контакт"};
        internal static string Name(Lens39 m)=>Names[(int)m];
        internal static int Nearest(float s,bool halt,bool cape){
            int best=0;void Maybe(int n){if(Mathf.Abs(s-n)<Mathf.Abs(s-best))best=n;}
            if(halt)Maybe(ServicePlan.Halt);Maybe(Line.Terminus);if(cape)Maybe(CapePlan.End);return best;
        }
        internal static bool Available(Lens39 m,bool passenger,float s,bool halt,bool cape)=>
            (m!=Lens39.Passenger||passenger)&&(m!=Lens39.Platform||Mathf.Abs(s-Nearest(s,halt,cape))<=240);
        internal void Reset(){last=-1;}
        internal static float MenuX(float t)=>-10+.6f*Mathf.Sin(t*.225f); // 25% faster; unchanged path and amplitude.
        internal float StreamChain(float train,Lens39 m)=>last!=(int)m?train:m==Lens39.Free?freeS:m==Lens39.Platform||m==Lens39.Trackside?anchor:train;
        internal void Pair(Lens39 m,Vector2 pan,float spread,float yaw,float pitch){
            if(last!=(int)m)return;
            if(m==Lens39.Free){
                // Local track coordinates keep world-space position fixed as train moves; pan traverses, pinch dollies.
                float h=(-33+yaw)*Mathf.Deg2Rad,p=(11+pitch)*Mathf.Deg2Rad;
                freeX+=Mathf.Cos(h)*pan.x*.065f+Mathf.Sin(h)*spread*.15f*Mathf.Cos(p);
                freeS-=Mathf.Sin(h)*pan.x*.065f-Mathf.Cos(h)*spread*.15f*Mathf.Cos(p);
                freeY+=pan.y*.05f-Mathf.Sin(p)*spread*.15f;
            }else if(m==Lens39.Locomotive||m==Lens39.Side)orbit=Mathf.Clamp(orbit*Mathf.Exp(-spread*.008f),8,85);
            else zoom=Mathf.Clamp(zoom-spread*.09f,32,82);
        }
        internal void FreeKeyboard(Lens39 m,float yaw,float pitch,float dt){
            if(last!=(int)m)return;
            float scroll=Input.mouseScrollDelta.y; if(scroll!=0)Pair(m,Vector2.zero,scroll*8,yaw,pitch);
            if(m!=Lens39.Free||dt<=0)return;float k=dt*(Input.GetKey(KeyCode.LeftShift)?65:24);
            Pair(m,new Vector2(((Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.LeftArrow)?1:0))*k/.065f,
                ((Input.GetKey(KeyCode.PageUp)?1:0)-(Input.GetKey(KeyCode.PageDown)?1:0))*k/.05f),
                ((Input.GetKey(KeyCode.UpArrow)?1:0)-(Input.GetKey(KeyCode.DownArrow)?1:0))*k/.15f,yaw,pitch);
        }
        internal void Place(Lens39 mode,Camera eye,RailRoute rail,float s,bool backward,float end,bool halt,bool cape,
            float locoLen, Transform coach,bool doubleDeck,float yaw,float pitch,bool input,
            Transform collector,float shoeZ){
            bool fresh=(int)mode!=last;var p=rail.At(s);float sign=backward?-1:1;
            if(fresh){last=(int)mode;orbit=mode==Lens39.Side?34:Mathf.Max(26,locoLen*.96f);zoom=55;
                anchor=s+sign*48;platform=Nearest(s,halt,cape);freeS=s-14;freeX=9;freeY=6;}
            if(input)FreeKeyboard(mode,yaw,pitch,Mathf.Min(.08f,Time.unscaledDeltaTime));
            Vector3 P(TrackPose frame,float x,float y,float z)=>frame.Position+frame.Rotation*new Vector3(x,y,z);
            Vector3 target=P(p,0,2.4f,0),point;Quaternion rot;
            switch(mode){
                case Lens39.Free:
                    freeS=Mathf.Clamp(freeS,-300,end+220); freeX=Mathf.Clamp(freeX,-60,60);freeY=Mathf.Clamp(freeY,1.3f,96);
                    var f=rail.At(freeS);point=P(f,freeX,0,0);
                    point.y=Mathf.Max(f.Position.y,Countryside.Surface(rail,freeX,freeS).y)+freeY;
                    rot=f.Rotation*Quaternion.Euler(11+pitch,yaw-33,0); // Free axes must use same heading as camera.
                    break;
                case Lens39.Platform:
                    anchor=platform-20;var st=rail.At(anchor);
                    point=P(st,4.0f,2.67f,0);rot=Quaternion.LookRotation(target-point,Vector3.up)*Quaternion.Euler(pitch,yaw,0);break;
                case Lens39.Trackside:
                    if(sign*(s-anchor)>35||Mathf.Abs(s-anchor)>180)anchor=s+sign*56;
                    anchor=Mathf.Clamp(anchor,-260,end+130);
                    // Watch from the non-platform side of the main line, beyond parallel traffic.
                    point=Countryside.Surface(rail,-13,anchor)+Vector3.up*2.35f;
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
