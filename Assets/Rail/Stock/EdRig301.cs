using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;

namespace RailSim
{
    // Only one copy of each mesh/material for both cabs and all cars.
    internal sealed class EdRig301 : IDisposable
    {
        readonly Dictionary<string,Mesh> kit=new Dictionary<string,Mesh>();
        readonly List<Object> objects=new List<Object>();
        readonly Material metal,glass,light,print;
        readonly Consist41 plan;
        readonly Car[] cars;
        readonly Transform root;
        readonly Font font;
        readonly AudioSource motors;
        float sweep;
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
            internal Transform body,near,far,saloon,shoe,desk,power,brake,reverse,lamp,tail;
            internal Transform[] bogie=new Transform[2],axle=new Transform[4],leaf=new Transform[8],link=new Transform[8],needle=new Transform[3],wipe=new Transform[2];
            internal TextMesh speed,info,state;
            internal Light bulb;
        }
        T Own<T>(T asset) where T:Object {objects.Add(asset);return asset;}
        public void Dispose(){foreach(var o in objects)if(o)Object.Destroy(o);objects.Clear();}
        Material Paint(string shader)=>Own(new Material(Resources.Load<Shader>(shader)){enableInstancing=true});
        void Read(){
            using(var data=new MemoryStream(Resources.Load<TextAsset>("Ed301").bytes))
            using(var zip=new GZipStream(data,CompressionMode.Decompress))
            using(var b=new BinaryReader(zip)){
                if(b.ReadUInt32()!=0x31334445)throw new InvalidDataException("ED31");
                while(true){
                    int n=b.ReadByte();if(n==0)break;
                    string name=System.Text.Encoding.ASCII.GetString(b.ReadBytes(n));
                    int count=b.ReadInt32()*3;
                    if(count<=0||count>=65535)throw new InvalidDataException(name);
                    var v=new Vector3[count];var colors=new Color32[count];var triangles=new int[count];
                    for(int i=0;i<count;i+=3){
                        int col=b.ReadInt32();
                        var rgb=new Color32((byte)(col>>16),(byte)(col>>8),(byte)col,255);
                        for(int j=i;j<i+3;j++){
                            triangles[j]=j;
                            v[j]=new Vector3(b.ReadSingle(),b.ReadSingle(),b.ReadSingle());
                            // Baked wheel recess and suspension contact darkening.
                            if(name=="Mframe"||name=="Pframe"){
                                float relief=Mathf.Abs(Mathf.Abs(v[j].z)-(name=="Mframe"?1.3f:1.2f));
                                rgb.a=(byte)(255-76*Mathf.Clamp01(1-relief*1.7f)*Mathf.Clamp01((1.14f-Mathf.Abs(v[j].x))*3));
                            }
                            colors[j]=rgb;
                        }
                    }
                    var mesh=Own(new Mesh{name=name,vertices=v,colors32=colors,triangles=triangles});
                    mesh.RecalculateNormals();mesh.RecalculateBounds();mesh.UploadMeshData(true);kit.Add(name,mesh);
                }
            }
        }
        Transform Node(Transform parent,string name,float x=0,float y=0,float z=0){
            var t=new GameObject(name).transform;t.SetParent(parent,false);t.localPosition=new Vector3(x,y,z);return t;
        }
        Transform Part(Transform parent,string id,float x=0,float y=0,float z=0){
            var t=Node(parent,id,x,y,z);var f=t.gameObject.AddComponent<MeshFilter>();
            var r=t.gameObject.AddComponent<MeshRenderer>();f.sharedMesh=kit[id];
            bool clear=id.EndsWith("_glass",StringComparison.Ordinal);
            r.sharedMaterial=clear?glass:id=="beams"||id=="tail"?light:metal;
            if(clear||id=="needle")r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            if(!clear&&kit.ContainsKey(id+"_glass"))Part(t,id+"_glass");
            return t;
        }
        internal EdRig301(Transform parent,FleetDrive35 run){
            drive=run;plan=run.Formation;root=Node(parent,"ЭД4М • 62-301");
            cars=new Car[plan.Code.Length];
            try{
                Read();metal=Paint("EdMetal");glass=Paint("EdGlass");light=Paint("EdMetal");light.SetFloat("_Glow",2.3f);
                ConfigureSky();font=Resources.Load<Font>("Russo");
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
            sky.Apply(true,true);glass.SetTexture("_Sky301",sky);metal.SetTexture("_Sky301",sky);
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
            c.body=Node(root,"ЭД4М-0200 "+(i+1));c.near=Part(c.body,type+"shell");c.far=Part(c.body,type+"low");
            c.saloon=Part(c.near,c.head?"Htrim":"trim");
            Part(c.saloon,"vestibule",0,0,-8.23f);Part(c.saloon,"vestibule",0,0,c.head?4.92f:8.23f);
            for(int k=0;k<2;k++){
                int e=k*2-1;
                c.bogie[k]=Part(c.near,truck+"frame");
                Part(c.far,truck+"far",0,0,e*Ed301.Pivot);
                for(int j=0;j<2;j++){
                    c.axle[k*2+j]=Part(c.bogie[k],truck+"wheel",0,Ed301.Radius(c.motor),(j*2-1)*Ed301.Axle(c.motor));
                    for(int f=0;f<2;f++)c.leaf[k*4+j*2+f]=Part(c.near,"leaf");
                }
            }
            if(c.motor){
                Part(c.body,"plant");c.shoe=Part(c.body,"shoe");
                for(int j=0;j<8;j++)c.link[j]=Part(c.body,"arm");
            }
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
            c.desk=Part(c.near,"desk");
            c.power=Part(c.desk,"traction");c.reverse=Part(c.desk,"rev",.123f,2.364f,9.57f);
            c.brake=Part(c.desk,"brake",1.301f,2.474f,9.595f);
            c.lamp=Part(c.body,"beams");c.tail=Part(c.body,"tail");
            for(int i=0;i<2;i++)c.wipe[i]=Part(c.near,"wipe",i==0?-.727f:.727f,2.658f,10.759f);
            c.bulb=Node(c.desk,"Плафон",.51f,3.66f,9.071f).gameObject.AddComponent<Light>();
            c.bulb.type=LightType.Point;c.bulb.color=new Color(1,.89f,.71f);c.bulb.range=2.2f;c.bulb.intensity=1.3f;
            float[] x={.285f,1.138f,1.342f};string[] unit={"А","ТЦ","ГР"};
            for(int i=0;i<3;i++){
                float y=i==0?2.544f:2.55f;
                c.needle[i]=Part(c.desk,"needle",x[i],y,9.842f);
                if(i==0)c.needle[i].localScale=new Vector3(1,1.23f,1);else c.needle[i].localScale=new Vector3(1,.84f,1);
                for(int j=0;j<5;j++){
                    float angle=(j*60-120)*Mathf.Deg2Rad,rad=i==0?.079f:.054f;
                    Text(c.desk,(j*(i==0?100:2)).ToString(),x[i]+rad*Mathf.Sin(angle),y+rad*Mathf.Cos(angle),9.85f,.018f,Color.black);
                }
                Text(c.desk,unit[i],x[i],y-.044f,9.851f,.029f,Color.black);
            }
            c.speed=Text(c.desk,"000",.679f,2.57f,9.872f,.101f,Color.green);
            c.info=Text(c.desk,"",.877f,2.57f,9.871f,.033f,Color.yellow);
            c.state=Text(c.desk,"",.744f,2.457f,9.869f,.029f,Color.white);
            Text(c.desk,"КЛУБ-У",.753f,2.712f,9.908f,.026f,Color.white);
            Text(c.desk,"РЕВ    М  1  2  3  4",.238f,2.364f,9.386f,.024f,Color.black,70);
            Text(c.desk,"ДВЕРИ     ЗАКР     ТОК      СВЕТ     КАБ     ЩЁТ      РБ      ТИФ      ЭКСТ     II",.807f,2.368f,9.718f,.017f,Color.black,70);
            Text(c.desk,"КРАН",1.306f,2.366f,9.396f,.032f,Color.black,70);
        }
        static void Visible(Transform t,bool state){if(t.gameObject.activeSelf!=state)t.gameObject.SetActive(state);}
        static void Align(Transform t,Vector3 a,Vector3 b,Vector3 up){
            t.SetPositionAndRotation((a+b)*.5f,Quaternion.LookRotation(b-a,up));
        }
        void Collector(Car c,float height){
            c.shoe.localPosition=new Vector3(0,height,Ed301.Shoe);
            float rise=(height-4.571f)*.5f,span=Mathf.Sqrt(1.18f*1.18f-rise*rise);
            for(int j=0;j<8;j++){
                int end=(j&2)==0?1:-1;float x=(j&4)==0?.437f:-.437f;
                var joint=new Vector3(x,4.571f+rise,Ed301.Shoe+span*end);
                var origin=new Vector3(x,(j&1)==0?4.571f:height,Ed301.Shoe);
                c.link[j].localPosition=origin;c.link[j].localRotation=Quaternion.LookRotation(joint-origin,Vector3.up);
            }
        }
        internal void Present(RailRoute rail,float s,FleetDrive35 r,float door,Vector3 eye,bool ultra,bool cabin,bool dome,bool lamps,bool wipers,Klub53 safety,bool audible){
            metal.SetVector(CabLight,new Vector4(Active.body.position.x,Active.body.position.y,Active.body.position.z,dome?1:0));
            sweep=wipers?Mathf.Repeat(sweep+Time.deltaTime,1.35f):0;
            bool tailFirst=r.Direction<0;
            for(int i=0;i<cars.Length;i++){
                var c=cars[i];float at=i==0?s:s-plan.Offset(i-1),sign=c.flip?-1:1;
                var a=rail.At(at-sign*Ed301.Pivot);var b=rail.At(at+sign*Ed301.Pivot);
                Align(c.body,a.Position,b.Position,a.Rotation*Vector3.up+b.Rotation*Vector3.up);
                float distance=(c.body.position-eye).magnitude;
                bool near=distance<(ultra?155:93)||door>0||cabin&&c==Active;
                Visible(c.near,near);Visible(c.far,!near);
                if(near){
                    Visible(c.saloon,distance<(ultra?65:34));
                    for(int k=0;k<2;k++){
                        var p=k==0?a:b;
                        c.bogie[k].SetPositionAndRotation(p.Position,p.Rotation*(c.flip?Quaternion.Euler(0,180,0):Quaternion.identity));
                        for(int j=0;j<2;j++){
                            c.axle[2*k+j].localRotation=Quaternion.AngleAxis(sign*s*Mathf.Rad2Deg/Ed301.Radius(c.motor),Vector3.right);
                            int side=j*2-1;
                            float f=side==sign?Mathf.SmoothStep(0,1,door):0;
                            for(int m=0;m<2;m++)
                                c.leaf[4*k+2*j+m].localPosition=new Vector3(side*(1.692f-.089f*Mathf.Clamp01(f*8)),0,Ed301.Door(c.head,2*k-1)+(2*m-1)*(.343f+.681f*f));
                        }
                    }
                }
                if(c.motor){
                    var hit=r.Shoe301(i-1,s,r.PantographATravel);
                    Collector(c,Mathf.Lerp(4.91f,hit.WirePresent?hit.Y:6.095f,r.PantographATravel));
                }
                if(c.head){
                    Visible(c.lamp,lamps&&c.flip==tailFirst);Visible(c.tail,c.flip!=tailFirst);
                    Visible(c.desk,near&&(distance<30||cabin&&c==Active));c.bulb.enabled=dome&&c==Active&&cabin;
                    if(near&&(distance<30||cabin&&c==Active))Instruments(c,r,safety);
                }
            }
            motors.pitch=.35f+r.Kmh*.024f;motors.volume=.18f*r.EffectiveTraction+.025f*Mathf.Clamp01(r.Kmh/20);
            if(audible&&!motors.isPlaying)motors.Play();else if(!audible&&motors.isPlaying)motors.Stop();
        }
        float nextText;
        void Instruments(Car c,FleetDrive35 r,Klub53 k){
            c.needle[0].localRotation=Quaternion.Euler(0,0,120-240*r.EdCurrent/400);
            c.needle[1].localRotation=Quaternion.Euler(0,0,120-190*r.BrakeCylinder*(1-r.ElectricalFraction));
            c.needle[2].localRotation=Quaternion.Euler(0,0,120-200*r.Air);
            c.power.localPosition=new Vector3(.27f,2.399f,9.456f+Ed301.Notch(r.Power)*.055f);
            c.brake.localRotation=Quaternion.Euler(0,95*r.Brake-42,0);
            c.reverse.localRotation=Quaternion.Euler(0,55*r.Direction*(c.flip?-1:1),0);
            foreach(var w in c.wipe)w.localRotation=Quaternion.Euler(0,0,39*Mathf.Cos(sweep*4.6542f));
            if(c!=Active||Time.unscaledTime<nextText)return;
            nextText=Time.unscaledTime+.099f;
            if(print.mainTexture!=font.material.mainTexture)print.mainTexture=font.material.mainTexture;
            c.speed.text=Mathf.RoundToInt(r.Kmh).ToString("000");
            c.info.text=k.Active?k.Allowed+" / "+k.Target+"\n"+(k.Prompt>0?"РБ !":k.Code==Aspect.Stop?"К":k.Code==Aspect.Caution?"Ж":"З"):"ВЫКЛ";
            c.state.text=(r.ContactA?"3 кВ":"0 кВ")+"  "+(r.ElectricalFraction*r.BrakeCylinder>.01f?"ЭТ":Ed301.Position(r.Power))+"   "+(r.DoorsLocked?"ЗАКР":"ДВЕРИ")+"  "+Mathf.RoundToInt(r.DistanceToTarget)+" м";
        }
        internal bool Camera(Camera eye,FleetView35 view,bool focus,bool zoom,float yaw,float pitch){
            Transform t;Vector3 p;float angle;
            switch(view){
                case FleetView35.Cab:
                    t=Active.body;p=zoom?new Vector3(.731f,2.797f,9.273f):focus?new Vector3(.73f,2.993f,8.933f):new Vector3(.758f,2.986f,8.974f);
                    angle=zoom?23:focus?32:9;eye.fieldOfView=zoom?48:focus?68:63;break;
                case FleetView35.Passenger39:t=Motor;p=new Vector3(0,2.87f,-6.85f);eye.fieldOfView=66;angle=5;break;
                case FleetView35.Collector40:t=Motor;p=new Vector3(3.49f,6.82f,3.32f);yaw-=49;angle=18;eye.fieldOfView=55;break;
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
                control=Ed301.Project(o.x,o.y,o.z,d.x,d.y,d.z,r.Power);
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
                    case 2:r.TogglePantographA();break;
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
