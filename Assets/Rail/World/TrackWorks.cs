using UnityEngine;
using static RailSim.SceneryMesh;

namespace RailSim
{
    internal static class TrackWorks
    {
        static readonly Color32 Rust = Paint(0x6F6B65, TrackFinish71.Upright);
        static readonly Color32 Chrome = Paint(0xC0C6C9, TrackFinish71.Crown);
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
                    Profile(m, a,b,-1.62f,-.24f,1.62f,-.24f,ballast);
                    Profile(m, a,b,1.62f,-.24f,2.65f,-.79f,ballast);
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    if(crossing && side==1 && PassingAlignment.FrogCell(start+d-1))continue;
                    // 1520 mm working faces; match the 76 mm section in both insertions.
                    float crown=forest?.038f:.037f;
                    float x=side*(.760f+crown);
                    Profile(m,a,b,x-.077f,-.16f,x+.077f,-.16f,Rust);
                    Profile(m,a,b,x-.01f,-.16f,x-.01f,-.04f,Rust);
                    Profile(m,a,b,x-crown,-.04f,x-crown,0,Rust);
                    Profile(m,a,b,x-crown,0,x+crown,0,Chrome);
                    Profile(m,a,b,x+crown,0,x+crown,-.04f,Rust);
                    Profile(m,a,b,x+.01f,-.04f,x+.01f,-.16f,Rust);
                }
                a = b;
            }
            for (int i = 0; i < (forest?175:160); i++)
            {
                float centre=start+(i+.5f)*(forest?4f/7:.625f);
                if(forest&&Junction45.NearSite(centre,.124f))continue;
                m.Frame(route.At(centre));
                // The distant sleeper keeps its exact top face, pitch and ballast footprint.
                if(m.lowWire61){
                    m.Face(m.Point(-1.355f,-.17f,-.125f),m.Point(-1.355f,-.17f,.125f),
                           m.Point(1.355f,-.17f,.125f),m.Point(1.355f,-.17f,-.125f),
                           i%7==0?Paint(0x928D83,TrackFinish71.Tie):TrackFinish71.Finish(Grey,TrackFinish71.Tie));
                    continue;
                }
                m.Box(0,-.224f,0,2.71f,.108f,.25f, i % 7 == 0 ? Paint(0x928D83, TrackFinish71.Tie) : TrackFinish71.Finish(Grey, TrackFinish71.Tie));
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
                    // Short-range contact occlusion, painted into the existing close-detail batch.
                    for(int edge=-1;edge<=1;edge+=2){
                        float a=rail+edge*.163f,b=rail+edge*.225f;
                        var lo=Paint(0x494846,Stone);var hi=Paint(0x999892,Stone);
                        m.FacePaint(m.Point(a,-.168f,-.094f*edge),m.Point(a,-.168f,.094f*edge),
                            m.Point(b,-.168f,.094f*edge),m.Point(b,-.168f,-.094f*edge),lo,lo,hi,hi);
                    }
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
