using UnityEngine;
namespace RailSim
{
    // Add head movement only after computing the absolute camera pose. The same
    // transform is used for picking switches and projecting the cab overlays.
    internal sealed class RideMotion48
    {
        static readonly string[] labels={"Выключена","Слабая","Обычная","Сильная"};
        static int level=-1;
        static int Level=>level<0?(level=Mathf.Clamp(PlayerPrefs.GetInt("CabMotion48",2),0,3)):level;
        internal const float CabGain78=.90f;
        internal static float Motion76=>Level==0?0:Level==1?.5f:Level==2?1:1.4f;
        internal static float Dial76(FleetDrive35 r,int i)=>r==null||r.Line76==null?0:
            Motion76*Mathf.Sin(58*r.Elapsed+2.1f*i)*(.14f*r.EffectiveTraction+.14f*Mathf.Min(1,r.Kmh/65)+.35f*r.Line76.Impact);
        internal static string Name=>labels[Level];
        internal static void Cycle(){
            level=(Level+1)%4;PlayerPrefs.SetInt("CabMotion48",level);PlayerPrefs.Save();
        }
        // One sample per 20 ms simulation step, then interpolate exactly like
        // the vehicle. Only a rising compressive force at the adjacent coupling
        // can start a pulse. A stationary load settles without periodic motion.
        TrainLine76 sampled79;
        float pressure79,impulse79,prior79,head79;
        bool tail79;
        internal void Rest79(){
            sampled79=null;
            pressure79=impulse79=prior79=head79=0;
        }
        internal void Capture79(FleetDrive35 r){
            var line=r.Line76;
            if(line==null||r.Stopped||r.Yard77!=null&&!r.Yard77.Line){Rest79();return;}
            bool tail=r.Ed&&r.EdRearCab;
            float pressure=line.Compression79(tail);
            if(sampled79!=line||tail!=tail79||!line.AppliedBrake79||r.Acceleration*r.Speed>=0||Level==0){
                Rest79();sampled79=line;tail79=tail;pressure79=pressure;
                return;
            }
            float rise=Mathf.Max(0,pressure-pressure79-.12f);
            pressure79=pressure;
            prior79=head79;
            impulse79=Mathf.Min(1,impulse79*.74f+rise/46f);
            head79+=.42f*(impulse79-head79);
            if(head79<.003f&&impulse79<.003f)head79=impulse79=0;
        }
        internal void Coupling79(Camera eye,RailRoute route,float s,float blend,bool focus,bool yard){
            if(sampled79==null||Level==0)return;
            float push=Mathf.Lerp(prior79,head79,blend)*Motion76*CabGain78*(focus?.14f:1);
            if(push==0)return;
            // Relative to the vehicle, not to the current mouse/look direction.
            if(tail79||yard)push=-push;
            var basis=route.At(s).Rotation;
            var t=eye.transform;
            t.position-=basis*Vector3.forward*(.012f*push);
            t.rotation=basis*Quaternion.Euler(-.084f*push,0,0)*Quaternion.Inverse(basis)*t.rotation;
        }

        // Passenger carriage only. The driver and assistant never receive
        // automatic sway from track joints, acceleration, turns or traction.
        float lastSpeed,lean,nod;
        Vector3 filtered;
        Vector2 angles;
        int previous=-2;
        static float Impact(float d){
            if(d<0||d>6)return 0;
            return Mathf.Sin(d*2.7f)*Mathf.Exp(-d*.79f);
        }
        internal void Apply(Camera eye,RailRoute route,float s,float speed,bool rear,bool focus,
            bool live,bool network,bool yard,bool passing,bool inside=false)
        {
            if(!inside)return;
            if(Level==0){filtered=Vector3.zero;angles=Vector2.zero;return;}
            float dt=Mathf.Min(.08f,Time.deltaTime);
            if(previous<Time.frameCount-1){lastSpeed=speed;lean=nod=0;filtered=Vector3.zero;angles=Vector2.zero;}
            bool step=live&&previous!=Time.frameCount&&dt>0;
            if(step){
                var f=route.At(s+6).Rotation*Vector3.forward;
                var b=route.At(s-6).Rotation*Vector3.forward;
                float lateral=Vector3.Cross(b,f).y*speed*speed/12;
                float accel=Mathf.Clamp((speed-lastSpeed)/dt,-2,2);
                lean=Mathf.Lerp(lean,Mathf.Clamp(lateral,-1.7f,1.7f),1-Mathf.Exp(-dt*4));
                nod=Mathf.Lerp(nod,accel,1-Mathf.Exp(-dt*6));
                lastSpeed=speed;
            }
            previous=Time.frameCount;
            float rate=Mathf.Abs(speed),direction=speed<0?-1:1;
            float gain=(Level==1?.5f:Level==3?1.55f:1f)*.48f;
            float motion=gain*Mathf.SmoothStep(0,1,Mathf.Min(1,rate/2));

            float rough=Mathf.Min(1,rate/23);
            float joint=Impact(Mathf.Repeat(direction*s,25))+.55f*Impact(Mathf.Repeat(direction*s-2.6f,25));
            float Points(float toe)=>Impact((s-toe)*direction)+1.4f*Impact((s-toe-63)*direction);
            float kick=(passing?Points(MeetPlan.LowJoin)+Points(MeetPlan.HighJoin-63):0)
                +(network?Points(Junction45.Toe):0)+(yard?Points(Junction45.Yard):0);
            float sway=rough*(Mathf.Sin(.315f*s)+.39f*Mathf.Sin(.83f*s)+.59f*kick);
            float bounce=rough*(.45f*Mathf.Sin(.68f*s)+.18f*Mathf.Sin(1.71f*s)+.55f*joint+kick);
            var axis=route.At(s).Rotation;
            var t=eye.transform;
            // Smooth offsets in carriage space so camera input remains immediate.
            if(step){
                float alpha=1-Mathf.Exp(-dt*7f);
                var offset=new Vector3(.016f*sway-.013f*lean,.014f*bounce,-.016f*nod)*motion;
                var rotation=new Vector2(.12f*bounce-.25f*nod,.34f*sway+.52f*lean)*motion;
                filtered=Vector3.Lerp(filtered,offset,alpha);
                angles=Vector2.Lerp(angles,rotation,alpha);
            }
            t.position+=axis*filtered;
            // Tilt in train axes even when looking sideways or through the rear cab.
            var basis=rear?axis*Quaternion.Euler(0,180,0):axis;
            float facing=rear?-1:1;
            var tilt=Quaternion.Euler(angles.x*facing,0,angles.y*facing);
            t.rotation=basis*tilt*Quaternion.Inverse(basis)*t.rotation;
        }
    }
}
