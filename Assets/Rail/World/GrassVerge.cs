using UnityEngine;
using System.Collections.Generic;

namespace RailSim
{
    // Reuse a short strip around the current camera, including free and trackside views.
    internal sealed class GrassVerge
    {
        const int Radius = 9;
        const int Slots = 2 * Radius + 1;
        readonly Transform[] patches = new Transform[Slots * 2];
        readonly Transform[] clumps = new Transform[Slots * 2];
        readonly Transform[] fill = new Transform[Slots * 2];
        bool tallProfile;
        readonly RailRoute route;
        int previous = int.MinValue;
        JourneyId service;

        internal GrassVerge(RailRoute alignment, Transform parent, Material terrain)
        {
            route = alignment;
            owner = parent;
            blades = Resources.Load<Material>("GrassPack/Blades");
            var ground = Resources.Load<Material>("GrassPack/Ground");
            var prefab = Resources.Load<GameObject>("GrassPack/Verge");
            if (!prefab || !ground || !blades)
                throw new System.InvalidOperationException("GrassPack: run Northline/Prepare rendering");
            terrain.SetTexture("_GrassGround", ground.GetTexture("_BaseMap"));
            for (int i = 0; i < patches.Length; i++)
            {
                var patch = Object.Instantiate(prefab, parent, false);
                patch.SetActive(false);
                patches[i] = patch.transform;
                clumps[i] = patch.transform.Find("Close grass");
                // Reuse the near mesh and material. A half-turn keeps the footprint
                // inside the verge while interleaving a second set of blades.
                var near = patch.transform.Find("Meadow/Near");
                var extra = Object.Instantiate(near.gameObject, patch.transform, false);
                extra.name = "Ultra undergrowth";
                extra.SetActive(false);
                fill[i] = extra.transform;
                fill[i].localRotation = Quaternion.Euler(0,180,0);
            }
        }

        // A rolling window of 25 m rows, rooted on the same triangles as the terrain.
        // Each side is a single mesh. Recycle buffers instead of spawning individual plants.
        const int Step = 25, Reach = 16, Rows = 2 * Reach + 1;
        sealed class Field
        {
            internal Mesh mesh;
            internal GameObject obj;
            internal int row = int.MinValue;
        }
        readonly Field[] fields = new Field[Rows * 2];
        readonly List<Vector3> roots = new List<Vector3>();
        readonly List<Vector2> uv = new List<Vector2>();
        readonly List<int> indices = new List<int>();
        readonly Transform owner;
        readonly Material blades;
        JourneyId fieldJourney;

        void UpdateFields(float focus, JourneyId journey, bool ultra, int pressure)
        {
            int centre = Mathf.FloorToInt(focus / Step);
            int radius = !ultra || pressure >= 2 ? -1 : pressure == 1 ? 6 : Reach;
            int end = CapePlan.Coastal(journey) ? VegPlan.CoastEnd : VegPlan.BaseEnd;
            foreach (var f in fields)
            {
                if (f == null) continue;
                if (fieldJourney != journey) f.row = int.MinValue;
                bool active = f.row >= centre-radius && f.row <= centre+radius;
                if (active != f.obj.activeSelf) f.obj.SetActive(active);
            }
            fieldJourney = journey;
            int budget = 2;
            for (int n=0; n<=2*radius && budget>0; n++)
            {
                int row = centre + (n%2==0 ? n/2 : -(n+1)/2);
                if (row*Step < VegPlan.Start || row*Step >= end) continue;
                int first = ((row%Rows+Rows)%Rows)*2;
                for (int j=0; j<2 && budget>0; j++)
                {
                    var f = fields[first+j];
                    if (f == null)
                    {
                        f = fields[first+j] = new Field();
                        f.obj = new GameObject("Meadow strip",typeof(MeshFilter),typeof(MeshRenderer));
                        f.obj.transform.SetParent(owner,false);
                        f.obj.layer = owner.gameObject.layer;
                        f.mesh = new Mesh { name = "Windblown meadow" };
                        f.mesh.MarkDynamic();
                        f.obj.GetComponent<MeshFilter>().sharedMesh = f.mesh;
                        var renderer = f.obj.GetComponent<MeshRenderer>();
                        renderer.sharedMaterial = blades;
                        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    }
                    if (f.row == row) continue;
                    BuildField(f.mesh, row*Step, j==0 ? -1 : 1, journey);
                    f.row = row;
                    f.obj.SetActive(true);
                    budget--;
                }
            }
        }

