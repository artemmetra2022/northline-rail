using System;
namespace RailSim
{
    // Pure visual budget. Pressure is never inferred here; the user must opt in.
    // Zero pressure reproduces the release 0.2.7 settings exactly.
    public static class VisualPlan
    {
        public static int Clamp(int pressure)=>Math.Max(0,Math.Min(2,pressure));
        public static float Clamp(float pressure)=>Math.Max(0,Math.Min(2,pressure));
        static float Tier(float first,float second,float third,float pressure)
        {
            float p=Clamp(pressure);
            return p<=1?first+(second-first)*p:second+(third-second)*(p-1);
        }
        public static float ShadowDistance(bool ultra,int pressure)
        {
            switch(Clamp(pressure)){case 1:return ultra?120:52;case 2:return ultra?88:40;default:return ultra?155:68;}
        }
        public static float Approach(float value,float target,float step)
        {
            if(value<target)return Math.Min(target,value+Math.Max(0,step));
            return Math.Max(target,value-Math.Max(0,step));
        }
        public static int StockDetail(float distance,int previous,bool ultra,float pressure)
        {
            float p=Clamp(pressure);
            if(p==0)return RenderBudget.Detail(distance,previous,ultra);
            float near=ultra?Tier(42,35,30,p):Tier(27,23,19,p),far=ultra?Tier(100,82,68,p):Tier(66,54,44,p);
            near+=previous==0?3:previous>0?-3:0;far+=previous==2?-6:previous>=0?6:0;
            return distance<near?0:distance<far?1:2;
        }
        public static int PassengerDetail(float distance,int previous,bool ultra,float pressure)
        {
            float p=Clamp(pressure);if(p==0)return PassengerFlow.Detail(distance,previous,ultra);
            float boundary=ultra?Tier(49,40,31,p):Tier(33,27,23,p);
            if(previous==0)boundary+=3;else if(previous==1)boundary-=3;
            return distance<boundary?0:1;
        }
        public static int OpposingDetail(float distance,int previous,bool ultra,float pressure)
        {
            float p=Clamp(pressure);
            float nearEnter=Tier(38,34,30,p),nearExit=nearEnter+9;
            float farEnter=ultra?Tier(145,122,100,p):Tier(95,84,72,p);
            float farExit=farEnter+(ultra?20:17);
            if(ultra&&distance<(previous==0?nearExit:nearEnter))return 0;
            return distance<(previous==1?farExit:farEnter)?1:2;
        }
        public static int RainStreaks(bool ultra,int pressure)
        {
            switch(Clamp(pressure)){case 1:return ultra?136:64;case 2:return ultra?88:48;default:return ultra?192:88;}
        }
        // Every streak keeps its original world ID. The last visible ID is
        // continuously faded; pooled meshes shrink only after its alpha is zero.
        public static float RainCutoff(float count)=>count+1;
        public static float RainAlpha(float id,float cutoff)=>cutoff<=0?1:Math.Max(0,Math.Min(1,cutoff-id));
        public static int RainMeshSize(float count)=>count<=48?48:count<=64?64:count<=88?88:count<=136?136:192;
    }
    // Distance thresholds move continuously over one second per pressure rung.
    // Large pause/focus gaps cannot fast-forward this visual transition.
    internal struct PressureBlend
    {
        bool ready,ultra;float value,last;
        internal float Update(int target,bool quality,float now)
        {
            float dst=VisualPlan.Clamp(target);
            if(!ready||quality!=ultra){ready=true;ultra=quality;value=dst;}
            else value=VisualPlan.Approach(value,dst,Math.Max(0,Math.Min(.10f,now-last)));
            last=now;return value;
        }
    }
}
