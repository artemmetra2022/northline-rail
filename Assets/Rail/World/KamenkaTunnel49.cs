using UnityEngine;
using static RailSim.SceneryMesh;

namespace RailSim
{
    internal static class Tunnel49
    {
        internal const int Start=Junction45.TunnelStart,End=Junction45.TunnelEnd;
        internal const float R=4.5f,Spring=4.05f;
        internal const int DepotIn=-480,DepotOut=DepotIn+100;
        internal static bool Inside(float s)=>s>=Start&&s<=End;
        internal static bool Clear(float s,float x,float margin){
            if(s<Start-75||s>End+75||x<=0)return true;
            float a=Junction45.Heading(s),side=(x-Junction45.East(s))*Mathf.Cos(a);
            float along=s+side*Mathf.Tan(a);
            return along<Start-14-margin||along>End+14+margin||Mathf.Abs(side)>13+margin;
        }
        // Match the shelter volume to both portal planes, not to the location
        // of the locomotive. A rear coach can still be outside in the rain.
        internal static void Shelter(RailRoute line,bool depot=false){
            if(line==null){Shader.SetGlobalVector("_NLTube49",Vector4.zero);return;}
            var a=line.At(depot?DepotIn:Start);var b=line.At(depot?DepotOut:End);
            Vector4 Plane(TrackPose frame,float sign){
                var n=frame.Rotation*Vector3.forward*sign;
                return new Vector4(n.x,n.z,-Vector3.Dot(frame.Position,n),0);
            }
            var tangent=(b.Position-a.Position).normalized;
            Shader.SetGlobalVector("_NLMouthA49",Plane(a,1));
            Shader.SetGlobalVector("_NLMouthB49",Plane(b,-1));
            Shader.SetGlobalVector("_NLTube49",new Vector4(tangent.x,tangent.z,
                Vector3.Dot(a.Position,tangent),a.Position.y+9));
            Shader.SetGlobalFloat("_NLTubeSide49",a.Position.x*tangent.z-a.Position.z*tangent.x);
        }
        internal static void Support(SceneryMesh m,TrackPose frame,float stagger){
            m.Frame(frame);
            var steel=Paint(0x596366,Steel);
            m.Box(0,8.48f,0,1.27f,.21f,.31f,steel);
            m.Box(stagger,7.89f,0,.068f,1.2f,.068f,steel);
            for(int j=0;j<5;j++)m.Box(stagger,8.21f-.102f*j,0,.22f,.054f,.21f,Paint(0x674A3A));
            m.Beam(m.Point(-.5f,8.46f),m.Point(stagger,7.28f),.055f,.055f,steel);
        }
        // Profile across the ridge. Vertices at the two portals are shared
        // with the exposed cut faces. Noise coordinates span the chunk joins.
        static Vector3 Ridge(TrackPose p,float s,int col){
            float x=col*6f;
            bool depot=s<0;
            float t=depot?Mathf.Min(s-DepotIn,DepotOut-s):Mathf.Min(s-Start,End-s);
            float a=Mathf.SmoothStep(0,1,Mathf.Clamp01(t/100));
            float n=Mathf.PerlinNoise(45+s*.016f,63+x*.021f);
            float weight=Mathf.Max(0,1-Mathf.Pow(Mathf.Abs(x)/108,1.6f));
            float h=-2+weight*(19+(n-.45f)*6+a*(27+34*n+7*Mathf.Sin(.043f*s+.02f*x)));
            float drift=Mathf.Clamp01((Mathf.Abs(x)-9)/48);
            return p.Position+p.Rotation*new Vector3(x+drift*3*(n-.5f),h,
                drift*(17+22*n)*Mathf.Clamp(depot?(s-DepotIn-50)/50:(s-6700)/160,-1,1));
        }
        // Use the same triangle diagonal as Hill for instanced trees.
        internal static Vector3 TreeRoot(RailRoute line,int s,int col,float u,float v){
            var a=line.At(s);var b=line.At(s+5);
            var p=Ridge(a,s,col);var r=Ridge(b,s+5,col+1);
            return u<v?p*(1-v)+Ridge(b,s+5,col)*(v-u)+r*u
                :p*(1-u)+Ridge(a,s,col+1)*(u-v)+r*v;
        }
        static readonly Color32 rock=Paint(0x726F67,Stone),moss=Paint(0x626947,65);
        static void Rock(SceneryMesh m,Vector3 a,Vector3 b,Vector3 c){
            var n=Vector3.Cross(b-a,c-a).normalized;
            Color32 tint=n.y>.72f?moss:n.y>.38f?rock:Paint(0x514F4B,Stone);
            m.Triangle(a,b,c,tint);
        }
        internal static void Hill(SceneryMesh m,RailRoute line,int start){
            // Roll the two cross sections without changing triangle order or the tree surface.
            var prev=new Vector3[37];
            var next=new Vector3[37];
            var pose=line.At(start);
            for(int j=0;j<37;j++)prev[j]=Ridge(pose,start,j-18);
            for(int s=start;s<start+100;s+=5){
                pose=line.At(s+5);
                for(int j=0;j<37;j++)next[j]=Ridge(pose,s+5,j-18);
                for(int j=0;j<36;j++){
                    Rock(m,prev[j],next[j],next[j+1]);
                    Rock(m,prev[j],next[j+1],prev[j+1]);
                }
                var swap=prev;prev=next;next=swap;
            }
        }
        static Vector3 Arch(TrackPose pose,int k,float radius,float dz=0){
            float a=k*Mathf.PI/24;
            return pose.Position+pose.Rotation*new Vector3(-radius*Mathf.Cos(a),Spring+radius*Mathf.Sin(a),dz);
        }
        internal static void Bore(SceneryMesh m,RailRoute line,int start){
            var dark=Paint(0x353942,Steel);var rim=Paint(0x656765,Stone);
            for(int s=start;s<start+100;s+=2){
                var a=line.At(s);var b=line.At(s+2);
                for(int k=0;k<24;k++){
                    Color32 tint=Paint((s/2+k)%5==0?0x918E86:0x9E9B93,Stone);
                    m.Face(Arch(a,k,R),Arch(a,k+1,R),Arch(b,k+1,R),Arch(b,k,R),tint);
                    if(s%10==0){
                        var u=Arch(a,k,R-.042f);var v=Arch(a,k+1,R-.042f);
                        m.Beam(u,v,.14f,.12f,rim);
                    }
                }
                m.Frame(a);
                Vector3 P(TrackPose p,float x,float y)=>p.Position+p.Rotation*new Vector3(x,y,0);
                for(int side=-1;side<=1;side+=2){
                    float x=side*R;
                    var lo=P(a,x,-.92f);var hi=P(a,x,Spring);
                    var lo2=P(b,x,-.92f);var hi2=P(b,x,Spring);
                    var wall=Paint(s%8==0?0x83827B:0x919089,Stone);
                    if(side<0)m.Face(lo,hi,hi2,lo2,wall);else m.Face(lo,lo2,hi2,hi,wall);
                    void Run(float at,float y,float w,float h,Color32 paint)=>
                        m.Beam(P(a,side*at,y),P(b,side*at,y),w,h,paint);
                    Run(3.66f,-.41f,1.68f,.84f,rim);
                    Run(2.94f,.035f,.14f,.035f,Paint(0xE2B650));
                    Run(4.32f,.92f,.075f,.075f,dark);
                    Run(4.32f,1.18f,.058f,.058f,Paint(0xC89C50,Steel));
                    Run(4.36f,3.54f,.17f,.11f,dark);
                    m.Box(side*4.44f,2,0,.12f,4.1f,.041f,rim);
                    m.Box(side*4.34f,1.06f,0,.25f,.46f,.074f,dark);
                    if((s%20+20)%20==(side<0?0:10)){
                        m.Box(side*4.24f,3.32f,0,.32f,.43f,1.59f,dark);
                        m.Box(side*4.06f,3.3f,0,.09f,.27f,1.4f,Paint(0xFFF2CC,231));
                        for(int k=-1;k<=1;k++)m.Box(side*3.99f,3.3f,k*.51f,.04f,.33f,.027f,dark);
                    }
                    if(s%50==0){
                        m.Box(side*4.19f,1.34f,3,.43f,1.03f,.79f,Paint(0x942F24,Steel));
                        m.Box(side*3.95f,1.34f,3,.06f,.67f,.55f,Paint(0xCA4339));
                        m.Box(side*3.92f,2.14f,3,.055f,.28f,.71f,Paint(0x53AD86,232));
                    }
                }
            }
        }
        internal static void Portal(SceneryMesh m,RailRoute line,int s){
            var frame=line.At(s);float sign=s==Start||s==DepotIn?1:-1;
            var p=sign>0?frame:new TrackPose(frame.Position,frame.Rotation*Quaternion.Euler(0,180,0));
            m.Frame(p);
            var coping=Paint(0xC2B9A5,Stone);var block=Paint(0x90897F,43);
            for(int j=-18;j<18;j++){
                var a=Ridge(frame,s,(int)sign*j);var b=Ridge(frame,s,(int)sign*(j+1));
                float h=j>=-1&&j<1?10.3f:-2;
                var c=m.Point(6*j,h);var d=m.Point(6*(j+1),h);
                Rock(m,c,a,b);Rock(m,c,b,d);
            }
            // Solid spandrel above the semicircular bore and individual voussoirs.
            for(int i=0;i<24;i++){
                var a=Arch(p,i,R);var b=Arch(p,i+1,R);
                var topA=a+Vector3.up*(10.65f-(a.y-p.Position.y));
                var topB=b+Vector3.up*(10.65f-(b.y-p.Position.y));
                m.Face(a,topA,topB,b,block);
                var u=Arch(p,i,R,-.27f);var v=Arch(p,i+1,R,-.27f);
                var f=Arch(p,i,R+.69f,-.27f);var g=Arch(p,i+1,R+.69f,-.27f);
                m.Face(u,f,g,v,i%3==0?block:coping);
                m.Face(u,v,b,a,block);
                m.Beam(u,f,.045f,.055f,Paint(0x5E584E));
            }
            for(int side=-1;side<=1;side+=2){
                m.Box(side*5.45f,4.84f,.12f,1.9f,11.56f,.29f,block);
                for(int j=0;j<9;j++)
                    m.Box(side*4.845f,.015f+j*.475f,-.14f,.69f,.46f,.29f,coping);
                for(int j=0;j<19;j++)
                    m.Box(side*6.06f,-.49f+j*.595f,-.19f,1.16f,.575f,.84f,j%2==0?block:coping);
                m.Box(side*6.06f,10.64f,-.17f,1.48f,.44f,1.15f,coping);
                for(int j=0;j<10;j++){
                    float y=6.9f-j*.64f;
                    m.Box(side*(6.63f+j*.44f),y*.5f-.76f,-j*.84f,.81f,y,1.01f,block);
                    m.Box(side*(6.63f+j*.44f),y-.71f,-j*.84f,.96f,.19f,1.1f,coping);
                }
                m.Box(side*5.83f,4.36f,-.72f,.48f,.75f,.28f,Paint(0x383B3C,Steel));
                m.Box(side*5.83f,4.36f,-.88f,.34f,.59f,.08f,Paint(0xFFE9BA,Fixture));
            }
            m.Box(0,10.65f,-.09f,11.1f,.48f,.85f,coping);
            m.Box(0,9.78f,-.17f,5.75f,.91f,.35f,Paint(0x233640,Steel));
            m.Box(0,11.42f,0,12.4f,.085f,.085f,Paint(0x525D60,Steel));
            for(int j=-6;j<=6;j++)m.Box(j,11.13f,0,.06f,.71f,.06f,Paint(0x525D60,Steel));
        }
    }
}
