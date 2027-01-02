using UnityEngine;
using System.Collections.Generic;

namespace RailSim
{
    // Route-specific ground, not a second renderer: the very same models,
    // fields, wind, UV packing, snow, LODs and budgets serve an edited line.
    internal interface IMeadow79 {
        int End79 {get;}
        bool Platform79(int row);
        bool Ground79(float d,float x,bool tile,out Vector3 point);
    }

    // Reuse a short strip around the current camera, including free and trackside views.
    internal sealed class GrassVerge
    {
        // A 380 m half-window keeps entire patches outside the longest
        // shader fade, including when a camera reverses direction.
        const int Radius=38, Slots=2*Radius+1, Strips=4;
        readonly Patch[] patches=new Patch[Slots*Strips];
        readonly GameObject prefab;
        readonly Plane[] planes65=new Plane[6];
        Camera camera65;
        Vector3 patchExtent67;
        readonly RailRoute route;
        float tallRange=-1,midXL,farXL,farRange,denseRange,extraWeight,fieldReach;
        static readonly int Ranges=Shader.PropertyToID("_NLGrassRanges");
        static readonly int Window=Shader.PropertyToID("_NLFieldWindow");
        int previous=int.MinValue;
        JourneyId service;
        bool previousNetwork;

        sealed class Patch
        {
            internal Transform root,near,fill,low,xl,mid,far;
            internal bool valid;
            internal Vector3 position;
            internal Bounds box67;
            bool shown;
            int mask=63; // all six children in the generated Verge prefab start enabled
            float fillHeight=1;
            internal void Show(bool value){
                if(shown==value)return;
                shown=value;root.gameObject.SetActive(value);
            }
            internal void Layers(int next,float height){
                int changed=mask^next;
                if((changed&1)!=0)low.gameObject.SetActive((next&1)!=0);
                if((changed&2)!=0)near.gameObject.SetActive((next&2)!=0);
                if((changed&4)!=0)xl.gameObject.SetActive((next&4)!=0);
                if((changed&8)!=0)mid.gameObject.SetActive((next&8)!=0);
                if((changed&16)!=0)far.gameObject.SetActive((next&16)!=0);
                if((changed&32)!=0)fill.gameObject.SetActive((next&32)!=0);
                mask=next;
                if(height<=0||height==fillHeight)return;
                var scale=fill.localScale;scale.y=fillHeight=height;fill.localScale=scale;
            }
            internal int chunk,chain;
            internal Patch(GameObject prefab,Transform parent){
                var obj=Object.Instantiate(prefab,parent,false);
                obj.SetActive(false);root=obj.transform;
                near=root.Find("Meadow/Near");low=root.Find("Meadow/Far");
                xl=root.Find("Close grass/XL");mid=root.Find("Close grass/XLmid");
                far=root.Find("Close grass/XLfar");
                fill=Object.Instantiate(near.gameObject,root,false).transform;
                fill.name="Ultra undergrowth";
                fill.localRotation=Quaternion.Euler(0,180,0);
            }
        }

        readonly IMeadow79 map79;
        int End79(JourneyId journey,bool network)=>map79?.End79??VegPlan.End(journey,network);
        internal GrassVerge(RailRoute alignment,Transform parent,Material terrain,IMeadow79 map=null)
        {
            route=alignment;map79=map;
            owner=new GameObject("Луговая и путевая трава").transform;
            owner.gameObject.layer=parent.gameObject.layer;
            owner.SetParent(parent,false);
            blades=Resources.Load<Material>("GrassPack/Blades");
            var ground=Resources.Load<Material>("GrassPack/Ground");
            prefab=Resources.Load<GameObject>("GrassPack/Verge");
            if(!prefab||!ground||!blades)
                throw new System.InvalidOperationException("GrassPack: run Northline/Prepare rendering");
            // The authored verge and seed heads still share their original
            // material. Only procedural blades use the compact vertex stream.
            blades=new Material(blades){name="Луг • ветер"};
            blades.EnableKeyword("NL_FIELD78");
            // All Verge layers are rooted at the tile origin and cast no shadows.
            // Include the rotated duplicate, longitudinal stretch, wind and snow.
            foreach(var filter in prefab.GetComponentsInChildren<MeshFilter>(true)){
                var bounds=filter.sharedMesh.bounds;
                var c=bounds.center;
                patchExtent67=Vector3.Max(patchExtent67,bounds.extents+new Vector3(Mathf.Abs(c.x),Mathf.Abs(c.y),Mathf.Abs(c.z)));
            }
            terrain.SetTexture("_GrassGround",ground.GetTexture("_BaseMap"));
        }

