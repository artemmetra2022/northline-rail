using UnityEngine;
using static RailSim.SceneryMesh;

namespace RailSim
{
    internal static class Countryside
    {
        static readonly float[] Widths = { -320,-205,-140,-104,-80,-60,-43,-30,-20,-12,-6,-2,2,6,12,20,30,43,60,80,104,140,205,320 };
        static readonly int[] Pines = { 0x254839, 0x34523A, 0x45613E, 0x315042, 0x3D5C49 };
        static readonly int[] Birch = { 0x6C8339, 0x91A44A, 0x829944, 0x6E913B, 0xB1AA42 };
        static readonly int[] Houses = { 0xDFC59D, 0xE8DABB, 0x899BA1, 0xA37652 };
        static readonly int[] Roofs = { 0x675851, 0x884331, 0x495960, 0x476259 };
        static readonly Color32 WaterColour = Paint(0x2D7288, Water);

        static bool StationArea(float d)
        {
            return (d >= -230 && d < 145) || (d >= 2760 && d < 3145);
        }

        static float Elevation(float x, float d)
        {
            float radius = Mathf.Abs(x);
            if (radius <= 12) return -.72f;
            if (x >= 20 && x <= 104 && d > 2280 && d < 2790) return -3.2f;
            float wave = Mathf.PerlinNoise(500 + x * .014f,500 + d * .007f);
            float ridge = Mathf.Clamp01((radius - 35) / 230);
            return -.72f + (radius - 12) * .047f * wave + ridge * (9 + 60 * wave);
        }

        static Vector3 Ground(TrackPose frame, float x, float d)
        {
            return frame.Position + frame.Rotation * Vector3.right * x + Vector3.up * Elevation(x,d);
        }

        internal static void Section(SceneryMesh m, RailRoute route, int start)
        {
            var random = new System.Random(start + 5216);
            for (int d = start; d < start + 100; d += 10)
            {
                TrackPose a = route.At(d), b = route.At(d+10);
                for (int i = 0; i < Widths.Length-1; i++)
                {
                    float x = Widths[i], next = Widths[i+1];
                    float radius = Mathf.Abs((x + next) / 2);
                    int colour = radius > 115 ? 0x486658 : radius > 28 ? 0x657947 : 0x899052;
                    if (radius < 5) colour = 0x958565;
                    m.Face(Ground(a,x,d),Ground(b,x,d+10),Ground(b,next,d+10),Ground(a,next,d),Paint(colour,Stone));
                }
                if (d >= 2280 && d < 2790)
                {
                    Vector3 left = Vector3.right * 12 + Vector3.down * 1.6f;
                    Vector3 right = Vector3.right * 140 + Vector3.down * 1.6f;
                    m.Face(a.Position + a.Rotation * left, b.Position + b.Rotation * left,
                        b.Position + b.Rotation * right,a.Position + a.Rotation * right, WaterColour);
                }
            }
            for (int i = 0; i < 145; i++)
            {
                int side = random.Next(2) == 0 ? 1 : -1;
                float d = start + (float)random.NextDouble() * 100;
                float offset = Mathf.Lerp(8,117,Mathf.Pow((float)random.NextDouble(),1.7f));
                if (Mathf.Abs(d - 128) < 20 && offset < 100) continue;
                if (StationArea(d) && offset < 36) continue;
                if (side > 0 && d >= 2270 && d <= 2800 && offset > 10) continue;
                if (side < 0 && d >= 560 && d < 980 && offset < 46) continue;
                float x = offset * side;
                Vector3 ground = Ground(route.At(d),x,d);
                float height = random.Next(70,174) * .1f;
                Tree(m,ground,height,random,offset > 58);
            }
            if (start >= 550 && start < 950)
            {
                for (int i = 0; i < 5; i++)
                {
                    float d = start + i * 20 + 8;
                    m.Frame(route.At(d));
                    House(m,-random.Next(18,30),random);
                }
            }
            if (start == 2450 || start == 2650)
            {
                m.Frame(route.At(start + 38));
                m.Box(62,-1.47f,0,1.8f,.55f,6,Paint(0xE2DFD7));
                m.Box(62,2,0,.09f,6.6f,.09f,Paint(0x434350));
                Vector3 tip = m.Point(62,5.25f), foot = m.Point(62,-.8f), stern = m.Point(62,-.8f,-2.8f);
                m.Triangle(tip,foot,stern,Paint(0xF5F1CF));
                m.Triangle(stern,foot,tip,Paint(0xF5F1CF));
            }
            if (start == 50)
            {
                m.Frame(route.At(128));
                Overpass(m);
            }
            if (start == -350 || start == 3550)
            {
                m.Frame(route.At(start + 50));
                Portal(m);
            }
        }

