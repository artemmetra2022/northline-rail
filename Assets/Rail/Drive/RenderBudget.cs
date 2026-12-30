namespace RailSim
{
    // Pure policy, shared by Unity and the headless checks. 50 Hz physics is independent.
    public static class RenderBudget
    {
        public static int ValidRate(int requested) => requested == 90 || requested == 30 || requested == 120 ? requested : 60;
        public static int NextRate(int current) => current == 30 ? 60 : current == 60 ? 90 : current == 90 ? 120 : 30;

        // Distance to the nearest point of the car body, not the global scene origin.
        // Separate enter/exit boundaries stop thrashing when panning near a threshold.
        public static int Detail(float metres, int previous, bool ultra)
        {
            float near = ultra ? 42f : 27f, far = ultra ? 100f : 66f;
            float n = previous == 0 ? near + 3f : previous > 0 ? near - 3f : near;
            float f = previous == 2 ? far - 6f : previous >= 0 ? far + 6f : far;
            return metres < n ? 0 : metres < f ? 1 : 2;
        }
    }
}

namespace RailSim {
    // All distances use track chainage. The reference stays on the original engine
    // even after a cab swap, so the lower end is always the last car.
    public sealed class RearWindow61 {
        public int Sign {get;private set;}
        public float Tail {get;private set;}
        public float Reserve {get;private set;}
        float extreme;bool terminal,open;
        public void Reset(){Sign=0;open=true;}
        public void Follow(float s,float length,bool reverseCab,bool outside){
            if(Sign==0||terminal!=reverseCab||System.Math.Abs(s-extreme)>500){
                Sign=reverseCab?-1:1;terminal=reverseCab;extreme=s;
            }
            if((s-extreme)*Sign>0)extreme=s;
            float back=(extreme-s)*Sign;
            if(back>150){Sign=-Sign;extreme=s;back=0;}
            Reserve=System.Math.Max(0,back-50)*9;
            open=outside;
            Tail=Sign>0?s-length:s+22;
        }
        public float Behind(float at)=>open||Sign==0?0:(Tail-at)*Sign-Reserve;
    }
}