        // A rolling window of 25 m rows, rooted on the same triangles as the terrain.
        // Each side is a single mesh. Recycle buffers instead of spawning individual plants.
        const int Step = 25, Reach = 16, Rows = 2 * Reach + 1;
        sealed class Field
        {
            internal Mesh mesh,outer;
            internal GameObject obj;
            internal bool active;
            internal int density61;
            // One byte per root (2 or 3 triangles), not a copy of the vertices.
            internal readonly List<byte> innerMask=new List<byte>(4096),outerMask=new List<byte>(2048);
            internal int row = int.MinValue;
        }
        readonly Field[] fields = new Field[Rows * 2];
        // Spatial bins share one generator/PRNG. Each half can be culled independently.
        sealed class MeadowBuffer68 {
            internal readonly List<Vector3> roots = new List<Vector3>();
            internal readonly List<Vector2> uv = new List<Vector2>();
            internal List<byte> mask;
            internal void Reset(List<byte> next){roots.Clear();uv.Clear();mask=next;mask.Clear();}
        }
        readonly MeadowBuffer68 inner68=new MeadowBuffer68(),outer68=new MeadowBuffer68();
        readonly List<int> fieldIndices=new List<int>(49152);
        internal void Probe57(bool show)=>owner.gameObject.SetActive(show);
        readonly Transform owner;
        readonly Material blades;
        JourneyId fieldJourney;
        bool fieldNetwork;
        int settledCentre=int.MinValue,settledRadius,settledChunks;

        int lastBack61;
        int checkedRow=int.MinValue;
        JourneyId checkedJourney;
        bool checkedNetwork, stationNearby;
        Field NewField(){
            var f=new Field{obj=new GameObject("Meadow strip")};
            f.obj.SetActive(false);
            f.obj.transform.SetParent(owner,false);
            f.obj.layer=owner.gameObject.layer;
            f.mesh=FieldMesh68(f.obj);
            var child=new GameObject("Outer meadow");
            child.transform.SetParent(f.obj.transform,false);
            child.layer=f.obj.layer;
            f.outer=FieldMesh68(child);
            return f;
        }
        // Stage ONE additional invisible row. Generate each side on a
        // different frame, clear of the 25/100-m rollover and LOD changes.
        // On a cut/teleport, or while restoring, use the normal path below.
        readonly Field[] upcoming=new Field[2];
        float lastFocus=float.NaN;
        void Stage(RearWindow61 rear,float focus,float previousFocus,int centre,int radius,HashSet<int> loaded){
            if(radius<1||float.IsNaN(previousFocus)||focus==previousFocus)return;
            int sign=focus>previousFocus?1:-1;
            float fraction=focus/Step-centre;
            if(sign<0)fraction=1-fraction;
            if(fraction<.55f)return;
            int row=centre+sign*(radius+1);
            int start=row*Step;
            if(start<VegPlan.Start||start>=End79(fieldJourney,fieldNetwork)||rear.Behind(start)>=300||
                fieldNetwork&&start>=VegPlan.CoastEnd&&!loaded.Contains(Chunk(start)))return;
            int first=((row%Rows+Rows)%Rows)*2;
            for(int j=0;j<2;j++){
                if(j==1&&fraction<.79f)return;
                if(fields[first+j]?.row==row)continue;
                var f=upcoming[j];
                if(f==null)upcoming[j]=f=NewField();
                if(f.row==row)continue;
                float back=rear.Behind(start+Step*.5f);
                f.density61=back<100?100:back<200?70:35;
                BuildField(f,start,j==0?-1:1,fieldJourney,f.density61);
                f.row=row;
                return;
            }
        }

