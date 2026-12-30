using System;

namespace RailSim
{
    // Coordinates in the rigid coach body. Positive Z always points towards the engine,
    // including return trips. Slots are physical car indices in a mixed consist.
    internal sealed class CoachPath48
    {
        readonly int[] slots;
        internal readonly bool Double;
        internal readonly int Count;
        internal int Car {get;private set;}
        internal readonly bool Continuous;
        internal float Half=>Car==0||Car==Count-1?11.05f:11.029375f;
        internal bool Upper {get;private set;}
        internal float X {get;private set;}
        internal float Z {get;private set;}
        internal int Slot=>slots==null?Car:slots[Car];
        internal float End=>!Double?10.58f:Upper?7.34f:8.21f;
        internal bool AtDoor=>Math.Abs(Z)>=End-1.6f;
        internal int Adjacent{
            get{
                if(!AtDoor)return -1;
                int next=Car+(Z>0?-1:1);
                if(next<0||next>=Count)return -1;
                return slots==null||Math.Abs(slots[next]-Slot)==1?next:-1;
            }
        }
        internal CoachPath48(bool twoLevels,int count,int[] indices=null,bool continuous=false){
            Continuous=continuous&&!twoLevels;
            Double=twoLevels;Count=count;slots=indices;
        }
        internal float Lateral=>X+(!Double?0:Upper?1.02f:-1.03f);
        internal float Eye{
            get{
                if(!Double)return 2.86f;
                if(Upper)return 4.39f;
                // Lower deck rises to the entrance landings on both ends.
                return 1.88f+.82f*Math.Min(1,Math.Max(0,(Math.Abs(Z)-6.96f)/.82f));
            }
        }
        internal void Move(float dx,float dz){
            float width=Double?.22f:.14f;
            X=Math.Max(-width,Math.Min(width,X+dx));
            if(!Continuous){Z=Math.Max(-End,Math.Min(End,Z+dz));return;}
            Z+=dz;
            while(Z>Half&&Car>0){Z-=Half;Car--;Z-=Half;}
            while(Z< -Half&&Car<Count-1){Z+=Half;Car++;Z+=Half;}
            if(Car==0)Z=Math.Min(Z,4.45f);
            if(Car==Count-1)Z=Math.Max(Z,-4.45f);
        }
        internal bool Transfer(bool stairs){
            if(Continuous||!AtDoor)return false;
            if(stairs){
                if(!Double)return false;
                Upper=!Upper;
                Z=Math.Sign(Z)*(End-.65f);
            }else{
                int adjacent=Adjacent;
                if(adjacent<0)return false;
                Car=adjacent;Upper=false;
                Z=-Math.Sign(Z)*(End-.65f);
            }
            X=0;return true;
        }
    }
}
