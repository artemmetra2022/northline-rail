// Native timings are synthetic. Drive the actual pause dialog, A/B controller,
// Daylight, weather, production meter and fleet pause/resume hooks under .NET.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
namespace UnityEngine.UI {sealed class Text:Object {internal string text;internal HorizontalWrapMode horizontalOverflow;internal float lineSpacing;}}
namespace UnityEngine {
    static class GUIUtility {internal static string systemCopyBuffer;}
    struct FrameTiming {internal ulong frameStartTimestamp;internal double cpuMainThreadFrameTime,gpuFrameTime;}
    static class FrameTimingManager {
        internal static double gpu;
        static ulong stamp;
        internal static bool IsFeatureEnabled()=>true;
        internal static int GetLatestTimings(int count,FrameTiming[] data){
            data[0]=new FrameTiming{frameStartTimestamp=++stamp,cpuMainThreadFrameTime=2,gpuFrameTime=gpu};return 1;
        }
        internal static void CaptureFrameTimings(){}
    }
}
namespace RailSim {
    partial class GpuTrial {
        static class SystemInfo {internal const string deviceModel="test";}
        const int Ink=0,Slate=1,Frost=2,Sea=3,Muted=4,Amber=5,Center=6;
        Dictionary<string,Action> keys=new Dictionary<string,Action>();
        bool graphicsPanel,testPanel57;
        GpuTrial game=>this;
        RectTransform Modal(RectTransform p,int height)=>p;
        void Key(RectTransform p,string name,int x,int y,int w,int h,Action click,int bg,int color,int size)=>keys.Add(name,click);
        UnityEngine.UI.Text Label(params object[] o)=>new UnityEngine.UI.Text();
        void Box(params object[] o){}
        void TryCloseGraphics(){}
        void Rebuild(){keys.Clear();TestDialog57(null);}
        void Tap(string name){Rebuild();keys[name]();}
        class Device {public Device State=>this;public double ActiveHz=120;public int ThermalStatus=0;}
        Device screenRequest34=new Device();
        class Layer {public bool FullWidth78,enabled=true;public int Skipped78=>FullWidth78?0:100;public void Hide()=>enabled=false;public void Probe57(bool val)=>enabled=val;}
        partial class Scene:UnityEngine.Object {
            public Layer flora=new Layer(),grass=new Layer();
        }
        Scene world=new Scene();
        readonly Daylight sky=new GameObject("Sky").AddComponent<Daylight>();
        readonly Camera eye=new GameObject("Camera").AddComponent<Camera>();
        enum FleetPage35 {Pause,Driving}
        enum ScreenMode {Paused,Running}
        class Trip {
            public string Kind="test",Engine="test",Journey="test",TargetName="test";
            public Trip Formation=>this;public float Position;public bool Built=true;
        }
        partial class Host:UnityEngine.Object {
            internal FleetPage35 Page=FleetPage35.Pause;
            internal readonly Trip Run=new Trip();
            internal string ViewName="test",Status="";
            internal GpuTrial Owner;
            internal Host ui=>this;
            internal Host link77=>null;
            internal Host feel76=>null;
            internal Host sound=>this;
            internal void Stop(){} internal void Silence(){} internal void ResetSound(){}
            bool Controls,savingIssue;
            void SnapPrevious(){} void Save(bool _){} void Rebuild(){}
        }
        readonly Trip Run=new Trip();
        Host fleet35;
        ScreenMode Page=ScreenMode.Paused;
        int FrameCap=120,RenderPressure,HeatMode64=HeatControl64.Off;
        int ActiveCap61=>FrameCap;
        bool enabled,Adaptive,Eco63,Ultra=true;
        string EnvironmentSummary="day",ProfileName="Ultra",view="cab";
        readonly PerformanceMeter meter=new PerformanceMeter();
        readonly LoadGovernor governor=new LoadGovernor();
        readonly FrameTiming[] timingBuffer=new FrameTiming[1];
        int priorGc65,priorTarget65,session;
        object observed65;
        void ClearLive34(){}
        void TogglePause()=>throw new Exception();
        void Record59(double dt,double cpu,double gpu,float s){if(dt>0)session++;}
        const string Start="Стоя на месте: лес, тени и MSAA · 55 с";
        static void Check(bool b,string label){if(!b)throw new InvalidOperationException(label);}
        double clock;
        void Tick(double dt=.01){
            clock+=dt;Time.unscaledTime=(float)clock;
            sky.Weather(Atmosphere.Target(default),default,fleet35.Run.Position);
            Measure57(meter.Frame(clock),fleet35.Run.Position);
        }
        void CheckProfile(int mode){
            var p=(UniversalRenderPipelineAsset)QualitySettings.renderPipeline;
            Check(p.shadowDistance==(mode==6?88:155)&&p.shadowCascadeCount==2&&p.mainLightShadowmapResolution==2048,"shadow range");
            Check(Math.Abs(p.shadowDistance*p.cascade2Split-155*.205f)<.001f,"near cascade moved");
            Check(p.msaaSampleCount==(mode==7?2:4)&&p.renderScale==1&&eye.farClipPlane==1430,"samples/clip");
            Check(Shader.GlobalFloats39["_NLSurface78"]==1&&eye.data.renderShadows,"surface detail");
            Check(world.grass.enabled&&world.flora.enabled&&world.flora.FullWidth78==(mode==8),"probe changed visibility");
        }
        internal void Test(){
            fleet35=new Host{Owner=this};
            sky.Initialize(eye);sky.Apply(true);badge57=new UnityEngine.UI.Text();
            foreach(int at in new[]{5900,7100}){
                fleet35.Run.Position=at;
                Tap(Start);
                Check(fleet35.Page==FleetPage35.Driving&&Testing57,"start");
                int[] effects={0,8,0,6,0,7,0,7,0,6,0,8,0};
                int frames=0;
                while(Testing57&&frames++<5700){
                    FrameTimingManager.gpu=at==5900?12-Effect57:0;
                    Tick();CheckProfile(effects[pass57]);
                }
                Check(!Testing57&&!moved78&&frames>5400&&session==0,"duration/sampling");
                fleet35.Pause();Tap("Копировать отчёт");
                string result=GUIUtility.systemCopyBuffer;
                Check(result.Contains("13 Обычный вид")&&result.Contains("MSAA ×2")&&result.Contains("Лес: вся полоса")&&
                    result.Contains("Тени 88 м")&&result.Contains("Гц 120–120")&&result.Contains("деревьев до 100"),"report");
                for(int i=0;i<13;i++){
                    var row=passes57[i];
                    Check(row.wall>=3.2&&row.wall<3.22&&(at==7100?row.gpuCount==0:Math.Abs(row.gpu/row.gpuCount-12+effects[i])<.001),"sample");
                }
                Check(at!=7100||result.Contains("GPU —"),"missing GPU");
            }
            foreach(int probe in new[]{6,7,8}){
                Tap(Start);
                for(int i=0;i<3300&&Effect57!=probe;i++)Tick();
                CheckProfile(probe);fleet35.Pause();CheckProfile(0);
                Tap("Продолжить");Tick();CheckProfile(probe);
                fleet35.Pause();Tap("Закончить замер");CheckProfile(0);
                Check(!Testing57&&Results57(false).Contains("не завершено"),"cancel");
            }
            foreach(int reason in new[]{0,1,2,3}){
                Tap(Start);Tick();
                if(reason==0)fleet35.Run.Position+=1;
                if(reason==1)eye.fieldOfView+=3;
                if(reason==2)EnvironmentSummary="rain";
                if(reason==3)Adaptive=true;
                for(int i=0;i<700&&Testing57;i++)Tick();
                Check(moved78&&!Testing57&&Results57(false).Contains("прерван"),"abort");CheckProfile(0);
                Adaptive=false;fleet35.Pause();
            }
            foreach(int reason in new[]{0,1,2,3}){
                Eco63=reason==0;Adaptive=reason==1;Ultra=reason!=2;HeatMode64=reason==3?HeatControl64.Balanced:HeatControl64.Off;
                Rebuild();Check(!keys.ContainsKey(Start),"invalid comparison");
            }
            HeatMode64=HeatControl64.Off;
            Tap("Запустить тест");
            for(int i=0;i<4600&&Testing57;i++)Tick();
            Check(!Testing57&&Results57(true).Contains("Этап 11")&&!Results57(true).Contains("Этап 12"),"legacy");
            fleet35.Pause();Tap("Запись маршрута");Tick();Tick(.085);Tick(.093);Tick();
            fleet35.Pause();Tap("Продолжить");Tick();Tick(.104);Tick();Tick();
            fleet35.Pause();Tap("Закончить замер");Tap("Копировать отчёт");
            Check(session==6&&total57.frames==session&&total57.slow==3&&GUIUtility.systemCopyBuffer.Contains("3/6"),"settling frames lost");
            Console.WriteLine("PASS pause menu: 2 × 13 probes, 3 pause/resume/restores, 4 aborts, 4 guards, legacy 11, route/session after resume. Synthetic timings only.");
        }
    }
}