        void UpdateFields(RearWindow61 rear,float focus, JourneyId journey, bool ultra, int pressure,HashSet<int> loaded)
        {
            int centre = Mathf.FloorToInt(focus / Step);
            // Keep a low-cost field beyond the modelled verges on Standard.
            float target = pressure>=2 ? 0 : ultra ? (pressure==1?185:375) : (pressure==1?95:180);
            // Retain a short platform verge even on the lowest frame budget.
            if(pressure>=2){
                if(checkedRow!=centre || checkedJourney!=journey || checkedNetwork!=(loaded!=null)){
                    checkedRow=centre;checkedJourney=journey;checkedNetwork=loaded!=null;
                    stationNearby=false;
                    for(int n=-4;n<=4;n++){
                        int start=(centre+n)*Step;
                        if(map79!=null?map79.Platform79(start):
                           Nearby(start,-1,journey,checkedNetwork)!=Stop.None||
                           Nearby(start,1,journey,checkedNetwork)!=Stop.None){stationNearby=true;break;}
                    }
                }
                if(stationNearby)target=95;
            }
            fieldReach = Mathf.MoveTowards(fieldReach,target,Time.unscaledDeltaTime*250);
            int radius = Mathf.CeilToInt(Mathf.Max(target,fieldReach)/Step)+1;
            if (target==0 && fieldReach==0) radius=-1;
            Shader.SetGlobalVector(Window,new Vector4(focus,fieldReach,midXL,farXL));
            bool network=loaded!=null;
            // The network only adds chunks during a run. Keep updating wind and
            // fade uniforms above even when the rolling mesh window is complete.
            int chunks=network?loaded.Count:0;
            float previousFocus=lastFocus;lastFocus=focus;
            if(centre==settledCentre&&lastBack61==(int)(rear.Behind(0)/Step)&&radius==settledRadius&&chunks==settledChunks&&
               journey==fieldJourney&&network==fieldNetwork){
                Stage(rear,focus,previousFocus,centre,radius,loaded);
                return;
            }
            if(fieldJourney!=journey||fieldNetwork!=network)
                foreach(var pending in upcoming)if(pending!=null)pending.row=int.MinValue;
            lastBack61=(int)(rear.Behind(0)/Step);settledCentre=int.MinValue;
            int end=End79(journey,network);
            foreach (var f in fields)
            {
                if (f == null) continue;
                if (fieldJourney != journey || fieldNetwork!=network) f.row = int.MinValue;
                bool active = f.row >= centre-radius && f.row <= centre+radius&&rear.Behind(f.row*Step)<300;
                if (active != f.active){f.active=active;f.obj.SetActive(active);}
            }
            fieldJourney = journey;fieldNetwork=network;
            int budget = 2;
            for (int n=0; n<=2*radius && budget>0; n++)
            {
                int row = centre + (n%2==0 ? n/2 : -(n+1)/2);
                if (rear.Behind(row*Step)>=300||row*Step < VegPlan.Start || row*Step >= end) continue;
                if(network&&row*Step>=VegPlan.CoastEnd&&!loaded.Contains(Chunk(row*Step)))continue;
                int first = ((row%Rows+Rows)%Rows)*2;
                for (int j=0; j<2 && budget>0; j++)
                {
                    var f=fields[first+j];
                    float behind=rear.Behind(row*Step+Step*.5f);
                    int density=behind<100?100:behind<200?70:35;
                    if(f!=null&&f.row==row&&f.density61==density)continue;
                    if(f?.row!=row&&upcoming[j]?.row==row){
                        // This slot is outside the current active ring. Hide
                        // it before returning it to the two-element pool.
                        if(f!=null){
                            if(f.active){f.active=false;f.obj.SetActive(false);}
                            f.row=int.MinValue;
                        }
                        var ready=upcoming[j];upcoming[j]=f;
                        fields[first+j]=f=ready;
                    }
                    if(f==null)fields[first+j]=f=NewField();
                    if(f.row!=row)BuildField(f,row*Step,j==0?-1:1,journey,density);
                    else if(f.density61!=density){
                        // Only the subset of complete clumps changes as the
                        // tail passes. Keep positions, wind phase and bounds.
                        SelectDensity(f.mesh,f.innerMask,density,false);
                        SelectDensity(f.outer,f.outerMask,density,false);
                    }
                    f.density61=density;
                    f.row = row;
                    if(!f.active){f.active=true;f.obj.SetActive(true);}
                    budget--;
                }
            }
            if(budget>0){settledCentre=centre;settledRadius=radius;settledChunks=chunks;}
        }

