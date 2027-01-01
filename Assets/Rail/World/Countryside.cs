using UnityEngine;
using static RailSim.SceneryMesh;

namespace RailSim
{
    internal static class Countryside
    {
        static readonly float[] Widths = { -320,-205,-140,-104,-80,-60,-43,-30,-20,-12,-6,-2,2,6,12,20,30,43,60,80,104,140,205,320 };
        // Separate lattice beyond the junction. The old terrain retains its
        // exact sample points. Both roads share rows at equal chainage.
        static readonly float[] North=NorthWidths();
        static readonly int[] edges68={0,System.Array.IndexOf(North,-900f),
            System.Array.IndexOf(North,-320f),System.Array.IndexOf(North,320f),
            System.Array.IndexOf(North,900f),North.Length-1};
        static float[] NorthWidths(){
            var widths=new System.Collections.Generic.SortedSet<float>(Widths);
            for(int i=-2004;i<=2004;i+=12)widths.Add(i);
            var result=new float[widths.Count];widths.CopyTo(result);return result;
        }
        // All lattice edges are integral metres. A floor lookup picks the same
        // lower edge as BinarySearch, including points exactly on an edge.
        static readonly ushort[] narrowLane=LaneIndex(Widths), wideLane=LaneIndex(North);
        static ushort[] LaneIndex(float[] widths)
        {
            int origin=(int)widths[0],last=(int)widths[widths.Length-1];
            var lookup=new ushort[last-origin+1];
            int i=0;
            for(int x=origin;x<=last;x++){
                while(i<widths.Length-2 && widths[i+1]<=x)i++;
                lookup[x-origin]=(ushort)i;
            }
            return lookup;
        }
        static readonly int[] Pines = { 0x254839, 0x34523A, 0x45613E, 0x315042, 0x3D5C49 };
        static readonly int[] Birch = { 0x6C8339, 0x91A44A, 0x829944, 0x6E913B, 0xB1AA42 };
        static readonly int[] Houses = { 0xDFC59D, 0xE8DABB, 0x899BA1, 0xA37652 };
        static readonly int[] Roofs = { 0x675851, 0x884331, 0x495960, 0x476259 };
        static readonly Color32 WaterColour = Paint(0x2D7288, Water);

        static bool StationArea(float d)
        {
            return (d >= -230 && d < 145) || (d >= 2760 && d < 3145) || (d>=5225 && d<5455);
        }

        // A wide row contains hundreds of samples. The arm separation,
        // frame and shoulder depend on the row, not the lateral coordinate.
        readonly struct RidgeRow {
            readonly float d,cs,shoulder,blend;
            internal readonly float east;
            internal RidgeRow(float d){
                this.d=d;east=Junction45.East(d);
                cs=Mathf.Cos(Junction45.Heading(d));
                shoulder=(d>6750&&d<7700)||Junction45.NearSite(d,38)?48:27;
                blend=Ease((d-Junction45.Toe)/95);
            }
            internal float Height(float x){
                float lateral=Mathf.Abs(Mathf.Abs(x)-east)*cs;
                float relief=Ease((lateral-shoulder)/175);
                float rise=relief==0?0:relief*(14+49*Mathf.PerlinNoise(384+x*.009f,222+d*.006f));
                if(blend>=1)return -.72f+rise;
                return Mathf.Lerp(Elevation(x,Junction45.Toe),-.72f+rise,blend);
            }
        }
        static float Elevation(float x, float d,bool originalLake=true)
        {
            float radius = Mathf.Abs(x);
            if(d>Junction45.Toe)return new RidgeRow(d).Height(x);
            if (radius <= 12) return -.72f;
            if (originalLake && x >= 20 && x <= 104 && d > 2280 && d < 2790) return -3.2f;
            float wave = Mathf.PerlinNoise(500 + x * .014f,500 + d * .007f);
            float ridge = Mathf.Clamp01((radius - 35) / 230);
            float ground=-.72f+(radius-12)*.047f*wave+ridge*(9+60*wave);
            // Flatten only the inland half, feathering outside both throats.
            if(x<0&&d>3070&&d<5290&&radius<186){
                float cut=Ease((d-3070)/90)*Ease((5290-d)/90)*Ease((186-radius)/46);
                ground=Mathf.Lerp(ground,-.72f,cut);
            }
            if(x<15 || d<4790 || d>5950)return ground;
            // A broad inlet, not a rectangular trench. Low water mesh extends
            // under the land, so the land surface itself defines the shoreline.
            float mouth=Mathf.Clamp01((d-4790)/240)*Mathf.Clamp01((5950-d)/240);
            float shore=23+4*Mathf.Sin(d*.014f)+3*Mathf.Cos(d*.022f);
            float water=Mathf.Clamp01((x-shore)/11)*mouth;
            return Mathf.Lerp(ground,-3.4f,water);
        }