        static void Overpass(SceneryMesh m)
        {
            var concrete = Paint(0xA69F91,Stone);
            var metal = Paint(0x485C64,Steel);
            var rail = Paint(0xAE5B35,Steel);
            m.Box(0,10.05f,0,114,.64f,11.4f,concrete);
            m.Box(0,9.44f,0,116,.84f,9.8f,metal);
            for (int side = -1; side <= 1; side += 2)
            {
                m.Box(side*77,4.35f,0,40,12,11.4f,concrete);
                for (int facing = -1; facing <= 1; facing += 2)
                {
                    Vector3 a = m.Point(side*57,-2,facing*18);
                    Vector3 b = m.Point(side*57,10.36f,facing*5.7f);
                    Vector3 c = m.Point(side*97,10.36f,facing*5.7f);
                    Vector3 d = m.Point(side*97,-2,facing*18);
                    var sod = Paint(0x688047,Stone);
                    if (side == facing) m.Face(d,c,b,a,sod);
                    else m.Face(a,b,c,d,sod);
                }
                for (int support = 0; support < 3; support++)
                {
                    int x = side * (9 + support*20);
                    m.Box(x,3.98f,0,1.42f,10.32f,7.88f,concrete);
                    m.Box(x,8.52f,0,2.4f,.94f,10,concrete);
                }
                float z = side*5.45f;
                m.Box(0,10.53f,z,116,.35f,.48f,concrete);
                m.Box(0,11.41f,z,116,.09f,.09f,rail);
                m.Box(0,11.07f,z,116,.055f,.055f,metal);
                for (int x = -56; x <= 56; x += 2)
                    m.Box(x,11,z,.067f,.83f,.067f,metal);
            }
        }

        static void Portal(SceneryMesh m)
        {
            var concrete = Paint(0x848078,Stone);
            var hillside = Paint(0x47604A,Stone);
            m.Box(0,4.2f,0,8.4f,10.5f,.5f,Paint(0x0C1017));
            m.Box(0,9.78f,0,18,1.8f,5,concrete);
            for (int side = -1; side <= 1; side += 2)
            {
                m.Box(side*6.28f,4.03f,0,4.38f,10.1f,5,concrete);
                Vector3 ridge = m.Point(side*23,29);
                Vector3 basePoint = m.Point(side*140,-1);
                Vector3 near = m.Point(side*8,-1);
                Vector3 cap = m.Point(side*8,10);
                m.Face(near,cap,ridge,basePoint,hillside);
                m.Face(basePoint,ridge,cap,near,hillside);
                m.Face(cap,ridge,m.Point(-side*23,29),m.Point(-side*8,10),hillside);
            }
        }

