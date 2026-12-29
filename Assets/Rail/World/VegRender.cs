using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace RailSim
{
    internal sealed class VegRender : IDisposable
    {
        readonly RailRoute route;readonly Transform parent;readonly VegAsset assets;
        readonly Dictionary<int,List<PlantPose>> cache=new Dictionary<int,List<PlantPose>>();
        readonly List<int> stale=new List<int>();
        // One set of reusable instance arrays per spatial bucket. No per-tree GameObjects.
        readonly Bounds[,] drawBounds=new Bounds[VegAsset.Species,VegAsset.Levels];
        readonly List<Matrix4x4>[,] draws=new List<Matrix4x4>[VegAsset.Species,VegAsset.Levels];
        readonly struct PlantPose
        {
            internal readonly VegPlan.Plant Plant;internal readonly Vector3 Root;internal readonly Matrix4x4 Matrix;
            internal PlantPose(VegPlan.Plant plant,Vector3 root)
            {Plant=plant;Root=root;Matrix=Matrix4x4.TRS(root,Quaternion.Euler(0,plant.Yaw,0),new Vector3(plant.Height*plant.Width,plant.Height,plant.Height*plant.Width));}
        }
        internal bool Ready{get;private set;}
        internal int DrawCalls{get;private set;}
        internal int Instances{get;private set;}
        internal int ActiveChunks=>cache.Count;
        internal VegRender(RailRoute route,Transform parent,Material corridor)
        {
            this.route=route;this.parent=parent;
            try
            {
                assets=new VegAsset();
                for(int i=0;i<VegAsset.Species;i++)for(int l=0;l<VegAsset.Levels;l++)draws[i,l]=new List<Matrix4x4>(256);
                Ready=true;
            }
            catch(Exception e){Debug.LogWarning("Flora29 unavailable: "+e.Message);}
        }
        JourneyId cachedService;
        bool cachedNetwork;
        RailRoute ridge49;
        void Add(int chunk)
        {
            var src=VegPlan.Build(chunk,cachedNetwork);var dst=new List<PlantPose>(src.Count);var rays=VegPlan.SightRays(route,chunk);
            foreach(var p in src)
            {
                if(!VegPlan.Clear(p.D,p.X,p.Shrub,cachedService,network:cachedNetwork)||
                   !VegPlan.FootprintClear(p,cachedService))continue;
                if(cachedNetwork&&p.D>=5550&&!VegPlan.OpenGround(p.D,p.X,VegPlan.Envelope(p,Vector3.zero).extents.x+1.75f))continue;
                var root=Countryside.Surface(route,p.X,p.D);
                if(!VegPlan.Dry(route,p))continue;
                // Slight planting depth prevents floating roots on a sharply sloped triangle.
                root-=Vector3.up*(p.Shrub?.035f:.18f);
                if(!VegPlan.SightSafe(p,root,rays))continue;
                dst.Add(new PlantPose(p,root));
            }
            if(cachedNetwork&&chunk>=Tunnel49.Start&&chunk<Tunnel49.End){
                if(ridge49==null)ridge49=new RailRoute{Branch45=true};
                var rng=new System.Random(3901+chunk);
                float Next()=>(float)rng.NextDouble();
                for(int s=chunk;s<chunk+100;s+=10)
                for(int col=-13;col<=13;col+=2){
                    if(Next()>.27f+.62f*Mathf.PerlinNoise(s*.012f,34+col*.15f))continue;
                    var root=Tunnel49.TreeRoot(ridge49,s,col,Next(),Next())-Vector3.up*.29f;
                    var pine=new VegPlan.Plant(s,col*6,7+Next()*9,Next()*360,.83f+.24f*Next(),rng.Next(3));
                    dst.Add(new PlantPose(pine,root));
                }
            }
            cache[chunk]=dst;
        }
        internal void Update(float metres,Vector3 eye,JourneyId journey,bool ultra,int pressure=0,HashSet<int> networkChunks=null)
        {
            if(!Ready)return;
            bool network=networkChunks!=null;
            if(cachedService!=journey||cachedNetwork!=network){
                cache.Clear();cachedService=journey;cachedNetwork=network;
            }
            int end=VegPlan.End(journey,network);
            int centre=VegPlan.Start+Mathf.FloorToInt((metres-VegPlan.Start)/VegPlan.Chunk)*VegPlan.Chunk;
            int range=ultra?1000:700;if(pressure>1)range-=200;range=ViewSettings39.Vegetation(range); // preserve the 100 m cache lattice
            int lo=Mathf.Max(VegPlan.Start,centre-range),hi=Mathf.Min(end-VegPlan.Chunk,centre+range);
            // Warm-start current and immediately visible corridor after restore; two surrounding chunks per frame.
            if(!cache.ContainsKey(centre))
            {
                for(int d=Mathf.Max(lo,centre-300);d<=Mathf.Min(hi,centre+300);d+=VegPlan.Chunk)
                    if(!cache.ContainsKey(d))Add(d);
            }
            int budget=2;
            for(int r=0;r<=range&&budget>0;r+=VegPlan.Chunk)
            {
                int a=centre-r,b=centre+r;
                if(a>=lo&&a<=hi&&!cache.ContainsKey(a)){Add(a);budget--;}
                if(budget>0&&b!=a&&b>=lo&&b<=hi&&!cache.ContainsKey(b)){Add(b);budget--;}
            }
            stale.Clear();foreach(var k in cache.Keys)if(k<lo-200||k>hi+200||k>=end)stale.Add(k);
            foreach(int k in stale)cache.Remove(k);
            DrawCalls=0;Instances=0;
            // Beyond 2x, extend the forest using the cheapest distant meshes.
            float lodScale = Mathf.Min(2f, ViewSettings39.Scale);
            // Group by 200 m longitudinal regions and species/LOD. Engine instancing culls
            // each actual aggregate bound, rather than one giant whole-line cloud.
            for(int bucket=lo;bucket<=hi;bucket+=2*VegPlan.Chunk)
            {
                for(int i=0;i<VegAsset.Species;i++)for(int l=0;l<VegAsset.Levels;l++)draws[i,l].Clear();
                for(int d=bucket;d<=Mathf.Min(bucket+VegPlan.Chunk,hi);d+=VegPlan.Chunk)
                {
                    if(network&&d>=VegPlan.CoastEnd&&!networkChunks.Contains(d))continue;
                    if(!cache.TryGetValue(d,out var list))continue;
                    foreach(var pose in list)
                    {
                        var p=pose.Plant;
                        var sq=(pose.Root-eye).sqrMagnitude;
                        if(sq>(range+140)*(range+140))continue;
                        float distance=Mathf.Sqrt(sq);
                        Matrix4x4 matrix=pose.Matrix;
                        if(p.Shrub){
                            // Fade small meadow clumps and ferns as well as the separate XL blades.
                            float reach=p.Species>=6?(ultra?225:155):(ultra?260:185);
                            if(distance>=reach)continue;
                            float growth=Mathf.SmoothStep(0,1,(reach-distance)/(reach*.39f));
                            matrix.m11*=growth;
                        }
                        int l=VegPlan.Lod(distance/lodScale,ultra,p.Shrub,pressure);
                        var batch=draws[p.Species,l];
                        // Conservative tight bound of rotated mesh's horizontal extent (including wind).
                        var e=assets.Extents[p.Species,l];
                        float radius=e.x*p.Height*p.Width;
                        var low=pose.Root+new Vector3(-radius,e.y*p.Height,-radius);
                        var high=pose.Root+new Vector3(radius,e.z*p.Height,radius);
                        var group=drawBounds[p.Species,l];
                        if(batch.Count==0)group=new Bounds((low+high)*.5f,high-low);
                        else {group.Encapsulate(low);group.Encapsulate(high);}
                        drawBounds[p.Species,l]=group;batch.Add(matrix);Instances++;
                    }
                }
                for(int i=0;i<VegAsset.Species;i++)for(int l=0;l<VegAsset.Levels;l++)
                {
                    var batch=draws[i,l];
                    if(batch.Count==0)continue;
                    // Upper bound from two 100m chunks is well below Unity's 1023-instance cap.
                    var rp=new RenderParams(assets.Material){worldBounds=drawBounds[i,l],layer=parent.gameObject.layer,shadowCastingMode=i<5&&l==0&&ultra&&pressure<2?ShadowCastingMode.On:ShadowCastingMode.Off,receiveShadows=true,lightProbeUsage=LightProbeUsage.Off};
                    Graphics.RenderMeshInstanced(rp,assets.Meshes[i,l],0,batch);
                    DrawCalls++;
                }
            }
        }
        public void Dispose(){Ready=false;cache.Clear();assets?.Dispose();}
    }
}

