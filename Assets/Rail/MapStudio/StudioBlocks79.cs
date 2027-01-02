using System;
using System.Collections.Generic;

namespace RailSim
{
    internal sealed class StudioHead79
    {
        internal readonly int At,Direction,Section;
        internal readonly string Name;
        internal readonly bool Side;
        internal StudioHead79 Next;
        internal bool Released;
        internal StudioHead79(int at,int direction,int section,string name,bool side=false)
        {
            At=at;Direction=direction;Section=section;Name=name;Side=side;
        }
    }

    internal sealed partial class StudioRun
    {
        // A single directed block graph drives the real masts, cab, KLUB,
        // automatic driver and the overrun rule. No stock-map signal IDs.
        readonly List<StudioHead79> blocks79=new List<StudioHead79>();
        internal IReadOnlyList<StudioHead79> Blocks79=>blocks79;
        internal int Shift79 {get;private set;}
        internal RailRoute TrackII79 {get;private set;}
        internal MeetState Traffic79;
        internal float Previous79;
        float lastFront79,lastTail79;
        StudioHead79 held79;
        int stoppedAi79;
        const int End79=-1,Exit79=-2,Guard79=-3,Side79=-4,Entry79=-5;
        internal static int Direction79(FleetDrive35 r)=>r.Speed<0||r.Stopped&&(r.Direction<0||r.Direction==0&&r.Return39)?-1:1;
        void ResetBlocks79()
        {
            blocks79.Clear();
            TrackII79=null;
            Traffic79=default;
            held79=null;stoppedAi79=0;
            lastFront79=lastTail79=float.NaN;
            blocks79.Add(new StudioHead79(Map.Length+60,1,End79,"ЧК"));
            blocks79.Add(new StudioHead79(-300,-1,End79,"НК"));
            for(int i=0;i<Map.Count;i++){
                var section=Map.Sections[i];
                if(section.Signal==StudioSignal.None)continue;
                int at=SignalAt(i);
                if(section.Facing>=0)blocks79.Add(new StudioHead79(at,1,i,"Ч"+(i+1)));
                if(section.Facing<=0)blocks79.Add(new StudioHead79(at,-1,i,"Н"+(i+1)));
            }
            if(Map.Loop79>=0){
                Shift79=Map.Loop79+310-MeetPlan.LowJoin;
                TrackII79=new RailRoute(alignment79,Shift79);
                Traffic79.ArcPrecise=MeetPlan.FlatArc79(MeetPlan.HighJoin+200);
                Previous79=Traffic79.Arc;
                blocks79.Add(new StudioHead79(Shift79+MeetPlan.LowJoin-55,1,Entry79,"Ч"));
                blocks79.Add(new StudioHead79(Shift79+MeetPlan.HighClear-40,1,Exit79,"Ч1"));
                blocks79.Add(new StudioHead79(Shift79+MeetPlan.LowClear,-1,Guard79,"Н1"));
                blocks79.Add(new StudioHead79(Shift79+MeetPlan.WestHold-25,-1,Side79,"Н2",true));
                blocks79.Add(new StudioHead79(Shift79+MeetPlan.HighJoin+85,-1,Entry79,"Н"));
            }
            blocks79.Sort((a,b)=>a.At.CompareTo(b.At));
            for(int d=-1;d<=1;d+=2){
                StudioHead79 next=null;
                for(int i=d>0?blocks79.Count-1:0;i>=0&&i<blocks79.Count;i-=d){
                    var h=blocks79[i];
                    if(h.Direction!=d||h.Side)continue;
                    h.Next=next;next=h;
                }
            }
        }
        bool Red79(StudioHead79 head)
        {
            switch(head.Section){
                case End79:return true;
                case Exit79:return !Traffic79.EastProved;
                case Guard79:return Traffic79.WestGranted;
                case Side79:return !Traffic79.WestProved;
                case Entry79:return head.Direction<0?Traffic79.EastClear:Traffic79.WestGranted;
                default:return Map.Sections[head.Section].Signal==StudioSignal.Hold&&!head.Released;
            }
        }
        bool Occupied79(StudioHead79 head,bool player)
        {
            if(head.Next==null)return false;
            float a=head.At,b=head.Next.At;
            if(player&&GameBlock39.Span(a,b,Vehicle79.Tail,Vehicle79.Front))return true;
            if(TrackII79==null||Traffic79.Exited)return false;
            float lo=MeetPlan.FlatChain79(Traffic79.Arc)-11,hi=MeetPlan.FlatTail79(Traffic79);
            a-=Shift79;b-=Shift79;
            return GameBlock39.Span(a,b,lo,Math.Min(hi,MeetPlan.LowClear))||
                   GameBlock39.Span(a,b,Math.Max(lo,MeetPlan.HighClear),hi);
        }
        bool IStudioRoute79.CrossingSound79(float a,float b,float offset)
        {
            if(TrackII79==null||a==b||Math.Abs(a-b)>8)return false;
            for(int j=0;j<2;j++){
                float axle=offset-j*2.56f-Shift79;
                float lo=Math.Min(a,b)+axle,hi=Math.Max(a,b)+axle;
                bool Hit(float at)=>lo<at&&hi>=at;
                if(Hit(MeetPlan.LowJoin)||Hit(PassingAlignment.LowFrog)||
                   Hit(PassingAlignment.HighFrog)||Hit(MeetPlan.HighJoin))return true;
            }
            return false;
        }
        float IStudioRoute79.PassingSound79(float s)=>TrackII79==null||Traffic79.Exited?0:
            Feedback76.Near(s-Shift79,MeetPlan.FlatChain79(Traffic79.Arc)-11,MeetPlan.FlatTail79(Traffic79))*
            Math.Min(1,.12f+Math.Abs(Vehicle79.Speed+Traffic79.Speed)/16);
        internal Aspect Authority79(StudioHead79 head,bool player=true)
        {
            if(Red79(head))return Aspect.Stop;
            if(head.Side)return MeetPlan.FlatChain79(Traffic79.Arc)-11<=head.At-Shift79?Aspect.Stop:Aspect.Clear;
            bool nextRed=head.Next!=null&&head.Next.Section!=End79&&Red79(head.Next);
            var command=head.Section>=0&&Map.Sections[head.Section].Signal==StudioSignal.Yellow?
                Aspect.Caution:Aspect.Clear;
            return GameBlock39.Indication(command,Occupied79(head,player),
                nextRed||head.Next!=null&&Occupied79(head.Next,player));
        }
        internal bool Blink79(StudioHead79 head)=>head.Next!=null&&head.Next.Section!=End79&&Red79(head.Next);
        Aspect IStudioRoute79.Signal(FleetDrive35 r,out float distance)=>Signal79(r,out distance);
        internal Aspect Signal79(FleetDrive35 r,out float distance)
        {
            int d=Direction79(r);
            float nose=d>0?r.Front:r.Tail;
            for(int i=d>0?0:blocks79.Count-1;i>=0&&i<blocks79.Count;i+=d){
                var h=blocks79[i];
                if(h.Side||h.Direction!=d||(h.At-nose)*d<=0)continue;
                distance=(h.At-nose)*d;
                return Authority79(h,false);
            }
            distance=0;
            return Aspect.Stop;
        }
        void IStudioRoute79.Tick(FleetDrive35 r)
        {
            lastFront79=r.Front;
            lastTail79=r.Tail;
            if(TrackII79==null)return;
            Previous79=Traffic79.Arc;
            // Keep the motor locked until *this* train's physical last vehicle,
            // not the fixed-length 707, is beyond the clearance point.
            // West-facing authored posts beyond the exit also govern the
            // opposing train. Hold its actual nose before its own red, then
            // release that direction only. Never release a motor interlock.
            StudioHead79 stopPost=null;
            for(int i=blocks79.Count-1;i>=0;i--){
                var h=blocks79[i];
                if(h.Direction<0&&h.Section>=0&&h.At<Map.Loop79&&Red79(h)){stopPost=h;break;}
            }
            float stop=stopPost==null?float.NegativeInfinity:MeetPlan.FlatArc79(stopPost.At-Shift79+26);
            Traffic79.StepRelative79(r.Elapsed,r.Tail-Shift79,false,0,-Shift79-300,10f,true,stop);
            if(stopPost!=null&&Traffic79.Speed==0&&Math.Abs(Traffic79.Arc-stop)<.01f){
                if(++stoppedAi79>=Trip.SignalTicks){stopPost.Released=true;stoppedAi79=0;}
            }else stoppedAi79=0;
        }
        string IStudioRoute79.AfterMove(FleetDrive35 r)
        {
            StudioHead79 waiting=null;
            int d=Direction79(r);
            foreach(var h in blocks79){
                if(h.Side)continue;
                bool east=h.Direction>0;
                float gap=east?h.At-r.Front:r.Tail-h.At;
                float prior=east?h.At-lastFront79:lastTail79-h.At;
                if(gap<=0&&prior>0&&Authority79(h,false)==Aspect.Stop)
                    return Result="Проезд на красный · "+h.Name;
                if(h.Direction==d&&h.Section>=0&&Red79(h)&&r.Stopped&&gap>0&&gap<=Line.WaitFar)waiting=h;
            }
            if(waiting!=held79){held=0;held79=waiting;}
            if(waiting!=null&&++held>=Trip.SignalTicks){waiting.Released=true;held79=null;held=0;}
            if(r.Tail< -300)return Result="Выезд за границу пути";
            if(r.DistanceToTarget*r.CabSign39< -35)return Result="Пропущена станция";
            return null;
        }
    }
}
