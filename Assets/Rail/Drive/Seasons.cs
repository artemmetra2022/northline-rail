using System;

namespace RailSim
{
    internal enum Season : byte { Summer, Autumn, Winter, Spring, Auto }

    // Game tuning. Zero losses deliberately preserve dry summer and old simulation fixtures.
    internal readonly struct RailClimate
    {
        internal readonly float Slip, Ice, BrakingLoss;
        internal readonly int Celsius;
        internal float Brake => 1f-BrakingLoss;
        // The advisory curve already assumes less than half the working brake effort.
        internal float AdvisoryFactor => 1f-.5f*BrakingLoss;
        // Adhesion caps effort at the wheel. At partial power the driver can stay
        // below this ceiling. Wire frost affects only electric locomotives.
        internal float Tractive(bool diesel,float command=1f) =>
            Math.Min(command,1f-Slip*.68f)*(diesel?1f:1f-.04f*Ice);

        internal static Season Resolve(int preference,int month)
        {
            if(preference<0 || preference>(int)Season.Auto)return Season.Summer;
            if(preference!=(int)Season.Auto)return (Season)preference;
            return month<3 || month==12?Season.Winter:month<6?Season.Spring:month<9?Season.Summer:Season.Autumn;
        }
        internal static WeatherKind Adapt(Season season,WeatherKind sky)
        {
            if(season==Season.Winter && sky==WeatherKind.Rain)return WeatherKind.Snow;
            if(season==Season.Summer && sky==WeatherKind.Snow)return WeatherKind.Rain;
            return sky;
        }
        internal static WeatherKind Next(Season season,WeatherKind sky)
        {
            var next=WeatherChoice.NextSky(sky);
            return Adapt(season,next)==next?next:WeatherChoice.NextSky(next);
        }
        internal RailClimate(Season season,WeatherChoice choice,WeatherFrame frame)
        {
            bool winter=season==Season.Winter,autumn=season==Season.Autumn,spring=season==Season.Spring;
            bool snow=choice.Sky==WeatherKind.Snow;
            int day=winter?-7:autumn?9:spring?7:23;
            int cooling=choice.Hour==DayPart.Night?6:choice.Hour==DayPart.Dusk?3:0;
            Celsius=(snow?Math.Min(day,-1):day)-cooling-(choice.Sky==WeatherKind.Rain?3:choice.Sky==WeatherKind.Cloud?1:0);
            float wet=Math.Max(frame.Wet,choice.Sky==WeatherKind.Fog?.42f:0);
            float fall=snow?frame.Rain:0;
            float thaw=spring?.04f:0;
            float leaves=autumn?.035f+.105f*wet:0;
            Ice=winter?.46f+.54f*fall:Celsius<=0?.55f*fall+.35f*wet:0;
            Slip=Math.Min(.38f,thaw+leaves+.115f*wet+.095f*fall+(winter?.17f:0));
            BrakingLoss=Math.Min(.25f,.72f*Slip);
        }
    }
}
