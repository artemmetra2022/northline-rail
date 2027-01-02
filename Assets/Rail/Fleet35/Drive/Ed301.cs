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
        // Coach() removes the rear head's 180° rotation. Keep the same chainage
        // and the same +X platform in either driving direction.
        internal static float Vestibule72(int entry,int count){
            int car=entry/2,flip=car==count?-1:1;
            return flip*Door(car==0||car==count,flip*((entry&1)==0?1:-1));
        }
        internal static float DoorOffset72(Consist41 plan,int entry)=>
            (entry<2?0:plan.Offset(entry/2-1))-Vestibule72(entry,plan.Count);
        internal static bool Crossing72(bool stopped,FleetDoor35 state,float travel,bool serving)=>
            serving&&stopped&&state==FleetDoor35.Open&&travel>=.999f;
        internal static bool OnDeck72(float z,float target)=>
            target==Junction45.Olkhovo?Math.Abs(z-Junction45.OakCentre)<101f:
            target==Junction45.Yelovaya?Math.Abs(z-Junction45.FirCentre)<156.5f:
            z>=target-185&&z<=target+17;
        // +Z is away from the driver. Use the same angles for rendering and picking.
        internal static float PowerAngle(float power)=>-26+8*Notch(power);
        internal static float BrakeAngle(float brake)=>72-100*(int)(brake*6+.5f)/6f;
        internal readonly struct Key {
            internal readonly int Mesh,Action;
            internal readonly float X,Y,Z;
            internal Key(int mesh,int action,float x,float y,float z){Mesh=mesh;Action=action;X=x;Y=y;Z=z;}
            internal float Top=>Y+(Mesh>=65?.035f:Mesh>=39&&Mesh<=52?.016f:Mesh>=61?.022f:Mesh>=53?.009f:0);
        }
        internal static readonly Key[] Keys={
            new Key(17,17,0.134267f,1.053585f,0.240605f), // Кнопка • ПУСК
            new Key(18,8,0.182566f,1.053585f,0.264754f), // Кнопка • СТОП
            new Key(19,19,0.230865f,1.053585f,0.288904f), // Кнопка • СБРОС
            new Key(20,6,0.141136f,0.979153f,0.226866f), // Кнопка • БД
            new Key(21,21,0.189436f,0.979153f,0.251016f), // Кнопка • ПЕСОК
            new Key(22,7,0.237735f,0.979153f,0.275166f), // Кнопка • СИГНАЛ
            new Key(28,4,-0.905000f,1.060541f,0.319285f), // Помощник • СВЕТ
            new Key(29,29,-0.905000f,1.003738f,0.307563f), // Помощник • ЭПТ
            new Key(30,30,-0.905000f,0.946935f,0.295841f), // Помощник • ОБДУВ
            new Key(39,2,0.817919f,0.881600f,0.185421f), // Тумблер • Токопр.
            new Key(40,13,0.854716f,0.881600f,0.181553f), // Тумблер • Опуск.
            new Key(41,41,0.891513f,0.881600f,0.177686f), // Тумблер • БВ
            new Key(42,42,0.928311f,0.881600f,0.173818f), // Тумблер • Вспом.
            new Key(43,43,0.965108f,0.881600f,0.169950f), // Тумблер • Отопл.
            new Key(44,4,1.001905f,0.881600f,0.166083f), // Тумблер • Свет
            new Key(45,45,1.038703f,0.881600f,0.162215f), // Тумблер • Буфер.
            new Key(46,3,1.075500f,0.881600f,0.158348f), // Тумблер • Прож.
            new Key(47,47,0.811542f,0.881600f,0.124755f), // Переключатель • Двери Л
            new Key(48,48,0.849334f,0.881600f,0.120783f), // Переключатель • Двери П
            new Key(49,49,0.887126f,0.881600f,0.116811f), // Переключатель • Вентил.
            new Key(50,50,0.924918f,0.881600f,0.112839f), // Переключатель • Обогрев
            new Key(51,51,0.962710f,0.881600f,0.108866f), // Переключатель • Блок.
            new Key(52,7,1.000502f,0.881600f,0.104894f), // Переключатель • Сигнал
            new Key(53,53,0.813072f,0.876600f,0.053203f), // Кнопка • Отпуск
            new Key(54,54,0.858820f,0.876600f,0.048395f), // Кнопка • Возврат
            new Key(55,55,0.904568f,0.876600f,0.043586f), // Кнопка • Подача
            new Key(56,21,0.950316f,0.876600f,0.038778f), // Кнопка • Песок
            new Key(57,7,0.807009f,0.876600f,-0.004479f), // Кнопка • Тифон
            new Key(58,14,0.852757f,0.876600f,-0.009288f), // Кнопка • Свисток
            new Key(59,1,0.898505f,0.876600f,-0.014096f), // Кнопка • Закрыть
            new Key(60,0,0.944253f,0.876600f,-0.018904f), // Кнопка • Открыть
            new Key(61,3,1.040811f,0.875000f,0.067476f), // Галетный • Прожектор
            new Key(62,62,1.031194f,0.875000f,-0.024020f), // Галетный • Освещение
            new Key(65,6,0.130000f,0.865000f,-0.201000f), // Рукоятка бдительности • 0
            new Key(66,6,-1.402000f,0.865000f,-0.075000f), // Рукоятка бдительности • 1
        };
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
            foreach(var k in Keys)Target(k.Action,k.X,k.Top,k.Z,k.Mesh>=65?.05f:k.Mesh<39?.029f:.023f);
            Target(5,.533f,.964f,.277f,.062f);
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
        static readonly string[] valveLabels={"I","II","III","IV","VЭ","V","VI"};
        int edValve=-1;
        internal bool EdBreaker=true,EdEpt=true,EdCompressor=true,EdDoorBlock;
        internal int EdStep=>Emergency?6:edValve>=0?edValve:brake>=.99f?5:brake>.01f?4:1;
        internal float EdHandle=>EdStep/6f;
        internal string EdLabel=>Ermak&&EdStep==4?"VА":valveLabels[EdStep];
        internal void EdValve(int step){
            if(ShiftBusy76||!(Ed||Chs||Ermak)||Observer39||Finished||step<0||step>6)return;
            if(step==6){if(!Emergency)ToggleEmergency();return;}
            if(Emergency){if(!Stopped)return;ToggleEmergency();}
            edValve=step;
            if(step<=1)brake=0;
            else if(step<=3)brake=cylinder;
        }
        // Valve positions command rates. III isolates the pipe, IV compensates leakage.
        void StepEdValve(){
            if(Observer39||Emergency)return;
            if(Ermak&&edValve==2)brake=Unit(brake+StepSeconds*.002f);
            else if(edValve==2)brake=Unit(brake-StepSeconds*.006f);
            if(edValve>=4)brake=Unit(brake+StepSeconds*(edValve==4?(EdEpt&&!Ermak?.32f:.16f):.69f));
        }
        internal bool EdRearCab { get; private set; }

        internal bool SwitchEdCab()
        {
            if (!Ed || LeavingShed72 || !Stopped || Power != 0 || Observer39 || Emergency || !DoorsLocked || Finished)
                return false;
            EdRearCab = !EdRearCab;
            SetReverser(EdRearCab ? -1 : 1);
            return true;
        }

        public bool Ed=>Formation!=null&&Formation.Ed;
        internal int LiveMotors {get;private set;}
        // Approximation of rheostat steps, 4 x 235 kW per powered car.
        static readonly float[] effort301={0,.16f,.38f,.59f,.81f,1};
        internal float EdDemand=>effort301[Ed301.Notch(EffectiveTraction)];
        float EdForce=>LiveMotors*77500f;
        // Electrical braking blends out at low speed. The air brake makes up
        // the balance of the requested effort, including loss of line contact.
        internal float ElectricalFraction=>Ed&&ContactA&&!Emergency?
            Math.Min(.65f,Unit((Kmh-8)/23)*.65f)*LiveMotors/(Formation.Code.Length/2):0;
        internal float EdCurrent=>ContactA?Math.Min(1,Math.Max(EdDemand*Grip78.PullRatio,ElectricalFraction*BrakeCylinder))*345:0;
        // Elapsed seconds at each of the existing stops, local service 6201.
        static readonly int[] due301={12,166,324,510};
        internal int EdDue=>due301[stop];
        internal PantographGeometry35.ContactSample Shoe301(int i,float centre,float travel)=>
            Studio79!=null?Studio79.Contact(centre-Formation.Offset(i)-Stretch76(i),travel,Ed301.Pivot,i==Formation.Count-2?-Ed301.Shoe:Ed301.Shoe):
            PantographGeometry35.ContactAt(JourneyId.Meet707,centre-Formation.Offset(i)-Stretch76(i),travel,WireEnd,Diverging,Ed301.Pivot,i==Formation.Count-2?-Ed301.Shoe:Ed301.Shoe);
        bool CheckEdContact(){
            LiveMotors=liveCars78=0;
            if(raiseA&&pantoA>=PantographTicks-1)
                for(int i=0;i<Formation.Count;i++)
                    if(Formation.Car(i)=='R'&&Shoe301(i,Position,1).InContact){LiveMotors++;liveCars78|=1<<(i+1);}
            return LiveMotors>0;
        }
    }
}
