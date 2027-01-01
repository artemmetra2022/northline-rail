using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RailSim {
    // CHS4T-285, Vladimir Agafonov (vold). The two cabs share mesh resources.
    internal sealed partial class Vl10Rig58 {
        internal static bool ChsReady=>Resources.Load<TextAsset>("Chs4T/p0")&&Resources.Load<Shader>(Path+"Finish");
        Texture2D[] chTex;
        Transform[] ch;
        Quaternion[] restCh;
        Vector3[] centresCh;
        readonly bool[] openCh=new bool[4];
        readonly float[] slideCh=new float[4];
        AudioSource signalCh,rollCh;
        readonly AudioClip[] rollingCh=new AudioClip[6];
        AudioClip hornCh,whistleCh;
        float hornUntilCh,whistleUntilCh;
        static readonly int[] keysCh={33,37,38,32,64,46,75,71,70,69,57,47,76,77,58,59,0,35,36,63,72,73,74,65};
        sealed class MotionCh {
            internal int id;
            internal Quaternion[] q;
            internal Vector3[] v;
            internal void Apply(Transform t,float value){
                int last=(q!=null?q.Length:v.Length)-1;
                float f=Mathf.Clamp01(value)*last;
                int k=Mathf.Min((int)f,last-1);
                if(q!=null)t.localRotation=Quaternion.Slerp(q[k],q[k+1],f-k);
                else{
                    var pos=Vector3.Lerp(v[k],v[k+1],f-k);
                    // Both cab instances sample the same imported window tracks.
                    // Reflect the longitudinal displacement around the closed key.
                    if(id==35||id==36)pos.z=v[0].z+(v[0].z-pos.z);
                    t.localPosition=pos;
                }
            }
        }
        readonly List<MotionCh> curvesCh=new List<MotionCh>();
        static Vector3 VecCh(BinaryReader r)=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
        static Quaternion RotCh(BinaryReader r)=>new Quaternion(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
        void LoadChs(Transform parent){
            using var stream=new MemoryStream();
            for(int i=0;i<16;i++){
                var bytes=Resources.Load<TextAsset>("Chs4T/p"+i).bytes;
                stream.Write(bytes,0,bytes.Length);
            }
            stream.Position=0;
            using var r=new BinaryReader(new GZipStream(stream,CompressionMode.Decompress));
            chTex=new Texture2D[r.ReadInt32()];
            for(int i=0;i<chTex.Length;i++){
                var tex=chTex[i]=new Texture2D(2,2,TextureFormat.RGBA32,true);
                if(!tex.LoadImage(r.ReadBytes(r.ReadInt32()),true))throw new InvalidDataException("CHS4T texture "+i);
            }
            var surfaces=new Material[r.ReadInt32()];
            for(int i=0;i<surfaces.Length;i++){
                int img=r.ReadInt32();
                if(i==2||i==30){
                    var glass=surfaces[i]=new Material(Resources.Load<Shader>("EdGlass"));
                    if(i==30)glass.SetFloat("_Interior61",1f);
                    materials.Add(i,glass);continue;
                }
                var m=surfaces[i]=Paint(i+1000, img<0?Color.gray:Color.white);
                if(img>=0)m.mainTexture=chTex[img];
                m.SetFloat("_Clip",i==3?.4f:0);
                m.SetFloat("_Cab",i>=12?1:0);
                if(i>=12)m.renderQueue=1980;
            }
            ch=new Transform[126];restCh=new Quaternion[126];centresCh=new Vector3[126];
            var cache=new Dictionary<int,Part>();
            for(int i=0;i<ch.Length;i++){
                int up=r.ReadInt32();
                var t=ch[i]=Child(up<0?parent:ch[up],"ЧС4Т • "+i);
                t.localPosition=VecCh(r);restCh[i]=t.localRotation=RotCh(r);t.localScale=VecCh(r);
                int id=r.ReadInt32();if(id<0)continue;
                if(!cache.TryGetValue(id,out var part)){
                    int count=r.ReadInt32();
                    part=new Part{slots=new Material[count],mesh=new Mesh{name="ЧС4Т "+id}};
                    cache.Add(id,part);meshes.Add(part.mesh);
                    var vertices=new List<Vector3>();var normals=new List<Vector3>();var uv=new List<Vector2>();
                    var tris=new int[count][];
                    for(int k=0;k<count;k++){
                        part.slots[k]=surfaces[r.ReadInt32()];
                        int n=r.ReadInt32(),size=r.ReadInt32(),offset=vertices.Count;
                        for(int v=0;v<n;v++){
                            vertices.Add(VecCh(r));normals.Add(VecCh(r));uv.Add(new Vector2(r.ReadSingle(),r.ReadSingle()));
                        }
                        tris[k]=new int[size];
                        for(int j=0;j<size;j++)tris[k][j]=offset+r.ReadUInt16();
                    }
                    var mesh=part.mesh;
                    if(vertices.Count>65535)mesh.indexFormat=IndexFormat.UInt32;
                    mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetUVs(0,uv);mesh.subMeshCount=count;
                    for(int k=0;k<count;k++)mesh.SetTriangles(tris[k],k,false);
                    mesh.RecalculateBounds();mesh.UploadMeshData(true);
                }
                centresCh[i]=part.mesh.bounds.center;
                t.gameObject.AddComponent<MeshFilter>().sharedMesh=part.mesh;
                var renderer=t.gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterials=part.slots;
                if(i>=30)renderer.shadowCastingMode=ShadowCastingMode.Off;
            }
            for(int id=r.ReadInt32();id>=0;id=r.ReadInt32()){
                int len=r.ReadInt32();var curve=new MotionCh{id=id};
                if(r.ReadInt32()==4){curve.q=new Quaternion[len];for(int j=0;j<len;j++)curve.q[j]=RotCh(r);}
                else {curve.v=new Vector3[len];for(int j=0;j<len;j++)curve.v[j]=VecCh(r);}
                curvesCh.Add(curve);
            }
            for(int i=0;i<2;i++){
                var u=sections[i];u.body=Child(ch[0],"Кабина "+(i+1));
                u.body.localRotation=Quaternion.Euler(0,180*i,0);
                u.cab=Child(u.body,"Стёкла");
                Extinguisher39.Put(u.cab,new Vector3(-1.07f,2.28f,7.52f),Quaternion.Euler(0,68,0),.64f);
                u.pane=new WetPane39(u.cab,1.22f,3.36f,9.12f,1.17f,.61f,chs:true);
            }
            signalCh=ch[0].gameObject.AddComponent<AudioSource>();rollCh=ch[0].gameObject.AddComponent<AudioSource>();
            signalCh.playOnAwake=rollCh.playOnAwake=false;rollCh.loop=true;
            hornCh=Resources.Load<AudioClip>("Chs4T/Horn");whistleCh=Resources.Load<AudioClip>("Chs4T/Signal-2");
            for(int i=0;i<6;i++)rollingCh[i]=Resources.Load<AudioClip>("Chs4T/Bogey-"+(i+1));
        }
        internal void SignalChs(bool whistle){
            if(whistle)whistleUntilCh=Time.unscaledTime+.3f;else hornUntilCh=Time.unscaledTime+.3f;
            signalCh.PlayOneShot(whistle?whistleCh:hornCh,.85f);
        }
        static readonly float[] speedsCh={1,4,8,12,17,23};
        internal void RollChs(bool active,bool cab){
            float speed=Mathf.Abs(run.Speed);
            if(!active)signalCh.Stop();
            if(!active||speed<.25f){if(rollCh.isPlaying)rollCh.Stop();return;}
            int k=0;while(k<5&&speed>(speedsCh[k]+speedsCh[k+1])*.5f)k++;
            if(rollCh.clip!=rollingCh[k])rollCh.clip=rollingCh[k];
            rollCh.pitch=Mathf.Clamp(speed/speedsCh[k],.65f,1.4f);
            rollCh.volume=(cab?.13f:.26f)*Mathf.Clamp01(speed*.5f);
            if(!rollCh.isPlaying)rollCh.Play();
        }
        readonly bool[] lampCh={true,true,true};
        internal void LampChs(int index){lampCh[index]=!lampCh[index];}
        internal void WindowChs(bool rear,bool left){
            int k=(rear?2:0)+(left?1:0);openCh[k]=!openCh[k];
        }
        internal bool TapWindowChs(bool rear,Ray ray){
            var cab=Body(rear);
            bool left=cab.InverseTransformDirection(ray.direction).x<0;
            float slide=slideCh[(rear?2:0)+(left?1:0)];
            // 0.49 m imported stroke, scaled by the authored cab parent.
            if(!SideVent72.Hit(cab,ray,0,1.26f,3.35f,3.96f,7.94f-.49f*.884f*slide,8.69f,out _))return false;
            WindowChs(rear,left);return true;
        }
        bool AnchorChs(bool rear,int key,out Vector3 pos){
            int id=keysCh[key];pos=default;if(id==0)return false;
            if(rear)id=48+(id==64?46:id==46?64:id);
            pos=ch[id].TransformPoint(centresCh[id]);return true;
        }
        void PresentChs(Func<float,TrackPose> track,float s,Vector3 eye,bool inside,bool rear,bool lights,bool dome,bool wipers,float dt,float rain,bool snow,float a,float b){
            Pose(ch[0],track,s,4.96233f,false);
            var spin=Quaternion.AngleAxis(s*Mathf.Rad2Deg/.625f,Vector3.right);
            for(int i=0;i<2;i++){
                bool back=i==1,driver=inside&&back==rear;
                int bogie=back?7:2;
                float centre=s+(back?-4.96233f:4.96233f);
                var dir=track(centre+2.32f).Position-track(centre-2.32f).Position;
                ch[bogie].rotation=Quaternion.LookRotation(dir,ch[0].up)*restCh[bogie];
                for(int k=1;k<=3;k++)ch[bogie+1+k].localRotation=spin*restCh[bogie+1+k];
                var u=sections[i];float travel=back?b:a;
                var h=run.Vl10Contact(back,s,travel);
                u.live=h.InContact&&(back?run.PantographBCommand:run.PantographACommand);
                u.contact=ch[0].TransformPoint(new Vector3(h.X,h.Y,back?-3.733f:3.773f));
                float lift=Mathf.Clamp01(((h.WirePresent?h.Y:6.089f)-5.261f)/.94315f)*travel;
                int offset=48*i;
                Show(ch[30+offset],driver||(!inside&&(eye-ch[30+offset].position).sqrMagnitude<3600));
                Show(u.cab,driver);
                foreach(var c in curvesCh){
                    if(c.id<30){if((c.id<19)==back)c.Apply(ch[c.id],lift);continue;}
                    if(!ch[30+offset].gameObject.activeSelf)continue;
                    float value;
                    switch(c.id){
                        case 32:value=VlDirection38.Local(back,run.Direction)>0?1:0;break;
                        case 33:value=run.Power;break;
                        case 35:case 36:
                            int index=i*2+c.id-35;
                            value=slideCh[index]=Mathf.MoveTowards(slideCh[index],openCh[index]?1:0,dt*1.6f);break;
                        case 37:value=run.EdHandle;break;
                        case 38:value=run.Aux38;break;
                        case 40:value=run.Kmh/160f;break;
                        case 41:case 45:value=run.Air;break;
                        case 42:case 44:value=run.Air*(1-.38f*run.Brake);break;
                        case 43:value=run.BrakeCylinder;break;
                        case 52:value=run.ContactA||run.ContactB?.86f:0;break;
                        case 54:case 55:value=run.EdBreaker?.75f:.55f;break;
                        case 56:value=run.Brake;break;
                        default:value=run.WheelPower78;break;
                    }
                    if(c.id>=40&&c.id<=45&&run.Line76!=null)
                        value=Mathf.Clamp01(value+RideMotion48.Dial76(run,c.id)/250f);
                    c.Apply(ch[c.id+offset],value);
                }
                if(driver){
                    int open=(slideCh[2*i+1]>0?1:0)|(slideCh[2*i]>0?2:0);
                    u.pane.Advance(dt,rain,snow,wipers,open);
                    void Switch(int id,bool on){int n=offset+id;ch[n].localRotation=restCh[n]*Quaternion.Euler(on?-24:18,0,0);}
                    Switch(64,back?run.PantographBCommand:run.PantographACommand);
                    Switch(46,back?run.PantographACommand:run.PantographBCommand);
                    Switch(58,run.EdBreaker);Switch(59,run.EdCompressor);Switch(69,wipers);
                    Switch(70,dome);Switch(71,lights);Switch(57,run.Emergency);
                    Switch(75,Time.unscaledTime<hornUntilCh);Switch(76,Time.unscaledTime<whistleUntilCh);
                    Switch(77,run.Aux38==0);Switch(63,run.EdSand>0);Switch(65,run.EdCompressor);
                    for(int j=0;j<3;j++)Switch(72+j,lampCh[j]);
                }
            }
            for(int i=26;i<=29;i++){
                bool tail=(i>=28)!=run.RearDuty38;
                bool on=tail?lampCh[0]:lights&&lampCh[1+(i%2)];
                var lamp=ch[i];
                float amount=on?(tail?1.4f:2f):0;
                if(lamps67.TryGetValue(lamp,out var last)&&last==amount)continue;
                lamps67[lamp]=amount;
                block.SetFloat("_Lamp",amount);block.SetColor("_Tint",tail?Color.red:Color.white);
                lamp.GetComponent<Renderer>().SetPropertyBlock(block);
            }
            if(lit!=dome){
                lit=dome;foreach(var e in materials)if(e.Key>=1012)e.Value.SetFloat("_Lamp",dome?.54f:0);
            }
        }
    }
}
