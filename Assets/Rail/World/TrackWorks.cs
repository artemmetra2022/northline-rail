using UnityEngine;
using static RailSim.SceneryMesh;

namespace RailSim
{
    internal static class TrackWorks
    {
        static readonly Color32 Wire = Paint(0x42413E, Steel);
        static readonly Color32 Grey = Paint(0xB0ACA0, Stone);

        static Vector3 Offset(TrackPose frame, float x, float y)
        {
            return frame.Position + frame.Rotation * new Vector3(x, y, 0);
        }

        static void Profile(SceneryMesh m, TrackPose a, TrackPose b, float x0, float y0,
            float x1, float y1, Color32 colour)
        {
            m.Face(Offset(a,x0,y0), Offset(b,x0,y0), Offset(b,x1,y1), Offset(a,x1,y1), colour);
        }

        // Encode the rail frame in spare RGB bytes, not a second vertex stream.
        // Only these tagged surfaces opt in. Switches, station inserts and
        // irregular sleepers keep the unmodified TrackFinish71 mesh protocol.
        const byte Bed78=103, Tie78=53, Crown78=154, Web78=4;
        static readonly Color32 Foot = new Color32(0,0,0,Web78);
        static void Web(SceneryMesh m,TrackPose a,TrackPose b,float x,float y0,float y1)
        {
            Color32 At(float y)=>new Color32((byte)Mathf.RoundToInt((y+.16f)*1500),0,0,Web78);
            var lo=At(y0);var hi=At(y1);
            m.FacePaint(Offset(a,x,y0),Offset(b,x,y0),Offset(b,x,y1),Offset(a,x,y1),lo,lo,hi,hi);
        }
        static void Bed(SceneryMesh m, TrackPose a, TrackPose b, int d, bool forest)
        {
            // Phase is in tenths of a sleeper pitch. Both 160 and 175 sleepers
            // span exactly 100 m, so the phase closes at every module boundary.
            int step=forest?35:32;
            byte start=(byte)((d/2-1)*step%10), end=(byte)(start+step);
            byte pitch=(byte)(forest?1:0);
            m.FacePaint(Offset(a,-1.62f,-.24f),Offset(b,-1.62f,-.24f),
                        Offset(b,1.62f,-.24f),Offset(a,1.62f,-.24f),
                        new Color32(0,start,pitch,Bed78),new Color32(0,end,pitch,Bed78),
                        new Color32(255,end,pitch,Bed78),new Color32(255,start,pitch,Bed78));
        }

        static Color32 Crown(byte edge,Vector3 right) => new Color32(edge,
            (byte)Mathf.RoundToInt(127+right.x*126),(byte)Mathf.RoundToInt(127+right.z*126),Crown78);

        static void Sleeper(SceneryMesh m,bool darker)
        {
            byte tint=(byte)(darker?0:255);
            var a=m.Point(-1.355f,-.17f,-.125f);var b=m.Point(-1.355f,-.17f,.125f);
            var c=m.Point(1.355f,-.17f,.125f);var d=m.Point(1.355f,-.17f,-.125f);
            m.FacePaint(a,b,c,d,new Color32(0,0,tint,Tie78),new Color32(0,255,tint,Tie78),
                        new Color32(255,255,tint,Tie78),new Color32(255,0,tint,Tie78));
            if(m.lowWire61)return;
            var colour=darker?Paint(0x928D83,TrackFinish71.Tie):TrackFinish71.Finish(Grey,TrackFinish71.Tie);
            Vector3 h=m.Point(0,-.17f)-m.Point(0,-.278f);
            m.Face(a-h,d-h,c-h,b-h,colour);
            m.Face(a-h,a,d,d-h,colour);m.Face(d-h,d,c,c-h,colour);
            m.Face(c-h,c,b,b-h,colour);m.Face(b-h,b,a,a-h,colour);
        }

