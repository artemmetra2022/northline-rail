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
        public string EnvironmentSummary=>SeasonName(ActiveSeason)+"  ·  "+WeatherName(Conditions.Sky)+"  ·  "+HourName(Conditions.Hour);
        const string SeasonPrefs="Northline.Season.v1";
        internal Season SelectedSeason {get;private set;}
        Season localSeason;
        internal Season ActiveSeason => InStorm40 ? Season.Summer : localSeason;
        internal RailClimate CurrentClimate => new RailClimate(ActiveSeason,Conditions,atmosphere.Frame);
        internal static string SeasonName(Season s)=>s==Season.Spring?"Весна":s==Season.Summer?"Лето":
            s==Season.Autumn?"Осень":s==Season.Winter?"Зима":"Авто";
        void InitialWeather()
        {
            int p=PlayerPrefs.GetInt(WeatherPrefs,0);
            if(!WeatherChoice.TryUnpack(p,out var c))c=default;
            // Keep the landscape of older installations unless snow was explicitly selected.
            int pref=PlayerPrefs.GetInt(SeasonPrefs,c.Sky==WeatherKind.Snow?(int)Season.Winter:0);
            SelectedSeason=pref>=0&&pref<=(int)Season.Auto?(Season)pref:Season.Summer;
            localSeason=RailClimate.Resolve((int)SelectedSeason,System.DateTime.Now.Month);
            c.Sky=RailClimate.Adapt(localSeason,c.Sky);
            atmosphere.Set(c,true);
        }
        void RefreshCalendar()
        {
            localSeason=RailClimate.Resolve((int)SelectedSeason,System.DateTime.Now.Month);
            AdaptSky();
        }
        void AdaptSky()
        {
            var c=Conditions;
            c.Sky=RailClimate.Adapt(ActiveSeason,c.Sky);
            atmosphere.Set(c);
        }
        internal void SelectSeason(Season season)
        {
            if(InStorm40 || season>Season.Auto)return;
            SelectedSeason=season;
            RefreshCalendar();
            if(InPractice31)RememberPracticeSeason();
            else PlayerPrefs.SetInt(SeasonPrefs,(int)season);
            Choose(Conditions);
        }
        string PracticeSeasonKey=>SeasonPrefs+"."+PracticeMode;
        void RememberPracticeSeason()
        {
            PlayerPrefs.SetInt(PracticeSeasonKey,(int)SelectedSeason);
            PlayerPrefs.Save();
        }
        void RestorePracticeSeason()
        {
            int value=PlayerPrefs.GetInt(PracticeSeasonKey,(int)SelectedSeason);
            if(value>=0&&value<=(int)Season.Auto)SelectedSeason=(Season)value;
            RefreshCalendar();
        }
        WeatherSnapshot WeatherForNew(){var w=atmosphere.Snapshot();w.Glass=null;w.Deposit=0;return w;}
        void RestoreWeather(WeatherSnapshot snapshot)
        {
            atmosphere.Restore(snapshot);
            int p=PlayerPrefs.GetInt(WeatherPrefs,snapshot.Choice.Packed);
            if(WeatherChoice.TryUnpack(p,out var c))atmosphere.Set(c);
            AdaptSky(); // menu choice wins; gradients transition from saved frame
        }
        void Choose(WeatherChoice c)
        {
            if(InStorm40){c.Sky=WeatherKind.Rain;c.Hour=DayPart.Night;atmosphere.Set(c);return;}
            atmosphere.Set(c);if(!InPractice31){PlayerPrefs.SetInt(WeatherPrefs,c.Packed);PlayerPrefs.Save();}
            if(Page==ScreenMode.Paused && (CanCapture||ActivePractice31))SaveNow();else MarkCheckpointSoon();
        }
        public void NextWeather(){var c=Conditions;c.Sky=RailClimate.Next(ActiveSeason,c.Sky);Choose(c);}
        public void NextHour(){var c=Conditions;c.Hour=(DayPart)(((int)c.Hour+1)%3);Choose(c);}
        public void NextStationLamps(){var c=Conditions;c.Stations=(LampMode)(((int)c.Stations+1)%3);Choose(c);}
        public void ToggleHeadlamps(){var c=Conditions;c.HeadOff=!c.HeadOff;Choose(c);}
        public void ToggleCabLamp(){var c=Conditions;c.CabOn=!c.CabOn;Choose(c);}
        public void ToggleWeatherWipers(){cab.ToggleWipers();if(Page==ScreenMode.Paused && (CanCapture||ActivePractice31))SaveNow();else MarkCheckpointSoon();}
    }
}