        void BuildField(Mesh mesh, int start, int side, JourneyId journey)
        {
            roots.Clear(); uv.Clear(); indices.Clear();
            var rng = new System.Random(unchecked(start*3917 + side*8317 + 177));
            float Next() => (float)rng.NextDouble();
            for (int band=0; band<3; band++)
            {
                float from = band==0 ? 11.5f : band==1 ? 36 : 100;
                float to = band==0 ? 36 : band==1 ? 100 : 320;
                float step = band==0 ? .7f : band==1 ? 1.5f : 2.8f;
                for (float a=from; a<to; a+=step)
                for (float z=0; z<Step; z+=step)
                {
                    float x = side*(a+Next()*Mathf.Min(step,to-a));
                    float d = start+z+Next()*Mathf.Min(step,Step-z);
                    // Use the route's shrub clearances, extending the last dry band to 320 m.
                    if (!VegPlan.Clear(d,x,true,journey,grass:true)) continue;
                    Vector3 point = Countryside.Surface(route,x,d);
                    if (x>12 && ((d>=2280 && d<2790 && x<=140) || (d>=4790 && d<5950))
                        && point.y < Countryside.Waterline(route,x,d).y+.32f) continue;
                    point.y -= .065f;
                    float h = .88f + Next()*.88f;
                    float angle = Next()*6.283185f;
                    Vector3 axis = new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                    Vector3 cross = new Vector3(-axis.z,0,axis.x);
                    float spread = band==0 ? .19f : band==1 ? .35f : .52f;
                    Blade(point,axis*spread,cross*(spread*.55f),h);
                    Blade(point,cross*spread,-axis*spread,h*.82f);
                    if (band==0) Blade(point,(axis+cross)*(.6f*spread),axis*spread,h*.68f);
                }
            }
            mesh.Clear();
            mesh.SetVertices(roots);
            mesh.SetUVs(0,uv);
            mesh.SetTriangles(indices,0);
            var bounds = mesh.bounds;
            bounds.Expand(new Vector3(4,2,4));
            mesh.bounds = bounds;
        }

        void Blade(Vector3 p, Vector3 span, Vector3 lean, float h)
        {
            int i = roots.Count;
            roots.Add(p-span*.45f); roots.Add(p+span*.45f); roots.Add(p+lean+Vector3.up*h);
            uv.Add(new Vector2(h,0)); uv.Add(new Vector2(h,0)); uv.Add(new Vector2(h,1));
            indices.Add(i); indices.Add(i+1); indices.Add(i+2);
        }

        internal void Dispose()
        {
            foreach (var f in fields) if (f != null) Object.Destroy(f.mesh);
        }

        static bool Clear(int d, int side, JourneyId journey)
        {
            if (d < -305 || d >= (CapePlan.Coastal(journey) ? 5940 : 3500)) return false;
            if (d < 155 || Mathf.Abs(d-Crossing38.Site)<18) return false;
            if ((d>2740 && d<3160) || (d>5180 && d<5470)) return false;
            if (side < 0) return d<540 || d>1010;
            if (d>=ServicePlan.DeckStart-18 && d<=ServicePlan.DeckEnd+18) return false;
            return journey!=JourneyId.Meet707 || d<MeetPlan.LowJoin-35 || d>MeetPlan.HighJoin+35;
        }

        internal void Update(float focus, Vector3 eye, JourneyId journey, bool ultra, int pressure)
        {
            UpdateFields(focus, journey, ultra, pressure);
            int centre = Mathf.FloorToInt(focus / 10f);
            if (previous != centre || service != journey)
            {
                for (int row=centre-Radius; row<=centre+Radius; row++)
                {
                    if (service==journey && previous!=int.MinValue && Mathf.Abs(row-previous)<=Radius)
                        continue;
                    int first = ((row % Slots + Slots) % Slots) * 2;
                    int d = row*10 + 5;
                    for (int j=0; j<2; j++)
                    {
                        int side = j==0 ? -1 : 1;
                        var patch = patches[first+j];
                        bool visible = Clear(d,side,journey);
                        patch.gameObject.SetActive(visible);
                        if (!visible) continue;
                        var pos = Countryside.Surface(route,side*8.05f,d);
                        var rotation = route.At(d).Rotation;
                        if ((row+j)%2==0) rotation *= Quaternion.Euler(0,180,0);
                        patch.SetPositionAndRotation(pos-Vector3.up*.025f,rotation);
                    }
                }
                previous=centre;
                service=journey;
            }
            bool full = ultra && pressure == 0;
            if (tallProfile != full)
            {
                tallProfile = full;
                foreach (var patch in patches)
                    patch.localScale = full ? new Vector3(1f,1.22f,1f) : Vector3.one;
            }
            float distance = ultra ? 80f : 10f;
            if (ultra && pressure == 1) distance = 32f;
            if (pressure >= 2) distance = 0f;
            for (int i=0; i<patches.Length; i++)
            {
                if (!patches[i].gameObject.activeSelf) continue;
                float d = (patches[i].position - eye).magnitude;
                // Taper height before recycling a strip, keeping the roots fixed.
                float tall = full ? Mathf.Clamp01((distance-d)/16f) : (d < distance ? 1f : 0f);
                SetLayer(clumps[i], tall);
                SetLayer(fill[i], full ? .76f * Mathf.Clamp01((36f-d)/14f) : 0f);
            }
        }

        static void SetLayer(Transform layer, float height)
        {
            bool show = height > 0f;
            if (layer.gameObject.activeSelf != show) layer.gameObject.SetActive(show);
            if (show && layer.localScale.y != height)
            {
                var scale = layer.localScale;
                scale.y = height;
                layer.localScale = scale;
            }
        }
    }
}