        static float Ease(float a){a=Mathf.Clamp01(a);return a*a*(3-2*a);}
        internal static float LandHeight(float x,float s)
        {
            if(x<=12 || s<2280||s>2790 || x>=140)return Elevation(x,s);
            // The original lake was one rectangular excavation with a straight green bank.
            // Retain every rail/catenary/station point; reshape only the bank east of the line.
            float land=Elevation(x,s,false),near=21.4f+5.8f*Mathf.Sin((s-2252)*.028f)+3.1f*Mathf.Sin((s-2347)*.071f);
            float far=109+9*Mathf.Sin((s-2291)*.025f)+6*Mathf.Cos((s-2284)*.053f);
            float mouth=Ease((s-2280)/35)*Ease((2790-s)/46);
            float cut=Ease((x-near+5.0f)/11)*Ease((far+10-x)/21)*mouth;
            return Mathf.Lerp(land,-3.15f-.42f*Mathf.Sin(s*.017f)*Mathf.Sin(x*.063f),cut);
        }
        static float BankWeight(float x,float s,float height)
        {
            if(x<12||!(s>=2280&&s<=2790 || s>=4790&&s<=5950))return 0;
            float relative=height+1.6f;
            // Exposure band crossing water level. Deep submerged ground may remain stony.
            return 1-Ease((relative+.18f)/1.13f);
        }
        static Vector3 Ground(TrackPose frame, float x, float d)
        {
            return frame.Position + frame.Rotation * Vector3.right * x + Vector3.up * Elevation(x,d);
        }

        // A 10 m row is generated once per route, not once per scattered prop.
        // Weak ownership lets test worlds/editor play sessions release their own grids.
        sealed class LandRow{
            internal readonly Vector3[] P;
            internal readonly Color32[] C;
            internal LandRow(int count){P=new Vector3[count];C=new Color32[count];}
        }
        sealed class Lattice
        {
            readonly LandRow[] rows=new LandRow[Junction45.LandEnd/10+122];
            internal LandRow Get(RailRoute route,float d,bool wide)
            {
                int slot=System.Math.Max(0,System.Math.Min((int)(d/10)+110,rows.Length-1));
                float s=(slot-110)*10;
                if(wide&&s==Junction45.Toe)slot=rows.Length-1;
                var row=rows[slot];if(row!=null)return row;
                var lanes=wide?North:Widths;
                row=rows[slot]=new LandRow(lanes.Length);
                var frame=route.At(s);
                var axis=frame.Rotation*Vector3.right;
                var ridge=s>Junction45.Toe?new RidgeRow(s):default;
                for(int k=0;k<lanes.Length;k++){
                    float x=lanes[k],height=s>Junction45.Toe?ridge.Height(x):LandHeight(x,s);
                    row.C[k]=Biome(x,s,ridge.east,height);
                    if(wide&&s==Junction45.Toe&&Mathf.Abs(x)<320){
                        // Interpolate the exact last legacy edge to avoid cracks.
                        int j=0;while(Widths[j+1]<x)j++;
                        height=Mathf.Lerp(LandHeight(Widths[j],s),LandHeight(Widths[j+1],s),
                            (x-Widths[j])/(Widths[j+1]-Widths[j]));
                    }
                    row.P[k]=frame.Position+axis*x+Vector3.up*height;
                }
                return row;
            }
        }
        static readonly System.Runtime.CompilerServices.ConditionalWeakTable<RailRoute,Lattice> grids=new System.Runtime.CompilerServices.ConditionalWeakTable<RailRoute,Lattice>();
        static readonly System.Runtime.CompilerServices.ConditionalWeakTable<RailRoute,Lattice>.CreateValueCallback createGrid=NewGrid;
        static Lattice NewGrid(RailRoute ignored)=>new Lattice();

