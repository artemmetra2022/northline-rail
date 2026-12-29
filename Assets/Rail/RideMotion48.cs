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
        internal static string Name=>labels[Level];
        internal static void Cycle(){
            level=(Level+1)%4;PlayerPrefs.SetInt("CabMotion48",level);PlayerPrefs.Save();
        }
        float lastSpeed,lean,nod;
        int previous=-2;
        static float Impact(float d){
            if(d<0||d>6)return 0;
            return Mathf.Sin(d*2.7f)*Mathf.Exp(-d*.79f);
        }
        internal void Apply(Camera eye,RailRoute route,float s,float speed,bool rear,bool focus,
            bool live,bool network,bool yard,bool passing,bool inside=false)
        {
            if(Level==0)return;
            float dt=Mathf.Min(.08f,Time.deltaTime);
            if(previous<Time.frameCount-1){lastSpeed=speed;lean=nod=0;}
            if(live&&previous!=Time.frameCount&&dt>0){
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
            float gain=(Level==1?.5f:Level==3?1.55f:1f)*(inside?.48f:focus?.27f:1f);
            float motion=gain*Mathf.SmoothStep(0,1,Mathf.Min(1,rate/2));
            if(motion==0)return;
            float rough=Mathf.Min(1,rate/23);
            float joint=Impact(Mathf.Repeat(direction*s,25))+.55f*Impact(Mathf.Repeat(direction*s-2.6f,25));
            float Points(float toe)=>Impact((s-toe)*direction)+1.4f*Impact((s-toe-63)*direction);
            float kick=(passing?Points(MeetPlan.LowJoin)+Points(MeetPlan.HighJoin-63):0)
                +(network?Points(Junction45.Toe):0)+(yard?Points(Junction45.Yard):0);
            float sway=rough*(Mathf.Sin(.315f*s)+.39f*Mathf.Sin(.83f*s)+.59f*kick);
            float bounce=rough*(.45f*Mathf.Sin(.68f*s)+.18f*Mathf.Sin(1.71f*s)+.55f*joint+kick);
            var axis=route.At(s).Rotation;
            var t=eye.transform;
            t.position+=axis*new Vector3(.016f*sway-.013f*lean,.014f*bounce,-.016f*nod)*motion;
            // Tilt in train axes even when looking sideways or through the rear cab.
            var basis=rear?axis*Quaternion.Euler(0,180,0):axis;
            float facing=rear?-1:1;
            var tilt=Quaternion.Euler((.12f*bounce-.25f*nod)*motion*facing,0,
                (.34f*sway+.52f*lean)*motion*facing);
            t.rotation=basis*tilt*Quaternion.Inverse(basis)*t.rotation;
        }
    }
}