        internal static void Line(SceneryMesh m, RailRoute route, int start, bool crossing=false,bool overhead=true,bool forest=false)
        {
            TrackPose a = route.At(start);
            for (int d = 2; d <= 100; d += 2)
            {
                TrackPose b = route.At(start + d);
                // Both module boundaries are even-metre joints. Keep the wire
                // continuous, but exclude rail, roadbed and sleepers under the GLB.
                if(forest&&Junction45.NearSite(start+d-1,0)){a=b;continue;}
                if(forest&&Junction45.NearSite(start+d-1,6)){
                    TrackFinish71.Join(m,a,b,TrackFinish71.Mix(start+d-2),TrackFinish71.Mix(start+d));
                }else{
                    var ballast = Paint(0x7F7871, TrackFinish71.Bed);
                    Profile(m, a,b,-2.65f,-.79f,-1.62f,-.24f, ballast);
                    Bed(m,a,b,d,forest);
                    Profile(m, a,b,1.62f,-.24f,2.65f,-.79f,ballast);
                }
                Vector3 rightA=a.Rotation*Vector3.right,rightB=b.Rotation*Vector3.right;
                for (int side = -1; side <= 1; side += 2)
                {
                    if(crossing && side==1 && PassingAlignment.FrogCell(start+d-1))continue;
                    // 1520 mm working faces; match the 76 mm section in both insertions.
                    float crown=forest?.038f:.037f;
                    float x=side*(.760f+crown);
                    Profile(m,a,b,x-.077f,-.16f,x+.077f,-.16f,Foot);
                    Web(m,a,b,x-.01f,-.16f,-.04f);
                    Web(m,a,b,x-crown,-.04f,0);
                    m.FacePaint(Offset(a,x-crown,0),Offset(b,x-crown,0),
                                Offset(b,x+crown,0),Offset(a,x+crown,0),
                                Crown(0,rightA),Crown(0,rightB),Crown(255,rightB),Crown(255,rightA));
                    Web(m,a,b,x+crown,0,-.04f);
                    Web(m,a,b,x+.01f,-.04f,-.16f);
                }
                a = b;
            }
            for (int i = 0; i < (forest?175:160); i++)
            {
                float centre=start+(i+.5f)*(forest?4f/7:.625f);
                if(forest&&Junction45.NearSite(centre,.124f))continue;
                m.Frame(route.At(centre));
                Sleeper(m,i%7==0);
            }
            if(overhead)for (int d = start; d < start + 100; d += 50)
                Catenary.Main(m, route, d);
        }

        internal static void CloseDetails(SceneryMesh m, RailRoute route, int start)
        {
            for (int i = 0; i < 160; i++)
            {
                m.Frame(route.At(start + (i + .5f) * .625f));
                for (int side = -1; side <= 1; side += 2)
                {
                    float rail = side * .797f;
                    // Occlusion now follows the seat in Corridor, not raised decals.
                    m.Box(rail,-.165f,0,.34f,.018f,.18f,TrackFinish71.Finish(Wire,TrackFinish71.Clip));
                    for (int clip = -1; clip <= 1; clip += 2)
                    {
                        float x = rail + .098f * clip;
                        Vector3 a = m.Point(x-.038f,-.129f,-.046f);
                        Vector3 b = m.Point(x-.038f,-.129f,.046f);
                        Vector3 c = m.Point(x+.038f,-.129f,.046f);
                        Vector3 d = m.Point(x+.038f,-.129f,-.046f);
                        Vector3 down = Vector3.down * .035f;
                        m.Face(a,b,c,d,Paint(0x776957,TrackFinish71.ClipRust));
                        m.Face(a+down,a,d,d+down,TrackFinish71.Finish(Wire,TrackFinish71.Clip));
                        m.Face(c+down,c,b,b+down,TrackFinish71.Finish(Wire,TrackFinish71.Clip));
                    }
                }
            }
        }
    }
}