        // A field sample is in the terrain grid. Test the actual world position
        // in each station's local frame, including the two concentric platforms.
        enum Stop { None, Sosnovaya, Forest, Lake, Cape, Grove, Kamenka }
        internal bool TwinPlatforms;
        static Stop Nearby(int row,int side,JourneyId journey,bool network)
        {
            if(row>=-325 && row<150)return Stop.Sosnovaya;
            if(row>=1275 && row<1575 && (journey==JourneyId.Local703||CapePlan.Coastal(journey)))return Stop.Forest;
            if(row>=2725 && row<3175)return Stop.Lake;
            if(row>=5150 && row<5500 && CapePlan.Coastal(journey))return Stop.Cape;
            if(network && side<0 && row>=6750 && row<7250)return Stop.Grove;
            if(network && side>0 && row>=7325 && row<7700)return Stop.Kamenka;
            return Stop.None;
        }

        TrackPose PlatformFrame(Stop stop)
        {
            if(stop==Stop.Grove||stop==Stop.Kamenka){
                bool spur=stop==Stop.Kamenka;
                float s=spur?Junction45.Kamenka-80:Junction45.GroveCentre;
                var origin=route.At(s).Position;
                float side=spur?1:-1;
                return new TrackPose(origin+Vector3.right*(side*Junction45.East(s)),
                    Quaternion.Euler(0,side*Junction45.Heading(s)*Mathf.Rad2Deg,0));
            }
            return route.At(stop==Stop.Cape?CapePlan.End:stop==Stop.Lake?Line.Terminus:0);
        }

        bool Meadow(Stop stop,float d,float x,Vector3 local)
        {
            if(SortPlan78.Reserve(d,x))return false;
            float a=local.x,z=local.z;
            switch(stop){
                case Stop.Sosnovaya:
                    if(TwinPlatforms){
                        if(d<100 && x<0 && x>RailWorld.Side37-2.95f)return false;
                        if(z>=-255 && z<=45 && a>=-13.055f && a<=8.41f)return false;
                        return true;
                    }
                    goto case Stop.Lake;
                case Stop.Lake:
                    return !(z>=-186 && z<=18 && a>0 && a<=9.98f)
                        && !(z>=-90 && z<=-42 && a>9 && a<=21.7f);
                case Stop.Forest:
                    return d<ServicePlan.DeckStart||d>ServicePlan.DeckEnd||x<0||x>ServicePlan.OuterEdge;
                case Stop.Cape:
                    if(z>=-186&&z<=21&&a>0&&a<=8.2f)return false;
                    if(z>=-108&&z<=-40&&a>8&&a<=18.7f)return false;
                    return !(z>=-44.9f&&z<=-33.1f&&a>8&&a<=32);
                case Stop.Grove:
                    const float radius=(float)Junction45.PlatformRadius;
                    float r=Mathf.Sqrt((radius+a)*(radius+a)+z*z)-radius;
                    if(r>-7.05f&&r<2.95f)return false;
                    if(Mathf.Abs(Mathf.Atan2(z,radius+a))<=.29f && r>=-12.11f && r<=7.83f)return false;
                    return !(Mathf.Abs(z)<=21.1f&&a>=3.83f&&a<=30.63f);
                case Stop.Kamenka:
                    if(Mathf.Abs(a)<2.95f)return false;
                    if(z>=-115&&z<=105&&a>0&&a<=9)return false;
                    return !(Mathf.Abs(z)<=35&&a>8&&a<=24.4f);
                default:return false;
            }
        }