        static void Tree(SceneryMesh m, Vector3 bottom, float height, System.Random rng, bool distant)
        {
            bool birch = rng.Next(4) == 0;
            var leaves = Paint(birch ? Birch[rng.Next(Birch.Length)] : Pines[rng.Next(Pines.Length)]);
            var trunk = Paint(birch ? 0xCECBB3 : 0x514638);
            m.Beam(bottom - Vector3.up,bottom + Vector3.up * (height * .57f),.28f,.28f,trunk);
            int layers = distant ? 1 : birch ? 2 : 3;
            int sides = distant ? 6 : 12;
            float offset = (float)rng.NextDouble() * 6;
            for (int layer = 0; layer < layers; layer++)
            {
                float t = layer / (float)layers;
                Vector3 centre = bottom + Vector3.up * (height * (.24f + t * .6f));
                float crown = (.76f - t * .6f) / (layers - layer);
                if (layers - layer > 1) crown *= 1.65f;
                Vector3 top = centre + Vector3.up * (height * crown);
                float radius = height * (birch ? .245f : .158f) * (1 - .65f*t);
                for (int i = 0; i < sides; i++)
                {
                    float a = offset + i * Mathf.PI * 2 / sides;
                    float b = offset + (i+1) * Mathf.PI * 2 / sides;
                    float ra = (i%2 == 0 ? 1 : .79f) * radius;
                    float rb = (i%2 == 0 ? .79f : 1) * radius;
                    Vector3 first = centre + new Vector3(Mathf.Cos(a), (i%2) * .32f, Mathf.Sin(a)) * ra;
                    Vector3 next = centre + new Vector3(Mathf.Cos(b), ((i+1)%2) * .32f, Mathf.Sin(b)) * rb;
                    if (birch && !distant)
                    {
                        Vector3 ring = centre + (top - centre) * .55f;
                        Vector3 upperA = ring + (first - centre) * .93f;
                        Vector3 upperB = ring + (next - centre) * .93f;
                        m.Face(first,upperA,upperB,next,leaves);
                        m.Triangle(upperA,top,upperB,leaves);
                    }
                    else
                        m.Triangle(first,top,next,leaves);
                }
                offset += 1.08f;
            }
        }

        static void House(SceneryMesh m, float x, System.Random random)
        {
            Color32 wall = Paint(Houses[random.Next(Houses.Length)],Stone);
            Color32 slate = Paint(Roofs[random.Next(Roofs.Length)]);
            m.Box(x,1,0,8,4,11,wall);
            m.Face(m.Point(x-4.5f,3,-6),m.Point(x-4.5f,3,6),m.Point(x,5.5f,6),m.Point(x,5.5f,-6),slate);
            m.Face(m.Point(x,5.5f,-6),m.Point(x,5.5f,6),m.Point(x+4.5f,3,6),m.Point(x+4.5f,3,-6),slate);
            m.Triangle(m.Point(x-4,3,-5.5f),m.Point(x,5.5f,-5.5f),m.Point(x+4,3,-5.5f),wall);
            m.Triangle(m.Point(x+4,3,5.5f),m.Point(x,5.5f,5.5f),m.Point(x-4,3,5.5f),wall);
            m.Box(x+1.6f,4.6f,-3,.64f,2.1f,.6f,Paint(0x885B4C));
            for (int z = -4; z <= 4; z += 4)
            {
                m.Box(x+4.03f,1.25f,z,.18f,1.82f,1.66f,Paint(0xF5F2DF));
                m.Box(x+4.13f,1.25f,z,.04f,1.62f,1.46f,Paint(0x344653,Glass));
                m.Box(x+4.17f,1.25f,z,.05f,1.68f,.08f,Paint(0xF5F2DF));
            }
            m.Box(-12,.01f,0,.15f,1.42f,20,slate);
            for (int z = -10; z < 10; z += 5)
                m.Box(-12,.03f,z,.29f,1.6f,.3f,Paint(0x998F7D));
        }

        internal static void Verge(SceneryMesh m, RailRoute route, int start)
        {
            var random = new System.Random(start + 978);
            for (int i = 0; i < 380; i++)
            {
                float d = start + (float)random.NextDouble() * 100;
                float x = random.Next(29,80) * .1f * (random.Next(2) == 0 ? -1 : 1);
                if (StationArea(d) && x > 0) continue;
                m.Frame(route.At(d));
                float h = random.Next(14,49) * .01f;
                var colour = Paint(random.Next(3) == 0 ? 0xB0A464 : 0x647738);
                m.Triangle(m.Point(x-.12f,-.75f),m.Point(x+.04f,h-.72f),m.Point(x+.09f,-.75f),colour);
                m.Triangle(m.Point(x,-.75f,-.12f),m.Point(x,h-.63f,-.04f),m.Point(x,-.75f,.15f),colour);
            }
        }
    }
}
