using UnityEngine;
using static RailSim.SceneryMesh;

namespace RailSim
{
    // Original mesh-only station fittings (no fetched assets, text textures,
    // extra renderers or lights). All dimensions below are metres.
    internal static class StationFittings
    {
        static readonly Color32 Graphite=Paint(0x404A48,Steel), Galv=Paint(0x8B9696,Steel),
            Teal=Paint(0x315A58,Steel), Blue=Paint(0x345E70,Steel), Pine=Paint(0xB68C5F),
            Copper=Paint(0x8B6650,Steel), Ivory=Paint(0xD6CEBD,Stone), Brass=Paint(0xB09861,Steel),
            SignalOrange=Paint(0xBA522F), Rubber=Paint(0x303A3A), Tactile=Paint(0xD8A139,Stone);
        internal static void Build(SceneryMesh m,RailRoute route,PlatformStop station)
        {
            int mark=CapePlan.MarkOf(station);
            if(station==PlatformStop.ForestHalt)Forest(m,route,mark);
            else if(station==PlatformStop.Cape){m.Frame(route.At(mark));Cape(m);}
            else if(station==PlatformStop.Sosnovaya||station==PlatformStop.Ozyornaya)
            {m.Frame(route.At(mark));Town(m,station==PlatformStop.Ozyornaya);}
        }
        // Low-profile tactile rib pattern: 4 mm high, within the established
        // warning strip; not a new kerb or barrier at the platform edge.
        static void Rib(SceneryMesh m,float x,float y,float z,float width)
        {m.Face(m.Point(x-width*.5f,y+.004f,z-.0175f),m.Point(x-width*.5f,y+.004f,z+.0175f),
                m.Point(x+width*.5f,y+.004f,z+.0175f),m.Point(x+width*.5f,y+.004f,z-.0175f),Tactile);}
        static void Grate(SceneryMesh m,float x,float y,float z,Color32 rim)
        {
            // Flush drainage cover: inlaid dark plate with lighter cross bars.
            // Not represented as a hole in the occupied pedestrian surface.
            m.Box(x,y+.003f,z,.30f,.006f,.56f,Graphite);
            for(int i=-4;i<=4;i++)m.Box(x,y+.007f,z+i*.052f,.255f,.003f,.023f,rim);
        }
        static void Cylinder(SceneryMesh m,float x,float z,float bottom,float top,float radius,Color32 colour,int n=12)
        {
            for(int i=0;i<n;i++)
            {
                float a=i*2*Mathf.PI/n,b=(i+1)*2*Mathf.PI/n;
                var p=m.Point(x+radius*Mathf.Cos(a),bottom,z+radius*Mathf.Sin(a));
                var q=m.Point(x+radius*Mathf.Cos(b),bottom,z+radius*Mathf.Sin(b));
                var r=m.Point(x+radius*Mathf.Cos(b),top,z+radius*Mathf.Sin(b));
                var s=m.Point(x+radius*Mathf.Cos(a),top,z+radius*Mathf.Sin(a));
                m.Face(p,s,r,q,colour);
                m.Triangle(m.Point(x,top,z),r,s,colour);
                m.Triangle(m.Point(x,bottom,z),p,q,colour);
            }
        }
        // Separate, easily serviceable face panel and hood. Opening is a dark
        // recessed-looking insert below the lid, not a fictitious brand mark.
        static void Bin(SceneryMesh m,float x,float y,float z,Color32 coat,bool woodland)
        {
            m.Box(x,y+.044f,z,.40f,.088f,.43f,Galv);
            m.Box(x,y+.40f,z,.38f,.63f,.41f,coat);
            m.Box(x,y+.79f,z,.43f,.078f,.46f,Graphite);
            m.Box(x-.201f,y+.67f,z,.025f,.14f,.29f,Rubber);
            m.Box(x-.214f,y+.74f,z,.07f,.035f,.34f,Galv);
            m.Box(x-.197f,y+.41f,z,.02f,.30f,.32f,woodland?Pine:coat);
            m.Box(x-.213f,y+.48f,z+.12f,.025f,.06f,.032f,Galv);
            if(woodland)for(int i=-2;i<=2;i++)
                m.Box(x-.210f,y+.36f,z+i*.059f,.012f,.16f,.011f,Copper);
            else m.Box(x-.214f,y+.22f,z,.018f,.035f,.29f,Galv);
        }
        static void Armrests(SceneryMesh m,float x,float y,float z,float span,Color32 tint)
        {
            for(int i=-1;i<=1;i++)
            {
                float zz=z+i*span*.44f;
                m.Box(x+.16f,y+.14f,zz,.037f,.28f,.042f,tint);
                m.Box(x-.12f,y+.12f,zz,.037f,.24f,.042f,tint);
                m.Box(x+.02f,y+.28f,zz,.35f,.036f,.056f,tint);
            }
        }
        static void Downpipe(SceneryMesh m,float x,float z,float top,float floor,Color32 tint)
        {
            Cylinder(m,x,z,floor+.19f,top,.046f,tint,10);
            foreach(float y in new[]{floor+.34f,floor+1.10f,top-.10f})
                Cylinder(m,x,z,y-.025f,y+.025f,.058f,Galv,10);
            m.Beam(m.Point(x,floor+.20f,z),m.Point(x-.10f,floor+.10f,z),.096f,.096f,tint);
        }
        static void Town(SceneryMesh m,bool lake)
        {
            const float floor=1.05f;
            Color32 coat=lake?Blue:Graphite;
            for(int z=-139;z<=16;z++)
                for(int j=0;j<4;j++)Rib(m,2.73f,1.064f,z+j*.25f,.126f);
            // Back of the waiting zone: bins are between lighting masts, not
            // beside a doorway. Existing timber seats get proper arm supports.
            foreach(int z in new[]{-121,-91,-51,-31})Grate(m,8.52f,floor,z,Galv);
            foreach(int z in new[]{-114,-84,-39})Bin(m,8.66f,floor,z,coat,false);
            foreach(int z in new[]{-118,-88,-58,-43})Armrests(m,6.50f,1.56f,z,2.4f,coat);
            // Roof water to downpipes on the masonry facade, beyond the
            // public doors at -70/-66/-62. Galvanized channel and end caps.
            m.Box(9.02f,7.94f,-66,.18f,.18f,50,coat);
            m.Box(8.95f,8.005f,-66,.045f,.055f,50,Galv);
            foreach(int z in new[]{-89,-43})
            {
                m.Beam(m.Point(9.02f,7.91f,z),m.Point(9.30f,7.63f,z),.10f,.10f,coat);
                Downpipe(m,9.30f,z,7.63f,floor,coat);Grate(m,9.14f,floor,z,Galv);
            }
            if(lake)
            {
                // Compact stainless drinking fountain (covered service water).
                m.Box(8.69f,floor+.47f,-112,.35f,.94f,.36f,Blue);
                m.Box(8.66f,floor+.98f,-112,.49f,.07f,.49f,Galv);
                m.Box(8.66f,floor+1.017f,-112,.30f,.009f,.30f,Graphite);
                m.Box(8.84f,floor+1.11f,-112,.08f,.18f,.08f,Galv);
                m.Box(8.78f,floor+1.19f,-112,.18f,.052f,.07f,Galv);
            }
            else
            {
                // Station maintenance cupboard, ventilated and bolted.
                m.Box(8.82f,floor+.06f,-102,.72f,.12f,1.06f,Graphite);
                m.Box(8.82f,floor+.70f,-102,.64f,1.17f,.98f,coat);
                m.Box(8.47f,floor+.70f,-102,.06f,1.10f,.89f,Galv);
                for(int i=0;i<5;i++)m.Box(8.435f,floor+.86f+i*.054f,-102,.014f,.023f,.65f,Graphite);
                m.Box(8.423f,floor+.55f,-101.67f,.06f,.09f,.036f,Brass);
            }
        }
        static void Forest(SceneryMesh m,RailRoute route,int mark)
        {
            const float floor=ServicePlan.DeckHeight;
            // Each rib follows the same tangent/grade as the track-sampled slab.
            for(float d=ServicePlan.DeckStart+1;d<ServicePlan.DeckEnd-1;d+=.30f)
            {m.Frame(route.At(d));Rib(m,ServicePlan.InnerEdge+.29f,floor+.002f,0,.135f);}
            foreach(int off in new[]{-136,-66,-44,-31})
            {
                m.Frame(route.At(mark+off));Grate(m,6.39f,floor,0,Galv);
            }
            foreach(int off in new[]{-132,-70})
            {m.Frame(route.At(mark+off));Bin(m,6.19f,floor,0,Teal,true);}
            foreach(int off in new[]{-121,-109,-87,-42})
            {
                m.Frame(route.At(mark+off));Armrests(m,off==-109||off==-87?4.92f:5.25f,1.533f,0,2.28f,Teal);
            }
            // One downpipe for each pavilion, on the outside of its post.
            for(int i=0;i<4;i++)
            {
                m.Frame(route.At(mark-109+i*11));
                m.Box(7.21f,3.83f,0,.12f,.10f,10.94f,Galv);
                m.Beam(m.Point(7.19f,3.82f,4.62f),m.Point(6.43f,3.62f,4.62f),.10f,.10f,Galv);
                Downpipe(m,6.43f,4.62f,3.62f,floor,Teal);
            }
            // Covered spring timetable/service box on the side of the kiosk,
            // not across the kiosk entrance near longitudinal offset +0.35.
            m.Frame(route.At(mark-53));m.Box(6.24f,1.79f,-4.08f,.16f,.61f,.48f,Teal);
            m.Box(6.149f,1.88f,-4.08f,.02f,.26f,.37f,Ivory);
            for(int j=0;j<3;j++)m.Box(6.136f,1.82f+j*.059f,-4.08f,.009f,.018f,.29f,Graphite);
            m.Box(6.136f,1.62f,-4.08f,.024f,.05f,.24f,Brass);
        }
        static void RescueRing(SceneryMesh m,float x,float y,float z)
        {
            // A 0.72 m rescue ring (original torus) on a harbour-side bracket.
            // No lettering, commercial emblems or signal-like lamps.
            const int around=20,sections=8;
            Vector3 P(float a,float b)=>m.Point(x+.075f*Mathf.Sin(b),y+(.286f+.075f*Mathf.Cos(b))*Mathf.Cos(a),z+(.286f+.075f*Mathf.Cos(b))*Mathf.Sin(a));
            for(int i=0;i<around;i++)for(int j=0;j<sections;j++)
            {
                float a=i*2*Mathf.PI/around,b=(i+1)*2*Mathf.PI/around,c=j*2*Mathf.PI/sections,d=(j+1)*2*Mathf.PI/sections;
                m.Face(P(a,c),P(b,c),P(b,d),P(a,d),(i%5==0)?Ivory:SignalOrange);
            }
        }
        static void Cape(SceneryMesh m)
        {
            const float floor=ServicePlan.DeckHeight;
            for(float z=-146;z<20;z+=.28f)Rib(m,ServicePlan.InnerEdge+.29f,floor+.001f,z,.136f);
            foreach(int z in new[]{-130,-115,-91,-77,-48,-36})Grate(m,7.52f,floor,z,Galv);
            foreach(int z in new[]{-124,-82,-45})Bin(m,7.47f,floor,z,Blue,false);
            foreach(int z in new[]{-118,-98,-71,-53,-34})Armrests(m,6.47f,1.56f,z,2.2f,Blue);
            foreach(int z in new[]{-107,-62})
            {
                // Valley gutter under the existing gull-wing canopy seam.
                m.Box(6.60f,3.74f,z,.19f,.17f,23.90f,Galv);
                foreach(int zz in new[]{z-8,z+8})
                    Downpipe(m,6.85f,zz,3.73f,floor,Blue);
            }
            // Lifebuoy at the hall wall, above the platform/concourse seam and
            // away from the principal entrance. Backboard and galvanized hook.
            m.Box(9.30f,2.13f,-95,.20f,.87f,.88f,Blue);
            m.Beam(m.Point(9.17f,2.44f,-95),m.Point(9.04f,2.44f,-95),.065f,.065f,Galv);
            RescueRing(m,9.03f,2.08f,-95);
        }
    }
}

