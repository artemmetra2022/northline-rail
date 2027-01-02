using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace RailSim {
    // ВЛ10-1773. Original model by Ilyon. Coordinates in metres relative to the bogie chord.
    internal sealed partial class Vl10Rig58 : IDisposable {
        internal const string Credit="Автор 3D-модели ВЛ10-1773 — Ilyon\nДвигатель и тележки — Ilyon\nТифон и свисток — NMarky";
        const string Path="VL10/";
        internal const float Centre=8.536f,HalfBase=3.788f,Shoe=3.654f;
        internal static bool Available=>Resources.Load<TextAsset>(Path+"stock")&&Resources.Load<Shader>(Path+"Finish");
        sealed class Part {
            internal Mesh mesh;
            internal Vector3 position;
            internal Material[] slots;
        }
        sealed class Unit {
            internal Transform body,cab,shoe;
            internal readonly Transform[] sash=new Transform[2];
            internal readonly MeshRenderer[] drops=new MeshRenderer[2];
            internal readonly bool[] open=new bool[2];
            internal readonly float[] slide=new float[2];
            internal readonly Transform[] part=new Transform[197],arm=new Transform[4],needle=new Transform[6];
            internal WetPane39 pane;
            internal Vector3 contact;
            internal TextMesh readout62,klubSpeed,klubRange,klubLimit;
            internal Transform preview69,lever215;
            internal int actual69=-1,range69=-1,limit69=-1;
            internal float refresh69;
            internal int display62=-1,switches67=-1;
            internal bool live;
        }
        readonly Dictionary<int,Part> kit=new Dictionary<int,Part>();
        readonly List<Mesh> meshes=new List<Mesh>();
        readonly Dictionary<int,Material> materials=new Dictionary<int,Material>();
        readonly Unit[] sections={new Unit(),new Unit()};
        readonly Shader finish;
        readonly FleetDrive35 run;
        readonly Material metal,carbon,red,ivory;
        internal Transform Body(bool rear)=>sections[rear?1:0].body;
        internal Vl10Rig58(Transform parent,FleetDrive35 r){
            run=r;
            finish=Resources.Load<Shader>(Path+"Finish");
            try{
                if(r.Chs){LoadChs(parent);return;}
                Read();
                metal=Paint(501,new Color(.35f,.31f,.29f));
                carbon=Paint(502,new Color(.12f,.13f,.13f));
                red=Paint(503,new Color(.86f,.12f,.065f));
                ivory=Paint(504,new Color(.87f,.85f,.72f));
                Build(parent,sections[0],false);
                Build(parent,sections[1],true);
            }catch{Dispose();throw;}
        }
        Material Paint(int key,Color tint){
            var m=new Material(finish);
            m.SetColor("_Tint",tint);materials.Add(key,m);return m;
        }
        Material Surface(int id,int texture,int type){
            bool cab=run.Ermak?id>=24&&id<=192:id>=9&&id<=62;
            int key=(cab?1000:0)+100*type+texture+1;
            if(materials.TryGetValue(key,out var m))return m;
            if(type==1){
                m=new Material(Resources.Load<Shader>("EdGlass"));
                if(cab)m.SetFloat("_Interior61",1f);
                if((run.VL10||run.Yard77!=null)&&cab)m.SetFloat("_Vl10Cab74",1f);
                if(run.Ermak&&!cab)m.SetFloat("_EngineRoom69",1f);
                materials.Add(key,m);return m;
            }
            m=Paint(key,type==3?new Color(.21f,.225f,.23f):Color.white);
            if(texture>=0){
                var tex=Resources.Load<Texture2D>(StockPath62+"t"+texture);
                if(!tex)throw new InvalidDataException("VL10 texture "+texture);
                m.mainTexture=tex;
            }
            // Bogie alpha encodes finish. Applying the window cutoff erases wheels.
            float cutoff=type!=2||texture==0?0:texture==5?.075f:.42f;
            m.SetFloat("_Clip",cutoff);
            // Write solid desk/walls before scenery. The glass uses its own shader.
            if(cab)m.renderQueue=cutoff==0?1980:1990;
            if(run.Ermak && cab)
                m.EnableKeyword(cutoff==0?"NL_DESK_SOLID":"NL_DESK_CUTOUT");
            m.SetFloat("_Cab",cab?1:0);
            if(run.Ermak)m.SetFloat("_Ermak62",1);
            return m;
        }
        MeshRenderer repeater;
        int displayed=-1;
        // The two banks face the driver and assistant. Use a single draw for the active pair.
        void BuildRepeater(){
            var node=Child(sections[0].cab,"АЛСН • повторитель");
            var mesh=new Mesh{name="АЛСН • линзы"};meshes.Add(mesh);
            var vertices=new Vector3[34];var triangles=new int[96];
            for(int bank=0;bank<2;bank++){
                int side=bank*2-1,k=bank*17;
                // Lens centres in the tilted instrument frame, just in front of the glass.
                var centre=run.Chs?new Vector3(side*.02035f,-.001f,-.00615f)
                                  :new Vector3(side*.01988f,0,-.00015f);
                var rotation=Quaternion.Euler(0,-side*(run.Chs?41.25f:53.1f),0);
                vertices[k]=centre;
                for(int j=0;j<16;j++){
                    float a=j*Mathf.PI/8;
                    vertices[k+1+j]=centre+rotation*new Vector3(Mathf.Cos(a),Mathf.Sin(a),0)*(run.Chs?.0088f:.0104f);
                    int n=bank*48+j*3;
                    triangles[n]=k;triangles[n+1]=k+1+(j+1)%16;triangles[n+2]=k+1+j;
                }
            }
            mesh.vertices=vertices;mesh.triangles=triangles;mesh.RecalculateNormals();mesh.UploadMeshData(true);
            node.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            repeater=node.gameObject.AddComponent<MeshRenderer>();
            repeater.shadowCastingMode=ShadowCastingMode.Off;
            var glow=Paint(-8900,Color.white);glow.SetFloat("_Cab",1);glow.SetFloat("_Lamp",2.4f);
            glow.renderQueue=1981;repeater.sharedMaterial=glow;
        }
        internal void Repeat(bool rear,Aspect aspect){
            if(run.Ermak)return;
            if(!repeater)BuildRepeater();
            int key=(rear?16:0)+(int)aspect;
            if(displayed==key)return;
            displayed=key;
            var node=repeater.transform;node.SetParent(sections[rear?1:0].cab,false);
            bool green=aspect==Aspect.Clear,yellow=aspect==Aspect.Caution,redLight=aspect==Aspect.Stop;
            node.localRotation=Quaternion.Euler(run.Chs?-22:-17,0,0);
            node.localPosition=run.Chs
                ?new Vector3(.008f,green?3.715f:yellow?3.684f:redLight?3.620f:3.589f,green?8.9927f:yellow?9.0053f:redLight?9.0311f:9.0436f)
                :new Vector3(.0021f,green?3.8025f:yellow?3.7566f:redLight?3.6704f:3.6292f,green?7.092f:yellow?7.1061f:redLight?7.1326f:7.1453f);
            repeater.sharedMaterial.SetColor("_Tint",green?new Color(.015f,1,.08f):yellow?new Color(1,.55f,.01f):redLight?new Color(1,.012f,.004f):Color.white);
        }
        readonly Mesh[] sashGlass=new Mesh[2];
        const float Travel58=.374f;
        // These two rounded panes share a material slot with opaque cab hardware.
        // Extract their original triangles once, and share them between both cabs.
        int[] SplitVents(byte[] bytes,Vector3 pivot,int[] indices){
            Vector3 Point(int index){
                int o=index*32;
                return pivot+new Vector3(BitConverter.ToSingle(bytes,o),BitConverter.ToSingle(bytes,o+4),BitConverter.ToSingle(bytes,o+8));
            }
            int Pane(Vector3 v){
                if(v.y<3.30f||v.y>3.96f||v.z<5.98f||v.z>6.45f)return -1;
                return Mathf.Abs(Mathf.Abs(v.x)-1.376f)<.005f?(v.x>0?1:0):-1;
            }
            var panes=new[]{new List<Vector3>(),new List<Vector3>()};
            var remaining=new List<int>(indices.Length);
            for(int i=0;i<indices.Length;i+=3){
                var a=Point(indices[i]);var b=Point(indices[i+1]);var c=Point(indices[i+2]);
                int side=Pane(a);
                if(side>=0&&Pane(b)==side&&Pane(c)==side){
                    panes[side].Add(a);panes[side].Add(b);panes[side].Add(c);
                }else{remaining.Add(indices[i]);remaining.Add(indices[i+1]);remaining.Add(indices[i+2]);}
            }
            if(panes[0].Count!=45||panes[1].Count!=45)return indices;
            for(int side=0;side<2;side++){
                var vertices=panes[side];
                var triangles=new int[vertices.Count];var uv=new Vector2[vertices.Count];var ids=new Vector2[vertices.Count];
                for(int i=0;i<vertices.Count;i++){
                    var v=vertices[i];triangles[i]=i;
                    uv[i]=new Vector2((v.z-5.99f)/.447f,(v.y-3.312f)/.634f);
                    ids[i]=new Vector2(2+side,.035f);
                }
                var mesh=sashGlass[side]=new Mesh{name="ВЛ10 • стекло форточки"};
                meshes.Add(mesh);mesh.SetVertices(vertices);mesh.uv=uv;mesh.uv2=ids;
                mesh.triangles=triangles;mesh.RecalculateNormals();mesh.UploadMeshData(true);
            }
            return remaining.ToArray();
        }
        // The two latches belong to the imported cab, not the procedural trim.
        // Keep the original normals, UVs and material; remove exactly those triangles.
        readonly Mesh[] latches72=new Mesh[2];
        Material latchFinish72;
        int[] SplitLatches72(byte[] bytes,Vector3 pivot,int[] indices,Material finish){
            float F(int i,int offset)=>BitConverter.ToSingle(bytes,i*32+offset);
            Vector3 V(int i,int o)=>new Vector3(F(i,o),F(i,o+4),F(i,o+8));
            int Latch(int i){
                var p=V(i,0)+pivot;float x=Mathf.Abs(p.x);
                return x>1.32f&&x<1.369f&&p.y>3.58f&&p.y<3.7f&&p.z>6.466f&&p.z<6.485f?(p.x<0?0:1):-1;
            }
            var groups=new[]{new List<int>(270),new List<int>(270),new List<int>(indices.Length)};
            for(int i=0;i<indices.Length;i+=3){
                int side=Latch(indices[i]);
                var t=groups[side>=0&&Latch(indices[i+1])==side&&Latch(indices[i+2])==side?side:2];
                t.Add(indices[i]);t.Add(indices[i+1]);t.Add(indices[i+2]);
            }
            if(groups[0].Count!=270||groups[1].Count!=270)return indices;
            latchFinish72=finish;
            for(int side=0;side<2;side++){
                var v=new Vector3[270];var n=new Vector3[270];var uv=new Vector2[270];var t=new int[270];
                for(int j=0;j<t.Length;j++){
                    int i=groups[side][j];t[j]=j;v[j]=V(i,0)+pivot;n[j]=V(i,12);uv[j]=new Vector2(F(i,24),F(i,28));
                }
                var m=latches72[side]=new Mesh{name="ВЛ10 • штатная ручка",vertices=v,normals=n,uv=uv,triangles=t};
                m.UploadMeshData(true);meshes.Add(m);
            }
            return groups[2].ToArray();
        }
        void Vents(Unit u){
            for(int i=0;i<2;i++){
                if(!sashGlass[i])continue;
                int side=i*2-1;
                var frame=u.sash[i]=Child(u.cab,"ВЛ10 • сдвижная форточка");
                MeshRenderer Layer(Transform parent,Material material){
                    parent.gameObject.AddComponent<MeshFilter>().sharedMesh=sashGlass[i];
                    var rd=parent.gameObject.AddComponent<MeshRenderer>();rd.sharedMaterial=material;
                    rd.shadowCastingMode=ShadowCastingMode.Off;return rd;
                }
                Layer(frame,Surface(29,-1,1));
                var wet=Child(frame,"Осадки на форточке");
                wet.localPosition=Vector3.left*(side*.002f);
                u.drops[i]=Layer(wet,u.pane.SideFilm58);u.drops[i].enabled=false;
                var rim=new CabGeometry(meshes);
                Vector3 At(float y,float z,float inset=0)=>new Vector3(side*(1.376f-inset),y,z);
                Vector3 last=default,first=default;
                for(int corner=0;corner<4;corner++){
                    float y=corner<2?3.877f:3.38f;
                    float z=corner==0||corner==3?6.369f:6.059f;
                    for(int j=0;j<=4;j++){
                        float a=(corner+j*.25f)*Mathf.PI*.5f;
                        var v=At(y+.068f*Mathf.Sin(a),z+.068f*Mathf.Cos(a));
                        if(corner==0&&j==0)first=v;else rim.Rod(carbon,last,v,.009f);
                        last=v;
                    }
                }
                rim.Rod(carbon,last,first,.009f);
                rim.Build(frame,"Уплотнитель",Vector3.zero);
                if(latches72[i]){
                    var h=Child(frame,"Штатная ручка");
                    h.gameObject.AddComponent<MeshFilter>().sharedMesh=latches72[i];
                    var rd=h.gameObject.AddComponent<MeshRenderer>();rd.sharedMaterial=latchFinish72;
                    rd.shadowCastingMode=ShadowCastingMode.Off;
                }
                frame.localPosition=Vector3.left*(side*.052f);
            }
        }
        internal bool TapVent58(bool rear,Ray ray,out bool opened){
            opened=false;
            var u=sections[rear?1:0];
            var p=u.body.InverseTransformPoint(ray.origin);
            var d=u.body.InverseTransformDirection(ray.direction);
            if(Mathf.Abs(d.x)<.05f)return false;
            int side=d.x>0?1:0;
            if(!u.sash[side])return false;
            float t=((side==1?1.324f:-1.324f)-p.x)/d.x;
            var hit=p+d*t;
            if(t<=0||hit.y<3.31f||hit.y>3.95f||hit.z<5.985f+u.sash[side].localPosition.z||hit.z>6.515f)return false;
            opened=u.open[side]=!u.open[side];return true;
        }
        void Read(){
            using(var src=new MemoryStream(Resources.Load<TextAsset>(StockPath62+"stock").bytes))
            using(var z=new GZipStream(src,CompressionMode.Decompress))
            using(var b=new BinaryReader(z)){
                if(b.ReadInt32()!=0x30314c56)throw new InvalidDataException("VL10");
                int count=b.ReadInt32();
                for(int i=0;i<count;i++){
                    int id=b.ReadInt32();
                    var p=new Part{position=new Vector3(b.ReadSingle(),b.ReadSingle(),b.ReadSingle())};
                    int size=b.ReadInt32(),slots=b.ReadInt32();
                    var mesh=p.mesh=new Mesh{name="ВЛ10 • "+id};meshes.Add(mesh);
                    mesh.SetVertexBufferParams(size,new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3),
                        new VertexAttributeDescriptor(VertexAttribute.Normal,VertexAttributeFormat.Float32,3),
                        new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,2));
                    var bytes=b.ReadBytes(size*32);

                    p.slots=new Material[slots];mesh.subMeshCount=slots;
                    var preview=run.Ermak&&id==24?new List<int>():null;
                    for(int j=0;j<slots;j++){
                        int texture=b.ReadInt32();
                        int type=b.ReadInt32();
                        // The rubber surrounds are solid. Only the separate clear panes use EdGlass.
                        if(!run.Ermak&&id==29&&texture==23)type=0;
                        p.slots[j]=Surface(id,texture,type);
                        if(preview!=null&&PreviewSurface69(texture))preview.Add(j);
                        int n=b.ReadInt32();
                        var indices=new int[n];
                        for(int k=0;k<n;k++)indices[k]=b.ReadUInt16();
                        if(!run.Ermak&&id==29&&texture==-1&&type==3)
                            indices=SplitVents(bytes,p.position,indices);
                        if(!run.Ermak&&id==29&&texture==4){
                            // Only the two upper fascia triangles use this rectangle. Reuse plain
                            // paint from its left edge without touching the gauges or exterior atlas.
                            var panel=new HashSet<int>();
                            for(int k=0;k<n;k+=3){
                                bool face=true;
                                for(int l=0;l<3;l++){
                                    int o=indices[k+l]*32+24;
                                    float u=BitConverter.ToSingle(bytes,o),v=BitConverter.ToSingle(bytes,o+4);
                                    if(u<.526f||u>1||v<.540f||v>.792f){face=false;break;}
                                }
                                if(face)for(int l=0;l<3;l++)panel.Add(indices[k+l]);
                            }
                            if(panel.Count==6)foreach(int vertex in panel){
                                int o=vertex*32+24;
                                float u=BitConverter.ToSingle(bytes,o);
                                Buffer.BlockCopy(BitConverter.GetBytes(.542f+(u-.527f)*.295f),0,bytes,o,4);
                            }
                        }
                        if(!run.Ermak&&id==29&&texture==23)
                            indices=SplitLatches72(bytes,p.position,indices,p.slots[j]);
                        mesh.SetTriangles(indices,j,false);
                    }
                    mesh.SetVertexBufferData(bytes,0,0,bytes.Length);
                    mesh.RecalculateBounds();
                    if(preview!=null)BuildPreview69(p,preview);
                    if(run.Ermak&&id==25)Separate215(mesh);
                    mesh.UploadMeshData(true);kit.Add(id,p);
                }
            }
        }
        static Transform Child(Transform parent,string name){
            var t=new GameObject(name).transform;t.SetParent(parent,false);return t;
        }
        void Build(Transform parent,Unit u,bool rear){
            if(run.Ermak){Build62(parent,u,rear);return;}
            u.body=Child(parent,rear?"ВЛ10-1773 Б":"ВЛ10-1773 А");u.cab=Child(u.body,"Кабина Ilyon");
            foreach(var pair in kit){
                int id=pair.Key;var p=pair.Value;bool cab=run.Ermak?id>=24&&id<=192:id>=9&&id<=62;
                if(id==58||id==59)continue; // wet pane supplies articulated blades
                var t=u.part[id]=Child(cab?u.cab:u.body,p.mesh.name);
                t.localPosition=p.position;
                t.gameObject.AddComponent<MeshFilter>().sharedMesh=p.mesh;
                var render=t.gameObject.AddComponent<MeshRenderer>();render.sharedMaterials=p.slots;
                if(cab)render.shadowCastingMode=ShadowCastingMode.Off;
            }
            foreach(int i in new[]{1,5})for(int k=1;k<=2;k++)u.part[i+k].SetParent(u.part[i],true);
            u.pane=new WetPane39(u.cab,1.30f,3.335f,7.045f,1.252f,.662f,false,false,true);
            Vents(u);
            Extinguisher39.Put(u.cab,new Vector3(-1.10f,2.18f,5.56f),Quaternion.Euler(0,68,0),.64f);
            for(int i=0;i<4;i++){
                var bar=new CabGeometry(meshes);
                float span=i%2==0?.52f:.565f;
                foreach(float x in new[]{-span,span})bar.Rod(metal,new Vector3(x,0,0),new Vector3(x,0,1.6f),.024f);
                bar.Rod(metal,new Vector3(-span,0,1.6f),new Vector3(span,0,1.6f),.024f);
                bar.Rod(metal,new Vector3(-span,0,.12f),new Vector3(span,0,1.52f),.012f);
                u.arm[i]=bar.Build(u.body,"Пантограф",Vector3.zero);
            }
            var top=new CabGeometry(meshes);
            foreach(float z in new[]{-.115f,.115f}){
                top.Plate(carbon,new Vector3(0,-.014f,z),new Vector3(1.40f,.028f,.073f),.004f);
                foreach(float sign in new[]{-1f,1f}){
                    top.Rod(metal,new Vector3(.69f*sign,-.018f,z),new Vector3(.92f*sign,-.19f,z),.015f);
                    top.Rod(metal,new Vector3(.53f*sign,-.13f,0),new Vector3(.53f*sign,-.018f,z),.017f);
                }
            }
            u.shoe=top.Build(u.body,"Полоз",Vector3.zero);
            // Supplement missing dial hands on the inclined lower gauge bank.
            float[] xPos={.551f,.705f,.705f,.862f,.862f,1.009f};
            for(int i=0;i<6;i++){
                var dial=new CabGeometry(meshes);
                dial.Rod(i==2||i==4?red:ivory,Vector3.down*.007f,Vector3.up*.044f,.00165f);
                u.needle[i]=dial.Build(u.cab,"Стрелка",new Vector3(xPos[i],3.154f,6.818f-.002f*(i%2)));
            }
        }
        static void Pose(Transform node,Func<float,TrackPose> track,float s,float half,bool rear){
            var a=track(s-half);var b=track(s+half);
            node.SetPositionAndRotation((a.Position+b.Position)*.5f,Quaternion.LookRotation(
                (b.Position-a.Position)*(rear?-1:1),a.Rotation*Vector3.up+b.Rotation*Vector3.up));
        }
        void Collector(Unit u,float height){
            u.shoe.localPosition=new Vector3(0,height,Shoe);
            float rise=(height-.13f-4.84f)*.5f;
            float reach=Mathf.Sqrt(1.6f*1.6f-rise*rise);
            for(int i=0;i<4;i++){
                float sign=i<2?1:-1;bool upper=(i&1)!=0;
                var a=u.arm[i];
                a.localPosition=new Vector3(0,4.84f+(upper?rise:0),Shoe+(upper?sign*reach:0));
                a.localRotation=Quaternion.LookRotation(new Vector3(0,rise,sign*reach*(upper?-1:1)));
            }
        }
        internal void Present(Func<float,TrackPose> track,float s,Vector3 eye61,bool inCab,bool rear,bool lights,bool dome,
            bool wipers,float dt,float rain,bool snow,float a,float b){
            if(run.Chs){PresentChs(track,s,eye61,inCab,rear,lights,dome,wipers,dt,rain,snow,a,b);return;}
            for(int i=0;i<2;i++){
                var u=sections[i];bool back=i!=0,inside=inCab&&rear==back;
                if(run.Ermak){
                    Present62(u,track,s,eye61,inside,back,rear,lights,dome,wipers,dt,rain,snow,back?b:a);
                    continue;
                }
                float sign=back?-1:1,centre=s+sign*Centre;
                Pose(u.body,track,centre,HalfBase,back);
                Show(u.part[68],!inside);
                Show(u.cab,inside);
                Show(u.part[65],!inside);Show(u.part[66],!inside);
                bool leading=back==run.RearDuty38;
                Glow(u.part[65],lights&&leading?2.2f:0,false);
                Glow(u.part[66],!leading?1.5f:0,true);
                for(int j=0;j<2;j++){
                    int k=1+j*4;
                    Pose(u.part[k],track,centre+sign*(j==0?HalfBase:-HalfBase),1.4945f,back);
                    if(inside||(u.body.position-eye61).sqrMagnitude>10000)continue;
                    var spin=Quaternion.AngleAxis(sign*s*Mathf.Rad2Deg/.625f,Vector3.right);
                    u.part[k+1].localRotation=u.part[k+2].localRotation=spin;
                }
                float travel=back?b:a;
                var h=run.Vl10Contact(back,s,travel);
                u.live=h.InContact&&(back?run.PantographBCommand:run.PantographACommand);
                u.contact=u.body.TransformPoint(new Vector3(sign*h.X,h.Y,Shoe));
                Collector(u,Mathf.Lerp(5.035f,h.WirePresent?h.Y:6.089f,travel));
                if(inside)u.pane.Advance(dt,rain,snow,wipers&&back==rear);
                if(inside){
                    for(int side=0;side<2;side++){
                        if(!u.sash[side])continue;
                        u.drops[side].enabled=rain>.018f;
                        float t=Mathf.MoveTowards(u.slide[side],u.open[side]?1f:0f,dt*1.65f);
                        if(t==u.slide[side])continue;
                        u.slide[side]=t;
                        u.sash[side].localPosition=new Vector3(side==1?-.052f:.052f,0,Mathf.SmoothStep(0,-Travel58,t));
                    }
                    Desk(u,back,lights,dome,wipers);
                }
            }
        }
        static void Show(Transform t,bool on){if(t.gameObject.activeSelf!=on)t.gameObject.SetActive(on);}
        readonly MaterialPropertyBlock block=new MaterialPropertyBlock();
        readonly Dictionary<Transform,float> lamps67=new Dictionary<Transform,float>(8);
        void Glow(Transform t,float amount,bool redLamp){
            // Lamp colour is fixed per emitter, including the rear section.
            if(lamps67.TryGetValue(t,out float previous) && previous==amount)return;
            lamps67[t]=amount;
            block.SetFloat("_Lamp",amount);block.SetColor("_Tint",redLamp?Color.red:Color.white);
            t.GetComponent<Renderer>().SetPropertyBlock(block);
        }
        void Desk(Unit u,bool rear,bool lights,bool dome,bool wipers){
            if(lit!=dome){
                lit=dome;
                foreach(var e in materials)if(e.Key>=1000&&e.Value.HasProperty("_Lamp"))e.Value.SetFloat("_Lamp",dome?.54f:0);
            }
            var p=u.part;
            p[51].localRotation=Quaternion.Euler(0,62*(1-run.Power),0);
            p[52].localRotation=Quaternion.Euler(0,66*run.Brake,0);
            p[28].localRotation=Quaternion.Euler(0,65*run.Aux38,0);
            p[43].localRotation=Quaternion.Euler(0,27*VlDirection38.Local(rear,run.Direction),0);
            p[34].localRotation=Quaternion.Euler((rear?run.PantographBCommand:run.PantographACommand)?-23:23,0,0);
            p[35].localRotation=Quaternion.Euler((rear?run.PantographACommand:run.PantographBCommand)?-23:23,0,0);
            p[19].localRotation=Quaternion.Euler(dome?-20:20,0,0);
            p[31].localRotation=Quaternion.Euler(0,lights?35:0,0);
            p[60].localRotation=Quaternion.Euler(0,0,wipers?44:0);
            p[49].localRotation=Quaternion.Euler(0,0,-run.Kmh*1.76f);
            p[20].localRotation=Quaternion.Euler(0,0,-run.Elapsed/120f);
            p[21].localRotation=Quaternion.Euler(0,0,-run.Elapsed/10f);
            var axis=new Vector3(0,-.5f,.866f);
            p[11].localRotation=p[12].localRotation=Quaternion.AngleAxis(-85*run.WheelPower78,axis);
            p[55].localRotation=Quaternion.AngleAxis(run.ContactA||run.ContactB?-73:0,axis);
            for(int i=0;i<6;i++){
                float v=i==0?run.WheelPower78:i==1?run.Air:i==2?1-.38f*run.Brake:i==3?run.BrakeCylinder:i==4?run.Aux38:run.Air*.8f;
                u.needle[i].localRotation=Quaternion.Euler(30,0,128-253*v+RideMotion48.Dial76(run,i));
            }
        }
        bool lit;
        internal void Arcs(ContactArcs40 fx){
            for(int i=0;i<2;i++){
                var u=sections[i];
                fx.Shoe(i,u.contact,u.body.forward*(i==0?run.Speed:-run.Speed),i==0?run.PantographATravel:run.PantographBTravel,u.live);
            }
        }
        internal void Seat(Camera eye,bool rear,bool focus,float yaw,float pitch){
            if(run.Chs){
                var seat=Body(rear);eye.fieldOfView=focus?69:64;eye.nearClipPlane=.018f;
                eye.transform.SetPositionAndRotation(seat.TransformPoint(new Vector3(.80f,3.726f,8.183f)),
                    seat.rotation*Quaternion.Euler((focus?36:8)+pitch,yaw,0));return;
            }
            if(run.Ermak){
                var body=Body(rear);eye.fieldOfView=focus?69:64;eye.nearClipPlane=.021f;
                eye.transform.SetPositionAndRotation(body.TransformPoint(focus?new Vector3(.805f,3.32f,7.045f):new Vector3(.815f,3.33f,6.86f)),
                    body.rotation*Quaternion.Euler((focus?34f:9f)+pitch,yaw,0));return;
            }
            var t=Body(rear);eye.fieldOfView=focus?69:62;eye.nearClipPlane=.024f;
            eye.transform.SetPositionAndRotation(t.TransformPoint(focus?new Vector3(.80f,3.76f,6.00f):new Vector3(.825f,3.675f,6.15f)),
                t.rotation*Quaternion.Euler((focus?33:6)+pitch,yaw,0));
        }
        static readonly int[] keys={51,52,28,43,34,35,0,31,19,60,0,0};
        internal bool Anchor(bool rear,int key,out Vector3 pos){
            if(run.Chs)return AnchorChs(rear,key,out pos);
            int id=run.Ermak?keys62[key]:keys[key];pos=Vector3.zero;
            if(id==0)return false;
            if(run.Ermak&&rear&&(id==64||id==65))id=129-id;
            if(!run.Ermak&&rear&&(id==34||id==35))id=69-id;
            var t=sections[rear?1:0].part[id];
            pos=run.Ermak&&id==25?new Vector3(0,.0363f,0):t.GetComponent<MeshFilter>().sharedMesh.bounds.center;
            pos=t.TransformPoint(pos);return true;
        }
        public void Dispose(){
            if(chTex!=null)foreach(var tex in chTex)if(tex)Object.Destroy(tex);
            foreach(var u in sections)u.pane?.Dispose();
            foreach(var m in meshes)if(m)Object.Destroy(m);
            foreach(var m in materials.Values)if(m)Object.Destroy(m);
        }
    }
}
