using System;
namespace RailSim {
    // Event positions in track space. Never advance shake, noise or events on a
    // paused simulation. No allocations per tick; same marks work in reverse.
    internal static class Feedback76 {
        static readonly int[] main={MeetPlan.LowJoin,MeetPlan.LowJoin+63,MeetPlan.HighJoin-63,MeetPlan.HighJoin,
            Junction45.Toe,Junction45.Toe+63};
        static readonly int[] grove={Junction45.Yard,Junction45.Yard+63};
        static readonly int[] forest={8520,8583,9037,9100};
        static readonly int[] fir={9518,9581,9678,9741};
        static bool Through(float a,float b,int[] marks){
            float low=Math.Min(a,b),high=Math.Max(a,b);
            for(int i=0;i<marks.Length;i++)if(low<marks[i]&&high>=marks[i])return true;
            return false;
        }
        internal static bool Strike(float prior,float now,bool branch,int extra,float offset){
            if(prior==now||Math.Abs(now-prior)>8)return false;
            for(int j=0;j<2;j++){
                float shift=offset-(j==0?0:2.56f);
                float a=prior+shift,b=now+shift;
                if(Through(a,b,main)||!branch&&Through(a,b,grove)||
                    extra!=0&&Through(a,b,forest)||extra==2&&Through(a,b,fir))return true;
            }
            return false;
        }
        internal static float Near(float s,float head,float tail){
            float d=Math.Max(0,Math.Max(Math.Min(head,tail)-s,s-Math.Max(head,tail)));
            float q=Math.Max(0,1-d/146);
            return q*q;
        }
        internal static float Passing(FleetDrive35 r,float s){
            float result=0;
            var f=r.Dispatch;
            if(f!=null&&f.Visible)
                result=Near(s,f.Head,f.Tail)*Math.Min(1,.07f+Math.Abs(r.Speed-f.Speed*f.Direction)/16);
            var traffic=r.CorridorTraffic;
            if(traffic==null||s>6200)return result;
            for(int i=0;i<traffic.Count;i++){
                var item=traffic.Train(i);
                if(item.Phase==TrafficDispatch56.Phase.Waiting||item.Phase==TrafficDispatch56.Phase.Exited)continue;
                float factor=Math.Min(1,.12f+(Math.Abs(r.Speed)+Math.Abs(item.Speed)*.001f)/16);
                result=Math.Max(result,factor*Near(s,traffic.Chain(i),traffic.Chain(i,traffic.Length(i))));
            }
            return result;
        }
        internal static float Wind(float kmh,float open){
            float speed=Math.Min(1,kmh/105);
            return speed*speed*(.028f+.27f*open);
        }
        internal static float Bypass(float envelope,float open)=>envelope*(.088f+.29f*open);
    }
}
