using System;

namespace RailSim
{
    // H = Пг, R = Мп, T = Пп. Closed sets cannot be mixed with freight codes.
    internal static class Ed301
    {
        internal const string Local="HRTRRH", Short="HRRH";
        internal static bool Valid(string s)=>s==Local||s==Short;
        internal const float Head=22.1f, Car=22.05875f, Pivot=7.5f, Shoe=6.3f;
        internal static float Mass(char role)=>role=='H'?45000:role=='R'?60500:41500;
        internal static float Radius(bool motor)=>motor?.525f:.4785f;
        internal static float Axle(bool motor)=>motor?1.30f:1.20f;
        internal static float Door(bool head,int end)=>end<0?-9.25f:head?5.85f:9.25f;
        // Project intersections onto the desk plane; keep mouse id -1 available.
        internal static int Hit(float x,float z){
            if(z<9.365f||z>9.888f)return -1;
            if(x>.16f&&x<.446f)return 10;
            if(x>1.152f&&x<1.527f)return 11;
            if(x>=0&&x<=.16f)return 12;
            if(z>=9.693f&&x>=.452f&&x<=1.152f)
                return Math.Min(9,Math.Max(0,(int)Math.Round((x-.488f)/.072f)));
            return -1;
        }
        internal static int Project(float x,float y,float z,float dx,float dy,float dz,float power){
            if(dy>=-.01f)return -1;
            float t=(2.412f-y)/dy;
            if(t<0)return -1;
            int key=Hit(x+dx*t,z+dz*t);
            if(key>=0&&key<10)return key;
            float high=(2.516f-y)/dy,gx=x+dx*high,gz=z+dz*high;
            if(gx>.165f&&gx<.38f&&Math.Abs(gz-9.456f-Notch(power)*.055f)<.045f)return 10;
            if(gx>1.035f&&gx<1.43f&&gz>=9.335f&&gz<=9.724f)return 11;
            return key;
        }
        internal static int Notch(float value)=>Math.Min(5,(int)(value*5+.5f));
        internal static string Position(float value)=>Notch(value)==0?"0":Notch(value)==1?"М":(Notch(value)-1).ToString();
    }

    public sealed partial class FleetDrive35
    {
        internal bool EdRearCab { get; private set; }

        internal bool SwitchEdCab()
        {
            if (!Ed || !Stopped || Power != 0 || Observer39 || Emergency || !DoorsLocked || Finished)
                return false;
            EdRearCab = !EdRearCab;
            SetReverser(EdRearCab ? -1 : 1);
            return true;
        }

        public bool Ed=>Formation!=null&&Formation.Ed;
        internal int LiveMotors {get;private set;}
        // Approximation of rheostat steps, 4 x 235 kW per powered car.
        static readonly float[] effort301={0,.16f,.38f,.59f,.81f,1};
        float EdDemand=>effort301[Ed301.Notch(EffectiveTraction)];
        float EdForce=>LiveMotors*77500f;
        // Electrical braking blends out at low speed. The air brake makes up
        // the balance of the requested effort, including loss of line contact.
        internal float ElectricalFraction=>Ed&&ContactA&&!Emergency?
            Math.Min(.65f,Unit((Kmh-8)/23)*.65f)*LiveMotors/(Formation.Code.Length/2):0;
        internal float EdCurrent=>ContactA?Math.Min(1,Math.Max(EdDemand,ElectricalFraction*BrakeCylinder))*345:0;
        // Elapsed seconds at each of the existing stops, local service 6201.
        static readonly int[] due301={12,166,324,510};
        internal int EdDue=>due301[stop];
        internal PantographGeometry35.ContactSample Shoe301(int i,float centre,float travel)=>
            PantographGeometry35.ContactAt(JourneyId.Meet707,centre-Formation.Offset(i),travel,WireEnd,Diverging,Ed301.Pivot,Ed301.Shoe);
        bool CheckEdContact(){
            LiveMotors=0;
            if(raiseA&&pantoA>=PantographTicks-1)
                for(int i=0;i<Formation.Count;i++)
                    if(Formation.Car(i)=='R'&&Shoe301(i,Position,1).InContact)LiveMotors++;
            return LiveMotors>0;
        }
    }
}
