using System;
using UnityEngine;
namespace RailSim
{
    public sealed partial class NorthLine
    {
        const string LiveFpsKey34="Northline.ShowLiveFPS.v1";
        readonly LiveFps34 liveFps34=new LiveFps34();
        public bool ShowLiveFPS {get;private set;}
        public string LiveFpsText34 {get;private set;}="— FPS";
        int lastLiveFps34=-2;
        void ClearLive34(){liveFps34.Boundary();lastLiveFps34=-2;LiveFpsText34="— FPS";}
        void SampleLive34(double dt){
            if(!ShowLiveFPS||!liveFps34.Add(dt))return;
            double f=liveFps34.Actual;
            int bucket=f<1?0:f>=999.5?1000:(int)Math.Round(f,MidpointRounding.AwayFromZero);
            if(bucket==lastLiveFps34)return;lastLiveFps34=bucket;
            LiveFpsText34=bucket==0?"<1 FPS":bucket==1000?"1k+ FPS":bucket.ToString(System.Globalization.CultureInfo.InvariantCulture)+" FPS";
        }
        public void ToggleLiveFPS34(){
            ShowLiveFPS=!ShowLiveFPS;PlayerPrefs.SetInt(LiveFpsKey34,ShowLiveFPS?1:0);PlayerPrefs.Save();ClearLive34();
        }
        const string AdaptiveKey="Northline.AdaptiveGraphics.v1";
        readonly PerformanceMeter meter=new PerformanceMeter();
        readonly LoadGovernor governor=new LoadGovernor();
        readonly FrameTiming[] timingBuffer=new FrameTiming[1];
        bool unfocused,suspended;double nextDisplayPoll,displayHz;
        public bool Adaptive{get;private set;}
        public int RenderPressure=>governor.Pressure;
        readonly MobileDisplay screenRequest34=new MobileDisplay();
        void ApplyDisplay34(){screenRequest34.Apply(FrameCap);}
        void DisplayForeground34(){screenRequest34.SetForeground(!unfocused&&!suspended);}
        static double UnityReportedHz34()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return Screen.currentResolution.refreshRateRatio.value;
#else
            return 0; // Do not assume a refresh divisor on the desktop.
#endif
        }
        void InitialPerformance(){ShowLiveFPS=PlayerPrefs.GetInt(LiveFpsKey34,1)!=0;Adaptive=PlayerPrefs.GetInt(AdaptiveKey,0)!=0;}
        double ReportedCadence34(){
            double h=screenRequest34.State.ActiveHz;
            return h>1 && h<1000?h:UnityReportedHz34();
        }
        public void RetryDisplay34(){ApplyDisplay34();}
        static string Rates34(string raw){
            if(string.IsNullOrEmpty(raw))return "Нет списка режимов";
            var rates=new System.Collections.Generic.List<double>();foreach(var word in raw.Split(',')){
                if(word.IndexOf('*')>=0)continue;
                if(double.TryParse(word.Trim(),System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out var h)&&h>1&&!double.IsInfinity(h)&&!rates.Contains(h))rates.Add(h);
            }
            if(rates.Count==0)return "Нет данных для текущего разрешения";
            rates.Sort();var b=new System.Text.StringBuilder();
            for(int i=0;i<rates.Count;i++){if(i==6){b.Append(" / …");break;}if(i>0)b.Append(" / ");b.Append(rates[i].ToString("0.##",System.Globalization.CultureInfo.InvariantCulture));}
            return b.Append(" Гц").ToString();
        }
        public string DisplayDetail34(int row){
            var s=screenRequest34.State;
            string Hz(double h)=>h>1&&h<1000?h.ToString("0.##",System.Globalization.CultureInfo.InvariantCulture)+" Гц":"нет данных";
            switch(row){
                case 0:return FrameCap+" FPS · заданный предел, не замер";
                case 1:return s.ModeHz>0?Hz(s.ModeHz)+" · режим "+s.ModeId:"Android не сообщил режим";
                case 2:return s.ActiveHz>0?Hz(s.ActiveHz)+" · Android Display":UnityReportedHz34()>0?Hz(UnityReportedHz34())+" · Unity Screen":"Частота не сообщена";
                case 3:switch(s.Status){
                    case DisplayRequestStatus34.WindowMode:return s.WindowModeId!=s.ChosenModeId?
                        "Запрос "+Hz(s.ChosenHz)+" · окно: режим "+s.WindowModeId:"Запрошен режим "+s.ChosenModeId+" · "+Hz(s.ChosenHz);
                    case DisplayRequestStatus34.WindowRate:return s.WindowRate>0&&Math.Abs(s.WindowRate-s.ChosenHz)>.4?
                        "Запрос "+Hz(s.ChosenHz)+" · окно: "+Hz(s.WindowRate):"Пожелание окна: "+Hz(s.ChosenHz);
                    case DisplayRequestStatus34.NoSameSizeMode:return "Совместимый режим не найден";
                    case DisplayRequestStatus34.Background:return "Окно в фоне: запрос снят";
                    case DisplayRequestStatus34.Pending:return "Ожидается ответ окна Android";
                    case DisplayRequestStatus34.Error:return "Окно не приняло запрос";
                    default:return "Доступно только на Android";}
                case 4:return Rates34(s.SupportedModes);
                default:
                    string power=s.PowerSave.HasValue?(s.PowerSave.Value?"экономия вкл.":"экономия выкл."):"экономия: нет данных";
                    string temp=s.ThermalStatus<0?"нет данных":s.ThermalStatus==0?"без огранич.":s.ThermalStatus<3?"умеренный":"высокий";
                    return power+" · нагрев: "+temp;
            }
        }
        void ResetPerformance()
        {
            displayHz=ReportedCadence34();nextDisplayPoll=Time.realtimeSinceStartupAsDouble+3;
            governor.Configure(Adaptive,FrameCap,displayHz);meter.Boundary(true);ClearLive34();
            sky.Apply(Ultra,0);
        }
        void StopPerformance(bool clear=false){ClearLive34();meter.Boundary(clear);governor.BreakEvidence();}
        void PollPerformance()
        {
            screenRequest34.Poll();
            if(Page!=ScreenMode.Running || unfocused || suspended)return;
            double now=Time.realtimeSinceStartupAsDouble;
            if(now>=nextDisplayPoll)
            {
                nextDisplayPoll=now+3;double hz=ReportedCadence34();
                if(Math.Abs(hz-displayHz)>.25){ResetPerformance();return;}
            }
            double dt=meter.Frame(now);SampleLive34(dt);
            if(FrameTimingManager.IsFeatureEnabled())
            {
                if(FrameTimingManager.GetLatestTimings(1,timingBuffer)>0)
                {var c=timingBuffer[0];meter.Native(c.frameStartTimestamp,c.cpuMainThreadFrameTime,c.gpuFrameTime);}
                FrameTimingManager.CaptureFrameTimings();
            }
            if(governor.Frame(dt))sky.Apply(Ultra,governor.Pressure);
        }
        public void ToggleAdaptive()
        {
            Adaptive=!Adaptive;PlayerPrefs.SetInt(AdaptiveKey,Adaptive?1:0);PlayerPrefs.Save();
            // The chosen profile is global, not an ephemeral setting in an active journey.
            ResetPerformance();
        }
        public string ProfileName=>Ultra?"Ультра":"Стандарт";
        public string BudgetName=>RenderPressure==0?"Полный":RenderPressure==1?"Умеренный":"Бережный";
        public string PacingNote{get{double h=ReportedCadence34();return h>1?$"ОС: {h:0.##} Гц  ·  расчётный ритм {LoadGovernor.DisplayCadence(FrameCap,h):0.##} FPS":"Ритм дисплея не определён";}}
        static string Percent(TimingStats s,int p)=>s.Count<(p==95?20:100)?"—":(p==95?s.P95:s.P99).ToString("0.0");
        public string PerformanceSummary
        {
            get{var s=meter.Wall.Read();return s.Count==0?"Пока нет замеров активного рейса":$"{s.Fps:0.#} FPS  ·  p95 {Percent(s,95)}  ·  p99 {Percent(s,99)} мс";}
        }
        public string SampleWindow
        {
            get{var s=meter.Wall.Read();return s.Count==0?"Начните или продолжите рейс":$"{s.Count} кадров  ·  среднее {s.Mean:0.0} мс  ·  макс. {s.Worst:0.0} мс";}
        }
        public string NativeTimes(bool cpu)
        {
            var s=(cpu?meter.Main:meter.Gpu).Read();
            return s.Count==0?"Нет данных":$"{s.Mean:0.0} / {Percent(s,95)} / {Percent(s,99)} мс  ·  n={s.Count}";
        }
    }
}
