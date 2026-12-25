using System;
using UnityEngine;
namespace RailSim
{
    public sealed partial class NorthLine
    {
        const string AdaptiveKey="Northline.AdaptiveGraphics.v1";
        readonly PerformanceMeter meter=new PerformanceMeter();
        readonly LoadGovernor governor=new LoadGovernor();
        readonly FrameTiming[] timingBuffer=new FrameTiming[1];
        bool unfocused,suspended;double nextDisplayPoll,displayHz;
        public bool Adaptive{get;private set;}
        public int RenderPressure=>governor.Pressure;
        static double MobileDisplay()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return Screen.currentResolution.refreshRateRatio.value;
#else
            return 0; // Do not assume a refresh divisor on the desktop.
#endif
        }
        void InitialPerformance(){Adaptive=PlayerPrefs.GetInt(AdaptiveKey,0)!=0;}
        void ResetPerformance()
        {
            displayHz=MobileDisplay();nextDisplayPoll=Time.realtimeSinceStartupAsDouble+3;
            governor.Configure(Adaptive,FrameCap,displayHz);meter.Boundary(true);
            sky.Apply(Ultra,0);
        }
        void StopPerformance(bool clear=false){meter.Boundary(clear);governor.BreakEvidence();}
        void PollPerformance()
        {
            if(Page!=ScreenMode.Running || unfocused || suspended)return;
            double now=Time.realtimeSinceStartupAsDouble;
            if(now>=nextDisplayPoll)
            {
                nextDisplayPoll=now+3;double hz=MobileDisplay();
                if(Math.Abs(hz-displayHz)>.25){ResetPerformance();return;}
            }
            double dt=meter.Frame(now);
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
        public string PacingNote=>displayHz>0?$"Экран {displayHz:0.##} Гц  ·  расчётный ритм {governor.Cadence:0.##} FPS":"Ритм дисплея не определён";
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
