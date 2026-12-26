using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace RailSim
{
    public sealed partial class DriverUI
    {
        // Keep the original format strings and culture. A key is used only
        // inside a safely rounded display interval; ambiguous boundaries use
        // the exact float bits instead. Formatting still happens on a miss.
        static long DisplayKey(float value,int decimals=0)
        {
            double scaled=(double)value*(decimals==0?1:decimals==1?10:100);
            double abs=Math.Abs(scaled);
            int raw=BitConverter.SingleToInt32Bits(value);
            if(!(abs<=1000000))return (1L<<40)+(uint)raw;
            int whole=(int)abs;
            double fraction=abs-whole;
            // Include the sign of a displayed zero, and retain exact input
            // near a midpoint (including older Mono float-format precision).
            if(Math.Abs(fraction-.5)<Math.Max(.004,abs*1e-6))
                return (1L<<40)+(uint)raw;
            return ((long)(whole+(fraction>=.5?1:0))<<1)|(raw<0?1L:0L);
        }

        struct DisplayMemo
        {
            int code;
            long a,b,c;
            string cached;
            internal bool Hit(int kind,long x=0,long y=0,long z=0)
            {
                return cached!=null && code==kind && a==x && b==y && c==z;
            }
            internal string Store(string text,int kind,long x=0,long y=0,long z=0)
            {code=kind;a=x;b=y;c=z;cached=text;return text;}
            internal string Value=>cached;
        }
        DisplayMemo speedMemo,limitMemo,timerMemo,distanceMemo,timetableMemo,aspectMemo,powerMemo,brakeMemo,doorMemo,hintMemo;

        CultureInfo readoutCulture;
        void EnsureReadoutCulture()
        {
            var c=CultureInfo.CurrentCulture;
            if(ReferenceEquals(c,readoutCulture))return;
            readoutCulture=c;
            speedMemo=limitMemo=timerMemo=distanceMemo=timetableMemo=aspectMemo=powerMemo=brakeMemo=doorMemo=hintMemo=default;
        }

        static void SetText(Text label,string value)
        {if(label.text!=value)label.text=value;}
        static void Active(GameObject o,bool value)
        {if(o.activeSelf!=value)o.SetActive(value);}

        static string Number(ref DisplayMemo memo,float v,int kind=0)
        {
            long key=DisplayKey(v);
            if(memo.Hit(kind,key))return memo.Value;
            string text=kind==1?$"{v:0}%":v.ToString("0");
            return memo.Store(text,kind,key);
        }
        static string IntText(ref DisplayMemo memo,int v)
        {return memo.Hit(0,v)?memo.Value:memo.Store(v.ToString(),0,v);}
        string TimerLabel()
        {
            int secs=(int)Run.Elapsed;
            return timerMemo.Hit(0,secs)?timerMemo.Value:timerMemo.Store(Clock(Run.Elapsed),0,secs);
        }
        string DistanceLabel()
        {
            float v=Run.ToGoal;int kind=v>1000?1:0;float shown=kind==1?v/1000:v;
            long key=DisplayKey(shown,kind==1?2:0);
            if(distanceMemo.Hit(kind,key))return distanceMemo.Value;
            return distanceMemo.Store(kind==1?$"{shown:0.00} км":$"{shown:0} м",kind,key);
        }
        string TimetableLabel()
        {
            string service=Run.Meeting?"№707":Run.Coastal?"№705":"№703";
            int index=Run.Return39?(Run.Coastal&&!Run.LakeServed?1:!Run.MidServed?(Run.Coastal?2:1):(Run.Coastal?3:2)):!Run.MidServed?1:Run.Coastal&&Run.LakeServed?3:2;
            bool mid=Run.AtIntermediate;int kind=mid?1:0;
            long journeyGoal=((long)Run.Journey<<8)+(int)Run.Goal;
            int due=mid?Run.DepartDue:Run.GoalDue;
            if(timetableMemo.Hit(kind,journeyGoal,index,due))return timetableMemo.Value;
            return timetableMemo.Store(mid?$"{service}  ·  {Run.GoalName}  ·  отправление +{Clock(Run.DepartDue)}":
                $"{service}  ·  остановка {index}/{(Run.Coastal?3:2)}  ·  прибытие +{Clock(Run.GoalDue)}",kind,journeyGoal,index,due);
        }
        string AspectLabel(float range,int upcoming)
        {
            int kind;float v;int lim=upcoming;
            if(Run.Return39){
                // Lower chainage ahead. The eastbound 360m and release signs may already be behind.
                if(Run.HoldForSignal39(out float gap)){kind=2;v=gap;}
                else if(!Run.Reversing){kind=upcoming>0?0:1;v=range;}
                else{kind=upcoming>0?4:5;v=range;}
            }
            else if(Run.Reversing){kind=upcoming>0?0:1;v=range;}
            else if(Run.Red && Run.NextAspect==Aspect.Stop){kind=2;v=Run.SignalDistance;}
            else if(Run.Red && Run.NextAspect==Aspect.Caution){kind=3;v=Run.SignalDistance;}
            else if(Run.Position<360){kind=4;v=360-Run.Position;lim=100;}
            else if(Run.Local && Run.MidServed && Run.Position>=ServicePlan.Approach && Run.Position<ServicePlan.Release)
                {kind=4;v=ServicePlan.Release-Run.Position;lim=100;}
            else if(upcoming>0){kind=4;v=range;}
            else{kind=5;v=range;}
            long key=DisplayKey(v,kind==1||kind==5?1:0);
            if(aspectMemo.Hit(kind,key,lim))return aspectMemo.Value;
            string text=kind switch
            {
                0=>$"Назад   /   через {v:0} м: {lim} км/ч",
                1=>$"Назад   /   до остановки {v:0.0} м",
                2=>$"Красный   /   до сигнала {v:0} м",
                3=>$"Жёлтый   /   до красного {v:0} м",
                4=>$"Через {v:0} м    ·    {lim} км/ч",
                _=>$"Метка «ОП»    ·    {v:0.0} м"
            };
            return aspectMemo.Store(text,kind,key,lim);
        }
        string DoorLabel()
        {
            switch(Run.Doors)
            {
                case DoorPhase.Opening:return "Открываются…";
                case DoorPhase.Exchange:
                    int exchange=Mathf.CeilToInt(Run.ExchangeRemaining);
                    return doorMemo.Hit(0,exchange)?doorMemo.Value:doorMemo.Store($"Обслуживание: {exchange} с",0,exchange);
                case DoorPhase.AwaitClose:
                    if(Run.DispatchWait<=0)return "Закрыть двери";
                    int wait=Mathf.CeilToInt(Run.DispatchWait);
                    return doorMemo.Hit(1,wait)?doorMemo.Value:doorMemo.Store($"Отпр. через {wait} с",1,wait);
                case DoorPhase.Closing:return "Закрываются…";
                default:return "Открыть двери";
            }
        }

        string practiceRaw31,practiceWrapped31;
        string HintLabel()
        {
            string linePower=game.CollectorHint35;if(linePower.Length!=0&&!Run.Emergency)return linePower;
            string feedback=game.DeskNotice33;
            if(feedback.Length!=0)return feedback; // existing advisory panel, no additional touch blocker
            if(game.PracticeMode!=PracticeMode31.None){
                string raw=game.PracticeHint31;if(practiceRaw31!=raw){practiceRaw31=raw;practiceWrapped31=PracticeWrap31(raw,45);}
                return practiceWrapped31;
            }
            // Only the allocating branches of the existing Hint() are cached.
            // Static messages and the notice retain their original ordering.
            if(Run.State==RunState.Boarding)
            {
                if(Run.Doors==DoorPhase.Exchange && Run.AtIntermediate && Run.ServiceStop!=PlatformStop.Sosnovaya)
                {
                    int goal=(int)Run.Goal;
                    return hintMemo.Hit(0,goal)?hintMemo.Value:hintMemo.Store(Hint(),0,goal);
                }
                if(Run.Doors==DoorPhase.AwaitClose && Run.DispatchWait>0)
                {
                    int seconds=Mathf.CeilToInt(Run.DispatchWait);
                    return hintMemo.Hit(1,seconds)?hintMemo.Value:hintMemo.Store(Hint(),1,seconds);
                }
                return Hint();
            }
            if(Run.CanServeGoal || Run.Emergency)return Hint();
            if(Run.Meeting && Run.Red && Run.Stopped && Line.InWaitWindow(Run.SignalDistance))
            {
                if(Run.Traffic.EastClear)return Hint();
                long key=DisplayKey(Mathf.Max(0,Run.OppTail-MeetPlan.HighClear));
                return hintMemo.Hit(2,key)?hintMemo.Value:hintMemo.Store(Hint(),2,key);
            }
            if(Run.WestGuard&&Run.Reversing&&Run.Position-MeetPlan.PlayerTail<MeetPlan.LowClear+120)return Hint();
            if(Run.WaitingForSignal)
            {
                int seconds=Mathf.CeilToInt(Run.WaitRemaining);
                return hintMemo.Hit(3,seconds)?hintMemo.Value:hintMemo.Store(Hint(),3,seconds);
            }
            return Hint();
        }
    }
}
