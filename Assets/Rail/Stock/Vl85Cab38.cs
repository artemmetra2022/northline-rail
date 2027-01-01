using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace RailSim {
 // Private VL85-v3 geometry. One active interior is reparented to either section;
 // passing and shunting locomotives never instantiate the interior.
 internal sealed class Vl85Cab38:IDisposable {
    internal const string Path="Vl85Cab38/";
    internal static readonly Vector3 Offset=new Vector3(0,1.945f,9.52f);
    internal static readonly Vector3 Seated=new Vector3(.80f,1.47f,-.15f),DeskEye=new Vector3(.90f,1.38f,-.26f);
    static StockModel high,low;static Material[] palette;
    readonly Transform root;readonly Dictionary<string,Transform> nodes=new Dictionary<string,Transform>();
    readonly MeshFilter[] filters;readonly Mesh[][] meshes;
    readonly MeshRenderer[] lights=new MeshRenderer[5];readonly Transform[] gauges=new Transform[9];readonly Light dome;
    static readonly Color[] colours={new Color(.14f,.91f,.29f),new Color(1f,.76f,.17f),new Color(1f,.53f,.12f),new Color(1f,.13f,.06f),new Color(.82f,.86f,1f)};
    readonly MaterialPropertyBlock block=new MaterialPropertyBlock();
    int lod=-1,lastAspect=-1;readonly WetPane39 pane39;
    readonly Vl85Desk54 desk;
    internal Transform Root=>root;
    internal Vector3 WorldAnchor38(string role,Vector3 localOffset)=>role=="RB"?root.TransformPoint(Vl85Desk54.RB):nodes[role].TransformPoint(localOffset);
    internal static bool Available=>Resources.Load<TextAsset>(Path+"Cab038Ready");
    static StockModel Model(int n){var model=n==0?high:low;if(!model){
        model=Resources.Load<StockModel>(Path+(n==0?"Desk":"DeskMobile"));
        if(!model||model.Parts==null||model.Parts.Length!=28)throw new InvalidOperationException("VL85-v3 incomplete cabin LOD");
        if(n==0)high=model;else low=model;
    }return model;}
    static void Assets(){
        if(palette!=null&&palette.Length==23&&palette[0])return;
        palette=new Material[23];
        for(int i=0;i<palette.Length;i++){
            var f=CabCatalogue38.Finishes[i];var m=Art.Surface("ВЛ85 v3 · "+f.Name,f.Color,f.Metal,f.Smooth);palette[i]=m;
            // URP/Lit with normal and metallic/gloss maps transformed from the author's glTF.
            m.SetFloat("_Cull",(float)CullMode.Off);m.enableInstancing=true;
            if(f.Normal.Length!=0){var n=Resources.Load<Texture2D>(Path+f.Normal);var mask=Resources.Load<Texture2D>(Path+f.Mask);if(!n||!mask)throw new InvalidOperationException("VL85-v3 texture pair "+f.Name);
                m.SetTexture("_BumpMap",n);m.SetFloat("_BumpScale",.8f);m.EnableKeyword("_NORMALMAP");
                m.SetTexture("_MetallicGlossMap",mask);m.SetFloat("_Smoothness",1f);m.EnableKeyword("_METALLICSPECGLOSSMAP");}
            if(i==7||i==10||i==11||i==12||i==13||i==14){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",Color.black);}
        }
    }
    internal Vl85Cab38(Transform owner,bool rear,bool ultra){
        Assets();root=new GameObject("ВЛ85 · авторская кабина v3").transform;Mount(owner,rear);
        int first=ultra?0:1;var model=Model(first);filters=new MeshFilter[model.Parts.Length];meshes=new Mesh[2][]{new Mesh[filters.Length],new Mesh[filters.Length]};
        for(int i=0;i<filters.Length;i++){
            var a=model.Parts[i];string role=a.Mesh.name;

            var p=new GameObject(role);p.transform.SetParent(root,false);p.transform.localPosition=CabCatalogue38.Pivot(role);nodes.Add(role,p.transform);
            filters[i]=p.AddComponent<MeshFilter>();meshes[first][i]=a.Mesh;
            var mat=new Material[a.Materials.Length];for(int j=0;j<mat.Length;j++){if(!a.Materials[j].StartsWith("Cab38_",StringComparison.Ordinal))throw new InvalidOperationException("VL85-v3 invalid material");mat[j]=palette[int.Parse(a.Materials[j].Substring(6),System.Globalization.CultureInfo.InvariantCulture)];}
            var rd=p.AddComponent<MeshRenderer>();rd.sharedMaterials=mat;rd.shadowCastingMode=ShadowCastingMode.Off;rd.receiveShadows=false;rd.lightProbeUsage=LightProbeUsage.Off;
            if(role.StartsWith("Gauge",StringComparison.Ordinal))gauges[int.Parse(role.Substring(5))]=p.transform;
            if(role.StartsWith("Lamp",StringComparison.Ordinal))lights[int.Parse(role.Substring(4))]=rd;
            if(!Application.isEditor){if(a.Mesh.isReadable)a.Mesh.UploadMeshData(true);}
        }
        var bulb=new GameObject("Плафон секции");bulb.transform.SetParent(root,false);bulb.transform.localPosition=new Vector3(.73f,1.99f,-.06f);dome=bulb.AddComponent<Light>();dome.type=LightType.Point;dome.intensity=1.1f;dome.range=3.0f;dome.shadows=LightShadows.None;dome.color=new Color(1,.87f,.68f);dome.enabled=false;
        nodes["WipeL"].gameObject.SetActive(false);nodes["WipeR"].gameObject.SetActive(false);
        SideWindows();
        SideVent72.Install(root,1.555f,1.0114f,1.711f,-.721f,-.191f,.49f,-.005f,.065f,.065f,.22f);
        pane39=new WetPane39(root,1.407f,1.164f,.967f,1.325f,.783f,true);pane39.SelectEnd(rear);
        Extinguisher39.Put(root,new Vector3(-1.32f,.048f,-.58f),Quaternion.Euler(0,68,0),.64f);
        desk=new Vl85Desk54(root);
        Detail(ultra);
    }
    // BodyA glass coordinates relative to the cab floor. Mount mirrors the complete
    // assembly for section B. The exterior renderer is disabled while seated.
    static Mesh sideLights,sideTrim;
    static Material reveal,gasket;
    void SideWindows(){
        if(!sideLights||!sideTrim){
            var v=new List<Vector3>();var glass=new List<int>();var lining=new List<int>();var seal=new List<int>();
            void Quad(List<int> to,Vector3 a,Vector3 b,Vector3 c,Vector3 d){
                int n=v.Count;v.Add(a);v.Add(b);v.Add(c);v.Add(d);
                to.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
            }
            foreach(int side in new[]{-1,1}){
                float x1=side<0?-1.57825f:1.56832f,x2=side<0?-1.60586f:1.59759f;
                Vector3 P(float x,float y,float z)=>new Vector3(x,y,z)-Offset;
                var a=P(x1,2.95641f,8.79862f);var b=P(x1,3.65573f,8.80026f);
                var c=P(x1,3.65573f,9.32990f);var d=P(x1,2.95641f,9.32887f);
                var e=P(x2,2.95641f,9.46825f);var f=P(x2,3.65573f,9.46989f);
                var g=P(x2,3.65573f,9.90226f);var h=P(x2,2.95641f,10.08264f);
                void Pane(Vector3 l,Vector3 u,Vector3 r,Vector3 w){
                    Quad(glass,l,u,r,w);
                    var corners=new[]{l,u,r,w};var middle=(l+u+r+w)*.25f;
                    for(int i=0;i<4;i++){
                        var m=corners[i];var n=corners[(i+1)%4];
                        var lip=Vector3.left*side*.006f;
                        Quad(seal,m+lip,n+lip,Vector3.Lerp(n,middle,.066f)+lip,Vector3.Lerp(m,middle,.066f)+lip);
                        Quad(seal,m,n,n+lip,m+lip);
                    }
                }
                Pane(e,f,g,h);
                Quad(lining,d,c,f,e);
                Vector3 L(float y,float z)=>new Vector3(side*1.52f,y,z);
                Quad(lining,L(.94f,-.85f),L(2.07f,-.85f),b,a);
                Quad(lining,h,g,L(2.07f,.77f),L(.94f,.77f));
                Quad(lining,b,L(2.07f,-.85f),L(2.07f,.77f),g);
                Quad(lining,b,g,f,c);
                Quad(lining,a,h,L(.94f,.77f),L(.94f,-.85f));
                Quad(lining,a,d,e,h);
            }
            Mesh Make(string name,params List<int>[] groups){
                var mesh=new Mesh{name=name};mesh.SetVertices(v);mesh.subMeshCount=groups.Length;
                for(int i=0;i<groups.Length;i++)mesh.SetTriangles(groups[i],i);
                mesh.RecalculateNormals();mesh.UploadMeshData(true);return mesh;
            }
            sideLights=Make("ВЛ85 • боковое остекление",glass);
            sideTrim=Make("ВЛ85 • простенки и резина",lining,seal);
            reveal=Art.Surface("ВЛ85 • откос",new Color(.39f,.48f,.47f),0,.22f);
            gasket=Art.Surface("ВЛ85 • уплотнитель",new Color(.057f,.066f,.068f),0,.12f);
            foreach(var m in new[]{reveal,gasket})m.SetFloat("_Cull",(float)CullMode.Off);
        }
        void Add(Mesh mesh,params Material[] materials){
            var go=new GameObject(mesh.name);go.transform.SetParent(root,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterials=materials;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
        }
        Add(sideLights,Vl85Rig35.SideGlass38);Add(sideTrim,reveal,gasket);
    }
    internal void Mount(Transform owner,bool rear){root.SetParent(owner,false);root.localRotation=Quaternion.Euler(0,rear?180:0,0);root.localPosition=root.localRotation*Offset;pane39?.SelectEnd(rear);}
    internal void Visible(bool value){root.gameObject.SetActive(value);if(!value)dome.enabled=false;}
    internal void Detail(bool ultra){int n=ultra?0:1;if(lod==n)return;lod=n;var model=Model(n);for(int i=0;i<filters.Length;i++){var m=meshes[n][i];if(!m){m=model.Parts[i].Mesh;if(m.name!=filters[i].gameObject.name)throw new InvalidOperationException("VL85-v3 LOD role mismatch");meshes[n][i]=m;if(!Application.isEditor&&m.isReadable)m.UploadMeshData(true);}filters[i].sharedMesh=m;}}
    void Rotation(string k,float x,float y,float z){nodes[k].localRotation=Quaternion.Euler(x,y,z);}
    internal static float Needle(int i,FleetDrive35 r){
        switch(i){case 0:return r.ContactA||r.ContactB?25/30f:0;case 1:return r.EffectiveTraction*(1-.38f*Mathf.Clamp01((r.Kmh-35f)/50f));case 2:return r.EffectiveTraction*Mathf.Min(1f,24.4f/Mathf.Max(1f,Mathf.Abs(r.Speed)));
            case 3:return r.Power;case 4:return Mathf.Max(r.BrakeCylinder,r.AuxCylinder38)*.58f;case 5:return r.Air*.54f;case 6:return Mathf.Max(0,(1-r.BrakeCylinder)*.50f);
            case 7:return (1-r.Brake)*.50f;default:return Mathf.Clamp01(r.Kmh/150f);}
    }
    internal void Values(FleetDrive35 r,bool lamp,bool headlights,bool sweep,Aspect aspect,bool rear,float dt,Klub53 safety){
        if(!root.gameObject.activeSelf)return;
        desk.Refresh(safety,r);
        // Front four electrical scales sweep 128°, circular gauges 250°. Simulated indications, not real equipment calibration.
        for(int i=0;i<9;i++){float angle=i<4?64.17f-128.34f*Needle(i,r):130.06f-260.12f*Needle(i,r);gauges[i].localRotation=Quaternion.Euler(0,0,angle+RideMotion48.Dial76(r,i));}
        Rotation("Wheel",0,250*r.Power,0);Rotation("Reverse",0,VlDirection38.LeverAngle(VlDirection38.Local(rear,r.Direction)),0);
        Rotation("Brake",0,-72*r.Brake,0);Rotation("Aux",0,-58*r.Aux38,0);
        Rotation("PantoA",r.PantographACommand?17:-6,0,0);Rotation("PantoB",r.PantographBCommand?17:-6,0,0);
        Rotation("Light",headlights?16:-4,0,0);Rotation("Dome",lamp?16:-4,0,0);Rotation("Wiper",sweep?16:-4,0,0);Rotation("Emergency",r.Emergency?22:0,0,0);
        // White means travel away from the active cab's forward view, not travel west.
        // On a normal return in cab II the coordinate direction is negative but the cab faces forward.
        int travel=r.Stopped?r.Direction:Math.Sign(r.Speed);
        int a=VlDirection38.Local(rear,travel)<0?4:aspect==Aspect.Clear?0:aspect==Aspect.Caution?1:3;
        if(a!=lastAspect){lastAspect=a;for(int i=0;i<lights.Length;i++){block.Clear();Color c=colours[i];block.SetColor("_BaseColor",i==a?c:c*.15f);block.SetColor("_EmissionColor",i==a?c.linear*.9f:Color.black);lights[i].SetPropertyBlock(block);}}
        if(dome.enabled!=lamp)dome.enabled=lamp;
    }
    internal void Film39(float dt,float wet,bool snow,bool sweep){pane39.Advance(dt,wet,snow,sweep);}
    public void Dispose(){desk.Dispose();pane39.Dispose();if(root)UnityEngine.Object.Destroy(root.gameObject);}
 }
}
