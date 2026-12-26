using UnityEngine;
using UnityEngine.UI;
namespace RailSim
{
    public sealed partial class DriverUI
    {
        bool dispatchPanel,returnDriving;Text dispatchText;
        void MeetCard(RectTransform root,float top)
        {
            bool selected=choice==JourneyId.Meet707;
            var card=Box(root,Width-462,top+157,424,219,Panel).rectTransform;
            Box(card,0,13,4,190,selected?Amber:Sea,ShapeType.Plain);
            Label(card,"ДИСПЕТЧЕРСКИЙ РЕЙС  /  5,4 КМ",21,13,384,28,16,Sea,true);
            Label(card,"Встречный на разъезде",21,49,384,47,26,Frost,true);
            Label(card,"Пропустите №706 на боковой путь.",21,100,384,31,19,Muted);
            Key(card,"№707 разъезд",21,146,382,52,()=>{choice=JourneyId.Meet707;Rebuild();},
                selected?Amber:Slate,selected?Ink:Frost,21);
        }
        public void OpenDispatch()
        {
            if(!Run.Meeting)return;
            returnDriving=game.Page==ScreenMode.Running;dispatchPanel=true;
            if(returnDriving)game.TogglePause();else Rebuild();
        }
        public bool TryCloseDispatch()
        {
            if(!dispatchPanel)return false;dispatchPanel=false;bool resume=returnDriving;returnDriving=false;
            if(resume && game.Page==ScreenMode.Paused)game.TogglePause();else Rebuild();return true;
        }
        static float RouteX(float s)=>32+496*Mathf.Clamp01((s-3200)/1360);
        void DispatchBoard(RectTransform root)
        {
            var p=Modal(root,621);Label(p,"Диспетчер разъезда",10,17,540,53,35,Frost,true,Center);
            Label(p,"БЕРЕГОВОЙ  /  3,31–4,45 КМ",20,77,520,29,17,Sea,true,Center);
            var q=Run.Traffic;
            Box(p,32,175,496,4,Muted,ShapeType.Plain);
            float lo=RouteX(MeetPlan.LowParallel),hi=RouteX(MeetPlan.HighParallel);
            Box(p,lo,140,hi-lo,4,Sea,ShapeType.Plain);
            for(int i=0;i<18;i++)
            {
                float v=(i+.5f)/18f;
                foreach(float s in new[]{Mathf.Lerp(MeetPlan.LowJoin,MeetPlan.LowParallel,v),Mathf.Lerp(MeetPlan.HighParallel,MeetPlan.HighJoin,v)})
                    Box(p,RouteX(s),175-35*MeetPlan.Offset(s)/MeetPlan.Spacing,4,4,Sea,ShapeType.Plain);
            }
            float x=RouteX(Run.Position);Box(p,x-7,169,14,14,Amber,ShapeType.Circle);
            if(!q.Exited){float ai=Run.OppCentre;Box(p,RouteX(ai)-7,168-35*MeetPlan.Offset(ai)/MeetPlan.Spacing,14,14,Sea,ShapeType.Circle);}
            Label(p,"● №707 — ваш поезд",26,195,245,30,17,Amber,true);
            Label(p,"● №706 — встречный",280,195,250,30,17,Sea,true,Right);
            Label(p,Run.DispatchText,16,242,528,40,22,Frost,true,Center);
            void Readout(int y,string k,string v){Label(p,k,28,y,227,39,19,Muted);Label(p,v,249,y,281,39,20,Frost,true,Right);}
            Readout(302,"Ваше положение",$"{Run.Position/1000f:0.00} км  ·  {Run.Kmh:0} км/ч");
            Readout(347,"Встречный №706",q.Exited?"Вне линии":$"{Run.OppCentre/1000f:0.00} км  ·  {q.Speed*3.6f:0} км/ч");
            Readout(392,"Входной 4,02 км",!Run.LakeServed?"Впереди":Run.Red?"Красный":"Маршрут открыт");
            Readout(437,"Маршрут №706",q.Exited?"Освобождён":q.WestProved?"Выход разрешён":q.WestGranted?"Перевод стрелки":"Выход закрыт");
            Label(p,$"№706 с Мыса +{Clock(MeetPlan.Depart)}  ·  ваш финиш +{Clock(MeetPlan.ArrivalDue)}",12,491,536,32,18,Muted,false,Center);
            Key(p,returnDriving?"К управлению":"Назад",52,548,456,54,()=>TryCloseDispatch(),Amber,Ink,22);
        }
    }
}
