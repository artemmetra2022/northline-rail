using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace RailSim {
    // Dimensions are in each cab's authored local frame. A reversed unit carries
    // that same frame through 180 degrees; no train/world direction hacks.
    internal sealed class SideVent72:MonoBehaviour {
        readonly Transform[] leaf=new Transform[2];
        readonly bool[] open=new bool[2];
        readonly List<Mesh> owned=new List<Mesh>();
        static Material seal,glass,seat;
        float centre,width,bottom,top,rear,front,travel;
        Vector2 clearance;
        float backStop;
        Transform[] strip,grip;
        internal float Rear=>rear;
        internal float Front=>front;
        bool Unsealed(int side)=>open[side]||leaf[side].localPosition.z!=0;
        internal int OpenMask=>(Unsealed(0)?1:0)|(Unsealed(1)?2:0);
        static void Finishes(){
            if(seal&&glass&&seat)return;
            seal=Art.Surface("Уплотнитель",new Color32(40,46,50,255),.15f,.32f);
            seat=Art.Surface("Обивка",new Color32(52,76,89,255),0,.21f);
            glass=Art.Surface("Сдвижное стекло",new Color(.36f,.48f,.50f,.11f),.01f,.46f);
            glass.SetFloat("_Surface",1);glass.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
            glass.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);glass.SetFloat("_ZWrite",0);
            glass.SetOverrideTag("RenderType","Transparent");glass.SetShaderPassEnabled("ShadowCaster",false);
            glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");glass.renderQueue=3001;
        }
        internal static SideVent72 Install(Transform frame,float x,float low,float high,
                                           float z0,float z1,float shift,float offset=0,
                                           float leftClearance=0,float rightClearance=0,float backStop=0){
            Finishes();
            var v=frame.gameObject.AddComponent<SideVent72>();
            v.enabled=false;v.centre=offset;v.width=x;v.bottom=low;v.top=high;
            // Reverse only the stroke, not the closed frame or its latch.
            v.rear=z0;v.front=z1;v.travel=-shift;
            v.clearance=new Vector2(leftClearance,rightClearance);
            // The VL85 partition starts at z=-.97. Only show the part of
            // the sheet still in front of the pocket; both ends stay rigid.
            v.backStop=backStop;
            if(backStop>0){v.strip=new Transform[2];v.grip=new Transform[2];}
            for(int i=0;i<2;i++){
                int side=i*2-1;
                var g=new CabGeometry(v.owned);
                var sliding=backStop>0?new CabGeometry(v.owned):g;
                var handle=backStop>0?new CabGeometry(v.owned):g;
                float u=offset+side*x,y=(low+high)*.5f,z=(z0+z1)*.5f;
                sliding.Plate(glass,new Vector3(u,y,z),new Vector3(.004f,high-low-.014f,z1-z0-.014f));
                foreach(float edge in new[]{low,high})
                    sliding.Plate(seal,new Vector3(u,edge,z),new Vector3(.019f,.023f,z1-z0));
                var jamb=new Vector3(.019f,high-low,.024f);
                handle.Plate(seal,new Vector3(u,y,z0),jamb);
                g.Plate(seal,new Vector3(u,y,z1),jamb);
                float latch=(shift<0?z1-.019f:z0+.019f);
                handle.Plate(seal,new Vector3(u-side*.047f,y,latch),new Vector3(.017f,.155f,.021f),.006f);
                foreach(float edge in new[]{y-.072f,y+.072f})
                    handle.Plate(seal,new Vector3(u-side*.023f,edge,latch),new Vector3(.048f,.015f,.021f));
                v.leaf[i]=g.Build(frame,i==0?"Левая форточка":"Правая форточка",Vector3.zero);
                if(backStop>0){
                    v.strip[i]=sliding.Build(v.leaf[i],"Стекло в пазу",Vector3.zero);
                    v.grip[i]=handle.Build(v.leaf[i],"Задняя кромка",Vector3.zero);
                }
            }
            return v;
        }
        internal void Fixed(params float[] edges){
            var g=new CabGeometry(owned);
            for(int i=0;i<edges.Length;i+=2){
                float z0=edges[i],z1=edges[i+1];
                for(int sign=-1;sign<=1;sign+=2){
                    float x=centre+(width+.019f)*sign;
                    g.Plate(glass,new Vector3(x,(bottom+top)*.5f,(z0+z1)*.5f),
                            new Vector3(.004f,top-bottom,z1-z0));
                    float split=z1<=rear?z1:z0;
                    g.Plate(seal,new Vector3(x,(bottom+top)*.5f,split),new Vector3(.019f,top-bottom,.018f));
                }
            }
            g.Build(transform,"Неподвижные стёкла",Vector3.zero).GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
        }
        internal void AssistantSeat(Vector3 basePoint){
            var g=new CabGeometry(owned);
            g.Plate(seal,new Vector3(0,.027f,0),new Vector3(.39f,.054f,.37f),.023f);
            g.Rod(seal,new Vector3(0,.05f,0),new Vector3(0,.51f,0),.071f);
            g.Plate(seat,new Vector3(0,.54f,0),new Vector3(.51f,.125f,.49f),.045f,.025f);
            g.Plate(seat,new Vector3(0,.948f,-.262f),new Vector3(.485f,.77f,.102f),.063f,.032f,Quaternion.Euler(-7,0,0));
            g.Plate(seat,new Vector3(0,1.411f,-.31f),new Vector3(.36f,.19f,.115f),.05f,.031f);
            foreach(float side in new[]{-.28f,.28f}){
                g.Rod(seal,new Vector3(side,.58f,-.20f),new Vector3(side,.75f,-.20f),.018f);
                g.Plate(seal,new Vector3(side,.76f,-.048f),new Vector3(.063f,.052f,.36f),.024f,.01f);
            }
            g.Build(transform,"Кресло помощника",basePoint);
        }
        internal static bool Hit(Transform frame,Ray ray,float offset,float w,float low,float high,float a,float b,out int side){
            var d=frame.InverseTransformDirection(ray.direction);
            var p=frame.InverseTransformPoint(ray.origin);
            side=d.x<0?0:1;
            if(Mathf.Abs(d.x)<.05f)return false;
            float t=(offset+(side*2-1)*w-p.x)/d.x;
            var hit=p+d*t;
            return t>0&&hit.y>=low&&hit.y<=high&&hit.z>=a-.035f&&hit.z<=b+.035f;
        }
        internal static bool Tap(Transform cab,Ray ray,out bool opened){
            opened=false;
            var v=cab?cab.GetComponentInChildren<SideVent72>():null;
            if(!v)return false;
            var leaf=v.leaf[v.transform.InverseTransformDirection(ray.direction).x<0?0:1].localPosition;
            float delta=v.backStop>0?Mathf.Max(-v.backStop,leaf.z):leaf.z;
            if(!Hit(v.transform,ray,v.centre,v.width-Mathf.Abs(leaf.x),v.bottom,v.top,v.rear+Mathf.Min(delta,0),v.front+Mathf.Max(delta,0),out int side))return false;
            opened=v.open[side]=!v.open[side];v.enabled=true;return true;
        }
        void Update(){
            bool moving=false;
            for(int i=0;i<2;i++){
                float to=open[i]?travel:0;
                float z=Mathf.MoveTowards(leaf[i].localPosition.z,to,.72f*Time.deltaTime);
                // Slide inside the rear jamb. The VL85 has a splayed reveal;
                // Ermak also has a projecting cupboard on the assistant side.
                float inset=i==0?clearance.x:clearance.y;
                float inward=inset*Mathf.Clamp01(Mathf.Abs(z)/Mathf.Max(.015f,inset*.55f));
                leaf[i].localPosition=new Vector3(i==0?inward:-inward,0,z);
                if(backStop>0){
                    float covered=Mathf.Max(0,-backStop-z);
                    float fraction=covered/(front-rear);
                    strip[i].localScale=new Vector3(1,1,1-fraction);
                    strip[i].localPosition=Vector3.forward*(front*fraction);
                    grip[i].localPosition=Vector3.forward*covered;
                }
                moving|=z!=to;
            }
            enabled=moving;
        }
        void OnDestroy(){foreach(var m in owned)if(m)Destroy(m);}
    }
}
