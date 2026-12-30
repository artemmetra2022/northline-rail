using System;

namespace RailSim
{
    // H = Пг, R = Мп, T = Пп. Closed sets cannot be mixed with freight codes.
    internal static class Ed301
    {
        internal const string Local="HRTRRH", Short="HRRH";
        internal static bool Valid(string s)=>s==Local||s==Short;
        internal const float Head=22.1f, Car=22.05875f, Pivot=7.5f, Shoe=4.25f, Floor=1.336f, DeskZ=9.51f;
        internal static float Mass(char role)=>role=='H'?45000:role=='R'?60500:41500;
        internal static float Radius(bool motor)=>motor?.525f:.4785f;
        internal static float Axle(bool motor)=>motor?1.30f:1.20f;
        internal static float Door(bool head,int end)=>head?(end<0?-9.197f:5.604f):9.226f*end;
        // +Z is away from the driver. Use the same angles for rendering and picking.
        internal static float PowerAngle(float power)=>-26+8*Notch(power);
        internal static float BrakeAngle(float brake)=>-28+100*brake;
        internal static float GripZ(float power){
            double angle=PowerAngle(power)*Math.PI/180;
            return .075f+.081f*(float)Math.Sin(angle)+.017f*(float)Math.Cos(angle);
        }
        // Each control has its own depth. Use the closest ray in units of its
        // touch radius instead of treating the slanted panels as a flat keyboard.
        internal static int Project(float x,float y,float z,float dx,float dy,float dz,float power,float brake=0){
            y-=Floor;z-=DeskZ;
            float norm=dx*dx+dy*dy+dz*dz;
            if(norm<1e-10f)return -1;
            float best=1;
            int key=-1;
            void Target(int id,float cx,float cy,float cz,float radius){
                float a=cx-x,b=cy-y,c=cz-z;
                float t=(a*dx+b*dy+c*dz)/norm;
                if(t<=0)return;
                a-=t*dx;b-=t*dy;c-=t*dz;
                float score=(a*a+b*b+c*c)/(radius*radius);
                if(score<best){key=id;best=score;}
            }
            Target(0,.944f,.886f,-.019f,.027f);
            Target(1,.899f,.886f,-.014f,.027f);
            Target(2,.818f,.898f,.185f,.024f);
            Target(13,.855f,.898f,.182f,.024f);
            Target(3,1.075f,.898f,.158f,.027f);
            Target(3,1.041f,.897f,.067f,.036f);
            Target(4,1.002f,.898f,.166f,.026f);
            Target(4,1.031f,.897f,-.024f,.036f);
            Target(5,.533f,.964f,.277f,.062f);
            Target(6,.141f,.979f,.227f,.033f);
            Target(6,.130f,.900f,-.201f,.055f);
            Target(7,.807f,.886f,-.004f,.027f);
            Target(7,.238f,.979f,.275f,.032f);
            Target(14,.853f,.886f,-.009f,.027f);
            Target(8,.183f,1.054f,.265f,.029f);
            Target(9,.800f,.964f,.277f,.062f);
            Target(10,.482f,.948f,GripZ(power),.071f);
            double angle=(BrakeAngle(brake)-13)*Math.PI/180;
            for(int i=0;i<4;i++){
                float len=i*.063f;
                Target(11,1.325f-len*(float)Math.Cos(angle),.985f,-.103f+len*(float)Math.Sin(angle),.066f);
            }
            Target(12,.3f,.900f,.066f,.052f);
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
            PantographGeometry35.ContactAt(JourneyId.Meet707,centre-Formation.Offset(i),travel,WireEnd,Diverging,Ed301.Pivot,i==Formation.Count-2?-Ed301.Shoe:Ed301.Shoe);
        bool CheckEdContact(){
            LiveMotors=0;
            if(raiseA&&pantoA>=PantographTicks-1)
                for(int i=0;i<Formation.Count;i++)
                    if(Formation.Car(i)=='R'&&Shoe301(i,Position,1).InContact)LiveMotors++;
            return LiveMotors>0;
        }
    }
}
