using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RailSim
{
    // Baked TEM18DM-1450 GLB. The native A end points towards increasing route metres.
    internal sealed class TemRig42
    {
        sealed class Part {internal Mesh mesh; internal Vector3 pivot;}
        static Dictionary<string,Part> parts;
        static Material paint,glass,labels,lit,red,dark,inside;
        static AudioClip idle;
        readonly Dictionary<string,Transform> nodes=new Dictionary<string,Transform>();
        readonly Transform[] wheels=new Transform[6];
        readonly Transform[] trucks=new Transform[2];
        readonly MeshRenderer[] lights=new MeshRenderer[4];
        readonly Transform[][] instruments=new Transform[2][];
        internal readonly Transform Body;
        readonly Transform interior;
        readonly AudioSource motor;
        readonly Light lamp;
        float fan,rpm;
        static TextAsset Asset(string key)=>Resources.Load<TextAsset>(key);
        internal static bool Available=>Asset("TemModel42")&&Asset("TemPaint42")&&Asset("TemDesk42");
        static Texture2D Atlas(string key,bool pixel){
            var tex=new Texture2D(2,2,TextureFormat.RGBA32,!pixel);
            if(!ImageConversion.LoadImage(tex,Asset(key).bytes,true))throw new InvalidDataException(key);
            tex.wrapMode=TextureWrapMode.Clamp;tex.filterMode=pixel?FilterMode.Point:FilterMode.Bilinear;
            return tex;
        }
        static Texture2D BodyPalette(){
            // Grade the exterior only. Rescale all three channels together to preserve the hue.
            var tex=new Texture2D(2,2,TextureFormat.RGBA32,false);
            if(!ImageConversion.LoadImage(tex,Asset("TemPaint42").bytes,false))throw new InvalidDataException("TemPaint42");
            var colors=tex.GetPixels32();
            for(int i=0;i<colors.Length;i++){
                var c=colors[i];float peak=Mathf.Max(c.r,Mathf.Max(c.g,c.b))/255f;
                if(peak<=0)continue;
                float gain=Mathf.Min(1.34f,.95f*Mathf.Pow(peak,-.21f));
                colors[i]=new Color32((byte)Mathf.RoundToInt(c.r*gain),(byte)Mathf.RoundToInt(c.g*gain),(byte)Mathf.RoundToInt(c.b*gain),255);
            }
            tex.SetPixels32(colors);tex.filterMode=FilterMode.Point;tex.wrapMode=TextureWrapMode.Clamp;
            tex.Apply(false,true);return tex;
        }
        static void Load(){
            if(parts!=null&&paint&&parts["Body"].mesh)return;
            var result=new Dictionary<string,Part>();
            // Inflate once, then read primitive values from memory instead of issuing millions of decompressor reads.
            var raw=new MemoryStream(7100000);
            using(var zipped=new GZipStream(new MemoryStream(Asset("TemModel42").bytes),CompressionMode.Decompress))zipped.CopyTo(raw);
            raw.Position=0;
            using(var br=new BinaryReader(raw)){
                if(br.ReadInt32()!=4201)throw new InvalidDataException("ТЭМ18ДМ");
                int count=br.ReadInt32();
                for(int k=0;k<count;k++){
                    var name=br.ReadString();var pivot=new Vector3(br.ReadSingle(),br.ReadSingle(),br.ReadSingle());
                    int n=br.ReadInt32(),m=br.ReadInt32();
                    var v=new Vector3[n];var normals=new Vector3[n];var uv=new Vector2[n];var idx=new int[m];
                    for(int i=0;i<n;i++)v[i]=new Vector3(br.ReadInt16(),br.ReadInt16(),br.ReadInt16())/3500f;
                    for(int i=0;i<n;i++)normals[i]=new Vector3(br.ReadSByte(),br.ReadSByte(),br.ReadSByte()).normalized;
                    for(int i=0;i<n;i++)uv[i]=new Vector2(br.ReadUInt16(),br.ReadUInt16())/65535f;
                    for(int i=0;i<m;i++)idx[i]=n<65536?br.ReadUInt16():br.ReadInt32();
                    var mesh=new Mesh{name="ТЭМ18ДМ • "+name,indexFormat=n<65536?IndexFormat.UInt16:IndexFormat.UInt32};
                    if(name=="Glass"){
                        bool Centre(int k){
                            var p=v[idx[k]]+pivot;
                            return Mathf.Abs(p.x)>1.46f&&p.z> -5.48f&&p.z< -4.85f;
                        }
                        var keep=new List<int>(m);
                        for(int j=0;j<m;j+=3)if(!(Centre(j)&&Centre(j+1)&&Centre(j+2))){
                            keep.Add(idx[j]);keep.Add(idx[j+1]);keep.Add(idx[j+2]);
                        }
                        idx=keep.ToArray();
                    }
                    mesh.vertices=v;mesh.normals=normals;mesh.uv=uv;mesh.triangles=idx;mesh.UploadMeshData(true);
                    result.Add(name,new Part{mesh=mesh,pivot=pivot});
                }
            }
            paint=Art.Surface("ТЭМ18ДМ • окраска",Color.white,0f,.24f);
            paint.SetTexture("_BaseMap",BodyPalette());
            // Painted steel is a dielectric. Keep direct light and shadows, suppress the bright moving station probe.
            paint.SetFloat("_EnvironmentReflections",0f);
            paint.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            inside=Art.Surface("ТЭМ18ДМ • кабина",Color.white,.04f,.28f);
            inside.SetTexture("_BaseMap",Atlas("TemPaint42",true));
            labels=Art.Surface("ТЭМ18ДМ • шкалы",Color.white);
            var tex=Atlas("TemDesk42",false);labels.SetTexture("_BaseMap",tex);
            labels.SetTexture("_EmissionMap",tex);labels.EnableKeyword("_EMISSION");labels.SetColor("_EmissionColor",Color.white*.36f);
            labels.SetFloat("_Cull",0);
            glass=Art.Surface("ТЭМ18ДМ • окна",new Color(.31f,.46f,.49f,.12f),0f,.44f);
            glass.SetFloat("_Surface",1);glass.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
            glass.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);glass.SetFloat("_ZWrite",0);
            glass.SetOverrideTag("RenderType","Transparent");glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            glass.renderQueue=(int)RenderQueue.Transparent;glass.SetShaderPassEnabled("ShadowCaster",false);
            lit=Art.Glow("ТЭМ18ДМ • прожектор",new Color(1,.87f,.62f),3f);
            red=Art.Glow("ТЭМ18ДМ • буферные огни",new Color(.95f,.04f,.01f),1.4f);
            dark=Art.Surface("ТЭМ18ДМ • линзы",new Color(.16f,.19f,.20f));
            parts=result;
        }
        static AudioClip Idle(){
            if(idle)return idle;
            const int hz=24000;
            var wave=new float[hz*2];var rng=new System.Random(1450);
            float noise=0;
            for(int i=0;i<wave.Length;i++){
                double t=i/(double)hz,q=t*32,phase=q-Math.Floor(q);
                noise=.84f*noise+.16f*((float)rng.NextDouble()*2-1);
                double pulse=Math.Exp(-7*phase)*(.85+.15*Math.Cos(2*Math.PI*4*t));
                wave[i]=(float)(.31*Math.Sin(2*Math.PI*q)+.19*Math.Sin(4*Math.PI*q)+pulse*(.42*Math.Sin(9*phase)+noise*.7)+noise*.18);
            }
            idle=AudioClip.Create("ТЭМ18ДМ • дизель",wave.Length,1,hz,false);idle.SetData(wave,0);return idle;
        }
        SideSnow39[] winter69;
        Material frost69;
        internal void Snow69(bool show){
            if(show&&winter69==null){
                frost69=new Material(Resources.Load<Shader>("WindRain"));
                frost69.SetFloat("_GlassSnow39",1);
                winter69=new[]{
                    new SideSnow39(Body,frost69,0,1.464f,2.69f,3.46f,-5.94f,-5.50f,0,.11f),
                    new SideSnow39(Body,frost69,0,1.464f,2.69f,3.46f,-5.45f,-4.88f,0,.10f),
                    new SideSnow39(Body,frost69,0,1.464f,2.69f,3.46f,-4.83f,-4.31f,0,.10f)};
            }
            if(winter69!=null)foreach(var pane in winter69)pane.Show(show);
        }
        internal void ReleaseSnow69(){
            if(winter69!=null)foreach(var pane in winter69)pane.Dispose();
            if(frost69)UnityEngine.Object.Destroy(frost69);
        }
        internal TemRig42(Transform scene){
            Load();
            Body=new GameObject("ТЭМ18ДМ-1450").transform;Body.SetParent(scene,false);
            SideVent72.Install(Body,1.461f,2.681f,3.473f,-5.464f,-4.856f,-.42f,0,.052f,.052f);
            Extinguisher39.Put(Body,new Vector3(-.60f,1.68f,-5.82f),Quaternion.Euler(0,68,0),.64f);
            foreach(var pair in parts){
                string id=pair.Key;var go=new GameObject(id);nodes.Add(id,go.transform);
                go.transform.SetParent(Body,false);go.transform.localPosition=pair.Value.pivot;
                go.AddComponent<MeshFilter>().sharedMesh=pair.Value.mesh;
                var rd=go.AddComponent<MeshRenderer>();
                rd.sharedMaterial=id=="Labels"?labels:id=="Glass"?glass:id=="Interior"?inside:paint;
                if(rd.sharedMaterial==paint){
                    rd.reflectionProbeUsage=ReflectionProbeUsage.Off;
                    rd.receiveShadows=true;rd.shadowCastingMode=ShadowCastingMode.On;
                }
                if(id=="Glass"||id=="Labels")rd.shadowCastingMode=ShadowCastingMode.Off;
            }
            interior=nodes["Interior"];
            for(int i=0;i<2;i++){
                string suffix=i==0?"_A":"_B";
                trucks[i]=nodes["Bogie"+suffix];
                lights[i]=nodes["Front"+suffix].GetComponent<MeshRenderer>();
                lights[2+i]=nodes["Red"+suffix].GetComponent<MeshRenderer>();
                instruments[i]=new Transform[7];int k=0;
                foreach(string key in new[]{"Controller","Brake","LocoBrake","Gauge1","Gauge2","Gauge3","Speed"})
                    instruments[i][k++]=nodes[key+suffix];
            }
            for(int i=0;i<6;i++){
                wheels[i]=nodes["Wheelset_"+(i+1)];wheels[i].SetParent(trucks[i/3],false);
            }
            var roof=new GameObject("Плафон");roof.transform.SetParent(Body,false);
            roof.transform.localPosition=new Vector3(0,3.35f,-5.13f);
            lamp=roof.AddComponent<Light>();lamp.type=LightType.Point;lamp.range=2.3f;lamp.intensity=2.4f;lamp.color=new Color(1,.9f,.71f);
            motor=Body.gameObject.AddComponent<AudioSource>();motor.playOnAwake=false;motor.loop=true;motor.clip=Idle();
        }
        internal void Seat(Camera camera,bool rear,bool focus,float yaw,float pitch){
            Vector3 local=rear?new Vector3(-1.26f,3.105f,-5.28f):new Vector3(1.26f,3.105f,-4.99f);
            if(focus)local=rear?new Vector3(-.84f,3.06f,-4.80f):new Vector3(.84f,3.06f,-5.47f);
            camera.fieldOfView=focus?74:62;camera.nearClipPlane=.028f;
            camera.transform.SetPositionAndRotation(Body.TransformPoint(local),Body.rotation*Quaternion.Euler((focus?36:2.6f)+pitch,(rear?180:0)+yaw,0));
        }
        internal Vector3 Lever(bool rear,int index)=>instruments[rear?1:0][index].position;
        internal void Present(Func<float,TrackPose> track,float s,FleetDrive35 r,Vector3 eye,bool cab,bool head,bool dome,bool live,bool sound){
            var front=track(s+4.4f);var back=track(s-4.4f);
            Body.SetPositionAndRotation((front.Position+back.Position)*.5f,Quaternion.LookRotation(front.Position-back.Position,front.Rotation*Vector3.up+back.Rotation*Vector3.up));
            trucks[0].SetPositionAndRotation(front.Position+front.Rotation*Vector3.up*.98f,front.Rotation);
            trucks[1].SetPositionAndRotation(back.Position+back.Rotation*Vector3.up*.98f,back.Rotation);
            var spin=RollingStock.WheelSpin(s,.525f);
            foreach(var axle in wheels)axle.localRotation=spin;
            float distance=Vector3.Distance(Body.position,eye);
            bool near=cab||distance<48;
            if(near!=interior.gameObject.activeSelf){
                interior.gameObject.SetActive(near);nodes["Labels"].gameObject.SetActive(near);
                foreach(var set in instruments)foreach(var t in set)t.gameObject.SetActive(near);
            }
            lamp.enabled=dome&&near;
            for(int i=0;i<2;i++){
                bool leading=(i==1)==r.Reverse;
                lights[i].sharedMaterial=leading&&head?lit:dark;lights[2+i].sharedMaterial=leading?dark:red;
                if(!near)continue;
                var a=instruments[i];float sign=i==0?1:-1;
                a[0].localRotation=Quaternion.Euler(0,68*r.Power,0);
                a[1].localRotation=Quaternion.Euler(0,-65*r.Brake,0);
                a[2].localRotation=Quaternion.Euler(0,-55*r.Aux38,0);
                void Needle(int idx,float value){a[idx].localRotation=Quaternion.AngleAxis(sign*(120-240*Mathf.Clamp01(value)+RideMotion48.Dial76(r,idx)),Vector3.forward);}
                Needle(3,r.Air);Needle(4,r.BrakeCylinder);Needle(5,r.AuxCylinder38);
                a[6].localRotation=Quaternion.AngleAxis(-sign*235*r.Kmh/100,Vector3.forward);
            }
            if(live){
                rpm=Mathf.MoveTowards(rpm,r.EngineRunning?1+1.25f*r.EffectiveTraction:0,Time.deltaTime*1.6f);
                fan=Mathf.Repeat(fan+rpm*340*Time.deltaTime,360);nodes["RadiatorFan"].localRotation=Quaternion.Euler(0,fan,0);
            }
            if(live&&sound&&rpm>.01f){
                motor.volume=Mathf.Min(1,rpm)*(cab?.27f:.49f)*Mathf.Clamp01(1-distance/165f);
                motor.pitch=.7f+.4f*rpm;if(!motor.isPlaying)motor.Play();
            }else if(motor.isPlaying)motor.Stop();
        }
    }
}