        // Match EXACTLY the two triangles submitted by SceneryMesh.Face,
        // rather than sampling smooth Perlin at the prop position (which need
        // not lie on the actual 10 m terrain lattice). Local fractional chainage
        // is interpolated along each lane; the returned Vector3 is world space.
        internal static Vector3 Surface(RailRoute route,float x,float d)
            =>new Sampler(route).Surface(x,d);

        // A scatter pass owns one sampler. Do not repeatedly lock the weak
        // route table for thousands of roots planted in the same three rows.
        internal readonly struct Sampler {
            readonly RailRoute route;
            readonly Lattice grid;
            internal Sampler(RailRoute route){
                this.route=route;
                grid=grids.GetValue(route,createGrid);
            }
            internal Vector3 Surface(float x,float d)
            {
                bool wide=d>=Junction45.Toe;var lanes=wide?North:Widths;
                x=Mathf.Clamp(x,lanes[0],lanes[lanes.Length-1]);
                int k=(wide?wideLane:narrowLane)[Mathf.FloorToInt(x)-(int)lanes[0]];
                float x0=lanes[k],x1=lanes[k+1],d0=Mathf.Floor(d/10)*10;
                float u=(x-x0)/(x1-x0),v=(d-d0)/10;
                var a=grid.Get(route,d0,wide);var b=grid.Get(route,d0+10,wide);var lo=a.P[k];var hi=b.P[k+1];
                if(u<=v)return lo*(1-v)+b.P[k]*(v-u)+hi*u;
                return lo*(1-u)+hi*v+a.P[k+1]*(u-v);
            }
        }
        internal static Vector3 Waterline(RailRoute route,float x,float d)
        {
            float d0=Mathf.Floor(d/10)*10,x0=12,x1=d>=4790?320:140;
            float u=Mathf.Clamp01((x-x0)/(x1-x0)),v=(d-d0)/10;var a=route.At(d0);var b=route.At(d0+10);
            Vector3 P(TrackPose frame,float across)=>frame.Position+frame.Rotation*new Vector3(across,-1.6f,0);
            var lo=P(a,x0);var hi=P(b,x1);
            return u<=v?lo*(1-v)+P(b,x0)*(v-u)+hi*u:lo*(1-u)+hi*v+P(a,x1)*(u-v);
        }
        static readonly Color32 NearSoil=Paint(0x928568,65), Meadow=Paint(0x84905E,65),Moss=Paint(0x6E8255,65),
            ShadowSoil=Paint(0x58694A,65),RockFace=Paint(0x747767,65),ShoreSilt=Paint(0x797665,65);
        static Color32 Tint(Color32 a,Color32 b,float t)
        {t=Mathf.Clamp01(t);return new Color32((byte)(a.r+(b.r-a.r)*t),(byte)(a.g+(b.g-a.g)*t),(byte)(a.b+(b.b-a.b)*t),65);}
        static Color32 Biome(float x,float s,float east,float height)
        {
            // Patch size is in metres. Shared vertices obtain identical colours,
            // so neighbouring 100-m landscape chunks do not form coloured stripes.
            float radius=Mathf.Abs(Mathf.Abs(x)-east),n=Mathf.PerlinNoise(74+x*.012f,204+s*.011f);
            float small=Mathf.PerlinNoise(619+x*.061f,791+s*.037f);
            var soil=Tint(Moss,Meadow,n*.8f+small*.35f);
            soil=Tint(soil,NearSoil,Mathf.Clamp01((8+n*4-radius)/6)*.9f);
            float wood=Mathf.Clamp01((radius-17)/35)*(.32f+.68f*n);
            soil=Tint(soil,ShadowSoil,wood*.75f);
            var colour=Tint(soil,RockFace,Mathf.Clamp01((radius-75)/160)*(small*.38f+.09f));
            float bank=BankWeight(x,s,height);colour=Tint(colour,ShoreSilt,bank*.92f);
            colour.a=(byte)(65+System.Math.Round(bank*7));return colour;
        }

