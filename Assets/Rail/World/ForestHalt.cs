using UnityEngine;
using static RailSim.SceneryMesh;

namespace RailSim
{
    // One static vertex-coloured mesh, no per-lamp lights. All longitudinal deck
    // sections sample both track tangents; the 162 m edge follows the rail grade.
    internal static class ForestHalt
    {
        internal const int NameA=ServicePlan.Halt-126, NameB=ServicePlan.Halt+5, BoardAt=ServicePlan.Halt-25;
        static readonly Color32 Concrete=Paint(0xB8B8AC,Stone), Paver=Paint(0xA6A99F,Stone),
            Paver2=Paint(0xACAFA5,Stone), Rim=Paint(0xEADDAD), Guide=Paint(0xF5C152), Teal=Paint(0x245B57,Steel),
            Dark=Paint(0x244644,Steel), Timber=Paint(0xAC794D), Honey=Paint(0xC69B67), RedRoof=Paint(0x955A43,Steel),
            GlassFace=Paint(0x526E6E,Window), Sign=Paint(0x174741), Night=Paint(0x192F35), Metal=Paint(0x687D7F,Steel);
        static Vector3 P(TrackPose s,float x,float y)=>s.Position+s.Rotation*new Vector3(x,y,0);
        static void Band(SceneryMesh m,TrackPose a,TrackPose b,float xa,float ya,float xb,float yb,Color32 paint)
        {m.Face(P(a,xa,ya),P(b,xa,ya),P(b,xb,yb),P(a,xb,yb),paint);}
        internal static void Build(SceneryMesh m,RailRoute route)
        {
            float left=ServicePlan.InnerEdge,right=ServicePlan.OuterEdge,h=ServicePlan.DeckHeight;
            for(int s=ServicePlan.DeckStart;s<ServicePlan.DeckEnd;s+=3)
            {
                TrackPose a=route.At(s),b=route.At(Mathf.Min(s+3,ServicePlan.DeckEnd));
                Band(m,a,b,left,-.72f,left,h,Concrete);          // inner fascia, normal to track
                Band(m,a,b,left,h,left+.18f,h,Rim);
                Band(m,a,b,left+.18f,h,left+.40f,h,Guide);
                Band(m,a,b,left+.40f,h,right,h,(s%9==0)?Paver2:Paver);
                Band(m,a,b,right,h,right,-.72f,Concrete);
                // Recessed coloured edge; not a coplanar polygon over the fascia.
                Band(m,a,b,left-.006f,.55f,left-.006f,.68f,Teal);
            }
            foreach(int s in new[]{ServicePlan.DeckStart,ServicePlan.DeckEnd})
            {
                var a=route.At(s);var x=P(a,left,-.72f);var y=P(a,left,h);var z=P(a,right,h);var w=P(a,right,-.72f);
                if(s==ServicePlan.DeckStart)m.Face(x,y,z,w,Concrete);else m.Face(w,z,y,x,Concrete);
            }

            // Two island-like timber pavilions leave the stopping mark/door camera clear.
            for(int module=0;module<4;module++)
            {
                int d=ServicePlan.Halt-109+module*11;
                m.Frame(route.At(d));Canopy(m);
                if(module%2==0)Bench(m,4.92f,0);
            }
            m.Frame(route.At(ServicePlan.Halt-53));Kiosk(m);
            foreach(int offset in new[]{-129,-62,-36,10})
            {m.Frame(route.At(ServicePlan.Halt+offset));Lantern(m,6.12f);}
            foreach(int offset in new[]{-42,-121})
            {m.Frame(route.At(ServicePlan.Halt+offset));Bench(m,5.25f,0);}
            foreach(int d in new[]{NameA,NameB}){m.Frame(route.At(d));NameBoard(m);}
            m.Frame(route.At(BoardAt));
            m.Box(5.15f,2.50f,0,.13f,2.94f,.16f,Dark);
            m.Box(5.15f,3.54f,0,4.72f,1.03f,.15f,Teal);
            m.Box(5.15f,3.54f,-.084f,4.56f,.90f,.025f,Night);
            // Sheltered bicycle stand and fencing on the outer edge, well outside loading gauge.
            m.Frame(route.At(ServicePlan.Halt-113));
            for(int i=0;i<5;i++)
            {
                float z=i*.65f;
                m.Beam(m.Point(5.65f,h,z),m.Point(5.65f,h+.68f,z),.045f,.045f,Metal);
                m.Beam(m.Point(6.23f,h,z),m.Point(6.23f,h+.68f,z),.045f,.045f,Metal);
                m.Beam(m.Point(5.65f,h+.68f,z),m.Point(6.23f,h+.68f,z),.045f,.045f,Metal);
            }
            for(int d=ServicePlan.DeckStart+4;d<ServicePlan.DeckEnd-4;d+=8)
            {
                if(d>ServicePlan.Halt-65 && d<ServicePlan.Halt-40)continue;
                var a=route.At(d);var b=route.At(d+8);m.Frame(a);
                m.Box(right-.09f,1.58f,0,.07f,1.07f,.07f,Teal);
                m.Beam(P(a,right-.09f,2.06f),P(b,right-.09f,2.06f),.055f,.065f,Teal);
                m.Beam(P(a,right-.09f,1.63f),P(b,right-.09f,1.63f),.03f,.035f,Metal);
            }
        }
        static void NameBoard(SceneryMesh m)
        {
            for(int s=-1;s<=1;s+=2)m.Box(4.96f+s*1.52f,2.10f,0,.095f,2.12f,.09f,Teal);
            m.Box(4.96f,3.12f,0,3.75f,.63f,.12f,Sign);
            m.Box(4.96f,2.845f,-.069f,3.74f,.042f,.012f,Guide);
        }
        static void Bench(SceneryMesh m,float x,float z)
        {
            for(int side=-1;side<=1;side+=2)
            {m.Box(x,1.27f,z+side*.88f,.52f,.42f,.092f,Teal);m.Box(x+.21f,1.60f,z+side*.88f,.06f,.95f,.068f,Teal);}
            for(int i=0;i<4;i++)m.Box(x-.19f+i*.12f,1.50f,z,.107f,.065f,2.28f,Honey);
            for(int i=0;i<3;i++)m.Box(x+.22f,1.67f+i*.14f,z,.07f,.112f,2.28f,Timber);
        }
        static void Lantern(SceneryMesh m,float x)
        {
            m.Box(x,2.89f,0,.102f,3.62f,.102f,Teal);
            m.Beam(m.Point(x,4.53f,0),m.Point(x-.62f,4.76f,0),.068f,.068f,Teal);
            m.Box(x-.61f,4.72f,0,.36f,.118f,.54f,Dark);
            m.Box(x-.61f,4.644f,0,.31f,.042f,.49f,Paint(0xF8E2AC,Fixture));
        }
        static void Canopy(SceneryMesh m)
        {
            foreach(float z in new[]{-4.62f,4.62f})
            {
                foreach(float x in new[]{3.30f,6.28f})
                {
                    m.Box(x,1.19f,z,.33f,.29f,.33f,Concrete);
                    m.Box(x,2.55f,z,.18f,2.51f,.18f,Timber);
                    float inward=x<5?.80f:-.80f;
                    m.Beam(m.Point(x,3.13f,z),m.Point(x+inward,3.92f,z),.10f,.13f,Honey);
                }
                m.Box(4.78f,3.86f,z,3.64f,.16f,.16f,Honey);
            }
            // Staggered sheet roof with a visible warm underside.
            foreach(int side in new[]{-1,1})
            {
                float ridge=4.8f,edge=ridge+side*2.35f;
                Vector3 a=m.Point(ridge,4.58f,-5.495f),b=m.Point(ridge,4.58f,5.495f);
                Vector3 c=m.Point(edge,3.95f,5.495f),d=m.Point(edge,3.95f,-5.495f);
                Vector3 off=Vector3.down*.14f;
                if(side>0){m.Face(a,b,c,d,RedRoof);m.Face(d+off,c+off,b+off,a+off,Timber);}
                else{m.Face(d,c,b,a,RedRoof);m.Face(a+off,b+off,c+off,d+off,Timber);}
                m.Box(edge,3.89f,0,.11f,.16f,10.99f,Dark);
                for(float z=-4.5f;z<=4.51f;z+=1.5f)m.Beam(m.Point(ridge,4.59f,z),m.Point(edge,3.965f,z),.026f,.036f,Teal);
            }
            m.Box(4.8f,4.584f,0,.12f,.07f,10.99f,Teal);
        }
        static void Kiosk(SceneryMesh m)
        {
            m.Box(8.20f,.17f,0,4.74f,1.77f,11.7f,Concrete);
            m.Box(8.36f,2.42f,0,4.02f,2.73f,9.3f,Timber);
            for(int i=0;i<=30;i++)m.Box(6.335f,2.41f,-4.55f+i*.30f,.065f,2.60f,.041f,Honey);
            foreach(float z in new[]{-2.9f,-1.7f,2.4f,3.6f})
            {
                m.Box(6.28f,2.65f,z,.10f,1.21f,1.06f,Dark);
                m.Box(6.215f,2.65f,z,.035f,1.03f,.91f,GlassFace);
                m.Box(6.19f,2.65f,z,.025f,1.03f,.045f,Teal);
            }
            m.Box(6.25f,2.11f,.35f,.17f,2.12f,1.12f,Teal);
            m.Box(6.15f,2.54f,.35f,.032f,.87f,.88f,GlassFace);
            m.Box(8.30f,3.86f,0,4.63f,.21f,9.97f,Dark);
            m.Box(8.30f,4.00f,0,4.48f,.10f,9.84f,RedRoof);
        }
    }
}
