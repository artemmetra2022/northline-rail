using System;
namespace RailSim {
    // Reduced-order draft gear, SI units. FleetDrive integrates the COM once:
    // internal forces must not be summed into the external tractive effort.
    // Each joint models the two equivalent masses ahead of and behind it.
    internal sealed class TrainLine76 {
        const int Mask=127;
        const float Dt=FleetDrive35.StepSeconds;
        readonly int n;
        readonly Consist41 consist;
        readonly bool unit;
        readonly float slack,steel,limit;
        readonly float[] history=new float[Mask+1],fraction,backFraction,effort,demand,extension,rate,behind,cyl;
        readonly int[] delay,reverseDelay;
        readonly float[] applied78;
        bool measured78;
        internal void SetBrake78(int i,float value){applied78[i]=value;measured78=true;}
        int index;
        internal float TailBrake {get;private set;}
        internal float BrakeMean {get;private set;}
        internal float FirstKN {get;private set;}
        // Presentation telemetry only; never feed it into a force or a save.
        internal bool AppliedBrake79 {get;private set;}
        internal float Compression79(bool tail){
            if(n==0)return 0;
            return tail?Math.Max(0,-extension[n]-slack)*steel*.001f:Math.Max(0,-FirstKN);
        }
        internal float FirstMm=>n==0?0:1000*extension[1];
        internal float Impact {get;private set;}
        internal int Knocks {get;private set;}
        internal float Offset(int slot)=>behind[slot+1];
        internal float End=>behind[n];
        internal float Cylinder(int vehicle)=>cyl[vehicle];
        internal TrainLine76(Consist41 p){
            consist=p;n=p.Count;unit=p.Ed;applied78=new float[n+1];
            slack=unit?.0016f:p.Cargo?.010f:.005f;
            limit=unit?.013f:.030f;
            steel=unit?24e6f:13e6f;
            fraction=new float[n+1];backFraction=new float[n+1];effort=new float[n+1];
            demand=new float[n+1];extension=new float[n+1];rate=new float[n+1];
            behind=new float[n+1];cyl=new float[n+1];
            delay=new int[n+1];reverseDelay=new int[n+1];
            float last=n==0?0:p.Offset(n-1),weight=0;
            for(int i=n;i>=1;i--){
                fraction[i]=p.CarMass(i-1)/p.Mass;weight+=fraction[i];
                backFraction[i]=weight;
                delay[i]=(int)Math.Round(p.Offset(i-1)/(218*Dt));
                reverseDelay[i]=(int)Math.Round((last-p.Offset(i-1))/(218*Dt));
                if(unit&&p.Car(i-1)=='R')effort[i]=1f/(p.Code.Length/2);
            }
            reverseDelay[0]=(int)Math.Round(last/(218*Dt));
            fraction[0]=1-weight;
            if(!unit)effort[0]=1;
        }
        internal float Propagate(float value,bool ept,bool rear){
            index=(index+1)&Mask;history[index]=value;
            float mean=0;
            for(int i=0;i<=n;i++){
                int lag=rear?reverseDelay[i]:delay[i];
                if(ept)lag=Math.Min(2,lag);
                cyl[i]=history[(index-lag)&Mask];
                mean+=consist.BrakeShare78(i)*cyl[i];
            }
            TailBrake=cyl[rear?0:n];
            return BrakeMean=Math.Min(1,Math.Max(0,mean));
        }
        // For an equal acceleration of both halves, F = q * F_total - F_trailing.
        // Grade and rolling drag proportional to mass cancel. Delayed brake demand
        // acts at each vehicle, unlike the independent brake at the locomotive.
        internal void Integrate(float motor,float totalBrake,float locoBrake,int rolling,int motors=0,int liveMask=0){
            AppliedBrake79=n!=0&&rolling!=0&&totalBrake+locoBrake>0;
            Impact=Math.Max(0,Impact-3.5f*Dt);
            if(n==0)return;
            float force=motor-(totalBrake+locoBrake)*rolling;
            float trailing=0;bool measured=measured78;measured78=false;
            for(int i=n;i>=1;i--){
                float brake=measured?applied78[i]:BrakeMean>.00001f?totalBrake*consist.BrakeShare78(i)*cyl[i]/BrakeMean:0;
                float drive=motors==0?effort[i]:(liveMask&(1<<i))!=0?1f/motors:0;
                trailing+=motor*drive-brake*rolling;
                demand[i]=backFraction[i]*force-trailing;
            }
            float sum=0;
            for(int i=1;i<=n;i++){
                float f=demand[i],last=extension[i],v=rate[i];
                float gap=last>slack?slack:last< -slack?-slack:last;
                // In dead travel there is no spring. Beyond it the pads load up.
                // A bounded damped mode rejects controller chatter near zero.
                float target=Math.Abs(f)<950?gap:Math.Sign(f)*slack+f/steel;
                target=Math.Max(-limit,Math.Min(limit,target));
                float omega=unit?32:19;
                v=(v+Dt*omega*omega*(target-last))/(1+Dt*omega*1.48f);
                float travel=Math.Max(-limit,Math.Min(limit,last+v*Dt));
                if(Math.Abs(last)<slack&&Math.Abs(travel)>=slack&&Math.Abs(v)>.048f){
                    Impact=Math.Max(Impact,Math.Min(1,Math.Abs(v)*4/(1+.16f*i)));Knocks++;
                }
                extension[i]=travel;rate[i]=travel==limit||travel== -limit?0:v;
                sum+=travel;behind[i]=sum;
            }
            FirstKN=(extension[1]-Math.Max(-slack,Math.Min(slack,extension[1])))*steel*.001f;
        }
    }
    public sealed partial class FleetDrive35 {
        internal TrainLine76 Line76 {get;private set;}
        internal float Stretch76(int slot)=>Line76==null||slot<0?0:Line76.Offset(slot);
        void Initialize76(){Line76=new TrainLine76(Formation);}
    }
}
