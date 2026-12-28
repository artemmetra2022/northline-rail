using UnityEngine;
using static RailSim.SceneryMesh;
namespace RailSim
{
    // At the end of the final tangent: the inland rails end at a physical buffer;
    // on the seaward side a stepped masonry hall, beacon and timber jetty share
    // the same station material. No dynamic lights or per-plank GameObjects.
    internal static class CapeTerminal
    {
        internal const int Start=CapePlan.End-186,End=CapePlan.End+21;
        static readonly Color32 Salt=Paint(0xE2D9CA,Stone),Stonework=Paint(0x939D9D,Stone),Blue=Paint(0x244D60,Steel),
            MidBlue=Paint(0x417588,Steel),Red=Paint(0xBC5942),Light=Paint(0xF5C45A),Pave=Paint(0xACB3AC,Stone),
            Dark=Paint(0x303F43,Steel),GlassBlue=Paint(0x6097A0,Window),Warm=Paint(0xAD8056),Green=Paint(0x42675F);
        static void Beam(SceneryMesh m,float ax,float ay,float az,float bx,float by,float bz,float w,float h,Color32 c)=>
            m.Beam(m.Point(ax,ay,az),m.Point(bx,by,bz),w,h,c);
        static void Quad(SceneryMesh m,float x0,float y0,float x1,float y1,float z0,float z1,Color32 tint)=>
            m.Face(m.Point(x0,y0,z0),m.Point(x0,y0,z1),m.Point(x1,y1,z1),m.Point(x1,y1,z0),tint);
        internal static void Build(SceneryMesh m,RailRoute route)
        {
            m.Frame(route.At(CapePlan.End));const float x=ServicePlan.InnerEdge,far=8.20f,h=ServicePlan.DeckHeight;
            for(int z=-186;z<21;z+=3)
            {
                Quad(m,x,-.72f,x,h,z,z+3,Stonework);Quad(m,x,h,x+.18f,h,z,z+3,Salt);
                Quad(m,x+.18f,h,x+.40f,h,z,z+3,Light);Quad(m,x+.40f,h,far,h,z,z+3,z%6==0?Paint(0xA6B0AB):Pave);
                Quad(m,far,h,far,-.72f,z,z+3,Stonework);Quad(m,x-.006f,.49f,x-.006f,.64f,z,z+3,MidBlue);
            }
            foreach(int z in new[]{-186,21})m.Box((x+far)*.5f,.165f,z,far-x,1.77f,.035f,Stonework);
            // Outer concourse takes pedestrians from the platform to the pier.
            m.Box(13.45f,.13f,-74,10.5f,1.84f,68,Salt);
            m.Box(20.1f,.14f,-39,23.8f,1.82f,11.8f,Stonework);
            Hall(m);Beacon(m,24,-27);Jetty(m);
            foreach(int z in new[]{-129,8})
            {
                for(int s=-1;s<=1;s+=2)m.Box(5.6f+s*1.72f,2.1f,z,.13f,2.06f,.12f,Blue);
                m.Box(5.60f,3.35f,z,4.27f,.76f,.19f,Blue);m.Box(5.60f,3.03f,z-.102f,4.24f,.033f,.016f,Light);
            }
            // Two light steel gull-wing canopies, away from the door-camera range.
            foreach(int z in new[]{-107,-62})
            {
                for(int i=-1;i<=1;i++)
                {
                    float dz=z+8*i;m.Box(6.7f,2.42f,dz,.19f,2.76f,.18f,MidBlue);
                    Beam(m,6.7f,2.91f,dz,3.45f,4.1f,dz,.12f,.14f,Blue);
                    Beam(m,6.7f,3.2f,dz,8.35f,4.25f,dz,.12f,.14f,Blue);
                }
                Quad(m,3.13f,4.29f,6.60f,3.82f,z-12,z+12,MidBlue);Quad(m,6.60f,3.82f,8.7f,4.42f,z-12,z+12,MidBlue);
                m.Box(3.13f,4.23f,z,.11f,.15f,24,Blue);m.Box(8.7f,4.35f,z,.11f,.15f,24,Blue);
                for(int i=-10;i<=10;i+=2)
                {Beam(m,3.13f,4.31f,z+i,6.60f,3.84f,z+i,.034f,.038f,Salt);Beam(m,6.60f,3.84f,z+i,8.70f,4.44f,z+i,.034f,.038f,Salt);}
            }
            foreach(int z in new[]{-118,-98,-71,-53,-34,14})
            {
                m.Box(6.47f,1.5f,z,.50f,.12f,2.2f,Warm);m.Box(6.68f,1.77f,z,.10f,.40f,2.2f,Warm);
                for(int s=-1;s<=1;s+=2)m.Box(6.47f,1.25f,z+s*.82f,.35f,.4f,.08f,Blue);
            }
            foreach(int z in new[]{-138,-87,-42,15})
            {
                m.Box(7.7f,3.3f,z,.15f,4.5f,.16f,Blue);Beam(m,7.7f,5.48f,z,6.80f,5.75f,z,.10f,.09f,Blue);
                m.Box(6.68f,5.7f,z,.52f,.14f,.38f,Dark);m.Box(6.68f,5.62f,z,.47f,.035f,.33f,Paint(0xF5C45A,Fixture));
            }
            for(int z=-141;z<16;z+=5)if(z<-107 || z>-38)
            {
                m.Box(8.04f,1.50f,z,.07f,.88f,.07f,Blue);m.Box(8.04f,1.92f,z+2.5f,.055f,.065f,5f,Blue);
                m.Box(8.04f,1.52f,z+2.5f,.045f,.055f,5f,MidBlue);
            }
        }
        internal static void Buffer(SceneryMesh m,TrackPose station)
        {
            m.Frame(station);
            // Wheel-level stopping beam is beyond both the mandatory mark (0)
            // and game's +35 m overrun boundary; track ends at +50 m.
            for(int side=-1;side<=1;side+=2)
            {
                float xx=side*.80f;Beam(m,xx,-.10f,48,xx,1.02f,45.2f,.19f,.20f,Dark);
                m.Box(xx,.52f,45.2f,.2f,1.0f,.24f,Dark);
            }
            m.Box(0,1.01f,45.2f,2.67f,.42f,.29f,Red);
            for(int i=-1;i<=1;i++)m.Box(i*.86f,1.01f,45.044f,.37f,.28f,.026f,Salt);
        }
        static void Hall(SceneryMesh m)
        {
            const float x=13.8f,z=-77f;
            m.Box(x,3.30f,z,8.7f,4.50f,46,Salt);m.Box(x,1.48f,z,8.84f,.86f,46.13f,Stonework);
            m.Box(x,5.43f,z,9.20f,.30f,46.54f,Blue);
            Quad(m,x-4.85f,5.61f,x,7.53f,z-23.7f,z+23.7f,MidBlue);Quad(m,x,7.53f,x+4.85f,5.61f,z-23.7f,z+23.7f,MidBlue);
            float west=x-4.35f;
            for(int i=-20;i<=20;i+=4)
            {
                bool entry=i==0 || i==4;
                m.Box(west-.09f,entry?2.45f:3.37f,z+i,.15f,entry?2.84f:2.08f,entry?2.47f:2.16f,Blue);
                m.Box(west-.18f,entry?2.73f:3.39f,z+i,.07f,entry?2.15f:1.75f,1.83f,GlassBlue);
                m.Box(west-.23f,3.40f,z+i,.045f,.075f,1.83f,Salt);m.Box(west-.23f,3.37f,z+i,.045f,1.75f,.07f,Salt);
                m.Box(west-.06f,3.39f,z+i-1.6f,.22f,3.98f,.39f,Stonework);
            }
            foreach(int side in new[]{-1,1})
            {
                float end=z+side*23.04f;m.Triangle(m.Point(x-4.35f,5.49f,end),m.Point(x,7.46f,end),m.Point(x+4.35f,5.49f,end),Salt);
                m.Triangle(m.Point(x+4.35f,5.49f,end),m.Point(x,7.46f,end),m.Point(x-4.35f,5.49f,end),Salt);
                for(int i=-1;i<=1;i++)m.Box(x+i*2.7f,3.37f,end+side*.05f,1.36f,1.91f,.08f,GlassBlue);
            }
            m.Box(8.06f,5.55f,-74.52f,4.19f,.68f,.18f,Blue);
            m.Box(8.06f,5.27f,-74.62f,4.16f,.035f,.022f,Light);
        }
        static void Ring(SceneryMesh m,float x,float z,float r1,float r2,float y1,float y2,Color32 paint,int count=12)
        {
            for(int i=0;i<count;i++)
            {
                float a=i*Mathf.PI*2/count,b=(i+1)*Mathf.PI*2/count;
                m.Face(m.Point(x+r1*Mathf.Cos(a),y1,z+r1*Mathf.Sin(a)),m.Point(x+r2*Mathf.Cos(a),y2,z+r2*Mathf.Sin(a)),
                       m.Point(x+r2*Mathf.Cos(b),y2,z+r2*Mathf.Sin(b)),m.Point(x+r1*Mathf.Cos(b),y1,z+r1*Mathf.Sin(b)),paint);
            }
        }
        static void Beacon(SceneryMesh m,float x,float z)
        {
            m.Box(x,.16f,z,8.8f,1.84f,8.8f,Stonework);
            Ring(m,x,z,3.38f,2.8f,1.07f,2.26f,Stonework);
            float[] heights={2.25f,5.39f,8.50f,11.61f,14.73f};float[] radii={2.79f,2.56f,2.30f,2.08f,1.84f};
            for(int i=0;i<4;i++)Ring(m,x,z,radii[i],radii[i+1],heights[i],heights[i+1],i%2==0?Salt:Red);
            Ring(m,x,z,1.84f,2.49f,14.73f,15.1f,Dark);Ring(m,x,z,2.49f,2.49f,15.10f,15.30f,Blue);
            Ring(m,x,z,1.55f,1.55f,15.29f,17.33f,GlassBlue);
            for(int i=0;i<12;i++)
            {
                float a=i*Mathf.PI/6,b=(i+1)*Mathf.PI/6;float c=Mathf.Cos(a),s=Mathf.Sin(a);
                m.Box(x+1.57f*c,16.3f,z+1.57f*s,.10f,2.09f,.10f,Blue);
                Beam(m,x+2.30f*c,15.28f,z+2.30f*s,x+2.30f*c,16.05f,z+2.30f*s,.07f,.07f,Blue);
                Beam(m,x+2.30f*c,16.05f,z+2.30f*s,x+2.30f*Mathf.Cos(b),16.05f,z+2.30f*Mathf.Sin(b),.06f,.06f,Blue);
            }
            Ring(m,x,z,1.86f,.21f,17.34f,18.55f,Red);m.Box(x,18.8f,z,.17f,.82f,.17f,Dark);
        }
        static void Jetty(SceneryMesh m)
        {
            for(int i=0;i<51;i++)m.Box(31+i*.66f,1.02f,-39,.64f,.18f,4.3f,Warm);
            for(int i=0;i<9;i++)for(int s=-1;s<=1;s+=2)
            {
                float x=31+i*4.0f;float z=-39+s*1.87f;m.Box(x,-.62f,z,.33f,3.62f,.35f,Dark);
                m.Box(x,1.44f,z,.12f,.9f,.12f,Blue);
                if(i<8)Beam(m,x,1.86f,z,x+4f,1.86f,z,.06f,.07f,Salt);
            }
            // Mooring dolphins, with high-visibility caps.
            foreach(float x in new[]{49f,62f}){m.Box(x,-.71f,-43,.49f,3.20f,.49f,Dark);m.Box(x,.98f,-43,.52f,.24f,.52f,Light);}
        }
    }
}
