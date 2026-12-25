// Frozen v0.2.7 numerical oracle. Not included in Unity Player.
using System;
namespace RailSim
{
    internal sealed class ReferenceGlass
    {
        public const int Cells=GlassKinematics.Cols*GlassKinematics.Rows;
        readonly byte[] film=new byte[Cells];public int Revision{get;private set;}
        public bool Visible{get;private set;}public float Deposit{get;private set;}
        public byte Cell(int x,int y)=>film[y*GlassKinematics.Cols+x];
        public static bool ValidMap(string s)
        {
            if(s==null)return true;if(s.Length!=(Cells+2)/3*4)return false;
            try{var b=Convert.FromBase64String(s);return b.Length==Cells&&Array.Exists(b,v=>v!=0)&&Convert.ToBase64String(b)==s;}catch(FormatException){return false;}
        }
        internal string RecordMap()=>Visible?Convert.ToBase64String(film):null;
        internal void Restore(string s,float deposit)
        {
            if(!ValidMap(s))throw new ArgumentException("Invalid glass map");Array.Clear(film,0,Cells);
            if(s!=null)Convert.FromBase64String(s).CopyTo(film,0);
            Deposit=deposit;Visible=Array.Exists(film,b=>b>0);Revision++;
        }
        void Erase(float degrees)
        {
            GlassKinematics.Blade(degrees,out float ax,out float ay,out float bx,out float by);
            float dx=bx-ax,dy=by-ay,den=dx*dx+dy*dy;
            const int w=GlassKinematics.Cols,h=GlassKinematics.Rows;const float radius=.032f;
            float ux=2*GlassKinematics.HalfWidth/w,uy=GlassKinematics.Height/h;
            int x0=Math.Max(0,(int)((Math.Min(ax,bx)+GlassKinematics.HalfWidth-radius)/ux)-1);
            int x1=Math.Min(w-1,(int)((Math.Max(ax,bx)+GlassKinematics.HalfWidth+radius)/ux)+1);
            int y0=Math.Max(0,(int)((Math.Min(ay,by)-radius)/uy)-1),y1=Math.Min(h-1,(int)((Math.Max(ay,by)+radius)/uy)+1);
            for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++)
            {
                float px=(x+.5f)*ux-GlassKinematics.HalfWidth-ax,py=(y+.5f)*uy-ay;
                float k=Atmosphere.Unit((px*dx+py*dy)/den);px-=k*dx;py-=k*dy;
                if(px*px+py*py<=radius*radius)film[y*w+x]=0;
            }
        }
        public void Step(float dt,float rain,float oldPhase,bool wipers)
        {
            if(dt<=0)return; // A parked blade does not clean a whole region.
            if(!Visible && rain<=.015f){Deposit=0;return;}
            float total=Deposit+dt*(rain>0.015f?54f*rain:-14f);
            int amount=(int)total;Deposit=total-amount;
            bool touched=false;
            if(amount!=0)
            {
                for(int i=0;i<film.Length;i++){int b=Math.Max(0,Math.Min(255,film[i]+amount));if(b!=film[i]){film[i]=(byte)b;touched=true;}}
            }
            if((Visible || amount>0) && (wipers || oldPhase>0))
            {
                // Step the swept interval, including sin² reversals and parking.
                float length=Math.Min(dt*GlassKinematics.Rate,wipers?1:1-oldPhase);
                int n=Math.Max(1,(int)Math.Ceiling(length*112));
                for(int i=0;i<=n;i++)Erase(GlassKinematics.Degrees(oldPhase+length*i/n));
                touched=true;
            }
            if(touched){Visible=false;for(int i=0;i<film.Length;i++)if(film[i]>0){Visible=true;break;}Revision++;}
        }
    }
    internal sealed class ReferenceAtmosphere
    {
        public WeatherChoice Choice{get;private set;} public WeatherFrame Frame{get;private set;}
        public readonly ReferenceGlass Glass=new ReferenceGlass();public float RainTime{get;private set;}
        public static float Unit(float x)=>Math.Max(0,Math.Min(1,x));
        public static float Smooth(float x){x=Unit(x);return x*x*(3-2*x);}
        public static WeatherFrame Target(WeatherChoice c)=>new WeatherFrame{Cloud=c.Sky==WeatherKind.Rain?1:c.Sky==WeatherKind.Cloud?.76f:0,
            Rain=c.Sky==WeatherKind.Rain?1:0,Dusk=c.Hour==DayPart.Dusk?1:0,Night=c.Hour==DayPart.Night?1:0,Wet=c.Sky==WeatherKind.Rain?1:0};
        public void Set(WeatherChoice c,bool snap=false){if(!c.Valid)throw new ArgumentException("Weather choice");Choice=c;if(snap)Frame=Target(c);}
        static float Towards(float a,float b,float k){float v=a+(b-a)*k;return Math.Abs(v-b)<.00025f?b:v;}
        public void Step(float skyDt,float effectDt,float beforeSweep,bool wipers)
        {
            if(skyDt<0||effectDt<0)return;var a=Frame;var b=Target(Choice);float k=1-(float)Math.Exp(-skyDt*.57);
            a.Cloud=Towards(a.Cloud,b.Cloud,k);a.Rain=Towards(a.Rain,b.Rain,k);a.Dusk=Towards(a.Dusk,b.Dusk,k);a.Night=Towards(a.Night,b.Night,k);
            a.Wet=Towards(a.Wet,b.Wet,1-(float)Math.Exp(-skyDt*(b.Wet>a.Wet?.14:.042)));Frame=a;
            if(effectDt>0){RainTime=(RainTime+effectDt)%4096;Glass.Step(effectDt,a.Rain,beforeSweep,wipers);}
        }
        public WeatherSnapshot Snapshot()=>new WeatherSnapshot{Choice=Choice,Frame=Frame,RainTime=RainTime,Deposit=Glass.Deposit,Glass=Glass.RecordMap()};
        public void Restore(WeatherSnapshot s){if(!s.Valid)throw new ArgumentException("Atmosphere snapshot");Choice=s.Choice;Frame=s.Frame;RainTime=s.RainTime;Glass.Restore(s.Glass,s.Deposit);}
    }
}
