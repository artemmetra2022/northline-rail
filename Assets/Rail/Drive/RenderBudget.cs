namespace RailSim
{
    // A temporary presentation limit never replaces the saved driving preference.
    public sealed class HeatControl64
    {
        public const int Off=0, Balanced=1, Saving=2;
        public int Mode {get; private set;}
        int limit=120;
        public bool BatteryWarm {get;private set;}
        public bool LightAA {get;private set;}
        double batteryCool=-1,lastBattery=-1;
        double coolStart=-1, lastSample=-1;
        public void Select(int mode)
        {
            Mode=mode==Balanced || mode==Saving ? mode : Off;
            limit=120;BatteryWarm=LightAA=false;
            BreakSamples();
        }
        public void BreakSamples(){lastBattery=batteryCool=coolStart=lastSample=-1;}
        public void Sample(int status,double now,int battery=-1000)
        {
            // Separate hysteresis so cooling never cancels a stricter OS limit.
            if(lastBattery<0 || now<lastBattery || now-lastBattery>6)batteryCool=-1;
            lastBattery=now;
            if(Mode==Balanced){
                if(battery>=390 && battery<=1000)LightAA=true;
                if(battery>=400 && battery<=1000)BatteryWarm=true;
                if(!LightAA || battery>380 || battery< -400)batteryCool=-1;
                else {
                    if(batteryCool<0)batteryCool=now;
                    if(now-batteryCool>=45){BatteryWarm=LightAA=false;batteryCool=-1;}
                }
            }
            // Missing reports and time in the background are not evidence of cooling.
            if(status<0 || status>6){coolStart=lastSample=-1;return;}
            if(lastSample<0 || now<lastSample || now-lastSample>6)coolStart=-1;
            lastSample=now;
            if(status>=3){
                limit=status>=4?30:90;
                coolStart=-1;
            }else if(limit<120){
                if(coolStart<0)coolStart=now;
                if(now-coolStart>=45){limit=120;coolStart=-1;}
            }
        }
        public int Drive(int selected,bool eco)
        {
            int cap=RenderBudget.ValidRate(selected);
            if(BatteryWarm)cap=System.Math.Min(cap,90);
            if(eco || Mode==Saving)cap=System.Math.Min(cap,60);
            if(Mode==Balanced || eco || Mode==Saving)cap=System.Math.Min(cap,limit);
            return cap;
        }
        // Drive is the window vote. Android may retain 120 Hz indefinitely.
        // Never soften an explicit user cap, Eco or an OS thermal limit.
        public int UnityCap(int selected,bool eco,double activeHz)
        {
            int vote=Drive(selected,eco);
            if(vote==90 && selected==120 && BatteryWarm && limit==120 &&
               !(activeHz>=89 && activeHz<=91))return 120;
            return vote;
        }
        public static int Presentation(int drive,bool driving,bool paused,bool background)
        {
            if(background || paused)return 10;
            return driving?drive:30;
        }
    }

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
