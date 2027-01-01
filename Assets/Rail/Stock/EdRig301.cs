using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace RailSim
{
    // Only one copy of each mesh/material for both cabs and all cars.
    internal sealed class EdRig301 : IDisposable
    {
        readonly Dictionary<string,Mesh> kit=new Dictionary<string,Mesh>();
        readonly List<Object> objects=new List<Object>();
        readonly Material metal,glass,light,print;
        readonly Material[] finishes=new Material[20];
        readonly Dictionary<string,Material[]> slots=new Dictionary<string,Material[]>();
        const float Lift=.225f;
        static readonly string[] full={"01","02","03","04","06","09"}, shortSet={"01","02","06","09"};
        readonly Consist41 plan;
        readonly Car[] cars;
        readonly Transform root;
        readonly Font font;
        readonly AudioSource motors;
        bool markers=true,saloonLight,blower,heater,fan,demist;
        int lastAction=-1;
        string feedback;
        float feedbackUntil;
        readonly AudioSource signal;
        readonly AudioClip typhon,whistle;
        internal void Signal(bool high){
            signal.Stop();
            signal.clip=high?whistle:typhon;
            signal.volume=high?.49f:.72f;
            signal.Play();
        }
        bool cabWasLit;
        static readonly int CabLight=Shader.PropertyToID("_CabLight301");
        readonly FleetDrive35 drive;
        int touch=-99,control;
        float start,value;
        internal static bool Available=>Resources.Load<TextAsset>("Ed301")&&Resources.Load<Shader>("EdMetal")&&Resources.Load<Shader>("EdGlass");
        internal Transform Head=>cars[0].body;
        internal Transform Motor=>cars[1].body;
        internal Transform Coach(int i)=>i<0?null:cars[i].walk;
        internal Transform LitEnd(bool second)=>cars[second?cars.Length-1:0].body;
        Car Active=>cars[Rear?cars.Length-1:0];
        internal Transform CabRoom76=>Active.room;
        internal Transform FreeLensFrame69=>closeUp==0&&panelBlend69==0?Active.desk:null;
        sealed class Car
        {
            internal bool motor,head,flip,touch;
            internal Vector3 contact;
            internal WetPane39 pane;
            internal Transform body,walk,near,far,saloon,shoe,desk,room,power,brake,reverse,lamp,tail;
            internal Transform[] bogie=new Transform[2],axle=new Transform[4],leaf=new Transform[8],link=new Transform[4],needle=new Transform[4],keys=new Transform[Ed301.Keys.Length];
            internal TextMesh speed,info,state,status;
            internal Light bulb;
        }
        T Own<T>(T asset) where T:Object {objects.Add(asset);return asset;}
        public void Dispose(){foreach(var c in cars)c?.pane?.Dispose();foreach(var o in objects)if(o)Object.Destroy(o);objects.Clear();}
        Material Paint(string shader)=>Own(new Material(Resources.Load<Shader>(shader)){enableInstancing=true});
        Material Finish(int id){
            if(finishes[id])return finishes[id];
            if(id==15)return glass;
            if(id==16)return glass;
            if(id==17)return metal;
            if(id==18)return light;
            var m=finishes[id]=Own(new Material(metal));
            if(id==19){m.SetFloat("_Glow",.85f);return m;}
            var atlas=Resources.Load<Texture2D>("Ed431/t"+id);
            if(!atlas)throw new InvalidDataException("Missing ED4M texture "+id);
            m.SetTexture("_Atlas431",atlas);
            if(id==12)m.SetFloat("_Glow",.48f);
            return m;
        }
        // bake431.py writes position, normal, sRGB color and UV in Unity vertex order.
        void Read(){
            using(var data=new MemoryStream(Resources.Load<TextAsset>("Ed301").bytes))
            using(var zip=new GZipStream(data,CompressionMode.Decompress))
            using(var b=new BinaryReader(zip)){
                if(b.ReadUInt32()!=0x31333445)throw new InvalidDataException("Expected ED4M-0431");
                while(true){
                    int n=b.ReadByte();if(n==0)break;
                    string name=System.Text.Encoding.ASCII.GetString(b.ReadBytes(n));
                    int count=b.ReadInt32(),indices=b.ReadInt32(),parts=b.ReadByte();
                    if(count<=0||count>500000||indices<=0||indices>3000000||parts==0)throw new InvalidDataException(name);
                    var mats=new Material[parts];
                    var sub=new SubMeshDescriptor[parts];
                    int first=0;
                    for(int i=0;i<parts;i++){
                        mats[i]=Finish(b.ReadByte());
                        int length=b.ReadInt32();
                        sub[i]=new SubMeshDescriptor(first,length);
                        first+=length;
                    }
                    if(first!=indices)throw new InvalidDataException(name);
                    var mesh=Own(new Mesh{name=name});
                    mesh.SetVertexBufferParams(count,
                        new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3),
                        new VertexAttributeDescriptor(VertexAttribute.Normal,VertexAttributeFormat.Float32,3),
                        new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.UNorm8,4),
                        new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,2));
                    var vertices=b.ReadBytes(count*36);
                    var faces=b.ReadBytes(indices*4);
                    if(vertices.Length!=count*36||faces.Length!=indices*4)throw new EndOfStreamException(name);
                    mesh.SetVertexBufferData(vertices,0,0,vertices.Length);
                    mesh.SetIndexBufferParams(indices,IndexFormat.UInt32);
                    var indexData=new int[indices];
                    Buffer.BlockCopy(faces,0,indexData,0,faces.Length);
                    if(name=="room"&&parts>3&&mats[3]==glass){
                        // The cab pack has a single monolithic pane per side. Remove
                        // its triangles only (not the windscreen) before GPU upload.
                        // Other submesh start indices and all vertex data stay intact.
                        bool Side(int index){
                            int o=36*index;
                            float x=BitConverter.ToSingle(vertices,o),y=BitConverter.ToSingle(vertices,o+4),z=BitConverter.ToSingle(vertices,o+8);
                            return Mathf.Abs(x)>1.52f&&y>.97f&&y<2.13f&&z> -1.30f&&z<.446f;
                        }
                        int at=sub[3].indexStart,end=at+sub[3].indexCount;
                        for(int i=at;i<end;i+=3){
                            int a=indexData[i],c=indexData[i+1],d=indexData[i+2];
                            if(Side(a)&&Side(c)&&Side(d))continue;
                            indexData[at++]=a;indexData[at++]=c;indexData[at++]=d;
                        }
                        sub[3]=new SubMeshDescriptor(sub[3].indexStart,at-sub[3].indexStart);
                    }
                    mesh.SetIndexBufferData(indexData,0,0,indices);
                    mesh.SetSubMeshes(sub);
                    mesh.RecalculateBounds();
                    mesh.UploadMeshData(true);
                    kit.Add(name,mesh);
                    slots.Add(name,mats);
                }
            }
        }
        Transform Node(Transform parent,string name,float x=0,float y=0,float z=0){
            var t=new GameObject(name).transform;t.SetParent(parent,false);t.localPosition=new Vector3(x,y,z);return t;
        }
        Transform Part(Transform parent,string id,float x=0,float y=0,float z=0){
            var t=Node(parent,id,x,y,z);var f=t.gameObject.AddComponent<MeshFilter>();
            var r=t.gameObject.AddComponent<MeshRenderer>();f.sharedMesh=kit[id];
            r.sharedMaterials=slots[id];
            if(id=="desk"||id=="room"||parent.name=="desk"){
                var block=new MaterialPropertyBlock();
                block.SetFloat("_Interior61",1);
                r.SetPropertyBlock(block);
                r.shadowCastingMode=ShadowCastingMode.Off;
                r.receiveShadows=false;
                r.allowOcclusionWhenDynamic=false;
            }
            if(id=="beams"||id=="tail"||id.StartsWith("g",StringComparison.Ordinal))
                r.shadowCastingMode=ShadowCastingMode.Off;
            return t;
        }
        internal EdRig301(Transform parent,FleetDrive35 run){
            drive=run;plan=run.Formation;root=Node(parent,"ЭД4М-0431");
            cars=new Car[plan.Code.Length];
            try{
                metal=Paint("EdMetal");glass=Paint("EdGlass");light=Paint("EdMetal");light.SetFloat("_Glow",2.3f);
                ConfigureSky();Read();font=Resources.Load<Font>("Russo");
                print=Own(new Material(Resources.Load<Shader>("StationType")));
                print.mainTexture=font.material.mainTexture;
                for(int i=0;i<cars.Length;i++)cars[i]=Build(i);
                typhon=Resources.Load<AudioClip>("Typhon431");
                whistle=Resources.Load<AudioClip>("Whistle431");
                signal=root.gameObject.AddComponent<AudioSource>();
                signal.playOnAwake=false;signal.spatialBlend=0;
                motors=Motor.gameObject.AddComponent<AudioSource>();
                motors.playOnAwake=false;motors.spatialBlend=.45f;motors.minDistance=12;motors.maxDistance=100;
                motors.loop=true;
                // Original DC motor whine. Speed controls the frequency, load controls level.
                var a=new float[22050];for(int i=0;i<a.Length;i++){
                    float t=i*Mathf.PI*2/a.Length;
                    a[i]=.39f*Mathf.Sin(t*117)+.23f*Mathf.Sin(t*234+.3f*Mathf.Sin(t*18))+.14f*Mathf.Sin(t*469);
                }
                motors.clip=Own(AudioClip.Create("ЭД4М • ТЭД",a.Length,1,22050,false));motors.clip.SetData(a,0);
            }catch{Dispose();throw;}
        }
        void ConfigureSky(){
            // Author-generated linear HDR environment map. Direct glint follows the real sun.
            var sky=Own(new Cubemap(32,TextureFormat.RGBAHalf,true));
            for(int side=0;side<6;side++){
                var pixels=new Color[1024];
                for(int j=0;j<pixels.Length;j++){
                    float x=(j%32-15.5f)/16f,y=(j/32-15.5f)/16f;
                    float up=(side==2?1:side==3?-1:-y)/Mathf.Sqrt(1+x*x+y*y);
                    pixels[j]=up<0?Color.Lerp(new Color(.42f,.47f,.41f),new Color(.066f,.058f,.044f),-up*5):
                        Color.Lerp(new Color(1.68f,1.81f,1.94f),new Color(.16f,.39f,.79f),Mathf.Sqrt(up));
                }
                sky.SetPixels(pixels,(CubemapFace)side);
            }
            sky.Apply(true,true);light.SetTexture("_Sky301",sky);glass.SetTexture("_Sky301",sky);metal.SetTexture("_Sky301",sky);
            var normal=Own(new Texture2D(128,128,TextureFormat.RGBA32,true,true));
            var buf=new Color32[128*128];var rng=new System.Random(301);
            for(int i=0;i<buf.Length;i++){
                float x=i%128-64,y=i/128-64,r=Mathf.Sqrt(x*x+y*y);
                float rivet=Mathf.Exp(-.26f*(r-3)*(r-3));
                buf[i]=new Color(.5f+(float)(rng.NextDouble()-.5)*.19f+rivet*x*.064f,.5f+(float)(rng.NextDouble()-.5)*.19f+rivet*y*.064f,(float)rng.NextDouble(),1);
            }
            normal.SetPixels32(buf);normal.Apply(true,true);metal.SetTexture("_Relief301",normal);
        }
        Car Build(int i){
            var c=new Car{head=plan.Code[i]=='H',motor=plan.Code[i]=='R',flip=i==cars.Length-1};
            string type=c.head?"H":"T",truck=c.motor?"M":"P";
            string number=(cars.Length==6?full:shortSet)[i];
            c.body=Node(root,"ЭД4М-0431"+number);
            c.walk=c.body;
            if(c.flip){c.walk=Node(c.body,"Проход");c.walk.localRotation=Quaternion.Euler(0,180,0);}
            c.near=Part(c.body,type+"shell",0,Lift);
            c.far=Part(c.body,type+"low",0,Lift);
            c.saloon=Part(c.near,type+"trim");
            Part(c.near,number);
            for(int j=0;j<8;j++)c.leaf[j]=Part(c.near,type+"door"+j);
            for(int k=0;k<2;k++){
                c.bogie[k]=Part(c.near,truck+"frame");
                Part(c.far,truck+"far",0,0,(k*2-1)*Ed301.Pivot);
                for(int j=0;j<2;j++)
                    c.axle[k*2+j]=Part(c.bogie[k],truck+"wheel",0,.251f,(j*2-1)*Ed301.Axle(c.motor));
            }
            if(c.motor){
                var equipment=Node(c.body,"Оборудование Мп");
                if(number=="06")equipment.localRotation=Quaternion.Euler(0,180,0);
                Part(equipment,"plant",0,Lift);
                c.shoe=Part(equipment,"shoe");
                for(int j=0;j<2;j++){
                    string suffix=j==0?"A":"B";
                    c.link[2*j]=Part(equipment,"lower"+suffix,0,4.36f+Lift,Ed301.Shoe+(j==0?.89f:-.89f));
                    c.link[2*j+1]=Part(c.link[2*j],"upper"+suffix,0,0,j==0?1.1f:-1.1f);
                }
            }else if(!c.head)Part(c.body,"trailer",0,Lift);
            if(c.head)Desk(c);
            return c;
        }
        TextMesh Text(Transform parent,string text,float x,float y,float z,float size,Color tint,float pitch=0){
            var t=Node(parent,"Scale",x,y,z);t.localRotation=Quaternion.Euler(pitch,0,0);
            var m=t.gameObject.AddComponent<TextMesh>();m.font=font;m.fontSize=44;m.anchor=TextAnchor.MiddleCenter;
            m.alignment=TextAlignment.Center;m.characterSize=size*10/44;m.color=tint;m.text=text;
            t.GetComponent<Renderer>().sharedMaterial=print;return m;
        }
        void Desk(Car c){
            c.desk=Part(c.body,"desk",0,Ed301.Floor,Ed301.DeskZ);
            c.room=Part(c.desk,"room");
            var window=SideVent72.Install(c.room,1.512f,1.01f,2.09f,-.711f,-.206f,.48f,0,.032f,.032f);
            window.Fixed(-1.28f,-.711f,-.206f,.42f);
            Extinguisher39.Put(c.room,new Vector3(-1.15f,.04f,-1f),Quaternion.Euler(0,68,0),.64f);
            c.power=Part(c.desk,"power",.482f,.869f,.075f);
            c.reverse=Part(c.desk,"rev",.3f,.882f,.078f);
            c.brake=Part(c.desk,"brake",1.325f,.985f,-.103f);
            c.lamp=Part(c.body,"beams",0,Lift);
            c.tail=Part(c.body,"tail",0,Lift);
            c.pane=new WetPane39(c.room,1.461f,1.202f,.742f,1.425f,1.037f,false,true);
            for(int i=0;i<c.keys.Length;i++){
                var k=Ed301.Keys[i];
                c.keys[i]=Part(c.desk,"key"+k.Mesh,k.X,k.Y,k.Z);
            }
            c.bulb=Node(c.desk,"Плафон",.51f,2.1f,-.47f).gameObject.AddComponent<Light>();
            c.bulb.type=LightType.Point;c.bulb.color=new Color(1,.89f,.71f);c.bulb.range=2.2f;c.bulb.intensity=1.3f;
            c.needle[0]=Part(c.desk,"g0",.343f,1.05056f,.28643f);
            c.needle[1]=Part(c.desk,"g1",.993f,1.077f,.29189f);
            c.needle[2]=Part(c.desk,"g2",.993f,1.07739f,.29003f);
            c.needle[3]=Part(c.desk,"g3",.993f,.96927f,.26966f);
            // Both LCDs tilt 11.7 degrees. Offset text 2 mm in front of the glass.
            TextMesh Line(float x,float y,float size,Color tint)=>
                Text(c.desk,"",x,y,.2909f+(y-1.03f)*.206f,size,tint,11.65f);
            c.speed=Line(.800f,1.064f,.059f,new Color(.63f,1,.91f));
            c.info=Line(.800f,.992f,.017f,Color.yellow);
            c.state=Line(.533f,1.053f,.020f,Color.white);
            c.status=Line(.533f,.985f,.018f,Color.cyan);
            Line(.533f,.959f,.015f,Color.yellow).text="ЩЁТКИ";
            Line(.800f,.959f,.015f,Color.cyan).text="СМЕНА КАБИНЫ";
        }
        static void Visible(Transform t,bool state){if(t.gameObject.activeSelf!=state)t.gameObject.SetActive(state);}
        static void Align(Transform t,Vector3 a,Vector3 b,Vector3 up){
            t.SetPositionAndRotation((a+b)*.5f,Quaternion.LookRotation(b-a,up));
        }
        void Collector(Car c,float height){
            c.shoe.localPosition=new Vector3(0,height-.135f,Ed301.Shoe);
            float travel=Mathf.InverseLerp(5.075f,6.089f,height);
            float lower=Mathf.Lerp(8.175f,37.405f,travel);
            float rise=height-.135f-(4.36f+Lift)-1.10f*Mathf.Sin(lower*Mathf.Deg2Rad);
            float run=.89f+1.10f*Mathf.Cos(lower*Mathf.Deg2Rad)-.22f;
            float upper=lower+Mathf.Atan2(rise,run)*Mathf.Rad2Deg;
            float scale=Mathf.Sqrt(run*run+rise*rise)/1.77f;
            for(int j=0;j<2;j++){
                float sign=j==0?1:-1;
                c.link[2*j].localRotation=Quaternion.Euler(-sign*lower,0,0);
                c.link[2*j+1].localRotation=Quaternion.Euler(sign*upper,0,0);
                c.link[2*j+1].localScale=new Vector3(1,1,scale);
            }
        }
        internal void Present(RailRoute rail,float s,FleetDrive35 r,float door,Vector3 eye,bool ultra,bool cabin,bool dome,bool lamps,Klub53 safety,bool audible){
            if(dome||cabWasLit){
                var pos=Active.body.position;
                var lighting=new Vector4(pos.x,pos.y,pos.z,dome?1:0);
                metal.SetVector(CabLight,lighting);
                foreach(var m in finishes)if(m)m.SetVector(CabLight,lighting);
            }
            cabWasLit=dome;
            if(!audible&&signal.isPlaying)signal.Stop();
            bool tailFirst=r.Direction<0;
            for(int i=0;i<cars.Length;i++){
                var c=cars[i];float at=i==0?s:s-plan.Offset(i-1)-r.Stretch76(i-1),sign=c.flip?-1:1;
                var a=rail.At(at-sign*Ed301.Pivot);var b=rail.At(at+sign*Ed301.Pivot);
                Align(c.body,a.Position,b.Position,a.Rotation*Vector3.up+b.Rotation*Vector3.up);
                float distance=(c.body.position-eye).magnitude;
                bool inside=cabin&&c==Active;
                bool near=distance<(ultra?155:93)||door>0;
                Visible(c.near,near&&!inside);Visible(c.far,!near&&!inside);
                if(near&&!inside){
                    Visible(c.saloon,distance<(ultra?65:34));
                    for(int k=0;k<2;k++){
                        var p=k==0?a:b;
                        var rot=p.Rotation*(c.flip?Quaternion.Euler(0,180,0):Quaternion.identity);
                        float lift=Ed301.Radius(c.motor)-.251f;
                        c.bogie[k].SetPositionAndRotation(p.Position+rot*Vector3.up*lift,rot);
                        if(distance<98)for(int j=0;j<2;j++)
                            c.axle[2*k+j].localRotation=Quaternion.AngleAxis(sign*s*Mathf.Rad2Deg/Ed301.Radius(c.motor),Vector3.right);
                    }
                    float opening=Mathf.SmoothStep(0,1,door);
                    for(int j=0;j<8;j++){
                        int side=j<4?-1:1;
                        float f=side==sign?opening:0;
                        c.leaf[j].localPosition=new Vector3(-side*.012f*Mathf.Clamp01(f*8),0,
                            ((j&1)==0?-1:1)*(c.head?.672f:.661f)*f);
                    }
                }
                if(c.motor){
                    var hit=r.Shoe301(i-1,s,r.PantographATravel);
                    c.touch=hit.InContact&&r.PantographACommand;
                    c.contact=c.body.TransformPoint(new Vector3(hit.X,hit.Y,i==cars.Length-2?-Ed301.Shoe:Ed301.Shoe));
                    Collector(c,Mathf.Lerp(5.075f,hit.WirePresent?hit.Y:6.095f,r.PantographATravel));
                }
                if(c.head){
                    Visible(c.lamp,!inside&&markers&&lamps&&c.flip==tailFirst);
                    Visible(c.tail,!inside&&markers&&c.flip!=tailFirst);
                    bool showDesk=inside||distance<23;
                    Visible(c.desk,showDesk);Visible(c.room,inside);c.bulb.enabled=dome&&inside;
                    if(inside)Instruments(c,r,safety,dome,lamps);
                }
            }
            motors.pitch=.35f+r.Kmh*.024f;motors.volume=.18f*r.WheelPower78+.025f*Mathf.Clamp01(r.Kmh/20);
            if(audible&&!motors.isPlaying)motors.Play();else if(!audible&&motors.isPlaying)motors.Stop();
        }
        internal void Arcs(ContactArcs40 fx){
            int id=0;
            foreach(var c in cars)if(c.motor)
                fx.Shoe(id++,c.contact,c.body.forward*drive.Speed,drive.PantographATravel,c.touch);
        }
        float nextText;
        void Instruments(Car c,FleetDrive35 r,Klub53 k,bool dome,bool lamps){
            var axis=new Vector3(0,-.202f,.979f);
            float cylinder=r.BrakeCylinder*(1-r.ElectricalFraction);
            c.needle[0].localRotation=Quaternion.AngleAxis(150-215*r.Air+RideMotion48.Dial76(r,0),axis);
            c.needle[1].localRotation=Quaternion.AngleAxis(123-126*(1-.38f*cylinder),axis);
            c.needle[2].localRotation=Quaternion.AngleAxis(120-126*(1-.38f*r.Brake),axis);
            c.needle[3].localRotation=Quaternion.AngleAxis(3-175*cylinder+RideMotion48.Dial76(r,3),axis);
            c.power.localRotation=Quaternion.Euler(Ed301.PowerAngle(r.Power),0,0);
            c.brake.localRotation=Quaternion.Euler(0,Ed301.BrakeAngle(r.EdHandle),0);
            c.reverse.localRotation=Quaternion.Euler(0,55*r.Direction*(c.flip?-1:1),0);
            for(int i=0;i<c.keys.Length;i++){
                var key=Ed301.Keys[i];
                var t=c.keys[i];
                bool down=key.Action==lastAction&&Time.unscaledTime<feedbackUntil-1.05f;
                if(key.Mesh>=39&&key.Mesh<=52){
                    switch(key.Action){
                        case 2:down=r.PantographACommand;break;
                        case 13:down=!r.PantographACommand;break;
                        case 41:down=r.EdBreaker;break;
                        case 42:down=r.EdCompressor;break;
                        case 43:down=heater;break;
                        case 4:down=dome;break;
                        case 45:down=markers;break;
                        case 3:down=lamps;break;
                        case 49:down=fan;break;
                        case 50:down=demist;break;
                        case 51:down=r.EdDoorBlock;break;
                    }
                    t.localRotation=Quaternion.Euler(down?24:-24,0,0);
                }else if(key.Mesh==61||key.Mesh==62)
                    t.localRotation=Quaternion.Euler(0,(key.Mesh==61?lamps:saloonLight)?50:0,0);
                else t.localPosition=new Vector3(key.X,key.Y-(down&&key.Mesh>=39?.006f:0),key.Z+(down&&key.Mesh<39?.006f:0));
            }
            if(c!=Active||Time.unscaledTime<nextText)return;
            nextText=Time.unscaledTime+.099f;
            if(print.mainTexture!=font.material.mainTexture)print.mainTexture=font.material.mainTexture;
            c.speed.text=Mathf.RoundToInt(r.Kmh).ToString("000");
            c.info.text=k.Active?"КЛУБ  "+k.Allowed+" / "+k.Target+"\n"+(k.Prompt>0?"РБ !":k.Code==Aspect.Stop?"К":k.Code==Aspect.Caution?"Ж":"З")+"   "+Mathf.RoundToInt(r.DistanceToTarget)+" м":"КЛУБ ВЫКЛ";
            c.state.text=(r.ContactA?"3 кВ":"0 кВ")+"    "+Mathf.RoundToInt(r.EdCurrent)+" А\nКМ  "+Ed301.Position(r.Power)+(r.ElectricalFraction*r.BrakeCylinder>.01f?"  ЭТ":"");
            c.status.text=Time.unscaledTime<feedbackUntil&&feedback!=null?feedback:"КР "+r.EdLabel+(r.DoorsLocked?"  ЗАКР":"  ОТКР");
        }
        internal bool Camera(Camera eye,FleetView35 view,bool focus,bool zoom,float yaw,float pitch){
            Transform t;Vector3 p;float angle;
            switch(view){
                case FleetView35.Cab:
                    t=Active.desk;p=zoom?new Vector3(.733f,1.21f,-.165f):focus?new Vector3(.69f,1.56f,-.65f):new Vector3(.735f,1.565f,-.51f);
                    angle=zoom?22:focus?38:10;eye.fieldOfView=zoom?47:focus?66:63;break;
                case FleetView35.Passenger39:t=Motor;p=new Vector3(0,2.87f,-6.85f);eye.fieldOfView=66;angle=5;break;
                case FleetView35.Collector40:t=Motor;p=new Vector3(3.49f,6.82f,1.26f);yaw-=49;angle=18;eye.fieldOfView=55;break;
                default:return false;
            }
            panelBlend69=view==FleetView35.Cab?Mathf.MoveTowards(panelBlend69,closeUp!=0?1:0,Time.unscaledDeltaTime*3.8f):0;
            if(panelBlend69>0){
                Vector3 aim=panelAim;
                bool low=aim.y<.94f;
                Vector3 from=aim+(low?new Vector3(0,.405f,-.235f):new Vector3(0,.151f,-.353f));
                float blend=Mathf.SmoothStep(0,1,panelBlend69);
                eye.nearClipPlane=Mathf.Lerp(.073f,.044f,blend);
                eye.fieldOfView=Mathf.Lerp(eye.fieldOfView,low?42:46,blend);
                var rotation=Quaternion.Slerp(Quaternion.Euler(angle+pitch,yaw,0),
                    Quaternion.LookRotation(aim+Vector3.up*.034f-from),blend);
                eye.transform.SetPositionAndRotation(t.TransformPoint(Vector3.Lerp(p,from,blend)),t.rotation*rotation);
                return true;
            }
            eye.nearClipPlane=view==FleetView35.Cab?.073f:.033f;
            eye.transform.SetPositionAndRotation(t.TransformPoint(p),t.rotation*Quaternion.Euler(angle+pitch,yaw,0));return true;
        }
        internal void Switch(FleetDrive35 r){
            if(r.SwitchEdCab()){nextText=0;Cancel();}
        }
        internal bool Rear=>drive.EdRearCab;
        float panelBlend69;
        const float TapWindow=.29f;
        int closeUp,zone,lastZone,pending=-1;
        float expires,pressed;
        bool dragged;
        Vector2 down,lastTap,previous;
        Vector3 panelAim,hitAim;
        internal void Cancel(){
            touch=-99;lastZone=closeUp=0;panelBlend69=0;pending=-1;
        }
        internal void TickCab(FleetHost35 host,float dt){
            bool driving=host.Page==FleetPage35.Driving;
            if(!driving||!host.CabR4||host.Walk.Active||host.Rider.Active){Cancel();return;}
            else if(lastZone!=0&&Time.unscaledTime>expires){
                Flush(host);
            }
            var owner=host.Owner;
            foreach(var c in cars)if(c.head&&c==Active){
                float wet=owner.CabPrecip39;
                if(c==Active){
                    if(blower)wet*=.78f;
                    if(fan)wet*=.9f;
                    if(demist)wet*=.62f;
                    if(heater&&owner.CabSnow39)wet*=.55f;
                }
                c.pane.Advance(dt,wet,owner.CabSnow39,c==Active&&owner.WipersActive);
            }
        }
        // Hit-test in desk coordinates, including blank areas between buttons.
        static int Panel(Vector3 o,Vector3 d,int key,out Vector3 aim){
            aim=Vector3.zero;
            if(key==10||key==12){aim=new Vector3(.410f,.895f,.073f);return 1;}
            if(key==11){aim=new Vector3(1.24f,.916f,-.06f);return 2;}
            if(d.y<-.001f){
                float t=(.886f-o.y)/d.y;
                Vector3 h=o+d*t;
                if(t>0&&h.z>-.23f&&h.z<.207f&&h.x>-.23f&&h.x<1.53f){
                    if(h.x>.745f&&h.x<1.126f){aim=new Vector3(.946f,.886f,.078f);return 3;}
                    if(h.x>=1.126f){aim=new Vector3(1.24f,.916f,-.06f);return 2;}
                    if(h.x>.235f){aim=new Vector3(.410f,.895f,.073f);return 1;}
                    aim=new Vector3(.03f,.886f,0);return 4;
                }
            }
            if(d.z<=.001f)return 0;
            float depth=(.293f-o.z)/d.z;
            Vector3 p=o+d*depth;
            if(depth<=0||p.y<.84f||p.y>1.19f||p.x< -1.5f||p.x>1.56f)return 0;
            float x=p.x;
            aim=new Vector3(x,1.025f,.293f);
            if(x<-.36f){aim.x=Mathf.Clamp(x,-1.23f,-.56f);return 5;}
            if(x<0){aim.x=-.13f;aim.z=.014f;return 6;}
            if(x<.275f){aim.x=.146f;aim.z=.246f;return 7;}
            if(x<.41f){aim.x=.343f;return 8;}
            if(x<.665f){aim.x=.533f;return 9;}
            if(x<.93f){aim.x=.800f;return 10;}
            if(x<1.09f){aim.x=.993f;return 11;}
            aim.x=1.285f;aim.z=.197f;return 12;
        }
        void Flush(FleetHost35 host){
            int action=pending;
            pending=-1;lastZone=0;
            if(action>=0&&!host.Run.Observer39)Activate(host,action);
        }
        internal bool Pointer(FleetHost35 host,Camera eye,int id,Vector2 p,TouchPhase phase){
            var r=host.Run;
            if(phase==TouchPhase.Began){
                if(touch!=-99||host.Walk.Active||host.Page!=FleetPage35.Driving)return false;
                var ray=eye.ScreenPointToRay(p);var t=Active.body;
                var o=t.InverseTransformPoint(ray.origin);var d=t.InverseTransformDirection(ray.direction);
                control=Ed301.Project(o.x,o.y,o.z,d.x,d.y,d.z,r.Power,r.EdHandle);
                zone=Panel(o-Active.desk.localPosition,d,control,out hitAim);
                if(closeUp!=0)zone=closeUp;
                if(zone==0&&control<0)return false;
                if(zone==0){
                    zone=20+control;
                    hitAim=o-Active.desk.localPosition+d*((Ed301.Floor+.90f-o.y)/Mathf.Min(-.01f,d.y));
                }
                // A second finger-down within the interval reserves the tap
                // until release, even if the second tap ends a little later.
                if(lastZone==zone&&Time.unscaledTime<=expires&&(p-lastTap).magnitude<Screen.height*.069f)
                    expires=Time.unscaledTime+.26f;
                touch=id;start=p.y;value=control==10?r.Power:r.EdHandle;
                pressed=Time.unscaledTime;down=previous=p;dragged=false;
                return true;
            }
            if(touch!=id||touch==-99)return false;
            if(phase==TouchPhase.Canceled){touch=-99;lastZone=0;pending=-1;return true;}
            float delta=(p.y-start)/Screen.height;
            if((p-down).magnitude>Mathf.Max(8,Screen.height*.016f))dragged=true;
            if(dragged){
                pending=-1;lastZone=0;
                if((control==10||control==11)&&!r.Observer39){
                    float f=Mathf.Clamp01(value+delta*(control==10?3.5f:-3.5f));
                    if(control==10)r.SetPower(Ed301.Notch(f)/5f);else r.EdValve(Mathf.RoundToInt(f*6));
                }else if(closeUp==0)host.Look((p-previous)*(720f/Screen.height));
                previous=p;
            }
            if(phase!=TouchPhase.Ended)return true;
            touch=-99;
            if(dragged)return true;
            float now=Time.unscaledTime;
            if(lastZone==zone&&now<=expires&&(p-lastTap).magnitude<Screen.height*.069f){
                pending=-1;lastZone=0;
                if(closeUp!=0)closeUp=0;
                else {closeUp=zone;panelAim=hitAim;}
                return true;
            }
            Flush(host);
            if(r.Observer39)control=-1;
            if(now-pressed>.37f){Activate(host,control);return true;}
            lastZone=zone;lastTap=p;expires=now+TapWindow;pending=control;
            return true;
        }
        void Activate(FleetHost35 host,int control){
                var r=host.Run;
                if(control<0||r.Observer39)return;
                lastAction=control;feedbackUntil=Time.unscaledTime+1.25f;feedback=null;nextText=0;
                string State(string title,bool on)=>title+(on?" ВКЛ":" ВЫКЛ");
                switch(control){
                    case 17:r.EdBreaker=true;feedback="БВ ВКЛ";break;
                    case 19:
                        if(r.Emergency&&r.Stopped)r.ToggleEmergency();
                        if(!r.Emergency){r.EdBreaker=true;r.SetPower(0);feedback="СБРОС";}
                        break;
                    case 21:r.Sand78();feedback=r.EdSand>0?"ПЕСОК":"";break;
                    case 29:feedback=State("ЭПТ",r.EdEpt=!r.EdEpt);break;
                    case 30:feedback=State("ОБДУВ",blower=!blower);break;
                    case 41:feedback=State("БВ",r.EdBreaker=!r.EdBreaker);if(!r.EdBreaker)r.SetPower(0);break;
                    case 42:feedback=State("МК",r.EdCompressor=!r.EdCompressor);break;
                    case 43:feedback=State("ОТОПЛ",heater=!heater);break;
                    case 45:feedback=State("БУФЕР",markers=!markers);break;
                    case 47:case 48:
                        if((control==47)==Rear){if(r.DoorsLocked)r.ToggleDoor();}
                        else feedback="НЕТ ПЛАТФ.";
                        break;
                    case 49:feedback=State("ВЕНТ",fan=!fan);break;
                    case 50:feedback=State("ОБОГР",demist=!demist);break;
                    case 51:feedback=State("БЛОК",r.EdDoorBlock=!r.EdDoorBlock);break;
                    case 53:r.EdValve(0);break;
                    case 54:r.EdValve(1);break;
                    case 55:r.EdValve(4);break;
                    case 62:
                        feedback=State("САЛОН",saloonLight=!saloonLight);
                        if(finishes[7])finishes[7].SetFloat("_Glow",saloonLight?.46f:0);
                        break;
                    case 0:if(r.DoorsLocked)r.ToggleDoor();break;
                    case 1:if(!r.DoorsLocked)r.ToggleDoor();break;
                    case 2:if(!r.PantographACommand)r.TogglePantographA();break;
                    case 13:if(r.PantographACommand)r.TogglePantographA();break;
                    case 14:((DriverCab.IDeskR4)host).Key(CabControl.Whistle,false,false);break;
                    case 3:host.Owner.ToggleHeadlamps();break;
                    case 4:host.Owner.ToggleCabLamp();break;
                    case 5:host.Owner.ToggleWeatherWipers();break;
                    case 6:host.Safety.Confirm();break;
                    case 7:host.Horn();break;
                    case 8:if(!r.Emergency||r.Stopped)r.ToggleEmergency();break;
                    case 9:Switch(r);break;
                    case 12:host.Reverse();break;
                }
        }
    }
}