        Mesh FieldMesh68(GameObject go){
            var mesh=new Mesh{name="Windblown meadow"};
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=blades;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            return mesh;
        }
        void BuildField(Field field, int start, int side, JourneyId journey,int density)
        {
            inner68.Reset(field.innerMask);outer68.Reset(field.outerMask);
            var ground=map79==null?new Countryside.Sampler(route):default;
            var rng = new System.Random(unchecked(start*3917 + side*8317 + 177));
            float Next() => (float)rng.NextDouble();
            bool split=fieldNetwork&&start>=Junction45.Toe;
            // Beyond the fork the old outer bin straddled 640 m with an
            // empty middle. Repartition by side of this road instead, still
            // two culling volumes and exactly the same generated clumps.
            bool separate=split&&VegPlan.East(start)>125;
            var stop=map79==null?Nearby(start,side,journey,fieldNetwork):Stop.None;
            bool station=stop!=Stop.None;
            var frame=station?PlatformFrame(stop):default;
            var inverse=station?Quaternion.Inverse(frame.Rotation):Quaternion.identity;
            bool firstRow=station&&Nearby(start-Step,side,journey,fieldNetwork)!=stop;
            bool lastRow=station&&Nearby(start+Step,side,journey,fieldNetwork)!=stop;
            bool deck=station||map79!=null&&map79.Platform79(start);
            for(int pass=0;pass<(split?2:1);pass++)
            for (int band=deck?-1:0; band<3; band++)
            {
                float from = band<0 ? (split?2.45f:2.95f) : band==0 ? 11.5f : band==1 ? 36 : 100;
                float to = band<0 ? 11.5f : band==0 ? 36 : band==1 ? 100 : 320;
                float step = band<0 ? .46f : band==0 ? .7f : band==1 ? 1.5f : 2.8f;
                for (float a=from; a<to; a+=step)
                for (float z=0; z<Step; z+=step)
                {
                    float x = side*(a+Next()*Mathf.Min(step,to-a));
                    float d = start+z+Next()*Mathf.Min(step,Step-z);
                    float east=split?VegPlan.East(d):0;
                    if(split){
                        float across=east+(pass==0?x*side:-x*side);
                        if(across<=0)continue;
                        x=side*across;
                    }
                    bool verge=deck&&band<=1;
                    Vector3 point;
                    if(map79!=null){
                        if(!map79.Ground79(d,x,false,out point))continue;
                    }else{
                        if (!verge&&!VegPlan.Clear(d,x,true,journey,grass:true,network:fieldNetwork)) continue;
                        point=ground.Surface(x,d);
                        if(verge&&!Meadow(stop,d,x,inverse*(point-frame.Position)))continue;
                        if(x>12 && ((d>=2280 && d<2790 && x<=140) || (d>=4790 && d<5950))
                            && point.y<Countryside.Waterline(route,x,d).y+.32f)continue;
                    }
                    point.y -= .065f;
                    float h = .88f + Next()*.88f;
                    if(verge){
                        // Low mixed grasses at the wall, blending into the long meadow.
                        float lateral=split?Mathf.Abs(Mathf.Abs(x)-east):Mathf.Abs(x);
                        float blend=Mathf.SmoothStep(0,1,(lateral-5)/14);
                        h*=Mathf.Lerp(.4f+.32f*Mathf.PerlinNoise(x*.21f,d*.16f),1,blend);
                    }
                    if(band<0&&(firstRow||lastRow)){
                        float depth=firstRow?d-start:start+Step-d;
                        h*=Mathf.SmoothStep(0,1,depth/(8+Next()*16));
                    }
                    float angle = Next()*6.283185f;
                    float roll=Mathf.Repeat(angle*111.40846f,100f);
                    Vector3 axis = new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                    Vector3 cross = new Vector3(-axis.z,0,axis.x);
                    float spread = band<0 ? .145f : band==0 ? .19f : band==1 ? .35f : .52f;
                    // Consume the same PRNG stream first: adjoining meadows
                    // must not move when only a yard or the lane is cleared.
                    if(split&&side>0&&pass==1&&Klyuchevoy78.ClearLot(point,d,x,true))continue;
                    var buffer=(separate?pass==0:band==2)?outer68:inner68;
                    // High bit marks three blades. The remaining bits encode
                    // the first density at which the whole root is visible.
                    buffer.mask.Add((byte)((band<=0?128:0)+(roll<35?35:roll<70?70:100)));
                    Blade(buffer,point,axis*spread,cross*(spread*.55f),h,d);
                    Blade(buffer,point,cross*spread,-axis*spread,h*.82f,d);
                    if (band<=0) Blade(buffer,point,(axis+cross)*(.6f*spread),axis*spread,h*.68f,d);
                }
            }
            // Trace the wall between the rail clearance and open ground.
            // A narrow broken fringe hides the coarse meadow grid at the slab.
            if(station){
                for(int pass=0;pass<(split?2:1);pass++){
                    float sign=pass==0?side:-side;
                    for(float z=.06f;z<Step;z+=.15f+Next()*.14f){
                        float d=start+z,centre=split?side*VegPlan.East(d):0;
                        Vector3 Point(float offset)=>ground.Surface(centre+sign*offset,d);
                        bool Open(float offset)=>Meadow(stop,d,centre+sign*offset,inverse*(Point(offset)-frame.Position));
                        float lo=split?6f:3.1f,hi=split?34:16;
                        if(stop==Stop.Grove&&sign<0)lo=8.5f/Mathf.Cos(Junction45.Heading(d));
                        if(stop==Stop.Sosnovaya&&TwinPlatforms&&sign<0)lo=8;
                        if(Open(lo)||!Open(hi))continue;
                        for(int k=0;k<9;k++){
                            float mid=(lo+hi)*.5f;
                            if(Open(mid))hi=mid;else lo=mid;
                        }
                        float edge=hi+.035f+Next()*.095f;
                        if(edge>13&&d>4790&&d<5950)continue;
                        var root=Point(edge)-Vector3.up*.04f;
                        float h=.24f+.39f*Next();
                        var fringe=separate&&pass==0?outer68:inner68;
                        fringe.mask.Add(0); // wall fringe is always present
                        Blade(fringe,root,Vector3.forward*.14f,Vector3.right*(.09f*sign),h,d);
                        Blade(fringe,root,Vector3.right*.13f,Vector3.forward*(Next()*.19f-.095f),h*.8f,d);
                    }
                }
            }
            Upload68(field.mesh,inner68,density);
            Upload68(field.outer,outer68,density);
        }

