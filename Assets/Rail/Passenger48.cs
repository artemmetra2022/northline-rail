using System;
using UnityEngine;
using UnityEngine.UI;

namespace RailSim
{
    internal sealed class Passenger48
    {
        internal CoachPath48 Path {get;private set;}
        internal bool Active=>Path!=null;
        internal bool WasAuto {get;private set;}
        internal Vector2 Stick;
        internal float Fade=>transition<=0?0:Mathf.Clamp01(1.25f-Mathf.Abs(transition-.18f)*7);
        readonly RailCamera39 mouse=new RailCamera39();
        float yaw,pitch,bob,transition;
        bool stairs,wait;
        int frame=-1;
        internal void Start(bool auto,bool twoLevels,int count,int[] slots=null,bool continuous=false){
            Path=new CoachPath48(twoLevels,count,slots,continuous);
            WasAuto=auto;Stick=Vector2.zero;mouse.Reset();
            yaw=180;pitch=6;transition=bob=0;frame=Time.frameCount;
        }
        internal void End(){
            if(!Active)return;
            Path=null;Stick=Vector2.zero;wait=true;
        }
        internal bool Ready(){
            if(wait)wait=Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.D);
            return !wait;
        }
        internal void Look(Vector2 delta){
            yaw=Mathf.DeltaAngle(0,yaw-ViewSettings39.X(delta.x)*.16f);
            pitch=Mathf.Clamp(pitch+ViewSettings39.Y(delta.y)*.15f,-79,81);
        }
        internal void Transfer(bool up){
            if(!Active||Path.Continuous||transition>0||!Path.AtDoor||(up?!Path.Double:Path.Adjacent<0))return;
            stairs=up;transition=.36f;
        }
        static float Axis(KeyCode a,KeyCode b)=>(Input.GetKey(a)?1:0)-(Input.GetKey(b)?1:0);
        internal void Step(bool live){
            if(!live||frame==Time.frameCount)return;
            frame=Time.frameCount;
            float dt=Mathf.Min(.06f,Time.deltaTime);
            if(Input.GetKeyDown(KeyCode.E))Transfer(false);
            if(Input.GetKeyDown(KeyCode.F))Transfer(true);
            if(transition>0){
                float old=transition;
                transition=Mathf.Max(0,transition-dt);
                if(old>.18f&&transition<=.18f&&Path.Transfer(stairs)){
                    yaw=Path.Z>0?180:0;pitch=5;bob=0;
                }
                return;
            }
            mouse.MouseLook(ref yaw,ref pitch);
            var input=Vector2.ClampMagnitude(Stick+new Vector2(Axis(KeyCode.D,KeyCode.A),Axis(KeyCode.W,KeyCode.S)),1);
            float a=yaw*Mathf.Deg2Rad,c=Mathf.Cos(a),s=Mathf.Sin(a);
            float stride=(Input.GetKey(KeyCode.LeftShift)?2.4f:1.55f)*dt;
            var before=new Vector2(Path.X,Path.Z);
            Path.Move((input.x*c+input.y*s)*stride,(input.y*c-input.x*s)*stride);
            bob+=(Path.Continuous?input.magnitude*stride:Vector2.Distance(before,new Vector2(Path.X,Path.Z)))*7.7f;
        }
        internal void Place(Camera eye,Transform coach,Transform adjacent=null){
            eye.fieldOfView=71;eye.nearClipPlane=.032f;
            var local=new Vector3(Path.Lateral,Path.Eye+.013f*Mathf.Sin(bob),Path.Z);
            Vector3 position=coach.TransformPoint(local);
            Quaternion heading=coach.rotation;
            if(Path.Continuous&&adjacent){
                float extent=Path.Half;
                int dir=Path.Z>0?1:-1;
                float mix=.5f*Mathf.SmoothStep(0,1,1-(extent-Mathf.Abs(Path.Z))/.95f);
                int next=Path.Car-dir;
                float other=next==0||next==Path.Count-1?11.05f:11.029375f;
                local.z-=dir*(extent+other);
                position=Vector3.Lerp(position,adjacent.TransformPoint(local),mix);
                heading=Quaternion.Slerp(heading,adjacent.rotation,mix);
            }
            eye.transform.SetPositionAndRotation(position,heading*Quaternion.Euler(pitch,yaw,0));
        }
    }

    public abstract partial class DriveCanvas
    {
        Text car48,door48,ride48;
        GameObject floor48;
        Image shade48;
        float refresh48;
        int hudCar48,hudCount48,hudSpeed48,hudLevel48,hudDoor48;
        string hudStation48;
        Text floorLabel48;
        internal void PassengerHud48(RectTransform page,Passenger48 passenger,Action leave,Action pause){
            passenger.Stick=Vector2.zero;refresh48=0;
            var info=Box(page,22,18,455,90,Panel).rectTransform;
            car48=Label(info,"",18,6,425,36,22,Sea,true);
            ride48=Label(info,"",18,44,425,34,18,Frost);
            Key(page,"В кабину",Width-352,18,182,76,leave,Slate,Frost,21);
            Key(page,"Пауза",Width-158,18,138,76,pause,Panel,Frost,20);
            var pad=Box(page,34,Height-240,208,208,Panel).rectTransform;
            Box(pad,24,103,160,2,Slate,ShapeType.Plain);
            Box(pad,103,24,2,160,Slate,ShapeType.Plain);
            var stick=Box(pad,70,70,68,68,Sea,ShapeType.Circle).rectTransform;
            Continuous(pad,p=>{
                var v=Vector2.ClampMagnitude(new Vector2(p.x-104,104-p.y)/70,1);
                passenger.Stick=v.magnitude<.10f?Vector2.zero:v;
                stick.anchoredPosition=new Vector2(70,-70)+70*v;
            },()=>{passenger.Stick=Vector2.zero;stick.anchoredPosition=new Vector2(70,-70);});
            door48=Key(page,"",Width-310,Height-112,286,80,()=>passenger.Transfer(false),Sea,Ink,22);
            floor48=Key(page,"",Width-310,Height-206,286,80,()=>passenger.Transfer(true),Slate,Frost,21).transform.parent.gameObject;
            Label(page,passenger.Path.Continuous?"Идите по проходу в соседний вагон":Application.isMobilePlatform?"Переходы у дверей в конце прохода":"WASD · Ходьба     E · Переход     F · Этаж",
                248,Height-75,Width-565,45,17,Frost,true,Center);
            shade48=Box(page,-100,-100,Width+200,Height+200,Color.black,ShapeType.Plain);
            shade48.gameObject.SetActive(false);
            floorLabel48=floor48.GetComponentInChildren<Text>(true);
            hudCar48=hudDoor48=-1;hudStation48=null;
            PassengerValues48(passenger,0,"");
            refresh48=0;
        }
        internal void PassengerValues48(Passenger48 passenger,float speed,string station){
            if(!shade48||!passenger.Active)return;
            float fade=passenger.Fade;
            if(shade48.gameObject.activeSelf!=(fade>0))shade48.gameObject.SetActive(fade>0);
            if(fade>0)shade48.color=new Color(.02f,.04f,.05f,fade);
            if(Time.unscaledTime<refresh48)return;
            refresh48=Time.unscaledTime+.09f;
            var p=passenger.Path;
            int kmh=Mathf.RoundToInt(speed),level=p.Double?(p.Upper?2:1):0;
            if(hudCar48!=p.Car || hudCount48!=p.Count || hudSpeed48!=kmh || hudLevel48!=level){
                hudCar48=p.Car;hudCount48=p.Count;hudSpeed48=kmh;hudLevel48=level;
                car48.text=$"Вагон {p.Car+1} из {p.Count}"+(p.Double?(p.Upper?"    ·    2 этаж":"    ·    1 этаж"):"")+"    ·    "+kmh+" км/ч";
                floorLabel48.text=p.Upper?"Вниз на 1 этаж":"Наверх на 2 этаж";
            }
            if(hudStation48!=station){hudStation48=station;ride48.text="Автоведение   ·   "+station;}
            int adjacent=p.Continuous?-1:p.Adjacent;
            if(hudDoor48!=adjacent || door48.transform.parent.gameObject.activeSelf!=(adjacent>=0)){
                hudDoor48=adjacent;
                door48.transform.parent.gameObject.SetActive(adjacent>=0);
                if(adjacent>=0)door48.text="В вагон № "+(adjacent+1);
            }
            if(floor48.activeSelf!=(p.Double&&p.AtDoor))floor48.SetActive(p.Double&&p.AtDoor);
        }
    }
}
