using System;using System.IO;using System.IO.Compression;
using UnityEngine;
namespace RailSim
{
    // One locomotive + two coaches; high and medium distances reuse the player's
    // immutable stock resources. Only the distant merged proxies and traffic
    // headlamp are additional assets. The player's Ultra model is untouched.
    internal sealed class OpposingStock
    {
        sealed class Part{internal MeshFilter Filter;internal Mesh Mid,Far;internal Material[] Materials;internal bool Wheel;internal MeshRenderer Renderer;}
        sealed class Car
        {
            internal Transform Body,Detail,Proxy;internal Transform[] Trucks,Wheels;
            internal Part[] Parts;internal Part Collector;internal int Level=-1;internal float Base,Behind,Radius;
        }
        readonly Func<float,TrackPose> westPath;readonly RollingStock finishes;readonly Transform parent;
        PressureBlend detailPressure;GameObject root;bool submitted;Car[] cars;Mesh[] proxy;Material proxyMat;Material[] proxyMaterials;Mesh drawbar;readonly Transform[] links=new Transform[2];float lastArc=float.NaN;
        internal OpposingStock(Transform parent,RailRoute route,RollingStock source){this.parent=parent;westPath=s=>PassingAlignment.West(route,-s);finishes=source;}
        static Mesh[] LoadProxy()
        {
            var raw=Resources.Load<TextAsset>("Traffic/DispatchProxy");if(!raw)throw new InvalidDataException("Missing traffic proxy");
            using(var r=new BinaryReader(new GZipStream(new MemoryStream(raw.bytes,false),CompressionMode.Decompress)))
            {
                if(r.ReadUInt32()!=0x3852544e || r.ReadUInt16()!=1 || r.ReadUInt16()!=4)throw new InvalidDataException("NTR8 version");
                var models=new Mesh[4];for(int j=0;j<4;j++)
                {
                    int nv=r.ReadUInt16(),nt=r.ReadUInt16();if(nv<16||nv>20000||nt<12||nt>((j&1)==1?300:j==0?7500:3900))throw new InvalidDataException("Traffic proxy count");
                    var q=new Vector3[nv];for(int i=0;i<nv;i++)q[i]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                    var pos=new Vector3[3*nt];var index=new int[pos.Length];var colors=new Color32[pos.Length];
                    for(int i=0;i<pos.Length;i++){int k=r.ReadUInt16();if(k>=nv)throw new InvalidDataException("Traffic index");pos[i]=q[k];
                        // Proxy positions retain the mirrored source winding. Reorient these
                        // flat triangles before Unity derives their normals and culls back faces.
                        index[i]=i%3==1?i+1:i%3==2?i-1:i;}
                    for(int i=0;i<nt;i++){var c=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),SceneryMesh.Matte);colors[3*i]=colors[3*i+1]=colors[3*i+2]=c;}
                    var m=new Mesh{name=(j<2?"№706 EP20":"№706 coach")+((j&1)==0?" proxy":" wheel proxy")};m.vertices=pos;m.colors32=colors;m.triangles=index;m.RecalculateNormals();m.RecalculateBounds();m.UploadMeshData(true);models[j]=m;
                }
                if(r.BaseStream.ReadByte()!=-1)throw new InvalidDataException("Traffic proxy trailing data");return models;
            }
        }
        static Transform Child(Transform p,string name){var t=new GameObject(name).transform;t.SetParent(p,false);return t;}
        static Mesh Drawbar()
        {
            var p=new Vector3[16];var ix=new System.Collections.Generic.List<int>();float[] zz={-.5f,-.21f,.21f,.5f};
            for(int j=0;j<4;j++)
            {
                float rx=j==0||j==3?.068f:.112f,ry=j==0||j==3?.053f:.080f;
                for(int k=0;k<4;k++)p[4*j+k]=new Vector3(k==0||k==3?-rx:rx,k<2?-ry:ry,zz[j]);
                if(j>0)for(int k=0;k<4;k++){int a=4*(j-1)+k,b=4*(j-1)+(k+1)%4;ix.AddRange(new[]{a,b,b+4,a,b+4,a+4});}
            }
            ix.AddRange(new[]{0,2,1,0,3,2,12,13,14,12,14,15});var m=new Mesh{name="Articulated coupling shank"};m.vertices=p;m.triangles=ix.ToArray();m.RecalculateNormals();m.RecalculateBounds();m.UploadMeshData(true);return m;
        }
        internal void Prepare()
        {
            if(root!=null)return;
            Build();
            Hide();
        }
        void Build()
        {
            root=new GameObject("Встречный №706");root.transform.SetParent(parent,false);proxy=LoadProxy();proxyMat=new Material(Resources.Load<Shader>("Corridor"));
            proxyMat.SetTexture("_Grain",Resources.Load<Texture2D>("SurfaceGrain"));proxyMaterials=new[]{proxyMat};cars=new Car[MeetPlan.TrafCoaches+1];
            for(int i=0;i<cars.Length;i++)
            {
                bool loco=i==0;string key=loco?"EP20":"Coach";var model=Resources.Load<StockModel>("RollingStock/"+key+"Mid");var far=Resources.Load<StockModel>("RollingStock/"+key+"Far");
                if(!model || !far || model.Parts.Length!=far.Parts.Length)throw new InvalidDataException("Missing №706 stock tables "+key);
                var c=cars[i]=new Car{Base=loco?6.765f:9.5f,Behind=loco?0:11+27.1f*(i-.5f),Radius=loco?.625f:.46f};
                var container=Child(root.transform,loco?"№706 ЭП20":"№706 вагон "+i);c.Body=Child(container,"Traffic body pose");c.Detail=Child(container,"Full bogie set");
                c.Proxy=Child(c.Body,"Merged distant vehicle");c.Proxy.gameObject.AddComponent<MeshFilter>().sharedMesh=proxy[loco?0:2];c.Proxy.gameObject.AddComponent<MeshRenderer>().sharedMaterial=proxyMat;
                c.Trucks=new Transform[loco?3:2];c.Wheels=new Transform[loco?6:4];c.Parts=new Part[model.Parts.Length];
                // Detail nodes are world-controlled children; proxies move as one body.
                var bodyParts=Child(c.Detail,"Detail body");var nodes=new System.Collections.Generic.Dictionary<string,Transform>();
                for(int g=0;g<c.Parts.Length;g++)
                {
                    var src=model.Parts[g];var f=far.Parts[g];if(src.Mesh.name!=f.Mesh.name)throw new InvalidDataException("Traffic LOD mismatch");
                    string n=src.Mesh.name;
                    if(n.StartsWith("CabInterior",StringComparison.OrdinalIgnoreCase)||
                       n.StartsWith("Interior",StringComparison.OrdinalIgnoreCase)||
                       n.StartsWith("Seat",StringComparison.OrdinalIgnoreCase)||
                       n.StartsWith("Saloon",StringComparison.OrdinalIgnoreCase)||
                       n.StartsWith("Dashboard",StringComparison.OrdinalIgnoreCase))continue;
                    var o=Child(n=="Body"||n.StartsWith("Door",StringComparison.Ordinal)?bodyParts:c.Detail,n);nodes.Add(n,o);
                    var mf=o.gameObject.AddComponent<MeshFilter>();mf.sharedMesh=src.Mesh;
                    var mats=new Material[src.Materials.Length];for(int k=0;k<mats.Length;k++)mats[k]=finishes.TrafficFinish(src.Materials[k],loco);
                    var renderer=o.gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterials=mats;
                    if(loco&&n=="Body"){
                        if(!model.TrafficCollectorRaised||!far.TrafficCollectorRaised)throw new InvalidDataException("Missing raised traffic collector");
                        var fixedHead=Child(bodyParts,"№706 raised collector");var rf=fixedHead.gameObject.AddComponent<MeshFilter>();
                        rf.sharedMesh=model.TrafficCollectorRaised;fixedHead.gameObject.AddComponent<MeshRenderer>().sharedMaterials=mats;
                        c.Collector=new Part{Filter=rf,Mid=model.TrafficCollectorRaised,Far=far.TrafficCollectorRaised};
                    }
                    c.Parts[g]=new Part{Filter=mf,Mid=src.Mesh,Far=f.Mesh,Materials=mats,Renderer=renderer,Wheel=n.StartsWith("Axle",StringComparison.Ordinal)};
                }
                for(int k=0;k<c.Trucks.Length;k++)c.Trucks[k]=nodes[k==0?"Front":k==c.Trucks.Length-1?"Rear":"Centre"];
                for(int k=0;k<c.Wheels.Length;k++)
                {var wheel=c.Wheels[k]=nodes["Axle"+k];wheel.SetParent(c.Trucks[k/2],false);wheel.localPosition=new Vector3(0,c.Radius,(k%2==0?1:-1)*(loco?1.45f:1.25f));}
                bodyOwners[i]=bodyParts;
            }
            drawbar=Drawbar();var metal=Art.Surface("Сцепки №706",new Color(.23f,.25f,.24f),.47f,.36f);
            for(int j=0;j<2;j++){var link=links[j]=Child(root.transform,"Coupling "+j);link.gameObject.AddComponent<MeshFilter>().sharedMesh=drawbar;
                link.gameObject.AddComponent<MeshRenderer>().sharedMaterial=metal;}
        }
        readonly Transform[] bodyOwners=new Transform[MeetPlan.TrafCoaches+1];
        internal static int Level(float d,int previous,bool ultra,int pressure=0)=>VisualPlan.OpposingDetail(d,previous,ultra,pressure);
        internal void Present(Trip t,float physicalArc,Vector3 eye,bool ultra,int pressure=0)
        {
            if(!t.Meeting||t.Traffic.Exited){Hide();return;}
            Present(westPath,-physicalArc,eye,ultra,pressure,true);
        }
        internal void Present(Func<float,TrackPose> path,float centreArc,Vector3 eye,bool ultra,int pressure,bool legacyBeam=false)
        {
            float activePressure=detailPressure.Update(pressure,ultra,Time.unscaledTime);
            var head=path(centreArc);
            float max=ultra?1430:810;float broad=(head.Position-eye).magnitude;
            if(broad>max+MeetPlan.TrafTail){Hide();return;}
            if(root==null)Build();if(!root.activeSelf)root.SetActive(true);bool moved=lastArc!=centreArc;lastArc=centreArc;
            for(int i=0;i<cars.Length;i++)
            {
                var c=cars[i];float a=centreArc-c.Behind;var p=i==0?head:path(a);
                float dist=Mathf.Max(0,(p.Position-eye).magnitude-(i==0?11.3f:13.6f));int level=VisualPlan.OpposingDetail(dist,c.Level,ultra,activePressure);
                bool swap=level!=c.Level;
                if(swap)
                {
                    // Wheel geometry remains visible at distance; only nearby axles spin.
                    c.Proxy.gameObject.SetActive(level==2);
                    bodyOwners[i].gameObject.SetActive(level<2);
                    if(level<2&&c.Collector!=null)c.Collector.Filter.sharedMesh=level==0?c.Collector.Mid:c.Collector.Far;
                    foreach(var part in c.Parts)
                    {
                        if(part==null)continue;
                        part.Renderer.shadowCastingMode=level==2||part.Wheel&&level>0?
                            UnityEngine.Rendering.ShadowCastingMode.Off:UnityEngine.Rendering.ShadowCastingMode.On;
                        part.Renderer.reflectionProbeUsage=level==0?UnityEngine.Rendering.ReflectionProbeUsage.Simple:UnityEngine.Rendering.ReflectionProbeUsage.Off;
                        part.Renderer.enabled=level<2||part.Wheel;
                        if(level==2&&part.Wheel)
                        {
                            part.Filter.sharedMesh=proxy[i==0?1:3];
                            part.Renderer.sharedMaterials=proxyMaterials;
                        }
                        else if(level<2)
                        {
                            part.Filter.sharedMesh=level==0?part.Mid:part.Far;
                            part.Renderer.sharedMaterials=part.Materials;
                        }
                    }
                    c.Level=level;
                }
                if(!moved&&!swap)continue;
                var front=path(a+c.Base);var rear=path(a-c.Base);
                var rotation=Quaternion.LookRotation(front.Position-rear.Position,front.Rotation*Vector3.up+rear.Rotation*Vector3.up);
                var centre=(front.Position+rear.Position)*.5f;c.Body.SetPositionAndRotation(centre,rotation);
                bodyOwners[i].SetPositionAndRotation(centre,rotation);
                for(int k=0;k<c.Trucks.Length;k++)
                {
                    var fp=k==0?front:k==c.Trucks.Length-1?rear:p;c.Trucks[k].SetPositionAndRotation(fp.Position,fp.Rotation);
                    if(dist>100||level==2)continue;
                    var spin=RollingStock.WheelSpin(centreArc,c.Radius);
                    c.Wheels[2*k].localRotation=spin;c.Wheels[2*k+1].localRotation=spin;
                }
            }
            if(moved)for(int j=0;j<2;j++)
            {
                var a=cars[j].Body;var b=cars[j+1].Body;
                var from=a.TransformPoint(new Vector3(0,1.04f,j==0?-10.89f:-13.03f));var to=b.TransformPoint(new Vector3(0,1.04f,13.03f));
                var axis=to-from;links[j].SetPositionAndRotation((from+to)*.5f,Quaternion.LookRotation(axis,a.rotation*Vector3.up+b.rotation*Vector3.up));
                links[j].localScale=new Vector3(1,1,axis.magnitude);
            }
            if(!legacyBeam)return;
            submitted=true;var h=cars[0].Body;var o=h.position+h.rotation*new Vector3(0,3.8f,10.55f);var dir=h.rotation*new Vector3(0,-.041f,1);
            Shader.SetGlobalVector("_NLOppOrigin",new Vector4(o.x,o.y,o.z,1));Shader.SetGlobalVector("_NLOppDir",new Vector4(dir.x,dir.y,dir.z,0));
        }
        internal void Hide(){if(root!=null && root.activeSelf)root.SetActive(false);if(submitted){Shader.SetGlobalVector("_NLOppOrigin",Vector4.zero);submitted=false;}lastArc=float.NaN;}
        internal void Dispose(){Hide();if(root!=null)UnityEngine.Object.Destroy(root);if(proxy!=null)foreach(var m in proxy)UnityEngine.Object.Destroy(m);if(proxyMat)UnityEngine.Object.Destroy(proxyMat);if(drawbar)UnityEngine.Object.Destroy(drawbar);}
    }
}