        void SelectDensity(Mesh mesh,List<byte> mask,int density,bool bounds){
            if(mask.Count==0)return;
            fieldIndices.Clear();
            int first=0;
            foreach(byte root in mask){
                int end=first+(root>=128?9:6);
                if((root&127)<=density)
                    for(int i=first;i<end;i++)fieldIndices.Add(i);
                first=end;
            }
            mesh.SetTriangles(fieldIndices,0,bounds);
        }
        void Upload68(Mesh mesh,MeadowBuffer68 buffer,int density){
            var roots=buffer.roots;
            mesh.Clear();
            if(roots.Count==0)return;
            if(roots.Count>65535&&mesh.indexFormat!=UnityEngine.Rendering.IndexFormat.UInt32)
                mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(roots);
            mesh.SetUVs(0,buffer.uv);
            SelectDensity(mesh,buffer.mask,density,true);
            var bounds = mesh.bounds;
            bounds.Expand(new Vector3(4,2,4));
            mesh.bounds = bounds;
        }

        static void Blade(MeadowBuffer68 buffer,Vector3 p,Vector3 span,Vector3 lean,float h,float d)
        {
            var roots=buffer.roots;var uv=buffer.uv;
            roots.Add(p-span*.45f); roots.Add(p+span*.45f); roots.Add(p+lean+Vector3.up*h);
            // The high bit of the height holds the tip flag. An edge stem
            // can be exactly zero; use a reserved value instead of negative
            // zero so even fast-math shader builds reproduce its UV.
            uv.Add(new Vector2(h,d));uv.Add(new Vector2(h,d));uv.Add(new Vector2(h==0?-4f:-h,d));
        }

        internal void Dispose()
        {
            if(blades)Object.Destroy(blades);
            foreach (var f in fields) if (f != null){Object.Destroy(f.mesh);Object.Destroy(f.outer);}
            foreach (var f in upcoming) if (f != null){Object.Destroy(f.mesh);Object.Destroy(f.outer);}
        }

        static int Chunk(int d)=>VegPlan.Start+((d-VegPlan.Start)/VegPlan.Chunk)*VegPlan.Chunk;