        internal static void Section(SceneryMesh m, RailRoute route, int start, SceneryMesh reserve=null, SceneryMesh endPortal=null, SceneryMesh passing=null, bool dressed=false,bool replaceTrees=false,int zone68=0)
        {
            var lattice=dressed?grids.GetValue(route,createGrid):null;
            for (int d = start; d < start + 100; d += 10)
            {
                TrackPose a = route.At(d), b = route.At(d+10);
                bool wide=d>=Junction45.Toe;var lanes=wide?North:Widths;
                var landA=lattice?.Get(route,d,wide);var landB=lattice?.Get(route,d+10,wide);
                // Retain every original triangle. Shared lattice positions avoid seams.
                int lo=0,hi=lanes.Length-1;
                if(wide && start>=Junction45.Toe && zone68!=0){
                    lo=edges68[zone68-1];hi=edges68[zone68];
                }
                for (int i = lo; i < hi; i++)
                {
                    float x = lanes[i], next = lanes[i+1];
                    float radius = Mathf.Abs((x + next) / 2);
                    int colour = radius > 115 ? 0x486658 : radius > 28 ? 0x657947 : 0x899052;
                    if (radius < 5) colour = 0x958565;
                    if(dressed)m.FacePaint(landA.P[i],landB.P[i],landB.P[i+1],landA.P[i+1],
                        landA.C[i],landB.C[i],landB.C[i+1],landA.C[i+1]);
                    else m.Face(Ground(a,x,d),Ground(b,x,d+10),Ground(b,next,d+10),Ground(a,next,d),Paint(colour,Stone));
                }
                if(zone68!=0 && zone68!=3)continue;
                if((d>=4790 && d<5950) || (d >= 2280 && d < 2790))
                {
                    Vector3 left = Vector3.right * 12 + Vector3.down * 1.6f;
                    Vector3 right = Vector3.right * (d>=4790?320:140) + Vector3.down * 1.6f;
                    m.Face(a.Position + a.Rotation * left, b.Position + b.Rotation * left,
                        b.Position + b.Rotation * right,a.Position + a.Rotation * right, WaterColour);
                }
            }
            if(zone68!=0 && zone68!=3)return;
            // No legacy landmarks consume the old tree RNG beyond the fork.
            // Retain every legacy placement when the atlas is unavailable.
            if(replaceTrees&&start>=Junction45.Toe)return;
            var random=new System.Random(start+5216);
            for (int i = 0; i < 145; i++)
            {
                int side = random.Next(2) == 0 ? 1 : -1;
                float d = start + (float)random.NextDouble() * 100;
                float offset = Mathf.Lerp(8,117,Mathf.Pow((float)random.NextDouble(),1.7f));
                if(Mathf.Abs(d-Crossing38.Site)<11&&offset<100)continue;
                if (Mathf.Abs(d - 128) < 20 && offset < 100) continue;
                if(start< -350 && (offset<16 || (d<Tunnel49.DepotOut+38 && d>Tunnel49.DepotIn-38 && offset<110)))continue;
                if (StationArea(d) && offset < 36) continue;
                if(d>=Junction45.Toe){
                    offset+=Junction45.East(d);
                    if(!VegPlan.OpenGround(d,side*offset,12))continue;
                }
                if(side>0 && d>=4790 && d<5950 && Elevation(offset,d)<-1.10f)continue;
                if(SortPlan78.Reserve(d,side*offset))continue;
                if (side > 0 && d >= 2270 && d <= 2800 && offset > 10) continue;
                if (side < 0 && d >= 560 && d < 980 && offset < 46) continue;
                float x = offset * side;
                float height = random.Next(70,174) * .1f;
                if(replaceTrees){
                    // Retain the released PRNG stream for cottages/boats/bridge scenery, not old tree meshes.
                    bool birch=random.Next(4)==0;random.Next(birch?Birch.Length:Pines.Length);random.NextDouble();continue;
                }
                Vector3 ground=Ground(route.At(d),x,d);
                Tree(reserve!=null && ServicePlan.SiteStrip(d,x)?reserve:passing!=null&&MeetPlan.Site(d,x)?passing:m,ground,height,random,offset > 58);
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
            if(start==3950)
            {
                // Compact block post on the inland side of the home signal.
                var cabin=route.At(3987);
                m.Frame(new TrackPose(cabin.Position+cabin.Rotation*(Vector3.left*86),cabin.Rotation));var timber=Paint(0x9E7757);var roof=Paint(0x3E5757,Steel);var cream=Paint(0xDFD5BC,Stone);
                m.Box(-12.4f,-.2f,0,6.60f,.98f,9.20f,cream);
                m.Box(-12.4f,1.9f,0,5.30f,3.30f,7.60f,timber);
                m.Box(-12.4f,3.64f,0,5.85f,.20f,8.13f,roof);
                m.Face(m.Point(-15.35f,3.75f,-4.06f),m.Point(-15.35f,3.75f,4.06f),m.Point(-12.4f,4.75f,4.06f),m.Point(-12.4f,4.75f,-4.06f),roof);
                m.Face(m.Point(-12.4f,4.75f,-4.06f),m.Point(-12.4f,4.75f,4.06f),m.Point(-9.45f,3.75f,4.06f),m.Point(-9.45f,3.75f,-4.06f),roof);
                for(int j=-1;j<=1;j++){m.Box(-9.68f,2.4f,j*2.35f,.13f,1.22f,1.69f,cream);m.Box(-9.60f,2.40f,j*2.35f,.07f,.97f,1.43f,Paint(0x557A83,Glass));}
                m.Box(-9.85f,.10f,6.5f,1.22f,1.65f,.92f,Paint(0x9AABA7,Steel));
            }
            if (start == 50)
            {
                m.Frame(route.At(128));
                Overpass(m);
            }
            if (start == 3550)
            {
                var portal=start==3550 && endPortal!=null?endPortal:m;portal.Frame(route.At(start+50));
                Portal(portal);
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

        internal static void Portal(SceneryMesh m)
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

        internal static void Verge(SceneryMesh m, RailRoute route, int start, SceneryMesh reserve=null, SceneryMesh passing=null)
        {
            var random = new System.Random(start + 978);
            for (int i = 0; i < 380; i++)
            {
                float d = start + (float)random.NextDouble() * 100;
                float x = random.Next(29,80) * .1f * (random.Next(2) == 0 ? -1 : 1);
                if (StationArea(d) && x > 0) continue;
                var outMesh=reserve!=null && ServicePlan.SiteStrip(d,x)?reserve:passing!=null&&MeetPlan.Site(d,x)?passing:m;
                outMesh.Frame(route.At(d));
                float h = random.Next(14,49) * .01f;
                var colour = Paint(random.Next(3) == 0 ? 0xB0A464 : 0x647738);
                outMesh.Triangle(outMesh.Point(x-.12f,-.75f),outMesh.Point(x+.04f,h-.72f),outMesh.Point(x+.09f,-.75f),colour);
                outMesh.Triangle(outMesh.Point(x,-.75f,-.12f),outMesh.Point(x,h-.63f,-.04f),outMesh.Point(x,-.75f,.15f),colour);
            }
        }
    }
}
