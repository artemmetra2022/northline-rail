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
        readonly List<(int x,int y,int x1,int y1,Action click)> areas=new List<(int,int,int,int,Action)>();
        UnityEngine.UI.Text samplesLabel80,pacingLabel34;
        UnityEngine.UI.Text[] displayLines34;
        int nextDisplayText34,Right,Panel;
        bool heatPanel64,historyPanel59,viewSettings39,screenDetails34,ShowLiveFPS;
        string HeatLabel64="",PacingNote="",BudgetName="",PerformanceSummary="",SampleWindow="";
        string NativeTimes(bool cpu)=>"";
        void ToggleQuality(){Ultra=!Ultra;sky.Apply(Ultra);}
        void CycleFrameCap(){} void ToggleAdaptive(){} void ToggleLiveFPS34(){}
        void HeatDialog64(RectTransform r){} void HistoryDialog59(RectTransform r){}
        void ViewSettingsDialog39(RectTransform r){}void DeviceDialog34(RectTransform r){}
        UnityEngine.UI.Text Key(RectTransform p,string name,int x,int y,int w,int h,Action click,int bg,int color,int size){
            keys.Add(name,click);areas.Add((x,y,x+w,y+h,click));
            return new UnityEngine.UI.Text{text=name};
        }
        UnityEngine.UI.Text Label(params object[] o)=>new UnityEngine.UI.Text();
        void Box(params object[] o){}
        void TryCloseGraphics(){}
        void Rebuild(){keys.Clear();areas.Clear();TestDialog57(null);}
        void GraphicsTap(int x,int y,bool enabled=true){
            keys.Clear();areas.Clear();testPanel57=false;GraphicsDialog(null);
            Action tap=null;
            foreach(var k in areas){
                Check(k.x>=0&&k.y>=0&&k.x1<=560&&k.y1<=688,"key outside panel");
                foreach(var other in areas)if(!ReferenceEquals(k.click,other.click))
                    Check(k.x>=other.x1||k.x1<=other.x||k.y>=other.y1||k.y1<=other.y,"overlap");
                if(x>=k.x&&x<k.x1&&y>=k.y&&y<k.y1)tap=k.click;
            }
            Check((tap!=null)==enabled,"unexpected key");
            tap?.Invoke();
        }
        void Tap(string name){Rebuild();keys[name]();}
        class Device {public Device State=>this;public double ActiveHz=120;public int ThermalStatus=0;}
        Device screenRequest34=new Device();
        class Layer {public bool Original81,enabled=true,CanCompare81=true;public int Skipped78=>100;public void Hide()=>enabled=false;public void Probe57(bool val)=>enabled=val;}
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
        const string Start="Стоя: лес №81/80, тени, MSAA ×4/×2 · 55 с";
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
            Check(world.grass.enabled&&world.flora.enabled&&world.flora.Original81==(mode==8),"probe changed visibility");
        }
        internal void Test(){
            fleet35=new Host{Owner=this};
            sky.Initialize(eye);sky.Apply(true);badge57=new UnityEngine.UI.Text();
            Check(sky.Selected80==4&&sky.Samples67==4,"fresh install");
            GraphicsTap(400,189);
            Check(sky.Selected80==2&&sky.Samples67==2,"Ultra x2");
            var fresh=new GameObject("restart").AddComponent<Daylight>();
            var old=QualitySettings.renderPipeline;
            fresh.Initialize(new GameObject("eye").AddComponent<Camera>());fresh.Apply(true);
            Check(fresh.Selected80==2&&fresh.Samples67==2,"restart");
            QualitySettings.renderPipeline=old;
            GraphicsTap(400,82);GraphicsTap(400,189,false);
            Check(!Ultra&&sky.Samples67==2,"Standard");
            GraphicsTap(400,82);
            Check(Ultra&&sky.Samples67==2,"Ultra restore");
            sky.ThermalAA67(true);GraphicsTap(400,189);
            Check(sky.Samples67==2&&SamplesLabel80.Contains("Выбор ×4 · сейчас ×2"),"hot");
            sky.ThermalAA67(false);Check(sky.Samples67==4,"cool");
            sky.ThermalAA67(true);GraphicsTap(400,189);sky.ThermalAA67(false);
            Check(sky.Samples67==2,"cool, explicit x2");
            mapProbe79=effect=>{};
            GraphicsTap(400,189);Check(sky.Samples67==4,"editor x4");
            GraphicsTap(400,189);Check(!CanCompare78&&sky.Samples67==2,"editor x2");
            mapProbe79=null;
            world.flora.CanCompare81=false;
            Check(!CanCompare78,"missing shader compare");world.flora.CanCompare81=true;
            fleet35.Run.Position=7048;
            Tap(Start);
            while(Testing57){Tick();if(Testing57)CheckProfile(Effect57);}
            Check(sky.Selected80==2&&sky.Samples67==2&&Results57(true).Contains("7048 м"),"finish restore x2");
            fleet35.Pause();Tap(Start);Tick();CheckProfile(0);
            fleet35.Pause();Check(sky.Samples67==2,"pause x2");
            Tap("Продолжить");Tick();CheckProfile(0);
            eye.fieldOfView+=3;Tick();
            Check(!Testing57&&sky.Samples67==2&&moved78,"camera change");
            fleet35.Pause();Tap(Start);Tick();fleet35.Pause();Tap("Закончить замер");
            Check(!Testing57&&sky.Samples67==2,"cancel x2");
            Tap(Start);Tick();fleet35.Pause();GraphicsTap(400,82);Tap("Продолжить");Tick();
            Check(!Testing57&&sky.Samples67==2&&moved78,"profile change");
            fleet35.Pause();GraphicsTap(400,82);Tap(Start);Tick();fleet35.Pause();GraphicsTap(400,189);
            Check(!Testing57&&sky.Samples67==4&&moved78,"selection change");
            Console.WriteLine("PASS Ultra x2/x4 actions, key bounds, profile, editor, restart, heat, comparison restores and point");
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
                Check(result.Contains("13 Обычный вид")&&result.Contains("MSAA ×2")&&result.Contains("Деревья №80")&&result.Contains("Лес №81 − №80")&&
                    result.Contains("Тени 88 м")&&result.Contains("Гц 120–120")&&result.Contains("деревьев до 100"),"report");
                for(int i=0;i<13;i++){
                    var row=passes57[i];
                    Check(row.wall>=3.2&&row.wall<3.22&&(at==7100?row.gpuCount==0:Math.Abs(row.gpu/row.gpuCount-12+effects[i])<.001),"sample");
                }
                Check(at!=7100||result.Contains("GPU —"),"missing GPU");
                if(at==5900)Check(result.Contains("+8.00 мс")||result.Contains("+8,00 мс"),"tree sign must be 81 minus 80");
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
