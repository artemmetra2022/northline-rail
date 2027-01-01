using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace RailSim
{
    internal sealed class VegRender : IDisposable
    {
        readonly RailRoute route;readonly Transform parent;VegAsset assets;
        readonly Dictionary<int,Stand> cache=new Dictionary<int,Stand>();
        // The two arms can be over a kilometre apart. Do not iterate every
        // root in a 100 m stand whose bounding box spans *both* valleys.
        const int BandSize=16;
        struct Band {
            internal float x0,x1,z0,z1;
            internal bool shrubs;
            // Pure managed broad phase; no engine calls per band. Ignoring
            // Y can only keep extra candidates for the exact pivot test.
            internal readonly bool Beyond(Vector3 eye,float squared){
                float x=eye.x<x0?x0-eye.x:eye.x>x1?eye.x-x1:0;
                float z=eye.z<z0?z0-eye.z:eye.z>z1?eye.z-z1:0;
                return x*x+z*z>squared;
            }
        }
        // Recycle managed staging storage, never Unity bindings, between
        // stands. Bounded even after a jump from maximum to minimum range.
        readonly Stack<Stand> spare=new Stack<Stand>(2);
        readonly List<VegPlan.Plant> seeds=new List<VegPlan.Plant>(1024);
        readonly List<VegPlan.SightRay> lines=new List<VegPlan.SightRay>(300);
        sealed class Stand
        {
            internal PlantPose[] plants;
            internal Band[] bands;
            internal int count;
            internal Bounds bounds;
            internal MeshRenderer cards;
            internal Mesh mesh;
            internal bool hasTrees;
            internal void Show(bool value){
                if(cards&&cards.enabled!=value)cards.enabled=value;
            }
            internal void Dispose(){
                Show(false);
                if(cards)UnityEngine.Object.Destroy(cards.gameObject);
                if(mesh)UnityEngine.Object.Destroy(mesh);
            }
            internal void Prepare(int capacity){
                if(plants==null||plants.Length<capacity){
                    int size=((capacity+255)/256)*256;
                    plants=new PlantPose[size];bands=new Band[size/BandSize];
                }
                count=0;hasTrees=false;cards=null;mesh=null;bounds=default;
            }
            internal void Measure(VegAsset assets){
                if(count==0)return;
                for(int first=0;first<count;first+=BandSize){
                    Vector3 low=plants[first].Root,high=low;
                    bool shrubs=false;
                    int stop=Math.Min(first+BandSize,count);
                    for(int k=first;k<stop;k++){
                        ref readonly var item=ref plants[k];
                        low=Vector3.Min(low,item.Root);high=Vector3.Max(high,item.Root);
                        shrubs|=item.Plant.Shrub;
                    }
                    // Root tests in Details use the pivot, not the crown.
                    bands[first/BandSize]=new Band{
                        x0=low.x-1,x1=high.x+1,z0=low.z-1,z1=high.z+1,shrubs=shrubs};
                }
                var box=new Bounds(plants[0].Root,Vector3.zero);
                for(int k=0;k<count;k++){
                    ref readonly var pose=ref plants[k];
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
        // Unlike Graphics.RenderMeshInstanced, these renderers persist across
        // frames. One immutable 32-byte vertex stream per *resident* stand;
        // never create a GameObject per tree or bake the near meshes into RAM.
        readonly List<Vector3> roots=new List<Vector3>(), axes=new List<Vector3>();
        readonly List<Vector2> ids=new List<Vector2>();
        readonly List<int> triangles=new List<int>();
        void BuildCards(Stand stand){
            roots.Clear();axes.Clear();ids.Clear();triangles.Clear();
            for(int k=0;k<stand.count;k++){
                ref readonly var pose=ref stand.plants[k];
                var p=pose.Plant;
                if(p.Shrub)continue;
                var axis=new Vector3(pose.axes.x,pose.axes.y,p.Height);
                for(int q=0;q<3;q++){
                    int start=roots.Count;
                    for(int i=0;i<4;i++){
                        roots.Add(pose.Root);axes.Add(axis);
                        ids.Add(new Vector2(12*p.Species+4*q+i,p.D));
                    }
                    triangles.Add(start);triangles.Add(start+1);triangles.Add(start+2);
                    triangles.Add(start);triangles.Add(start+2);triangles.Add(start+3);
                }
            }
            if(roots.Count==0)return;
            stand.hasTrees=true;
            var mesh=stand.mesh=new Mesh{name="Flora29 · stand"};
            if(roots.Count>65535)mesh.indexFormat=IndexFormat.UInt32;
            mesh.SetVertices(roots);mesh.SetUVs(0,ids);mesh.SetUVs(1,axes);
            mesh.SetTriangles(triangles,0,false);mesh.bounds=stand.bounds;
            mesh.UploadMeshData(true);
            var go=new GameObject("Лес • участок",typeof(MeshFilter),typeof(MeshRenderer));
            go.transform.SetParent(parent,false);go.layer=parent.gameObject.layer;
            go.GetComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=stand.cards=go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=assets.Cards;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.lightProbeUsage=LightProbeUsage.Off;
            renderer.allowOcclusionWhenDynamic=false;
            renderer.enabled=false;
        }
        void Clear(){
            foreach(var stand in cache.Values)stand.Dispose();
            cache.Clear();readyLo=readyHi=-1;
        }
        internal void Hide(){
            foreach(var stand in cache.Values)stand.Show(false);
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
            internal readonly VegPlan.Plant Plant;
            internal readonly Vector3 Root;
            internal readonly Vector4 axes;
            internal PlantPose(VegPlan.Plant plant,Vector3 root){
                Plant=plant;Root=root;
                // Upright, yaw only. Keep both horizontal columns from the
                // original TRS without storing a second copy of the root,
                // height and 8 constant matrix elements on every far tree.
                float width=plant.Height*plant.Width;
                var matrix=Matrix4x4.TRS(root,Quaternion.Euler(0,plant.Yaw,0),new Vector3(width,plant.Height,width));
                axes=new Vector4(matrix.m00,matrix.m20,matrix.m02,matrix.m22);
            }
            internal Matrix4x4 Matrix=>new Matrix4x4{
                m00=axes.x,m20=axes.y,m02=axes.z,m22=axes.w,m11=Plant.Height,
                m03=Root.x,m13=Root.y,m23=Root.z,m33=1
            };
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
        int retryAfter,emptyFrames;
        bool firstFrame=true;
        internal int VisibleStands{get;private set;}
        internal int NearTrees{get;private set;}
        internal void Restart72(){
            // Gallery, walk camera and last platform may have different culling planes.
            // Do not discard a complete stand if the route did not change.
            view=null;readyLo=readyHi=-1;warm72=true;
            firstFrame=true;retryAfter=emptyFrames=0;
        }
        RailRoute ridge49;
        void Add(int chunk)
        {
            var src=VegPlan.Build(chunk,cachedNetwork,seeds);
            var rays=VegPlan.SightRays(route,chunk,lines);
            bool hill=cachedNetwork&&chunk>=Tunnel49.Start&&chunk<Tunnel49.End;
            var stand=spare.Count>0?spare.Pop():new Stand();
            // The ridge loop adds at most 10 rows of 14 trees.
            stand.Prepare(src.Count+(hill?140:0));
            var terrain=new Countryside.Sampler(route);
            // Reject only envelopes outside the union of all sight segments.
            // Keep the original exact segment tests and their .25 m margin.
            var minimum=Vector3.zero;var maximum=Vector3.zero;
            if(rays.Count!=0){
                minimum=maximum=rays[0].Eye;
                foreach(var ray in rays){
                    minimum=Vector3.Min(minimum,Vector3.Min(ray.Eye,ray.Lens));
                    maximum=Vector3.Max(maximum,Vector3.Max(ray.Eye,ray.Lens));
                }
            }
            foreach(var p in src)
            {
                if(p.D< -350f && (Mathf.Abs(p.X)<22f || p.D>Tunnel49.DepotIn-10 && p.D<Tunnel49.DepotOut+10 && Mathf.Abs(p.X)<55f))continue;
                if(!VegPlan.Clear(p.D,p.X,p.Shrub,cachedService,network:cachedNetwork)||
                   !VegPlan.FootprintClear(p,cachedService))continue;
                if(cachedNetwork&&p.D>=5550&&!VegPlan.OpenGround(p.D,p.X,VegPlan.Envelope(p,Vector3.zero).extents.x+1.75f))continue;
                var root=terrain.Surface(p.X,p.D);
                if(!VegPlan.Dry(route,p))continue;
                // Slight planting depth prevents floating roots on a sharply sloped triangle.
                root-=Vector3.up*(p.Shrub?.035f:.18f);
                if(rays.Count>0){
                    float pad=VegPlan.Envelope(p,root).extents.x+1;
                    if(root.x>=minimum.x-pad&&root.x<=maximum.x+pad&&root.z>=minimum.z-pad&&root.z<=maximum.z+pad&&
                       !VegPlan.SightSafe(p,root,rays))continue;
                }
                stand.plants[stand.count++]=new PlantPose(p,root);
            }
            if(hill){
                if(ridge49==null)ridge49=new RailRoute{Branch45=true};
                var rng=new System.Random(3901+chunk);
                float Next()=>(float)rng.NextDouble();
                for(int s=chunk;s<chunk+100;s+=10)
                for(int col=-13;col<=13;col+=2){
                    if(Next()>.27f+.62f*Mathf.PerlinNoise(s*.012f,34+col*.15f))continue;
                    var root=Tunnel49.TreeRoot(ridge49,s,col,Next(),Next())-Vector3.up*.29f;
                    var pine=new VegPlan.Plant(s,col*6,7+Next()*9,Next()*360,.83f+.24f*Next(),rng.Next(3));
                    stand.plants[stand.count++]=new PlantPose(pine,root);
                }
            }
            stand.Measure(assets);
            try{BuildCards(stand);}
            catch{stand.Dispose();throw;}
            cache[chunk]=stand;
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
            if(species<5&&!only)NearTrees+=batch.Count;
            batch.Clear();DrawCalls++;
        }
        internal void Update(RearWindow61 rear,float metres,Vector3 eye,JourneyId journey,bool ultra,int pressure=0,HashSet<int> networkChunks=null,bool shed=false,Camera driver=null)
        {
            if(!Ready)return;
            // Ready is the immutable terrain choice. Never mix static legacy
            // tree geometry into a dynamically streamed world after a reset.
            if(!assets.Cards||!assets.Material||!assets.Atlas){
                if(Time.frameCount<retryAfter)return;
                try{
                    var replacement=new VegAsset();
                    Clear();assets.Dispose();assets=replacement;
                    Restart72();
                }catch(Exception e){
                    Debug.LogWarning("Flora74 reload: "+e.Message);
                    retryAfter=Time.frameCount+120;return;
                }
            }
            bool network=networkChunks!=null;
            if(cachedService!=journey||cachedNetwork!=network){
                Clear();cachedService=journey;cachedNetwork=network;
                warm72=true;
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
                foreach(int k in stale){
                    var retired=cache[k];cache.Remove(k);retired.Dispose();
                    if(spare.Count<2)spare.Push(retired);
                }
                if(budget>0&&cache.ContainsKey(centre)){readyLo=lo;readyHi=hi;}
            }
            DrawCalls=Instances=NearTrees=VisibleStands=0;
            if(driver)view=driver;
            else if(!view||!view.isActiveAndEnabled)view=Camera.main;
            bool cull=view&&Camera.allCamerasCount==1&&!view.stereoEnabled;
            if(cull)GeometryUtility.CalculateFrustumPlanes(view,planes);
            int renderLayer=parent.gameObject.layer;
            bool shadows=ultra&&pressure<2;
            // Beyond 2x, extend the forest using the cheapest distant meshes.
            float lodScale = Mathf.Min(2f, ViewSettings39.Scale);
            // Batch surviving instances, not raw plants. Keep smaller spatial groups
            // when Unity is responsible for multi-camera visibility.
            float maxSq=(range+140f)*(range+140f);
            bool detail=Time.frameCount>=retryAfter && SystemInfo.supportsInstancing;
            var material=assets.Cards;
            if(detail&&!assets.Material.enableInstancing)assets.Material.enableInstancing=true;
            bool checkBindings=firstFrame||Time.frameCount%120==0;
            if(checkBindings){
                if(!material.IsKeywordEnabled("NL_STAND74"))material.EnableKeyword("NL_STAND74");
                if(material.mainTexture!=assets.Atlas)material.SetTexture("_MainTex",assets.Atlas);
                if(assets.Material.mainTexture!=assets.Atlas)assets.Material.SetTexture("_MainTex",assets.Atlas);
            }
            float near=VegPlan.Near(ultra,false,pressure)*lodScale;
            float mid=VegPlan.Mid(ultra,false,pressure)*lodScale;
            float sign=rear.Behind(0)-rear.Behind(1);
            material.SetVector("_NLTreeEye74",new Vector4(eye.x,eye.y,eye.z,maxSq));
            material.SetVector("_NLTreeRear74",new Vector4(rear.Tail,sign,rear.Reserve,0));
            // No custom frustum rejection on the retained path. Unity culls
            // the padded stand for the actual rendering camera, including XR.
            int lastVisible=0;
            foreach(var entry in cache){
                int d=entry.Key;var stand=entry.Value;
                bool show=d>=lo&&d<=hi&&(!network||d<VegPlan.CoastEnd||networkChunks.Contains(d))&&
                    stand.bounds.SqrDistance(eye)<=maxSq;
                if(show&&stand.hasTrees){
                    if(!stand.cards||!stand.mesh){
                        stand.Dispose();BuildCards(stand);
                    }else if(checkBindings&&stand.cards.sharedMaterial!=material)
                        stand.cards.sharedMaterial=material;
                }
                stand.Show(show);
                if(show&&stand.cards){
                    VisibleStands++;
                    if(stand.cards.isVisible)lastVisible++;
                }
            }
            if(detail){
                try{
                    Details(lo,hi,eye,rear,ultra,pressure,networkChunks,cull,shadows,lodScale,maxSq,renderLayer);
                }catch(Exception e)when(e is InvalidOperationException || e is ArgumentException || e is UnityException){
                    // If native submission rejects a batch, leave all roots on
                    // their retained cards, including near ones. Do not retry at FPS.
                    foreach(var pending in draws)pending.Clear();
                    detail=false;retryAfter=Time.frameCount+120;
                    Debug.LogWarning("Flora74 detail paused: "+e.Message);
                }
            }
            material.SetVector("_NLTreeLod74",new Vector4(detail?near*near:0,mid*mid,0,0));
            bool empty=VisibleStands==0||!view||!view.isActiveAndEnabled||
                (view.cullingMask&(1<<renderLayer))==0||!parent.gameObject.activeInHierarchy;
            // Renderer.isVisible is from the preceding render, not a readback.
            // Report persistent losses, never change LOD based on this hint.
            emptyFrames=empty||lastVisible==0?emptyFrames+1:0;
            if(firstFrame||emptyFrames==30){
                string info=$"Flora74 {journey} m={metres:F0} [{lo},{hi}] net={networkChunks?.Count??-1} cache={cache.Count} stands={VisibleStands} prevVisible={lastVisible} detail={detail} near={NearTrees} calls={DrawCalls} mask={view?.cullingMask} layer={renderLayer} active={parent.gameObject.activeInHierarchy} api={SystemInfo.graphicsDeviceType}";
                if(empty||emptyFrames==30)Debug.LogWarning(info);else Debug.Log(info);
                firstFrame=false;
            }
        }
        void Details(int lo,int hi,Vector3 eye,RearWindow61 rear,bool ultra,int pressure,
            HashSet<int> networkChunks,bool cull,bool shadows,float lodScale,float maxSq,int renderLayer){
            bool network=networkChunks!=null;
            int endBucket;
            float near=VegPlan.Near(ultra,false,pressure)*lodScale;
            float treeSq=(near+.01f)*(near+.01f);
            float shrubSq=ultra?260*260:185*185;
            for(int bucket=lo;bucket<=hi;bucket=endBucket+VegPlan.Chunk)
            {
                // In the single-camera case each candidate already passes
                // individual culling. Combine by species/LOD across stands;
                // preserve the separate shadows-only batches and 511 cap.
                endBucket=cull?hi:Math.Min(hi,bucket+VegPlan.Chunk);
                for(int d=bucket;d<=endBucket;d+=VegPlan.Chunk)
                {
                    if(network&&d>=VegPlan.CoastEnd&&!networkChunks.Contains(d))continue;
                    if(!cache.TryGetValue(d,out var stand)||stand.count==0)continue;
                    // Only close models and low undergrowth use the transient
                    // instancing API. Distant stands need no per-tree CPU walk.
                    if(stand.bounds.SqrDistance(eye)>(ultra?260*260:185*185))continue;
                    // 72 m is the largest near-tree LOD threshold before distance scaling.
                    if(cull&&!GeometryUtility.TestPlanesAABB(planes,stand.bounds)&&
                       (!shadows||stand.bounds.SqrDistance(eye)>72f*72f*lodScale*lodScale))continue;
                    var plants=stand.plants;
                    for(int k=0;k<stand.count;k++)
                    {
                        if(k%BandSize==0){
                            ref readonly var band=ref stand.bands[k/BandSize];
                            if(band.Beyond(eye,band.shrubs?shrubSq:treeSq)){
                                k+=BandSize-1;continue;
                            }
                        }
                        ref readonly var pose=ref plants[k];
                        var sq=(pose.Root-eye).sqrMagnitude;
                        if(sq>maxSq || sq>(pose.Plant.Shrub?shrubSq:treeSq))continue;
                        var p=pose.Plant;
                        float behind=rear.Behind(p.D);
                        if(behind>=400)continue;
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
                        if(!p.Shrub&&l!=0)continue;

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
        public void Dispose(){Ready=false;Clear();assets?.Dispose();}
    }
}

