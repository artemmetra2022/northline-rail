using UnityEngine;
using UnityEngine.Rendering;

namespace RailSim {
    // Shared mesh reader and two-section camera interface, separate geometry and controls.
    internal sealed partial class Vl10Rig58 {
        internal const string Credit62="Автор модели 2ЭС5К-165 — Ilyon\nКабина — AlexTM, theSEWEGI  ·  Тележки и ТП — SLAVA\nТяга — ILIOS  ·  Сигналы — Horn 2es4_5_ep1_2";
        internal static bool ErmakReady=>Resources.Load<TextAsset>("Ermak/stock")&&Resources.Load<Shader>(Path+"Finish");
        string StockPath62=>run.Ermak?"Ermak/":Path;
        static readonly int[] keys62={27,26,25,28,64,65,34,59,60,0,69,41,36,39,62,57,157};
        Mesh previewMesh69;
        Material[] previewPaint69;
        // Cab shell, two seats, rear bulkhead, console and instrument faces.
        static bool PreviewSurface69(int t)=>t==14||t==16||t==22||t==23||t==48||t==60||t==67||t==68;
        void BuildPreview69(Part source,System.Collections.Generic.List<int> slots){
            var v=source.mesh.vertices;var n=source.mesh.normals;var uv=source.mesh.uv;
            var map=new System.Collections.Generic.Dictionary<int,int>();
            var positions=new System.Collections.Generic.List<Vector3>();
            var normals=new System.Collections.Generic.List<Vector3>();
            var coords=new System.Collections.Generic.List<Vector2>();
            var indices=new int[slots.Count][];
            previewPaint69=new Material[slots.Count];
            for(int i=0;i<slots.Count;i++){
                previewPaint69[i]=source.slots[slots[i]];
                var tri=indices[i]=source.mesh.GetTriangles(slots[i]);
                for(int j=0;j<tri.Length;j++){
                    int src=tri[j];
                    if(!map.TryGetValue(src,out int dst)){
                        map.Add(src,dst=positions.Count);
                        positions.Add(v[src]);normals.Add(n[src]);coords.Add(uv[src]);
                    }
                    tri[j]=dst;
                }
            }
            previewMesh69=new Mesh{name="2ЭС5К • интерьер снаружи"};meshes.Add(previewMesh69);
            previewMesh69.SetVertices(positions);previewMesh69.SetNormals(normals);previewMesh69.SetUVs(0,coords);
            previewMesh69.subMeshCount=slots.Count;
            for(int i=0;i<slots.Count;i++)previewMesh69.SetTriangles(indices[i],i,false);
            previewMesh69.RecalculateBounds();previewMesh69.UploadMeshData(true);
        }
        void Instruments69(Unit u,Font font){
            // Texture 22 on part 24 is the original KLUB face. Its Y/Z slope is 40.1 degrees.
            var face=Child(u.cab,"КЛУБ-У");
            face.localPosition=new Vector3(.7136f,2.879f,7.948f);
            face.localRotation=Quaternion.Euler(40.1f,0,0);
            TextMesh Digits(string name,float x,float y,float size,Color color){
                var node=Child(face,name);node.localPosition=new Vector3(x,y,-.002f);
                var label=node.gameObject.AddComponent<TextMesh>();
                label.font=font;label.fontSize=48;label.characterSize=size*10f/48;
                label.anchor=TextAnchor.MiddleCenter;label.alignment=TextAlignment.Center;label.color=color;
                var r=node.GetComponent<MeshRenderer>();r.sharedMaterial=font.material;
                r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
                return label;
            }
            u.klubSpeed=Digits("Фактическая скорость",-.015f,.018f,.018f,new Color(.44f,1,.65f));
            u.klubRange=Digits("До цели",.058f,.024f,.0085f,new Color(.49f,1,1));
            u.klubLimit=Digits("Ограничение",.058f,.004f,.009f,new Color(1,.82f,.24f));
        }
        void ReadKlub69(Unit u){
            if(Time.unscaledTime<u.refresh69)return;
            u.refresh69=Time.unscaledTime+.1f;
            int speed=Mathf.RoundToInt(run.SpeedKmh),limit=Mathf.FloorToInt(run.MaxKmh);
            int metres=Mathf.RoundToInt(Mathf.Abs(run.DistanceToTarget));
            if(speed!=u.actual69||limit!=u.limit69){
                u.actual69=speed;u.klubSpeed.text=speed.ToString("000");
                u.klubSpeed.color=speed>limit?new Color(1,.34f,.16f):new Color(.44f,1,.65f);
            }
            if(metres!=u.range69){u.range69=metres;u.klubRange.text=metres+" м";}
            if(limit!=u.limit69){u.limit69=limit;u.klubLimit.text=limit+" км/ч";}
        }
        Mesh lever215;
        // The original moving handle and the bolted valve body share one
        // part. Its origin is the centre of the spindle, not a tilt hinge.
        // Select the disconnected grip once, before the stock mesh upload.
        static bool Grip215(Vector3 p)=>p.z>.030f&&p.y>.004f&&p.y<.032f;
        void Separate215(Mesh body){
            var v=body.vertices;
            var tri=body.GetTriangles(0);
            var fixedPart=new System.Collections.Generic.List<int>(tri.Length);
            var movingPart=new System.Collections.Generic.List<int>(312);
            for(int i=0;i<tri.Length;i+=3){
                bool grip=Grip215(v[tri[i]]);
                if(grip!=Grip215(v[tri[i+1]])||grip!=Grip215(v[tri[i+2]]))return;
                var dst=grip?movingPart:fixedPart;
                dst.Add(tri[i]);dst.Add(tri[i+1]);dst.Add(tri[i+2]);
            }
            if(movingPart.Count!=312||fixedPart.Count!=1194)return;
            lever215=Object.Instantiate(body);meshes.Add(lever215);
            lever215.name="215 • рукоятка";
            lever215.SetTriangles(movingPart,0,true);
            lever215.UploadMeshData(true);
            body.SetTriangles(fixedPart,0,true);
        }
        // Keep the entire stroke tappable even when the grip points away
        // from the seat. The original tap on the housing still works.
        internal Vector3 GripEnd215(bool rear){
            var u=sections[rear?1:0];
            return (u.lever215?u.lever215:u.part[25]).TransformPoint(new Vector3(.001f,.0175f,.129f));
        }
        void Build62(Transform parent,Unit u,bool rear){
            u.body=Child(parent,rear?"2ЭС5К-165 Б":"2ЭС5К-165 А");
            u.cab=Child(u.body,"ЭП1М-717 • AlexTM / theSEWEGI");
            SideVent72.Install(u.cab,1.475f,2.88f,3.49f,6.89f,7.32f,.45f,0,.27f,.045f);
            Extinguisher39.Put(u.cab,new Vector3(-1.12f,1.89f,6.35f),Quaternion.Euler(0,68,0),.64f);
            foreach(var pair in kit){
                int id=pair.Key;
                if((id==1||id==195)&&rear||(id==194||id==196)&&!rear)continue;
                bool cab=id>=24&&id<=192;
                var part=pair.Value;
                var t=u.part[id]=Child(cab?u.cab:u.body,"Ермак "+id);
                t.localPosition=part.position;
                t.gameObject.AddComponent<MeshFilter>().sharedMesh=part.mesh;
                var renderer=t.gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterials=part.slots;
                if(cab||id>=195){renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;}
            }
            if(lever215){
                var lever=u.lever215=Child(u.part[25],lever215.name);
                lever.gameObject.AddComponent<MeshFilter>().sharedMesh=lever215;
                var hand=lever.gameObject.AddComponent<MeshRenderer>();
                hand.sharedMaterial=kit[25].slots[0];
                hand.shadowCastingMode=ShadowCastingMode.Off;hand.receiveShadows=false;
            }
            foreach(int id in new[]{12,16}){
                for(int j=1;j<=2;j++)u.part[id-j].SetParent(u.part[id],true);
            }
            u.preview69=Child(u.body,"Интерьер через окна");
            u.preview69.localPosition=kit[24].position;
            u.preview69.gameObject.AddComponent<MeshFilter>().sharedMesh=previewMesh69;
            var outside=u.preview69.gameObject.AddComponent<MeshRenderer>();
            outside.sharedMaterials=previewPaint69;outside.shadowCastingMode=ShadowCastingMode.Off;
            outside.receiveShadows=false;
            u.pane=new WetPane39(u.cab,1.207f,2.85f,8.337f,1.164f,.946f,ermak:true);
            var screen=Child(u.cab,"МСУД • скорость и тормоза");
            screen.localPosition=new Vector3(.984f,2.89f,7.913f);
            screen.localRotation=Quaternion.Euler(40,0,0);
            var text=u.readout62=screen.gameObject.AddComponent<TextMesh>();
            text.font=Resources.Load<Font>("Russo");text.fontSize=44;text.characterSize=.0054f;
            Instruments69(u,text.font);
            text.alignment=TextAlignment.Center;text.anchor=TextAnchor.MiddleCenter;
            text.color=new Color(.55f,1,.95f);
            var face=screen.GetComponent<MeshRenderer>();face.sharedMaterial=text.font.material;
            face.shadowCastingMode=ShadowCastingMode.Off;face.receiveShadows=false;
        }
        void Present62(Unit u,System.Func<float,TrackPose> track,float s,Vector3 eye,bool inside,bool back,bool rear,
            bool lights,bool dome,bool wipers,float dt,float rain,bool snow,float travel){
            float sign=back?-1:1,centre=s+sign*8.67f;
            var p=u.part;
            Pose(u.body,track,centre,4.26f,back);
            Show(p[back?194:1],!inside);Show(p[back?196:195],!inside);
            Show(u.cab,inside);
            float radius=u.preview69.gameObject.activeSelf?68:58;
            Show(u.preview69,!inside&&(eye-u.body.TransformPoint(new Vector3(0,3,7))).sqrMagnitude<radius*radius);
            Glow(p[back?196:195],lights&&back==run.RearDuty38?2.3f:0,false);
            for(int j=0;j<2;j++){
                int k=j==0?12:16;
                Pose(p[k],track,centre+sign*(j==0?4.26f:-4.26f),1.457f,back);
                if(!inside&&(eye-p[k].position).sqrMagnitude<10000){
                    var spin=Quaternion.AngleAxis(sign*s*Mathf.Rad2Deg/.625f,Vector3.right);
                    p[k-1].localRotation=p[k-2].localRotation=spin;
                }
            }
            var h=run.Vl10Contact(back,s,travel);
            u.live=h.InContact&&(back?run.PantographBCommand:run.PantographACommand);
            float top=h.WirePresent?h.Y:6.089f;
            float lift=Mathf.Lerp(5.062f,top,travel)-5.062f;
            float f=lift/1.196f;
            p[18].localRotation=Quaternion.Euler(-30*f,0,0);
            p[20].localRotation=Quaternion.Euler(14*f,0,0);
            p[20].localPosition=kit[20].position+new Vector3(0,.786f*f,-.267f*f);
            p[19].localPosition=kit[19].position+new Vector3(0,lift,-.199f*travel);
            u.contact=u.body.TransformPoint(new Vector3(sign*h.X,top,4.22f));
            if(!inside)return;
            ReadKlub69(u);
            u.pane.Advance(dt,rain,snow,wipers);
            if(lit!=dome){
                lit=dome;
                foreach(var e in materials)if(e.Key>=1000&&e.Value.HasProperty("_Lamp"))e.Value.SetFloat("_Lamp",dome?.45f:0);
            }
            // Fallback for an unknown stock revision: yaw, never tilt.
            var grip=u.lever215?u.lever215:p[25];
            // Released: original +Z. Fully applied: toward driver, not the window.
            grip.localRotation=Quaternion.Euler(0,-122*run.Aux38,0);
            p[26].localRotation=Quaternion.Euler(0,24-19*run.EdStep,0);
            p[27].localRotation=Quaternion.Euler(-20+56*run.Power,0,0);
            p[28].localRotation=Quaternion.Euler(28*VlDirection38.Local(rear,run.Direction),0,0);
            int switches=(run.PantographACommand?1:0)|(run.PantographBCommand?2:0)|
                (lights?4:0)|(dome?8:0)|(run.EdBreaker?16:0)|(run.EdCompressor?32:0)|
                (run.Emergency?64:0)|(rear?128:0);
            if(switches!=u.switches67){
                u.switches67=switches;
                p[64].localRotation=Quaternion.Euler((rear?run.PantographBCommand:run.PantographACommand)?-27:27,0,0);
                p[65].localRotation=Quaternion.Euler((rear?run.PantographACommand:run.PantographBCommand)?-27:27,0,0);
                p[59].localRotation=Quaternion.Euler(lights?-24:24,0,0);
                p[60].localRotation=Quaternion.Euler(dome?-24:24,0,0);
                p[62].localRotation=Quaternion.Euler(run.EdBreaker?-27:27,0,0);
                p[57].localRotation=Quaternion.Euler(run.EdCompressor?-27:27,0,0);
                p[69].localRotation=Quaternion.Euler(0,0,run.Emergency?52:0);
            }
            float cyl=Mathf.Max(run.BrakeCylinder,run.AuxCylinder38);
            p[49].localRotation=Quaternion.Euler(0,0,110-245*run.Air);
            p[50].localRotation=Quaternion.Euler(0,0,110-245*cyl);
            p[51].localRotation=Quaternion.AngleAxis(115-245*(1-run.Brake)+RideMotion48.Dial76(run,1),new Vector3(0,-.55f,.83f));
            p[52].localRotation=Quaternion.AngleAxis(115-245*(1-run.BrakeCylinder)+RideMotion48.Dial76(run,2),new Vector3(0,-.55f,.83f));
            bool power=run.EdBreaker&&(run.ContactA||run.ContactB);
            var axis=new Vector3(0,-.65f,.76f);
            p[153].localRotation=Quaternion.AngleAxis(-78*run.WheelPower78,axis);
            p[154].localRotation=Quaternion.AngleAxis(power?-65:0,axis);
            p[155].localRotation=Quaternion.AngleAxis(-66*cyl,axis);
            p[156].localRotation=Quaternion.AngleAxis(-59*run.Air,axis);
            Glow(p[147],power&&!run.Emergency?1.1f:0,false);
            Glow(p[149],run.Emergency?1.1f:0,true);
            int speed=Mathf.RoundToInt(run.Kmh),notch=Mathf.RoundToInt(run.Power*12);
            int key=speed*1000+notch*10+run.EdStep;
            int tm=Mathf.RoundToInt((1-run.Brake)*50),tc=Mathf.RoundToInt(cyl*40),energy=Mathf.RoundToInt(run.EnergyKwh);
            if(run.Screen62==1)key=1000000+tm*100+tc;
            if(run.Screen62==2)key=2000000+energy*1000+Mathf.RoundToInt(run.Peak62);
            if(key!=u.display62){
                u.display62=key;
                u.readout62.text=run.Screen62==1?"ТМ "+(tm*.1f).ToString("0.0")+"\nТЦ "+(tc*.1f).ToString("0.0"):
                    run.Screen62==2?energy+" кВт·ч\nПик "+Mathf.RoundToInt(run.Peak62):speed+" км/ч\nКМ "+notch+"  ТМ "+run.EdLabel;
            }
        }
    }
}