        // Each patch spans a little over 7 m across and 10 m along the rails.
        // Leave the ballast clear and follow the two outer shoulders through
        // the switches. Add the inner shoulders only once there is room.
        static bool Location(int d,int strip,JourneyId journey,bool network,out float x,out float yaw)
        {
            int side=(strip&1)==0?-1:1;
            x=side*8.05f;yaw=0;
            if(SortPlan78.Reserve(d,x))return false;
            if(d<155||Mathf.Abs(d-Crossing38.Site)<18)return false;
            if(network&&d>5450){
                if(d<5470)return false;
                if(d<Junction45.Toe)return strip<2;
                float east=VegPlan.East(d),angle=Junction45.Heading(d),cs=Mathf.Cos(angle);
                bool branch=strip>=2;
                if(d>=(branch?Junction45.RoadEnd-10:7240))return false;
                if(branch&&Junction45.NearSite(d,28))return false;
                if(branch&&side<0&&(d>=8500&&d<=9120||d>=9500&&d<=10182))return false;
                int road=branch?1:-1;
                // Stagger the two inner edges until a full second strip fits.
                if(side!=road&&2*east*cs<(branch?24:16))return false;
                float offset=side*8.05f;
                if(!branch&&side<0&&d>Junction45.Yard-10){
                    Junction45.Offset(d,out float west,out float loss,out float turn,true);
                    offset+=(west+east)*cs+(loss-Junction45.Loss(d))*Mathf.Sin(angle);
                    angle=-turn;
                }
                x=road*east+offset/cs;
                yaw=road*angle*Mathf.Rad2Deg;
                if(!branch&&d>=6805&&d<=7205)return false;
                if(branch&&d>=Tunnel49.Start-20&&d<Tunnel49.End+20)return false;
                if(branch&&side>0&&d>=7375&&d<=7655)return false;
                return true;
            }
            if(strip>=2||d>=(CapePlan.Coastal(journey)?5940:3500))return false;
            if((d>2740&&d<3160)||(d>5180&&d<5470))return false;
            if(side<0)return d<540||d>1010;
            if(d>=ServicePlan.DeckStart-18&&d<=ServicePlan.DeckEnd+18)return false;
            return journey!=JourneyId.Meet707||d<MeetPlan.LowJoin-35||d>MeetPlan.HighJoin+35;
        }

        void Place(int centre,JourneyId journey,bool network)
        {
            for(int row=centre-Radius;row<=centre+Radius;row++){
                if(previous!=int.MinValue&&service==journey&&network==previousNetwork&&
                    Mathf.Abs(row-previous)<=Radius)continue;
                int first=((row%Slots+Slots)%Slots)*Strips,d=row*10+5;
                for(int j=0;j<Strips;j++){
                    var patch=patches[first+j];
                    float yaw=0;
                    Vector3 pos;
                    if(map79!=null){
                        if(j>=2||!map79.Ground79(d,j==0?-8.05f:8.05f,true,out pos)){
                            if(patch!=null)patch.valid=false;
                            continue;
                        }
                    }else{
                        if(!Location(d,j,journey,network,out float x,out yaw)){
                            if(patch!=null)patch.valid=false;
                            continue;
                        }
                        pos=Countryside.Surface(route,x,d);
                    }
                    if(patch==null)patch=patches[first+j]=new Patch(prefab,owner);
                    patch.chain=d;patch.valid=true;patch.chunk=Chunk(d);
                    // On the branches the rows are spaced in projected chainage.
                    // Compensate along the tangent only, never across the track.
                    float stretch=network&&d>Junction45.Toe?1.035f/Mathf.Cos(yaw*Mathf.Deg2Rad):1f;
                    patch.root.localScale=new Vector3(1,1,stretch);
                    var rotation=route.At(d).Rotation*Quaternion.Euler(0,yaw,0);
                    patch.position=pos-Vector3.up*.025f;
                    patch.root.SetPositionAndRotation(patch.position,rotation);
                    // Bound every rotated layer, including the extra 22% blade height.
                    var e=patchExtent67;
                    var axisX=rotation*Vector3.right*e.x;
                    var axisY=rotation*Vector3.up*(e.y*1.22f);
                    var axisZ=rotation*Vector3.forward*(e.z*Mathf.Abs(stretch));
                    var half=new Vector3(
                        Mathf.Abs(axisX.x)+Mathf.Abs(axisY.x)+Mathf.Abs(axisZ.x),
                        Mathf.Abs(axisX.y)+Mathf.Abs(axisY.y)+Mathf.Abs(axisZ.y),
                        Mathf.Abs(axisX.z)+Mathf.Abs(axisY.z)+Mathf.Abs(axisZ.z));
                    patch.box67=new Bounds(patch.position,2*(half+Vector3.one*5f));
                }
            }
            previous=centre;service=journey;previousNetwork=network;
        }

