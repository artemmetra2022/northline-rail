using UnityEngine;
using static RailSim.SceneryMesh;

namespace RailSim
{
    // One static hamlet, not a station or a route entry. All offsets are
    // normal to the curved Kamenka road, not the global terrain grid.
    internal static class Klyuchevoy78
    {
        internal const int Load=7050,Begin=7008,End=7312;
        static readonly RailRoute line=new RailRoute{Branch45=true};
        static readonly int[] sites={7054,7090,7128,7164,7198,7235,7270};
        static readonly float[] offsets={30,33,28,32,31,29,32};
        static readonly float[] doors={-.82f,.47f,0,-.55f,.52f,.8f,-.2f};
        static readonly int[] timber={0xA6744C,0x829789,0xB28D60,0x9F6353,0x7B98A0,0xB3855B,0x918166};
        static readonly int[] roofs={0x535A59,0x8B4535,0x52766A,0x495764,0x834234,0x65777B,0x486454};
        static readonly Color32 trim=Paint(0xE2D8B9),wood=Paint(0x6C4A34),stone=Paint(0x81796D,Stone);

        static float Lane(float s){
            float turn=Mathf.Clamp01((s-7284)/28)+Mathf.Clamp01((7030-s)/22);
            return 19.5f+1.15f*Mathf.Sin((s-Begin)*.052f)+16*turn*turn;
        }
        // On this bend the terrain chainage of a yard can run tens of
        // metres ahead of its nearest sleeper. Resolve against the world root.
        internal static bool ClearLot(Vector3 root,float d,float terrainX,bool meadow){
            if(d<Begin-20||d>End+180)return false;
            float lateral=Junction45.East(d)-terrainX;
            if(lateral<0||lateral>128)return false;
            float s=d;
            for(int i=0;i<4;i++){
                var a=line.At(s);
                s+=Vector3.Dot(root-a.Position,a.Rotation*Vector3.forward);
            }
            if(s<Begin-4||s>End+4)return false;
            var frame=line.At(s);
            float x=-Vector3.Dot(root-frame.Position,frame.Rotation*Vector3.right);
            if(x<12||x>48)return false;
            if(!meadow)return true;
            if(Mathf.Abs(x-Lane(s))<2.8f)return true;
            if(Mathf.Abs(s-7027)<6||Mathf.Abs(s-7285)<4)return x>19&&x<36;
            for(int k=0;k<sites.Length;k++)
                if(Mathf.Abs(s-sites[k])<8&&x>=18&&x<offsets[k]+6)return true;
            return false;
        }
        static TrackPose Site(float s,float offset,float yaw=0){
            var p=line.At(s);
            return new TrackPose(p.Position+p.Rotation*new Vector3(-offset,-.72f,0),
                p.Rotation*Quaternion.Euler(0,yaw,0));
        }
        // Dirt and wheel tracks use the same opaque snow-aware shader.
        internal static void Road(SceneryMesh m){
            Color32 dirt=Paint(0xAD9372),rut=Paint(0x8F795E);
            var prev=Site(Begin,Lane(Begin));
            for(int s=Begin;s<End;s+=4){
                var next=Site(s+4,Lane(s+4));
                Vector3 At(TrackPose row,float x)=>row.Position+row.Rotation*new Vector3(x,.034f,0);
                void Strip(float a,float b,Color32 tint)=>m.Face(At(prev,a),At(next,a),At(next,b),At(prev,b),tint);
                Strip(-1.68f,-.97f,dirt);Strip(-.97f,-.58f,rut);
                Strip(-.58f,.58f,dirt);Strip(.58f,.97f,rut);Strip(.97f,1.68f,dirt);prev=next;
            }
        }
        static void Gable(SceneryMesh m,float w,float l,float eave,float rise,Color32 wall,Color32 roof,bool across=false){
            Vector3 P(float x,float y,float z)=>across?m.Point(z,y,-x):m.Point(x,y,z);
            if(across){float t=w;w=l;l=t;}
            var a=P(-w,eave,-l);var b=P(-w,eave,l);
            var c=P(w,eave,l);var d=P(w,eave,-l);
            var u=P(0,eave+rise,-l);var v=P(0,eave+rise,l);
            m.Triangle(a,u,d,wall);m.Triangle(c,v,b,wall);
            m.Face(a,b,v,u,roof);m.Face(u,v,c,d,roof);
        }
        static void Cottage(SceneryMesh m,int k){
            m.Frame(Site(sites[k],offsets[k],(k%3-1)*7));
            var wall=Paint(timber[k]);
            float w=3.45f+.32f*(k%2),l=4.2f+.45f*(k%3),h=3.3f+.28f*(k%3);
            m.Box(0,.1f,0,2*w+.2f,.76f,2*l+.2f,stone);
            m.Box(0,(h+.46f)*.5f,0,2*w,h-.46f,2*l,wall);
            bool cross=k==1||k==4||k==6;
            Gable(m,w+.38f,l+.34f,h,1.95f+.45f*(k%3),wall,Paint(roofs[k]),cross);
            m.Box(-.75f,h+1.81f,-1.7f,.58f,3.35f,.61f,Paint(0x854C39,Stone));
            // Board siding, sash and corner strips are faces, not little boxes.
            void Panel(float x,float y,float z,float width,float height,Color32 color){
                float a=y-height*.5f,b=y+height*.5f,c=z-width*.5f,d=z+width*.5f;
                m.Face(m.Point(x,a,c),m.Point(x,b,c),m.Point(x,b,d),m.Point(x,a,d),color);
            }
            for(float y=.75f;y<h-.1f;y+=.32f)Panel(w+.014f,y,0,2*l,.032f,wood);
            for(int side=-1;side<=1;side+=2){
                Panel(w+.035f,h*.5f,side*(l-.10f),.2f,h,trim);
                float z=side*l*.57f;
                Panel(w+.055f,1.94f,z,1.63f,1.58f,trim);
                Panel(w+.09f,1.94f,z,1.36f,1.29f,Paint(0x344750,(k+side+3)%3==0?Glass:Window));
                Panel(w+.11f,1.94f,z,.078f,1.34f,trim);
                Panel(w+.11f,2.18f,z,1.42f,.073f,trim);
                m.Box(0,1.96f,side*(l+.045f),1.58f,1.52f,.11f,trim);
                m.Box(0,1.96f,side*(l+.12f),1.28f,1.27f,.10f,Paint(0x374649,k%2==0?Window:Glass));
            }
            if(cross){
                Panel(w+.41f,h+.94f,0,.92f,.93f,trim);
                Panel(w+.45f,h+.94f,0,.69f,.68f,Paint(0x384459,Glass));
            }
            float door=doors[k];
            bool porch=k==0||k==3||k==5;
            float depth=porch?1.95f:1.35f,span=porch?4.85f:2;
            Panel(w+.075f,1.46f,door,1.17f,2.22f,wood);
            m.Box(w+depth*.5f,.2f,door,depth,.44f,span,stone);
            m.Box(w+depth*.5f,2.77f,door,depth+.2f,.15f,span+.27f,Paint(roofs[k]));
            if(porch)for(int side=-1;side<=1;side+=2){
                m.Box(w+depth-.1f,1.55f,door+side*(span*.5f-.14f),.15f,2.39f,.15f,trim);
                m.Box(w+depth-.1f,1.22f,door+side*1.57f,.13f,.13f,1.58f,trim);
            }
            // Stagger the short fence and leave a path from every door.
            int flank=door>0?-1:1;
            m.Box(w+2,.84f,flank*2.88f,.11f,.17f,3.4f,wood);
            m.Box(w+2,.58f,flank*1.23f,.16f,1.26f,.16f,trim);
            m.Box(w+2,.58f,flank*4.52f,.16f,1.26f,.16f,trim);
            if(k%2==0)for(int i=1;i<12;i++)
                Panel(w+2.07f,.54f,flank*(1.23f+i*.274f),.15f,1.12f,trim);
        }
        internal static void Build(SceneryMesh m){
            for(int i=0;i<sites.Length;i++)Cottage(m,i);
            m.Frame(Site(7027,30));
            Color32 tank=Paint(0x41676A),copper=Paint(0xA46340);
            for(int i=0;i<10;i++){
                Vector3 P(int j,float r,float y){
                    float t=(j%10)*Mathf.PI*.2f;
                    return m.Point(Mathf.Cos(t)*r,y,Mathf.Sin(t)*r);
                }
                void Ring(float lo,float hi,float r,float top,Color32 c)=>
                    m.Face(P(i,r,lo),P(i,top,hi),P(i+1,top,hi),P(i+1,r,lo),c);
                Ring(-.18f,8,2.17f,1.67f,Paint(0x9A6550,Stone));
                Ring(8,8.64f,1.67f,2.59f,wood);
                Ring(8.64f,10.43f,2.59f,2.59f,tank);
                Ring(10.43f,10.97f,2.59f,2.59f,trim);
                Ring(10.97f,12.41f,2.59f,2.59f,tank);
                m.Triangle(P(i,2.59f,12.41f),m.Point(0,14.6f),P(i+1,2.94f,12.41f),copper);
            }
            m.Frame(Site(7285,25));
            m.Box(0,.42f,0,1.91f,1.02f,1.84f,wood);
            m.Box(0,.93f,0,1.43f,.04f,1.39f,Paint(0x253139));
            for(int side=-1;side<=1;side+=2)m.Box(0,1.61f,side*.8f,.17f,1.72f,.16f,trim);
            m.Box(0,1.68f,0,.26f,.26f,1.8f,wood);
            Gable(m,1.28f,1.13f,2.39f,.66f,trim,Paint(0x386790));
        }
    }
}
