using System;
namespace RailSim
{
    public enum WeatherKind:byte{Clear,Cloud,Rain,Snow,Fog}
    public enum DayPart:byte{Day,Dusk,Night}
    public enum LampMode:byte{Auto,On,Off}
    public struct WeatherChoice
    {
        public WeatherKind Sky; public DayPart Hour; public LampMode Stations;
        public bool HeadOff,CabOn;
        public bool Valid=> (byte)Sky<=(byte)WeatherKind.Fog && (byte)Hour<=2 && (byte)Stations<=2;
        public static WeatherKind NextSky(WeatherKind sky) =>
            sky==WeatherKind.Fog ? WeatherKind.Clear : (WeatherKind)((int)sky+1);

        // Station mode 3 was unused. In fog the low two bits carry the station mode,
        // keeping all existing choices and the single-byte save layout intact.
        public int Packed => (Sky==WeatherKind.Fog ? 48 | (int)Stations : (int)Sky | ((int)Stations<<4))
            | ((int)Hour<<2) | (HeadOff?64:0) | (CabOn?128:0);

        public static bool TryUnpack(int value,out WeatherChoice c)
        {
            int lamps=(value>>4)&3;
            c=new WeatherChoice
            {
                Sky=lamps==3 ? WeatherKind.Fog : (WeatherKind)(value&3),
                Hour=(DayPart)((value>>2)&3),
                Stations=(LampMode)(lamps==3 ? value&3 : lamps),
                HeadOff=(value&64)!=0,
                CabOn=(value&128)!=0
            };
            return value>=0 && value<=255 && c.Valid;
        }
    }
    public struct WeatherFrame
    {
        public float Cloud,Rain,Dusk,Night,Wet;
        public bool Valid=>Unit(Cloud)&&Unit(Rain)&&Unit(Dusk)&&Unit(Night)&&Unit(Wet)&&Dusk+Night<=1.0001f;
        static bool Unit(float f)=>Trip.Between(f,0,1);
        public bool Same(WeatherFrame a)=>Cloud==a.Cloud&&Rain==a.Rain&&Dusk==a.Dusk&&Night==a.Night&&Wet==a.Wet;
        public float Darkness=>Math.Min(1,Night+Dusk*.46f+Cloud*.085f);
        public float LampPower(LampMode m)=>m==LampMode.On?1:m==LampMode.Off?0:Atmosphere.Smooth((Darkness-.15f)/.46f);
        public float SunPower=>Math.Max(.085f,1.55f*(1-.59f*Cloud)*(1-.55f*Dusk-.935f*Night));
        public float FogNear(bool ultra)=>(ultra?240:140)*(1-.69f*Rain-.13f*Cloud);
        public float FogFar(bool ultra)=>(ultra?1250:680)*(1-.55f*Rain-.11f*Cloud-.06f*Night);
    }
    public struct WeatherSnapshot
    {
        public WeatherChoice Choice;public WeatherFrame Frame;
        public float RainTime,Deposit;public string Glass;
        public bool Valid=>Choice.Valid&&Frame.Valid&&Trip.Between(RainTime,0,4096)&&Trip.Between(Deposit,-.999999f,.999999f)&&WindGlass.ValidMap(Glass);
    }
    public static class GlassKinematics
    {
        public const int Cols=32,Rows=12;public const float HalfWidth=.62f,Height=.529f,Tilt=19;
        public const float Pivot=.46f,JointY=.0577f,BladeY=.014f,HalfBlade=.445f,Rate=.62f;
        public static float PhaseAfter(float old,bool on,float dt)
        {
            if(dt<=0||(!on&&old==0))return old;
            float p=old+Math.Max(0,dt)*Rate;if(p>=1)return on?p-(float)Math.Floor(p):0f;return p;
        }
        public static float Degrees(float phase){float s=(float)Math.Sin(Math.PI*phase);return 50f*s*s;}
        // Left pane physical XY; right is mirrored. The arm is a linkage in the
        // actual inclined glass plane. The blade counterrotates by 65% of arm angle.
        public static void Blade(float angle,out float ax,out float ay,out float bx,out float by)
        {
            double a=angle*Math.PI/180,b=.35*a;
            float jx=-Pivot+(float)(Pivot*Math.Cos(a)-JointY*Math.Sin(a));
            float jy=(float)(Pivot*Math.Sin(a)+JointY*Math.Cos(a));
            float mx=jx-(float)Math.Sin(b)*BladeY,my=jy+(float)Math.Cos(b)*BladeY;
            float dx=(float)Math.Cos(b)*HalfBlade,dy=(float)Math.Sin(b)*HalfBlade;
            ax=mx-dx;ay=my-dy;bx=mx+dx;by=my+dy;
        }
    }
    public sealed class WindGlass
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
        // The wiper mostly revisits already-clear texels. Cache exact old cell
        // centres once and skip zero cells before projection. Preserve the final
        // capsule test, its operation order and the physical blade path.
        static readonly float[] cellX=Centres(true),cellY=Centres(false);
        static float[] Centres(bool horizontal)
        {
            int n=horizontal?GlassKinematics.Cols:GlassKinematics.Rows;
            float size=horizontal?2*GlassKinematics.HalfWidth/n:GlassKinematics.Height/n;
            var a=new float[n];for(int i=0;i<n;i++)a[i]=(i+.5f)*size-(horizontal?GlassKinematics.HalfWidth:0);
            return a;
        }
        bool Erase(float degrees)
        {
            GlassKinematics.Blade(degrees,out float ax,out float ay,out float bx,out float by);
            float dx=bx-ax,dy=by-ay,den=dx*dx+dy*dy;
            const int w=GlassKinematics.Cols,h=GlassKinematics.Rows;const float radius=.032f;
            float ux=2*GlassKinematics.HalfWidth/w,uy=GlassKinematics.Height/h;
            int x0=Math.Max(0,(int)((Math.Min(ax,bx)+GlassKinematics.HalfWidth-radius)/ux)-1);
            int x1=Math.Min(w-1,(int)((Math.Max(ax,bx)+GlassKinematics.HalfWidth+radius)/ux)+1);
            int y0=Math.Max(0,(int)((Math.Min(ay,by)-radius)/uy)-1),y1=Math.Min(h-1,(int)((Math.Max(ay,by)+radius)/uy)+1);
            bool changed=false;
            // Each horizontal cross-section of a capsule is convex. Use conservative
            // strip/box bounds and the original float distance test at BOTH ends.
            // Every cell between those two accepted centres is inside as well.
            float yMin=Math.Min(ay,by)-radius-.00001f,yMax=Math.Max(ay,by)+radius+.00001f;
            float strip=dy>.005f?(radius*(Math.Abs(dx)+Math.Abs(dy))+.00001f)/dy:0;
            for(int y=y0;y<=y1;y++)
            {
                float cy=cellY[y];if(cy<yMin || cy>yMax)continue;
                int left=x0,right=x1;float ry=cy-ay,pydy=ry*dy;
                if(dy>.005f)
                {
                    float mid=ax+ry*dx/dy+GlassKinematics.HalfWidth;
                    left=Math.Max(left,(int)((mid-strip)/ux)-1);
                    right=Math.Min(right,(int)((mid+strip)/ux)+1);
                }
                while(left<=right && !Inside(cellX[left]-ax,ry,pydy,dx,dy,den))left++;
                while(right>left && !Inside(cellX[right]-ax,ry,pydy,dx,dy,den))right--;
                int row=y*w;for(int x=left;x<=right;x++)if(film[row+x]!=0){film[row+x]=0;changed=true;}
            }
            return changed;
        }
        static bool Inside(float px,float py,float pydy,float dx,float dy,float den)
        {
            float k=(px*dx+pydy)/den;k=k<0?0:k>1?1:k;
            px-=k*dx;py-=k*dy;return px*px+py*py<=.032f*.032f;
        }
        public void Step(float dt,float rain,float oldPhase,bool wipers)
        {
            if(dt<=0)return; // A parked blade does not clean a whole region.
            if(!Visible && rain<=.015f){Deposit=0;return;}
            float total=Deposit+dt*(rain>0.015f?54f*rain:-14f);
            int amount=(int)total;Deposit=total-amount;
            bool touched=false;
            if(amount>0)
            {
                int limit=255-amount;
                for(int i=0;i<film.Length;i++){int b=film[i];if(b!=255){film[i]=(byte)(b>limit?255:b+amount);touched=true;}}
            }
            else if(amount<0)
            {
                for(int i=0;i<film.Length;i++){int b=film[i];if(b!=0){film[i]=(byte)(b<(-amount)?0:b+amount);touched=true;}}
            }
            if((Visible || amount>0) && (wipers || oldPhase>0))
            {
                // Step the swept interval, including sin² reversals and parking.
                float length=Math.Min(dt*GlassKinematics.Rate,wipers?1:1-oldPhase);
                int n=Math.Max(1,(int)Math.Ceiling(length*112));
                for(int i=0;i<=n;i++)touched|=Erase(GlassKinematics.Degrees(oldPhase+length*i/n));
            }
            if(touched){Visible=false;for(int i=0;i<film.Length;i++)if(film[i]>0){Visible=true;break;}Revision++;}
        }
    }
    public sealed class Atmosphere
    {
        public WeatherChoice Choice{get;private set;} public WeatherFrame Frame{get;private set;}
        public readonly WindGlass Glass=new WindGlass();public float RainTime{get;private set;}
        public static float Unit(float x)=>Math.Max(0,Math.Min(1,x));
        public static float Smooth(float x){x=Unit(x);return x*x*(3-2*x);}
        public static WeatherFrame Target(WeatherChoice c)=>new WeatherFrame{Cloud=(c.Sky==WeatherKind.Rain||c.Sky==WeatherKind.Snow)?1:c.Sky==WeatherKind.Fog?.93f:c.Sky==WeatherKind.Cloud?.76f:0,
            Rain=c.Sky==WeatherKind.Rain||c.Sky==WeatherKind.Snow?1:0,Dusk=c.Hour==DayPart.Dusk?1:0,Night=c.Hour==DayPart.Night?1:0,Wet=c.Sky==WeatherKind.Rain?1:c.Sky==WeatherKind.Snow?.26f:0};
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
