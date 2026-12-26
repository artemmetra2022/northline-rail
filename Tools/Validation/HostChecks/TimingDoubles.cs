using System;
using UnityEngine;
namespace UnityEngine
{
    internal struct FrameTiming{public ulong frameStartTimestamp;public double cpuMainThreadFrameTime,gpuFrameTime;}
    internal static class FrameTimingManager
    {
        public static bool Enabled;public static FrameTiming Data;public static uint Count;
        public static bool IsFeatureEnabled()=>Enabled;
        public static void CaptureFrameTimings(){}
        public static uint GetLatestTimings(uint n,FrameTiming[] d){d[0]=Data;return Count;}
    }
    internal struct RefreshRatio{public double value;}
    internal struct Resolution{public RefreshRatio refreshRateRatio;}
    internal static class Screen{public static Resolution currentResolution=new Resolution{refreshRateRatio=new RefreshRatio{value=120}};}
}
namespace RailSim
{
    public sealed partial class NorthLine
    {
        static void GraphicsScreen(string path)
        {
            TestViewSettings39(System.IO.Path.Combine(path,"view039"));
            ScreenFpsProof34(System.IO.Path.Combine(path,"new34"));
            PlayerPrefs.D.Clear();var n=Boot(path);var h=new DriverUI();n.ui.Changed=h.Rebuild;h.Initialize(n);
            Assert(h.Sees("Графика")&&!n.Adaptive&&n.RenderPressure==0,"default must be manual");
            h.Tap("Графика");Assert(h.Sees("Ультра")&&h.Sees("Выключена")&&h.Sees("Нет данных")&&h.Sees("физика: 50 Гц"),"menu diagnostics");
            h.Tap("Выключена");Assert(n.Adaptive&&n.Ultra,"opt-in overwrote Ultra");
            h.Tap("60 FPS");Assert(n.FrameCap==120 && h.Sees("120 FPS"),"frame cap did not change");
            h.Tap("Назад");h.Tap("№707 разъезд");h.Tap("Начать рейс");FrameTimingManager.Enabled=true;FrameTimingManager.Count=1;ulong stamp=100;
            void Emit(double dt,bool cpu=true)
            {
                Time.realtimeSinceStartupAsDouble+=dt;
                FrameTimingManager.Data=new FrameTiming{frameStartTimestamp=++stamp,cpuMainThreadFrameTime=cpu?4.25:0,gpuFrameTime=cpu?5.125:0};n.PollPerformance();
            }
            for(int i=0;i<800;i++)Emit(.035);
            Assert(n.RenderPressure==2 && n.Ultra && n.Adaptive && n.FrameCap==120,"adaptive overwrote selection");
            int active=n.meter.Wall.Read().Count;UseFocus(false,n);Emit(600);
            Assert(n.Page==ScreenMode.Paused && active==n.meter.Wall.Read().Count && n.meter.Wall.Read().Worst<36,"suspend entered diagnostics");
            h.Tap("Графика");Assert(h.Sees("Бережный")&&h.Sees("28.6 FPS")&&h.Sees("35.0")&&(h.Sees("4.2") || h.Sees("4.3"))&&h.Sees("5.1"),"frozen capture or real CPU/GPU missing");
            h.Tap("Назад");UseFocus(true,n);h.Tap("Продолжить");Emit(.01);
            Assert(n.meter.Wall.Read().Count==0 && n.RenderPressure==2,"resume polluted samples or changed profile");
            Emit(.6,false);Assert(n.meter.Wall.Read().Worst>599 && n.meter.Main.Read().Count==0,"low FPS hidden or CPU invented");
            n.TogglePause();h.Tap("Графика");h.Tap("Включена");Assert(n.Ultra&&!n.Adaptive&&n.RenderPressure==0,"manual did not restore Ultra");
            h.Tap("Выключена");h.Tap("Назад");h.Tap("В меню");
            var b=Boot(path);var q=new DriverUI();b.ui.Changed=q.Rebuild;q.Initialize(b);Assert(b.Adaptive,"adaptive preference lost on restart");
            q.Tap("Продолжить рейс");Assert(b.Page==ScreenMode.Paused&&b.RenderPressure==0&&b.FrameCap==120&&b.Ultra,"saved transient pressure or wrong cap");
            q.Tap("Графика");Assert(q.Sees("Ультра")&&q.Sees("Включена")&&q.Sees("120 FPS")&&q.Sees("Нет данных"),"restored UI invented history");
            Assert(q.TryCloseGraphics()&&!q.TryCloseGraphics(),"back did not dismiss exactly one dialog");
            q.Tap("120 FPS");Assert(q.Sees("30 FPS") && q.Sees("Пока нет замеров") && !q.Sees("28.6 FPS"),"quick target changed but stale diagnostics remained");
            FrameTimingManager.Enabled=false;FrameTimingManager.Count=0;b.suspended=true;b.PollPerformance();b.suspended=false;
        }
    }
}
