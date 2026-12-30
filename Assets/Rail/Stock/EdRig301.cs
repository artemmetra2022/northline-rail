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
        float sweep;
        bool cabWasLit;
        static readonly int CabLight=Shader.PropertyToID("_CabLight301");
        readonly FleetDrive35 drive;
        int touch=-99,control;
        float start,value;
        internal static bool Available=>Resources.Load<TextAsset>("Ed301")&&Resources.Load<Shader>("EdMetal")&&Resources.Load<Shader>("EdGlass");
        internal Transform Head=>cars[0].body;
        internal Transform Motor=>cars[1].body;
        internal Transform Coach(int i)=>cars[i+1].body;
        internal Transform LitEnd(bool second)=>cars[second?cars.Length-1:0].body;
        Car Active=>cars[Rear?cars.Length-1:0];
        sealed class Car
        {
            internal bool motor,head,flip;
            internal Transform body,near,far,saloon,shoe,desk,room,power,brake,reverse,lamp,tail;
            internal Transform[] bogie=new Transform[2],axle=new Transform[4],leaf=new Transform[8],link=new Transform[4],needle=new Transform[4],wipe=new Transform[2];
            internal TextMesh speed,info,state,status;
            internal Light bulb;
        }
        T Own<T>(T asset) where T:Object {objects.Add(asset);return asset;}
        public void Dispose(){foreach(var o in objects)if(o)Object.Destroy(o);objects.Clear();}
        Material Paint(string shader)=>Own(new Material(Resources.Load<Shader>(shader)){enableInstancing=true});
        Material Finish(int id){
            if(finishes[id])return finishes[id];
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
            c.power=Part(c.desk,"power",.482f,.869f,.075f);
            c.reverse=Part(c.desk,"rev",.3f,.882f,.078f);
            c.brake=Part(c.desk,"brake",1.325f,.985f,-.103f);
            c.lamp=Part(c.body,"beams",0,Lift);
            c.tail=Part(c.body,"tail",0,Lift);
            c.wipe[0]=Part(c.desk,"wipeL",-1.236f,1.27338f,.75813f);
            c.wipe[1]=Part(c.desk,"wipeR",1.236f,1.27338f,.75813f);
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
        internal void Present(RailRoute rail,float s,FleetDrive35 r,float door,Vector3 eye,bool ultra,bool cabin,bool dome,bool lamps,bool wipers,Klub53 safety,bool audible){
            if(dome||cabWasLit){
                var pos=Active.body.position;
                var lighting=new Vector4(pos.x,pos.y,pos.z,dome?1:0);
                metal.SetVector(CabLight,lighting);
                foreach(var m in finishes)if(m)m.SetVector(CabLight,lighting);
            }
            cabWasLit=dome;
            sweep=wipers?Mathf.Repeat(sweep+Time.deltaTime,1.35f):0;
            bool tailFirst=r.Direction<0;
            for(int i=0;i<cars.Length;i++){
                var c=cars[i];float at=i==0?s:s-plan.Offset(i-1),sign=c.flip?-1:1;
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
                        for(int j=0;j<2;j++)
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
                    Collector(c,Mathf.Lerp(5.075f,hit.WirePresent?hit.Y:6.095f,r.PantographATravel));
                }
                if(c.head){
                    Visible(c.lamp,!inside&&lamps&&c.flip==tailFirst);
                    Visible(c.tail,!inside&&c.flip!=tailFirst);
                    bool showDesk=inside||distance<23;
                    Visible(c.desk,showDesk);Visible(c.room,inside);c.bulb.enabled=dome&&inside;
                    if(showDesk)Instruments(c,r,safety);
                }
            }
            motors.pitch=.35f+r.Kmh*.024f;motors.volume=.18f*r.EffectiveTraction+.025f*Mathf.Clamp01(r.Kmh/20);
            if(audible&&!motors.isPlaying)motors.Play();else if(!audible&&motors.isPlaying)motors.Stop();
        }
        float nextText;
        void Instruments(Car c,FleetDrive35 r,Klub53 k){
            var axis=new Vector3(0,-.202f,.979f);
            float cylinder=r.BrakeCylinder*(1-r.ElectricalFraction);
            c.needle[0].localRotation=Quaternion.AngleAxis(150-215*r.Air,axis);
            c.needle[1].localRotation=Quaternion.AngleAxis(123-126*(1-.38f*cylinder),axis);
            c.needle[2].localRotation=Quaternion.AngleAxis(120-126*(1-.38f*r.Brake),axis);
            c.needle[3].localRotation=Quaternion.AngleAxis(3-175*cylinder,axis);
            c.power.localRotation=Quaternion.Euler(14-Ed301.Notch(r.Power)*8,0,0);
            c.brake.localRotation=Quaternion.Euler(0,79*r.Brake-19,0);
            c.reverse.localRotation=Quaternion.Euler(0,55*r.Direction*(c.flip?-1:1),0);
            float angle=sweep==0?0:26*(1-Mathf.Cos(sweep*4.6542f));
            for(int i=0;i<2;i++)c.wipe[i].localRotation=Quaternion.AngleAxis(i==0?angle:-angle,new Vector3(0,.242f,.97f));
            if(c!=Active||Time.unscaledTime<nextText)return;
            nextText=Time.unscaledTime+.099f;
            if(print.mainTexture!=font.material.mainTexture)print.mainTexture=font.material.mainTexture;
            c.speed.text=Mathf.RoundToInt(r.Kmh).ToString("000");
            c.info.text=k.Active?"КЛУБ  "+k.Allowed+" / "+k.Target+"\n"+(k.Prompt>0?"РБ !":k.Code==Aspect.Stop?"К":k.Code==Aspect.Caution?"Ж":"З")+"   "+Mathf.RoundToInt(r.DistanceToTarget)+" м":"КЛУБ ВЫКЛ";
            c.state.text=(r.ContactA?"3 кВ":"0 кВ")+"    "+Mathf.RoundToInt(r.EdCurrent)+" А\nКМ  "+Ed301.Position(r.Power)+(r.ElectricalFraction*r.BrakeCylinder>.01f?"  ЭТ":"");
            c.status.text=(r.DoorsLocked?"ДВЕРИ ЗАКР":"ДВЕРИ ОТКР");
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
            eye.nearClipPlane=.033f;
            eye.transform.SetPositionAndRotation(t.TransformPoint(p),t.rotation*Quaternion.Euler(angle+pitch,yaw,0));return true;
        }
        internal void Switch(FleetDrive35 r){
            if(r.SwitchEdCab())nextText=0;
        }
        internal bool Rear=>drive.EdRearCab;
        internal void Cancel(){touch=-99;}
        internal bool Pointer(FleetHost35 host,Camera eye,int id,Vector2 p,TouchPhase phase){
            var r=host.Run;
            if(phase==TouchPhase.Began){
                if(touch!=-99||r.Observer39||host.Walk.Active||host.Page!=FleetPage35.Driving)return false;
                var ray=eye.ScreenPointToRay(p);var t=Active.body;
                var o=t.InverseTransformPoint(ray.origin);var d=t.InverseTransformDirection(ray.direction);
                control=Ed301.Project(o.x,o.y,o.z,d.x,d.y,d.z,r.Power,r.Brake);
                if(control<0)return false;
                touch=id;start=p.y;value=control==10?r.Power:r.Brake;return true;
            }
            if(touch!=id||touch==-99)return false;
            if(phase==TouchPhase.Canceled){Cancel();return true;}
            float delta=(p.y-start)/Screen.height;
            if(control==10||control==11){
                float f=Mathf.Clamp01(value+delta*3.5f);
                if(control==10)r.SetPower(Ed301.Notch(f)/5f);else r.SetBrake(f);
            }
            if(phase==TouchPhase.Ended){
                Cancel();
                if(Mathf.Abs(delta)>.043f)return true;
                switch(control){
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
            return true;
        }
    }
}
