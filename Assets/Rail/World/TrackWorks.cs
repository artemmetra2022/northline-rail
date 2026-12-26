using UnityEngine;
using static RailSim.SceneryMesh;

namespace RailSim
{
    internal static class TrackWorks
    {
        static readonly Color32 Rust = Paint(0x754F39, TrackScan35.Upright);
        static readonly Color32 Chrome = Paint(0xB2B4B1, Steel);
        static readonly Color32 Wire = Paint(0x3B3730, Steel);
        static readonly Color32 Grey = Paint(0xA6A39C, Stone);
        static readonly Color32 Ceramics = Paint(0x553832, Glass);

        static Vector3 Offset(TrackPose frame, float x, float y)
        {
            return frame.Position + frame.Rotation * new Vector3(x, y, 0);
        }

        static void Profile(SceneryMesh m, TrackPose a, TrackPose b, float x0, float y0,
            float x1, float y1, Color32 colour)
        {
            m.Face(Offset(a,x0,y0), Offset(b,x0,y0), Offset(b,x1,y1), Offset(a,x1,y1), colour);
        }

        internal static void Line(SceneryMesh m, RailRoute route, int start, bool crossing=false)
        {
            TrackPose a = route.At(start);
            for (int d = 2; d <= 100; d += 2)
            {
                TrackPose b = route.At(start + d);
                var ballast = Paint(0x766D64, TrackScan35.Bed);
                Profile(m, a,b,-2.65f,-.79f,-1.62f,-.24f, ballast);
                Profile(m, a,b,-1.62f,-.24f,1.62f,-.24f,ballast);
                Profile(m, a,b,1.62f,-.24f,2.65f,-.79f,ballast);
                for (int side = -1; side <= 1; side += 2)
                {
                    if(crossing && side==1 && PassingAlignment.FrogCell(start+d-1))continue;
                    // The running faces are 1520 mm apart, railhead width is 74 mm.
                    float x = side * .797f;
                    Profile(m,a,b,x-.077f,-.16f,x+.077f,-.16f,Rust);
                    Profile(m,a,b,x-.01f,-.16f,x-.01f,-.04f,Rust);
                    Profile(m,a,b,x-.037f,-.04f,x-.037f,0,Rust);
                    Profile(m,a,b,x-.037f,0,x+.037f,0,Chrome);
                    Profile(m,a,b,x+.037f,0,x+.037f,-.04f,Rust);
                    Profile(m,a,b,x+.01f,-.04f,x+.01f,-.16f,Rust);
                }
                a = b;
            }
            for (int i = 0; i < 160; i++)
            {
                m.Frame(route.At(start + (i + .5f) * .625f));
                m.Box(0,-.224f,0,2.71f,.108f,.25f, i % 7 == 0 ? Paint(0x8B8479, TrackScan35.Tie) : TrackScan35.Finish(Grey, TrackScan35.Tie));
            }
            for (int d = start; d < start + 100; d += 50)
                Catenary(m, route, d);
        }

        static void Catenary(SceneryMesh m, RailRoute route, int d)
        {
            TrackPose a = route.At(d), b = route.At(d + 50);
            m.Frame(a);
            float x = (d % 100 == 0) ? .21f : -.21f;
            if(d>=-300&&d<=100){
                foreach(float post in new[]{-15.15f,9.65f}){m.Box(post,3.65f,0,.24f,8.95f,.25f,Grey);m.Box(post,.03f,0,.44f,1.7f,.44f,Grey);}
                m.Box(-2.75f,8.03f,0,25.08f,.23f,.23f,Grey);
                m.Beam(m.Point(x,8.0f,0),m.Point(x,6.12f,0),.035f,.035f,Wire);
                m.Beam(m.Point(-4.64f+x,8.0f,0),m.Point(-4.64f+x,6.12f,0),.035f,.035f,Wire);
            }else{
            m.Box(-3.45f,3.8f,0,.26f,9.3f,.26f,Grey);
            m.Box(-3.45f,.04f,0,.44f,1.68f,.44f,Paint(0x666762,Stone));
            m.Box(-3.45f,.52f,0,.45f,.25f,.45f,Paint(0xEEEEEB));
            m.Box(-1.48f,7.53f,0,4,.075f,.075f,Wire);
            m.Beam(m.Point(-3.45f,5.25f),m.Point(-.42f,7.53f),.085f,.085f,Wire);
            m.Beam(m.Point(-1.6f,6.65f),m.Point(x,6.12f),.045f,.045f,Wire);
            for (int i = 0; i < 5; i++)
                m.Box(-2.87f + .09f*i,7.53f,0,.05f,.24f,.24f,Ceramics);
            }
            Vector3 previous = Offset(a,x,7.5f);
            Vector3 from = Offset(a,x,6.1f), to = Offset(b,-x,6.1f);
            m.Beam(from,to,.022f,.022f,Wire);
            for (int i = 1; i <= 6; i++)
            {
                float t = i / 6f;
                Vector3 contact = Vector3.Lerp(from,to,t);
                Vector3 support = contact + Vector3.up * (1.4f - 3.5f * t * (1 - t));
                m.Beam(previous,support,.025f,.025f,Wire);
                m.Beam(contact,support,.014f,.014f,Wire);
                previous = support;
            }
        }

        internal static void CloseDetails(SceneryMesh m, RailRoute route, int start)
        {
            for (int i = 0; i < 160; i++)
            {
                m.Frame(route.At(start + (i + .5f) * .625f));
                for (int side = -1; side <= 1; side += 2)
                {
                    float rail = side * .797f;
                    m.Box(rail,-.165f,0,.34f,.018f,.18f,TrackScan35.Finish(Wire,TrackScan35.Clip));
                    for (int clip = -1; clip <= 1; clip += 2)
                    {
                        float x = rail + .098f * clip;
                        Vector3 a = m.Point(x-.038f,-.129f,-.046f);
                        Vector3 b = m.Point(x-.038f,-.129f,.046f);
                        Vector3 c = m.Point(x+.038f,-.129f,.046f);
                        Vector3 d = m.Point(x+.038f,-.129f,-.046f);
                        Vector3 down = Vector3.down * .035f;
                        m.Face(a,b,c,d,TrackScan35.Finish(Rust,TrackScan35.ClipRust));
                        m.Face(a+down,a,d,d+down,TrackScan35.Finish(Wire,TrackScan35.Clip));
                        m.Face(c+down,c,b,b+down,TrackScan35.Finish(Wire,TrackScan35.Clip));
                    }
                }
            }
        }
    }
}
