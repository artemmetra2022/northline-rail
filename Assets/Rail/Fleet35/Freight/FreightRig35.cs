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
        internal FreightRig35(Transform parent,string key)
        {
            var profile=FreightDimensions35.Profile(key);Length=profile.Length;radius=profile.Radius;halfbase=profile.HalfBase;offsets=profile.Offsets;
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
            if(disposed)return;var front=track(centre+halfbase);var rear=track(centre-halfbase);var up=front.Rotation*Vector3.up+rear.Rotation*Vector3.up;
            Body.SetPositionAndRotation((front.Position+rear.Position)*.5f,Quaternion.LookRotation(front.Position-rear.Position,up));
            float distance=Mathf.Max(0,(eye-Body.position).magnitude-Length*.5f);bool show=distance<(ultra?1430f:810f);
            if(show!=root.gameObject.activeSelf)root.gameObject.SetActive(show);if(!show)return;
            float near=ultra?43f:28f,far=ultra?122f:86f;
            int next=detail<0?(distance<near?0:distance<far?1:2):detail==0?(distance>far+8?2:distance>near+6?1:0):detail==1?(distance<near-6?0:distance>far+8?2:1):distance<near-6?0:distance<far-8?1:2;
            if(next!=detail){foreach(var m in meshes)m.Filter.sharedMesh=m.Detail[next];detail=next;}
            bogie[0].SetPositionAndRotation(front.Position,front.Rotation);bogie[1].SetPositionAndRotation(rear.Position,rear.Rotation);
            var spin=RollingStock.WheelSpin(rollMetres,radius);for(int i=0;i<4;i++)axles[i].localRotation=spin;
            if(coal){
                float a=Mathf.Clamp01(fill01);bool showCoal=a>.007f;
                if(coal.gameObject.activeSelf!=showCoal)coal.gameObject.SetActive(showCoal);
                // Author's near mound: y=2.551..2.774. Slide the whole mass within the open bed, not through its underside.
                // Full height reuses the unmodified source; tiny volumes contract around its centre.
                if(showCoal){float spread=Mathf.Sqrt(a);coal.localScale=new Vector3(.80f+.20f*spread,.20f+.80f*spread,.66f+.34f*spread);
                    coal.localPosition=new Vector3(0,Mathf.Lerp(CoalFloor35,2.550794f,a)-2.550794f*coal.localScale.y,0);}
            }
        }
        const float CoalFloor35=1.274f; // Vertical ray intersections on the actual gondola deck: y=1.271m.
        public void Dispose(){if(disposed)return;disposed=true;UnityEngine.Object.Destroy(root.gameObject);}
    }
}
