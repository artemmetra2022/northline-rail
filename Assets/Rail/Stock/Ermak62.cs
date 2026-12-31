using UnityEngine;
using UnityEngine.Rendering;

namespace RailSim {
    // Shared mesh reader and two-section camera interface, separate geometry and controls.
    internal sealed partial class Vl10Rig58 {
        internal const string Credit62="Автор модели 2ЭС5К-165 — Ilyon\nКабина — AlexTM, theSEWEGI  ·  Тележки и ТП — SLAVA\nТяга — ILIOS  ·  Сигналы — Horn 2es4_5_ep1_2";
        internal static bool ErmakReady=>Resources.Load<TextAsset>("Ermak/stock")&&Resources.Load<Shader>(Path+"Finish");
        string StockPath62=>run.Ermak?"Ermak/":Path;
        static readonly int[] keys62={27,26,25,28,64,65,34,59,60,0,69,41,36,39,62,57,157};
        void Build62(Transform parent,Unit u,bool rear){
            u.body=Child(parent,rear?"2ЭС5К-165 Б":"2ЭС5К-165 А");
            u.cab=Child(u.body,"ЭП1М-717 • AlexTM / theSEWEGI");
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
            foreach(int id in new[]{12,16}){
                for(int j=1;j<=2;j++)u.part[id-j].SetParent(u.part[id],true);
            }
            u.pane=new WetPane39(u.cab,1.207f,2.85f,8.337f,1.164f,.946f,ermak:true);
            var screen=Child(u.cab,"МСУД • скорость и тормоза");
            screen.localPosition=new Vector3(.984f,2.89f,7.913f);
            screen.localRotation=Quaternion.Euler(40,0,0);
            var text=u.readout62=screen.gameObject.AddComponent<TextMesh>();
            text.font=Resources.Load<Font>("Russo");text.fontSize=44;text.characterSize=.0054f;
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
            u.pane.Advance(dt,rain,snow,wipers);
            if(lit!=dome){
                lit=dome;
                foreach(var e in materials)if(e.Key>=1000&&e.Value.HasProperty("_Lamp"))e.Value.SetFloat("_Lamp",dome?.45f:0);
            }
            p[25].localRotation=Quaternion.Euler(58*run.Aux38,0,0);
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
            p[51].localRotation=Quaternion.AngleAxis(115-245*(1-run.Brake),new Vector3(0,-.55f,.83f));
            p[52].localRotation=Quaternion.AngleAxis(115-245*(1-run.BrakeCylinder),new Vector3(0,-.55f,.83f));
            bool power=run.EdBreaker&&(run.ContactA||run.ContactB);
            var axis=new Vector3(0,-.65f,.76f);
            p[153].localRotation=Quaternion.AngleAxis(-78*run.EffectiveTraction,axis);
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
