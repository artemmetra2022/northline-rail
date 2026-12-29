using System;
using UnityEngine;
using UnityEngine.UI;

namespace RailSim
{
    internal sealed class Walk44
    {
        internal FootPath44 Path;
        internal bool Active=>Path!=null;
        internal Vector2 Stick;
        internal bool Fast;
        float heading,tilt,bob,height;
        readonly RailCamera39 mouse=new RailCamera39();
        internal void Start(FootPath44 path,bool rear){
            Path=path;Stick=Vector2.zero;Fast=false;mouse.Reset();
            heading=rear?-140:-40;tilt=6;bob=0;height=path.Surface;
        }
        bool waitKeys;
        internal bool KeysReady(){
            if(waitKeys)waitKeys=Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.D);
            return !waitKeys;
        }
        internal void End(){waitKeys=Active;Path=null;Stick=Vector2.zero;Fast=false;}
        internal void Pan(Vector2 d){
            heading=Mathf.DeltaAngle(0,heading-ViewSettings39.X(d.x)*.16f);
            tilt=Mathf.Clamp(tilt+ViewSettings39.Y(d.y)*.16f,-82,82);
        }
        static float Axis(KeyCode positive,KeyCode negative)=>(Input.GetKey(positive)?1:0)-(Input.GetKey(negative)?1:0);
        internal void Place(Camera eye,RailRoute route,bool live){
            if(live){
                mouse.MouseLook(ref heading,ref tilt);
                var input=Vector2.ClampMagnitude(ViewSettings39.Axes(Stick)+new Vector2(Axis(KeyCode.D,KeyCode.A),Axis(KeyCode.W,KeyCode.S)),1);
                float dt=Mathf.Min(.08f,Time.deltaTime);
                float stride=dt*(Fast||Input.GetKey(KeyCode.LeftShift)?4.5f:1.75f);
                float a=heading*Mathf.Deg2Rad,c=Mathf.Cos(a),s=Mathf.Sin(a);
                float before=Path.S,side=Path.X;
                Path.Move((input.y*c-input.x*s)*stride,(input.y*s+input.x*c)*stride);
                float moved=Vector2.Distance(new Vector2(before,side),new Vector2(Path.S,Path.X));
                bob+=moved*7.5f;
                height=Mathf.MoveTowards(height,Path.Surface,dt*4.5f);
            }
            var frame=route.At(Path.S);
            var position=frame.Position+frame.Rotation*Vector3.right*Path.X+Vector3.up*(height+1.68f+.018f*Mathf.Sin(bob));
            eye.fieldOfView=69;eye.nearClipPlane=.045f;
            eye.transform.SetPositionAndRotation(position,frame.Rotation*Quaternion.Euler(tilt,heading,0));
        }
    }
    public abstract partial class DriveCanvas
    {
        Text walkInfo,boardText;
        int walkDistance=-1;
        internal void WalkKey(RectTransform p,bool stopped,Walk44 walk,Action toggle){
            if(stopped||walk.Active)Key(p,walk.Active?"В кабину":"Выйти из кабины",244,9,295,60,toggle,Slate,Sea,20);
            else Label(p,"Выход после остановки",244,10,295,58,18,Muted,false,Center);
        }
        internal void WalkHud(RectTransform page,Walk44 walk,Action board,Action pause){
            walk.Stick=Vector2.zero;walkDistance=-1;
            var panel=Box(page,20,18,380,78,Panel).rectTransform;
            Label(panel,"ПЕШКОМ",16,6,340,26,17,Sea,true);
            walkInfo=Label(panel,"",16,32,350,37,19,Frost,true);
            Key(page,"Пауза",Width-158,18,138,76,pause,Panel,Frost,19);
            var pad=Box(page,34,Height-240,208,208,Panel,ShapeType.Circle).rectTransform;
            Box(pad,24,103,160,2,Slate,ShapeType.Plain);Box(pad,103,24,2,160,Slate,ShapeType.Plain);
            var knob=Box(pad,70,70,68,68,Sea,ShapeType.Circle).rectTransform;
            Continuous(pad,p=>{
                var v=Vector2.ClampMagnitude(new Vector2(p.x-104,104-p.y)/70,1);
                walk.Stick=v.magnitude<.10f?Vector2.zero:v;
                knob.anchoredPosition=new Vector2(70,-70)+70*walk.Stick;
            },()=>{walk.Stick=Vector2.zero;if(knob)knob.anchoredPosition=new Vector2(70,-70);});
            Text pace=null;pace=Key(page,walk.Fast?"Перейти на шаг":"Бежать",Width-276,Height-203,244,76,()=>{walk.Fast=!walk.Fast;pace.text=walk.Fast?"Перейти на шаг":"Бежать";},Slate,Frost,20);
            boardText=Key(page,"",Width-276,Height-115,244,84,board,Sea,Ink,21);
            Label(page,Application.isMobilePlatform?"Джойстик — ходьба    •    Свайп — обзор":"WASD — ходьба   •   Shift — бег   •   ПКМ — обзор   •   X — в кабину",252,Height-102,Width-538,58,17,Frost,true,Center);
            WalkValues(walk);
        }
        internal void WalkValues(Walk44 walk){
            if(!walkInfo||!walk.Active||!boardText)return;
            int distance=Mathf.CeilToInt(walk.Path.Distance);
            if(distance==walkDistance)return;
            walkDistance=distance;
            walkInfo.text="До кабины   "+distance+" м";
            boardText.text=walk.Path.CanBoard?"Войти в кабину":"Вернуться в кабину";
        }
    }
}
