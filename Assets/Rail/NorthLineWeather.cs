using UnityEngine;
namespace RailSim
{
    public sealed partial class NorthLine
    {
        const string WeatherPrefs="Northline.Environment.v1";
        readonly Atmosphere atmosphere=new Atmosphere();
        public WeatherChoice Conditions=>atmosphere.Choice;
        internal float CabPrecip39=>atmosphere.Frame.Rain;
        bool lastSnow39;internal bool CabSnow39 {get{if(Conditions.Sky==WeatherKind.Snow)lastSnow39=true;else if(Conditions.Sky==WeatherKind.Rain)lastSnow39=false;return lastSnow39;}}
        public bool WipersActive=>cab.WipersEnabled;
        public static string WeatherName(WeatherKind s)=>s==WeatherKind.Fog?"Туман":s==WeatherKind.Snow?"Снег":s==WeatherKind.Rain?"Дождь":s==WeatherKind.Cloud?"Пасмурно":"Ясно";
        public static string HourName(DayPart t)=>t==DayPart.Night?"Ночь":t==DayPart.Dusk?"Вечер":"День";
        public static string LampName(LampMode m)=>m==LampMode.On?"Вкл.":m==LampMode.Off?"Выкл.":"Авто";
        public string EnvironmentSummary=>WeatherName(Conditions.Sky)+"  ·  "+HourName(Conditions.Hour);
        void InitialWeather(){int p=PlayerPrefs.GetInt(WeatherPrefs,0);atmosphere.Set(WeatherChoice.TryUnpack(p,out var c)?c:default,true);}
        WeatherSnapshot WeatherForNew(){var w=atmosphere.Snapshot();w.Glass=null;w.Deposit=0;return w;}
        void RestoreWeather(WeatherSnapshot snapshot)
        {
            atmosphere.Restore(snapshot);
            int p=PlayerPrefs.GetInt(WeatherPrefs,snapshot.Choice.Packed);
            if(WeatherChoice.TryUnpack(p,out var c))atmosphere.Set(c); // menu choice wins; gradients transition from saved frame
        }
        void Choose(WeatherChoice c)
        {
            if(InStorm40){c.Sky=WeatherKind.Rain;c.Hour=DayPart.Night;atmosphere.Set(c);return;}
            atmosphere.Set(c);if(!InPractice31){PlayerPrefs.SetInt(WeatherPrefs,c.Packed);PlayerPrefs.Save();}
            if(Page==ScreenMode.Paused && (CanCapture||ActivePractice31))SaveNow();else MarkCheckpointSoon();
        }
        public void NextWeather(){var c=Conditions;c.Sky=WeatherChoice.NextSky(c.Sky);Choose(c);}
        public void NextHour(){var c=Conditions;c.Hour=(DayPart)(((int)c.Hour+1)%3);Choose(c);}
        public void NextStationLamps(){var c=Conditions;c.Stations=(LampMode)(((int)c.Stations+1)%3);Choose(c);}
        public void ToggleHeadlamps(){var c=Conditions;c.HeadOff=!c.HeadOff;Choose(c);}
        public void ToggleCabLamp(){var c=Conditions;c.CabOn=!c.CabOn;Choose(c);}
        public void ToggleWeatherWipers(){cab.ToggleWipers();if(Page==ScreenMode.Paused && (CanCapture||ActivePractice31))SaveNow();else MarkCheckpointSoon();}
    }
}
