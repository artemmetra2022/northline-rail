using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace RailSim
{
    internal sealed class VegRender : IDisposable
    {
        readonly RailRoute route;readonly Transform parent;readonly VegAsset assets;
        readonly Dictionary<int,Stand> cache=new Dictionary<int,Stand>();
        sealed class Stand
        {
            internal readonly List<PlantPose> plants;
            internal readonly Bounds bounds;
            internal Stand(List<PlantPose> plants,VegAsset assets){
                this.plants=plants;
                if(plants.Count==0)return;
                var box=new Bounds(plants[0].Root,Vector3.zero);
                foreach(var pose in plants){
                    var p=pose.Plant;
                    for(int i=0;i<VegAsset.Levels;i++){
                        var e=assets.Extents[p.Species,i];
                        float r=e.x*p.Height*p.Width;
                        box.Encapsulate(pose.Root+new Vector3(-r,e.y*p.Height,-r));
                        box.Encapsulate(pose.Root+new Vector3(r,e.z*p.Height,r));
                    }
                }
                box.Expand(4f);
                bounds=box;
            }
        }
        int readyLo=-1,readyHi=-1;
        // Cull only for a single active camera. Preserve off-screen shadow
        // casters, and fall back to Unity's batch culling for other views.
        readonly Plane[] planes=new Plane[6];
        Camera view;
        bool Outside(Vector3 root,float radius,float bottom,float top){
            for(int i=0;i<planes.Length;i++){
                var plane=planes[i];
                var n=plane.normal;
                float farthest=plane.GetDistanceToPoint(root)+radius*(Mathf.Abs(n.x)+Mathf.Abs(n.z))
                    +n.y*(n.y>=0?top:bottom);
                if(farthest< -2f)return true;
            }
            return false;
        }
        readonly List<int> stale=new List<int>();
        // One set of reusable instance arrays per spatial bucket. No per-tree GameObjects.
        readonly Bounds[,] drawBounds=new Bounds[VegAsset.Species,VegAsset.Levels+1];
        readonly List<Matrix4x4>[,] draws=new List<Matrix4x4>[VegAsset.Species,VegAsset.Levels+1];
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
                for(int i=0;i<VegAsset.Species;i++)for(int l=0;l<=VegAsset.Levels;l++)draws[i,l]=new List<Matrix4x4>(256);
                Ready=true;
            }
            catch(Exception e){Debug.LogWarning("Flora29 unavailable: "+e.Message);}
        }
        JourneyId cachedService;
        bool cachedNetwork,warm72=true;
        internal void Restart72(){
            // Gallery, walk camera and last platform may have different culling planes.
            // Do not discard a complete stand if the route did not change.
            view=null;readyLo=readyHi=-1;warm72=true;
        }
        RailRoute ridge49;
        void Add(int chunk)
        {
            var src=VegPlan.Build(chunk,cachedNetwork);var dst=new List<PlantPose>(src.Count);var rays=VegPlan.SightRays(route,chunk);
            foreach(var p in src)
            {
                if(p.D< -350f && (Mathf.Abs(p.X)<22f || p.D>Tunnel49.DepotIn-10 && p.D<Tunnel49.DepotOut+10 && Mathf.Abs(p.X)<55f))continue;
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
            cache[chunk]=new Stand(dst,assets);
        }
        // Extra slot holds only off-camera LOD0 casters, preserving visible shadows.
        void Submit(int species,int slot,int layer,bool shadows){
            var batch=draws[species,slot];
            if(batch.Count==0)return;
            bool only=slot==VegAsset.Levels;
            var casting=only?ShadowCastingMode.ShadowsOnly:
                species<5&&slot==0&&shadows?ShadowCastingMode.On:ShadowCastingMode.Off;
            var rp=new RenderParams(assets.Material){worldBounds=drawBounds[species,slot],
                layer=layer,shadowCastingMode=casting,receiveShadows=!only,lightProbeUsage=LightProbeUsage.Off};
            Graphics.RenderMeshInstanced(rp,assets.Meshes[species,only?0:slot],0,batch);
            batch.Clear();DrawCalls++;
        }
        internal void Update(RearWindow61 rear,float metres,Vector3 eye,JourneyId journey,bool ultra,int pressure=0,HashSet<int> networkChunks=null,bool shed=false)
        {
            if(!Ready)return;
            bool network=networkChunks!=null;
            if(cachedService!=journey||cachedNetwork!=network){
                cache.Clear();readyLo=readyHi=-1;cachedService=journey;cachedNetwork=network;
            }
            int end=VegPlan.End(journey,network);
            int range=ultra?1000:700;if(pressure>1)range-=200;range=ViewSettings39.Vegetation(range); // preserve the 100 m cache lattice
            var w=new StandWindow72(metres,range,shed?-1050:VegPlan.Start,end,VegPlan.Chunk);
            int centre=w.Centre,lo=w.Low,hi=w.High;
            while(lo<centre&&rear.Behind(lo+50)>=450)lo+=VegPlan.Chunk;
            while(hi>centre&&rear.Behind(hi+50)>=450)hi-=VegPlan.Chunk;
            if(warm72||lo!=readyLo||hi!=readyHi||!cache.ContainsKey(centre)){
                readyLo=readyHi=-1;
                // Warm-start current and immediately visible corridor after restore; two surrounding chunks per frame.
                if(warm72||!cache.ContainsKey(centre))
                {
                    for(int d=Mathf.Max(lo,centre-300);d<=Mathf.Min(hi,centre+300);d+=VegPlan.Chunk)
                        if(!cache.ContainsKey(d))Add(d);
                }
                warm72=false;
                int budget=2;
                for(int r=0;r<=range&&budget>0;r+=VegPlan.Chunk)
                {
                    int a=centre-r,b=centre+r;
                    if(a>=lo&&a<=hi&&!cache.ContainsKey(a)){Add(a);budget--;}
                    if(budget>0&&b!=a&&b>=lo&&b<=hi&&!cache.ContainsKey(b)){Add(b);budget--;}
                }
                stale.Clear();foreach(var k in cache.Keys)if(rear.Behind(k+50)>=450||k<lo-200||k>hi+200||k>=end)stale.Add(k);
                foreach(int k in stale)cache.Remove(k);
                if(budget>0&&cache.ContainsKey(centre)){readyLo=lo;readyHi=hi;}
            }
            DrawCalls=0;Instances=0;
            if(!view||!view.isActiveAndEnabled)view=Camera.main;
            bool cull=view&&Camera.allCamerasCount==1&&!view.stereoEnabled;
            if(cull)GeometryUtility.CalculateFrustumPlanes(view,planes);
            int renderLayer=parent.gameObject.layer;
            bool shadows=ultra&&pressure<2;
            // Beyond 2x, extend the forest using the cheapest distant meshes.
            float lodScale = Mathf.Min(2f, ViewSettings39.Scale);
            // Batch surviving instances, not raw plants. Keep smaller spatial groups
            // when Unity is responsible for multi-camera visibility.
            float maxSq=(range+140f)*(range+140f);
            int endBucket;
            for(int bucket=lo;bucket<=hi;bucket=endBucket+VegPlan.Chunk)
            {
                int span=cull?(Mathf.Abs(bucket-metres)>650?8:4):2;
                endBucket=Math.Min(hi,bucket+(span-1)*VegPlan.Chunk);
                for(int d=bucket;d<=endBucket;d+=VegPlan.Chunk)
                {
                    if(network&&d>=VegPlan.CoastEnd&&!networkChunks.Contains(d))continue;
                    if(!cache.TryGetValue(d,out var stand)||stand.plants.Count==0)continue;
                    if(stand.bounds.SqrDistance(eye)>maxSq)continue;
                    // 72 m is the largest near-tree LOD threshold before distance scaling.
                    if(cull&&!GeometryUtility.TestPlanesAABB(planes,stand.bounds)&&
                       (!shadows||stand.bounds.SqrDistance(eye)>72f*72f*lodScale*lodScale))continue;
                    foreach(var pose in stand.plants)
                    {
                        var p=pose.Plant;
                        float behind=rear.Behind(p.D);
                        if(behind>=400)continue;
                        var sq=(pose.Root-eye).sqrMagnitude;
                        if(sq>maxSq)continue;
                        float distance=Mathf.Sqrt(sq);
                        float growth=1;
                        if(p.Shrub){
                            // Fade small meadow clumps and ferns as well as the separate XL blades.
                            float reach=p.Species>=6?(ultra?225:155):(ultra?260:185);
                            if(distance>=reach)continue;
                            growth=Mathf.SmoothStep(0,1,(reach-distance)/(reach*.39f));
                        }
                        int l=VegPlan.Lod(distance/lodScale,ultra,p.Shrub,pressure);
                        if(behind>100)l=Mathf.Max(l,behind>200?2:1);

                        // Conservative tight bound of rotated mesh's horizontal extent (including wind).
                        var e=assets.Extents[p.Species,l];
                        float radius=e.x*p.Height*p.Width;
                        float bottom=e.y*p.Height,top=e.z*p.Height;
                        if(cull&&Outside(pose.Root,radius,bottom,top)){
                            if(!shadows||p.Species>=5||l!=0)continue;
                            l=VegAsset.Levels;
                        }
                        var batch=draws[p.Species,l];
                        if(batch.Count>=511)Submit(p.Species,l,renderLayer,shadows);
                        Matrix4x4 matrix=pose.Matrix;
                        if(p.Shrub)matrix.m11*=growth;
                        if(behind>350)matrix.m11*=Mathf.SmoothStep(0,1,(400-behind)/50);
                        var low=pose.Root+new Vector3(-radius,bottom,-radius);
                        var high=pose.Root+new Vector3(radius,top,radius);
                        var group=drawBounds[p.Species,l];
                        if(batch.Count==0)group=new Bounds((low+high)*.5f,high-low);
                        else {group.Encapsulate(low);group.Encapsulate(high);}
                        drawBounds[p.Species,l]=group;batch.Add(matrix);Instances++;
                    }
                }
                for(int i=0;i<VegAsset.Species;i++)for(int l=0;l<=VegAsset.Levels;l++)
                    Submit(i,l,renderLayer,shadows);
            }
        }
        public void Dispose(){Ready=false;cache.Clear();assets?.Dispose();}
    }
}