        internal void Update(RearWindow61 rear,float focus,Vector3 eye,JourneyId journey,bool ultra,int pressure,HashSet<int> loaded=null)
        {
            bool network=loaded!=null;
            for(int pass=0;pass<2;pass++){
                var frame=route.At(focus);
                float scale=network?Mathf.Cos(Junction45.Heading(focus)):1;
                focus=Mathf.Clamp(focus+Vector3.Dot(eye-frame.Position,frame.Rotation*Vector3.forward)/scale,
                    VegPlan.Start,End79(journey,network));
            }
            int centre=Mathf.FloorToInt(focus/10f);
            if(previous!=centre||service!=journey||network!=previousNetwork)Place(centre,journey,network);
            bool full=ultra&&pressure==0;
            float dt=tallRange<0?2f:Mathf.Min(.05f,Time.unscaledDeltaTime);
            // Preserve a distant silhouette even under thermal pressure.
            farRange=Mathf.MoveTowards(farRange,ultra?226:146,dt*180);
            denseRange=Mathf.MoveTowards(denseRange,full?68:40,dt*80);
            tallRange=Mathf.MoveTowards(tallRange,pressure>=2?32:ultra?(full?128:86):62,dt*100);
            midXL=Mathf.MoveTowards(midXL,pressure>=2?82:ultra?(full?208:156):112,dt*125);
            farXL=Mathf.MoveTowards(farXL,pressure>=2?128:ultra?(full?300:236):180,dt*165);
            extraWeight=Mathf.MoveTowards(extraWeight,full?1:0,dt*1.6f);
            UpdateFields(rear,focus,journey,ultra,pressure,loaded);
            Shader.SetGlobalVector(Ranges,new Vector4(farRange,denseRange,tallRange,1+.22f*extraWeight));
            float reach=Mathf.Max(farRange,farXL)+12;
            if(!camera65||!camera65.isActiveAndEnabled)camera65=Camera.main;
            bool cull65=patchExtent67.sqrMagnitude>0 && camera65 && !camera65.stereoEnabled && Camera.allCamerasCount==1;
            if(cull65)GeometryUtility.CalculateFrustumPlanes(camera65,planes65);
            foreach(var p in patches){
                if(p==null)continue;
                if(!p.valid||(network&&p.chunk>=VegPlan.CoastEnd&&!loaded.Contains(p.chunk))){
                    p.Show(false);continue;
                }
                float back=rear.Behind(p.chain);
                if(back>=300){p.Show(false);continue;}
                float sq=(p.position-eye).sqrMagnitude;
                if(sq>=reach*reach){p.Show(false);continue;}
                // Reject only whole shadowless tiles beyond the padded frustum.
                // Re-evaluate layers before drawing on the first frame back in view.
                if(cull65 && !GeometryUtility.TestPlanesAABB(planes65,p.box67)){p.Show(false);continue;}
                float d=Mathf.Sqrt(sq);
                if(back>100)d+=Mathf.SmoothStep(0,1,(back-100)/200)*105;
                p.Show(d<reach);
                if(d>=reach)continue;
                float fill=.76f*extraWeight*Mathf.SmoothStep(0,1,(42f-d)/24f);
                int mask=(d<farRange+12?1:0)|(d<denseRange+12?2:0)|(d<tallRange+12?4:0)
                    |(d<midXL+12?8:0)|(d<farXL+12?16:0)|(fill>0?32:0);
                p.Layers(mask,fill);
            }
        }
    }
}
