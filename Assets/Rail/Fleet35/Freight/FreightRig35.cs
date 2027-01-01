using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace RailSim
{
    // One body, two independent bogies, each wheelset has its own rail-relative pivot.
    // Unity resources are immutable and shared across cars. No per-frame mesh creation.
    internal sealed class FreightRig35 : IDisposable
    {
        sealed class Record {public MeshFilter Filter; public Mesh[] Detail=new Mesh[3];}
        sealed class ResourceSet {public StockModel[] Levels;public Material Material;}
        static bool? installed;
        // A small optional overlay marker; no material/mesh allocation to decide whether to show the depot option.
        internal static bool Available
        {
            get
            {
                if(installed.HasValue)return installed.Value;
                var m=Resources.Load<TextAsset>("RollingStock/Freight35Ready");
                installed=m && m.bytes.Length>=4 && m.bytes[0]=='F' && m.bytes[1]=='R' && m.bytes[2]=='3' && m.bytes[3]=='5';
                return installed.Value;
            }
        }
        static readonly Dictionary<string,ResourceSet> Shared=new Dictionary<string,ResourceSet>();
        readonly Transform root;readonly Transform[] bogie=new Transform[2],axles=new Transform[4];
        readonly List<Record> meshes=new List<Record>(8);readonly Transform coal;
        readonly float radius,halfbase;readonly float[] offsets;int detail=-1;bool disposed;
        internal Transform Body{get;}
        internal float Length{get;}
        static ResourceSet Assets(string key)
        {
            if(Shared.TryGetValue(key,out var r)&&r.Material&&r.Levels[0])return r;
            string prefix="RollingStock/"+key+"35";var levels=new StockModel[3];string[] names={"","Mid","Far"};
            for(int i=0;i<3;i++)
            {
                levels[i]=Resources.Load<StockModel>(prefix+names[i]);
                if(!levels[i]||levels[i].Parts==null||levels[i].Parts.Length!=(key=="Tank"?7:8))throw new InvalidOperationException("Bad freight model: "+prefix+names[i]);
                foreach(var p in levels[i].Parts)if(!Application.isEditor&&p.Mesh.isReadable)p.Mesh.UploadMeshData(true);
            }
            var material=Art.Surface(key=="Tank"?"Цистерна • окраска":"Полувагон • окраска",Color.white,0f,1f);
            var col=Resources.Load<Texture2D>(prefix+"Color");var metal=Resources.Load<Texture2D>(prefix+"Metal");
            if(!col||!metal)throw new InvalidOperationException("Missing freight atlas: "+prefix);
            material.enableInstancing=true;material.SetTexture("_BaseMap",col);material.SetTexture("_MetallicGlossMap",metal);material.EnableKeyword("_METALLICSPECGLOSSMAP");material.SetFloat("_Cull",(float)CullMode.Off);
            if(key=="Gondola"){var normal=Resources.Load<Texture2D>(prefix+"Normal");if(!normal)throw new InvalidOperationException("Missing normal atlas: "+prefix);material.SetTexture("_BumpMap",normal);material.EnableKeyword("_NORMALMAP");}
            var item=new ResourceSet{Levels=levels,Material=material};Shared[key]=item;return item;
        }
        // Mobile GLB conversion. Per material: three meshes, each with interleaved
        // float position, normal, UV and 16-bit triangle indices.
        const string Folder="WagonMobile/";
        sealed class Part {internal Material Paint;internal Mesh[] Levels=new Mesh[3];}
        static readonly Dictionary<string,Part[]> mobileParts=new Dictionary<string,Part[]>();
        static readonly Dictionary<string,Material> paints=new Dictionary<string,Material>();
        static Mesh ReadLevel(System.IO.BinaryReader input,string name,bool keepReadable)
        {
            int count=input.ReadInt32();
            var vertices=new Vector3[count];var normals=new Vector3[count];var uv=new Vector2[count];
            for(int i=0;i<count;i++){
                vertices[i]=new Vector3(input.ReadSingle(),input.ReadSingle(),input.ReadSingle());
                normals[i]=new Vector3(input.ReadSingle(),input.ReadSingle(),input.ReadSingle());
                uv[i]=new Vector2(input.ReadSingle(),input.ReadSingle());
            }
            var triangles=new int[input.ReadInt32()];
            for(int i=0;i<triangles.Length;i++)triangles[i]=input.ReadUInt16();
            var mesh=new Mesh{name=name,vertices=vertices,normals=normals,uv=uv,triangles=triangles};
            // Keep only the tiny wheel and bogie LOD2 sources readable for combining.
            if(!keepReadable)mesh.UploadMeshData(true);
            return mesh;
        }
        static Part[] LoadParts(string name)
        {
            if(mobileParts.TryGetValue(name,out var parts)&&parts[0].Paint&&parts[0].Levels[0])return parts;
            var data=Resources.Load<TextAsset>(Folder+name);
            if(!data)throw new InvalidOperationException("Missing wagon part "+name);
            using(var input=new System.IO.BinaryReader(new System.IO.MemoryStream(data.bytes))){
                parts=new Part[input.ReadInt32()];
                for(int i=0;i<parts.Length;i++){
                    string key=input.ReadString();
                    if(!paints.TryGetValue(key,out var paint)||!paint){
                        var texture=Resources.Load<Texture2D>(Folder+key);
                        if(!texture)throw new InvalidOperationException("Missing wagon texture "+key);
                        paint=Art.Surface(key,Color.white,.04f,.26f);
                        paint.SetTexture("_BaseMap",texture);
                        paint.SetFloat("_Cull",(float)CullMode.Off);
                        paint.enableInstancing=true;
                        paints[key]=paint;
                    }
                    var part=parts[i]=new Part{Paint=paint};
                    for(int l=0;l<3;l++)part.Levels[l]=ReadLevel(input,name+l,l==2&&(name=="Front"||name=="Axle0"));
                }
            }
            Resources.UnloadAsset(data);
            return mobileParts[name]=parts;
        }
        Transform Mount(string name,Transform parent)
        {
            var pivot=new GameObject(name).transform;
            pivot.SetParent(parent,false);
            foreach(var part in LoadParts(name)){
                var child=new GameObject(part.Paint.name);
                child.transform.SetParent(pivot,false);
                var filter=child.AddComponent<MeshFilter>();
                filter.sharedMesh=part.Levels[0];
                child.AddComponent<MeshRenderer>().sharedMaterial=part.Paint;
                meshes.Add(new Record{Filter=filter,Detail=part.Levels});
            }
            return pivot;
        }
        // LOD2 only. Bake both trucks at the source pivots, retaining their
        // original UVs and one submesh per paint. Shared by cars of equal base.
        sealed class RunningGear {
            internal Mesh Mesh;
            internal Material[] Paint;
        }
        static readonly Dictionary<float,RunningGear> gearCache=new Dictionary<float,RunningGear>();
        readonly GameObject distantGear;
        int gearStart;
        float lastFill=-1f;
        TrackPose lastFront,lastRear;
        bool placed,aligned;
        float lastCentre=float.NaN,lastRoll=float.NaN;
        static bool Same(TrackPose a,TrackPose b)=>
            a.Position.Equals(b.Position)&&a.Rotation.Equals(b.Rotation);

        GameObject BuildDistantGear()
        {
            if(!gearCache.TryGetValue(halfbase,out var gear)||!gear.Mesh||!gear.Paint[0]){
                var batches=new Dictionary<Material,List<CombineInstance>>();
                void Add(string name,Vector3 position){
                    foreach(var part in LoadParts(name)){
                        var mesh=part.Levels[2];
                        if(mesh.GetIndexCount(0)==0)continue;
                        if(!batches.TryGetValue(part.Paint,out var list))
                            batches.Add(part.Paint,list=new List<CombineInstance>());
                        list.Add(new CombineInstance{mesh=mesh,transform=Matrix4x4.Translate(position)});
                    }
                }
                for(int i=0;i<2;i++){
                    var pivot=new Vector3(0,0,i==0?halfbase:-halfbase);
                    Add("Front",pivot);
                    for(int j=0;j<2;j++)Add("Axle0",pivot+new Vector3(0,radius,offsets[i*2+j]));
                }
                var groups=new CombineInstance[batches.Count];
                var materials=new Material[batches.Count];
                int index=0;
                foreach(var batch in batches){
                    var group=new Mesh();
                    group.CombineMeshes(batch.Value.ToArray(),true,true);
                    groups[index]=new CombineInstance{mesh=group};
                    materials[index++]=batch.Key;
                }
                var combined=new Mesh{name="Freight running gear LOD2"};
                combined.CombineMeshes(groups,false,false);
                combined.RecalculateBounds();
                combined.UploadMeshData(true);
                foreach(var group in groups)UnityEngine.Object.Destroy(group.mesh);
                gearCache[halfbase]=gear=new RunningGear{Mesh=combined,Paint=materials};
            }
            var proxy=new GameObject("Running gear LOD2");
            proxy.SetActive(false);
            proxy.transform.SetParent(Body,false);
            proxy.AddComponent<MeshFilter>().sharedMesh=gear.Mesh;
            proxy.AddComponent<MeshRenderer>().sharedMaterials=gear.Paint;
            return proxy;
        }
        readonly bool mobile;
        internal FreightRig35(Transform parent,string key)
        {
            var profile=FreightDimensions35.Profile(key);Length=profile.Length;radius=profile.Radius;halfbase=profile.HalfBase;offsets=profile.Offsets;
            if(key!="Tank"&&key!="Gondola"){
                mobile=true;
                root=new GameObject(key).transform;root.SetParent(parent,false);
                Body=Mount(key,root);
                if(key=="Gondola-12-7023-02")coal=Mount("Coal",Body);
                gearStart=meshes.Count;
                for(int i=0;i<2;i++)bogie[i]=Mount("Front",root);
                for(int i=0;i<4;i++){
                    axles[i]=Mount("Axle0",bogie[i/2]);
                    axles[i].localPosition=new Vector3(0,radius,offsets[i]);
                }
                distantGear=BuildDistantGear();
                return;
            }
            var model=Assets(key);root=new GameObject(key=="Tank"?"Цистерна УВЗ":"Полувагон").transform;root.SetParent(parent,false);var table=new Dictionary<string,Transform>();
            for(int i=0;i<model.Levels[0].Parts.Length;i++)
            {
                var p=model.Levels[0].Parts[i];string name=p.Mesh.name;
                if(p.Materials.Length!=1||p.Materials[0]!="Passenger")throw new InvalidOperationException("Freight material contract");
                var n=new GameObject(name).transform;n.SetParent(root,false);var mf=n.gameObject.AddComponent<MeshFilter>();mf.sharedMesh=p.Mesh;n.gameObject.AddComponent<MeshRenderer>().sharedMaterial=model.Material;
                var m=new Record{Filter=mf};
                for(int l=0;l<3;l++){var q=model.Levels[l].Parts[i];if(q.Mesh.name!=name||q.Materials.Length!=1||q.Materials[0]!="Passenger")throw new InvalidOperationException("Freight LOD contract "+name);m.Detail[l]=q.Mesh;}
                meshes.Add(m);table.Add(name,n);
            }
            Body=table["Body"];bogie[0]=table["Front"];bogie[1]=table["Rear"];
            for(int i=0;i<4;i++){axles[i]=table["Axle"+i];axles[i].SetParent(bogie[i/2],false);axles[i].localPosition=new Vector3(0,radius,offsets[i]);}
            if(table.TryGetValue("Coal",out var cargo)){coal=cargo;coal.SetParent(Body,false);}
        }
        internal void Present(Func<float,TrackPose> track,float centre,float rollMetres,Vector3 eye,bool ultra,bool loaded)=>Present(track,centre,rollMetres,eye,ultra,loaded?1f:0f);
        internal void Present(Func<float,TrackPose> track,float centre,float rollMetres,Vector3 eye,bool ultra,float fill01)
        {
            if(disposed)return;
            var front=track(centre+halfbase);var rear=track(centre-halfbase);
            var position=(front.Position+rear.Position)*.5f;
            // Do not dirty the entire child hierarchy of a stopped consist
            // every frame. The same chainage can move to another track:
            // always sample both pivots, including after a shunting cut.
            if(!placed||centre!=lastCentre||!Same(front,lastFront)||!Same(rear,lastRear)){
                var up=front.Rotation*Vector3.up+rear.Rotation*Vector3.up;
                Body.SetPositionAndRotation(position,Quaternion.LookRotation(front.Position-rear.Position,up));
                lastCentre=centre;lastFront=front;lastRear=rear;placed=true;aligned=false;
            }
            float distance=Mathf.Max(0,(eye-position).magnitude-Length*.5f);bool show=distance<(ultra?1430f:810f);
            if(show!=root.gameObject.activeSelf)root.gameObject.SetActive(show);if(!show)return;
            float near=ultra?43f:28f,far=ultra?122f:86f;
            int next=detail<0?(distance<near?0:distance<far?1:2):detail==0?(distance>far+8?2:distance>near+6?1:0):detail==1?(distance<near-6?0:distance>far+8?2:1):distance<near-6?0:distance<far-8?1:2;
            bool baked=mobile&&next==2;
            if(next!=detail){
                if(mobile && (detail==2)!=baked){
                    distantGear.SetActive(baked);
                    for(int i=0;i<2;i++)bogie[i].gameObject.SetActive(!baked);
                }
                int count=baked?gearStart:meshes.Count;
                for(int i=0;i<count;i++)meshes[i].Filter.sharedMesh=meshes[i].Detail[next];
                detail=next;
            }
            if(!baked){
                if(!aligned){
                    bogie[0].SetPositionAndRotation(front.Position,front.Rotation);
                    bogie[1].SetPositionAndRotation(rear.Position,rear.Rotation);
                    aligned=true;
                }
                if(next!=2&&lastRoll!=rollMetres){
                    lastRoll=rollMetres;
                    var spin=RollingStock.WheelSpin(rollMetres,radius);
                    for(int i=0;i<4;i++)axles[i].localRotation=spin;
                }
            }
            if(coal&&lastFill!=fill01){
                lastFill=fill01;
                float a=Mathf.Clamp01(fill01);bool showCoal=a>.007f;
                if(coal.gameObject.activeSelf!=showCoal)coal.gameObject.SetActive(showCoal);
                // Author's near mound: y=2.551..2.774. Slide the whole mass within the open bed, not through its underside.
                // Full height reuses the unmodified source; tiny volumes contract around its centre.
                if(showCoal){float spread=Mathf.Sqrt(a);coal.localScale=new Vector3(.80f+.20f*spread,.20f+.80f*spread,.66f+.34f*spread);
                    float bottom=mobile?3.222158f:2.550794f;
                    coal.localPosition=new Vector3(0,Mathf.Lerp(mobile?1.54f:CoalFloor35,bottom,a)-bottom*coal.localScale.y,0);}
            }
        }
        const float CoalFloor35=1.274f; // Vertical ray intersections on the actual gondola deck: y=1.271m.
        public void Dispose(){if(disposed)return;disposed=true;UnityEngine.Object.Destroy(root.gameObject);}
    }
}
