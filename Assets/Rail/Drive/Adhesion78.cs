using System;

namespace RailSim
{
    // Game model, not an operating rule. One driven group, independent slide
    // valves per vehicle/group. Only one owner advances these at the 50 Hz tick.
    // Speeds are wheel-rim speed relative to ground speed (m/s), forces in N.
    internal sealed class Adhesion78
    {
        const float Dt=.02f;
        const int PulseTicks=300;
        struct Contact
        {
            internal float Cut,Slip;
            internal float Transfer(float request,float peak,float response,float maxSlip)
            {
                if(request<=0||peak<=0){
                    this=default;
                    return 0;
                }
                if(request<=peak&&Cut==0&&Slip==0)return 1;
                // Reduce torque/vent the affected valve to just below the peak.
                // Recover slowly. Refer the reduction to *requested* effort, not
                // last tick's clamped output: no on/off limit cycle at full lever.
                float excess=Math.Max(0,1-peak/request);
                float trim=excess+Math.Min(.18f*excess,.025f*(1-excess));
                Cut+=(trim-Cut)*(trim>Cut?response:.055f);
                if(Cut<.0001f&&excess==0)Cut=0;
                float drive=request*(1-Cut);
                float rim=Math.Min(maxSlip,Math.Max(0,drive/peak-1)*3.2f);
                Slip=Math.Min(maxSlip,Slip+(rim-Slip)*(rim>Slip?.22f:.11f));
                if(Slip<.0001f&&rim==0)Slip=0;
                // Sliding friction drops with excess rim speed. The protector
                // brings it back towards the rolling maximum as wheels recover.
                return Math.Min(drive,peak*(1-.055f*Math.Min(3,Slip)))/request;
            }
        }

        Contact motors;
        readonly Contact[] valves;
        int pulse,assist;
        bool braking;
        float surface,sand,treated,untreated,response,rolling,speed;
        internal float SandSeconds=>pulse*Dt;
        internal bool AutoSand=>pulse==0&&assist>0;
        internal float Spin=>motors.Slip;
        internal float Slide {get;private set;}
        internal float PowerCut=>motors.Cut;
        internal float BrakeCut {get;private set;}
        internal float PullRatio {get;private set;}=1;
        internal float PadFactor {get;private set;}
        internal Adhesion78(int groups){valves=new Contact[groups];}
        internal void Sand()=>pulse=PulseTicks;
        internal void Reset(){
            if(surface==0&&pulse==0)return;
            pulse=assist=0;sand=surface=Slide=BrakeCut=0;PullRatio=1;
            motors=default;
            Release();
        }
        internal void Release(){
            if(!braking)return;
            Array.Clear(valves,0,valves.Length);braking=false;
        }

        internal void Begin(RailClimate climate,float velocity,bool quick,bool pilot)
        {
            if(pilot&&pulse==0&&(PowerCut>.18f||BrakeCut>.08f))Sand();
            if(pulse>0)pulse--;
            if(assist>0)assist--;
            float nozzle=pulse>0?1:assist>0?.66f:0;
            sand+=Math.Max(-1.35f*Dt,Math.Min(2.5f*Dt,nozzle-sand));
            // A weather/season change must not step the rail force. Use the
            // existing film, leaves and frost calculation once, not the old
            // flat throttle cap in series with another adhesion penalty.
            float target=2.94f/(1+8*climate.Slip);
            surface=surface==0?target:surface+(target-surface)*.073f;
            speed=Math.Abs(velocity);
            float roll=1/(1+.005f*speed);
            treated=Math.Min(2.94f,surface+1.1f*sand/(1+.03f*speed))*roll;
            untreated=surface*roll;
            // Keep a small pad loss in wet weather; rail contact does the rest.
            PadFactor=1-.32f*climate.BrakingLoss;
            rolling=Math.Max(0,Math.Min(1,(speed-.22f)*.85f));
            response=quick?.22f:.095f;
            Slide=BrakeCut=0;
        }
        static float AxleLoad(float kg,int axles)=>
            Math.Max(.91f,Math.Min(1.02f,.90f+kg/(210000*axles)));

        internal float Pull(float demand,float drivenKg,int drivenAxles,float totalKg,bool metering=false)
        {
            if(drivenAxles<=0||demand<=0){
                motors=default;PullRatio=1;return 0;
            }
            // Only driven axles contribute adhesive weight. Allow for the
            // least-loaded bogie under drawbar pull, never add trailing mass.
            float drawbar=1-.09f*Math.Max(0,1-drivenKg/totalKg);
            float normal=drivenKg*AxleLoad(drivenKg,drivenAxles)*drawbar;
            // Metering on modern locomotives under a severe tractive overload.
            // Compare against untreated rail so the valve does not hunt. A
            // manual pulse can pre-treat the rail and opens the nozzle fully.
            if(metering&&demand>1.45f*normal*untreated)assist=75;
            float peak=normal*treated;
            PullRatio=motors.Transfer(demand,peak,response,4);
            return demand*PullRatio;
        }

        // Returns the fraction transmitted by this vehicle. Independent,
        // pneumatic and electrical effort share the very same wheel contact.
        internal float Brake(int i,float request,float kg,int axles,bool sanded)
        {
            if(request<=0||rolling==0){
                valves[i]=default;return 1;
            }
            braking=true;
            float peak=kg*(sanded?treated:untreated)*AxleLoad(kg,axles);
            // Fade out wheel-slide control below walking speed. The holding
            // brake remains applied at rest; a skid cannot reverse the train.
            peak+=Math.Max(0,request-peak)*(1-rolling);
            float scale=valves[i].Transfer(request,peak,sanded?response:.11f,speed);
            Slide=Math.Max(Slide,valves[i].Slip);
            BrakeCut=Math.Max(BrakeCut,valves[i].Cut);
            return scale;
        }
    }

    public sealed partial class Trip
    {
        internal readonly Adhesion78 Grip78=new Adhesion78(2);
        internal void Sand78(){
            if(!Finished&&!Observer39&&State==RunState.Driving)Grip78.Sand();
        }
    }
}
