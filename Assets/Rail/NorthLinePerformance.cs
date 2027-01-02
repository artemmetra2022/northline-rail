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
        readonly string[] fpsLabels=new string[1001];
        int lastLiveFps34=-2;
        void ClearLive34(){liveFps34.Boundary();lastLiveFps34=-2;LiveFpsText34="— FPS";}
        void SampleLive34(double dt){
            if(!ShowLiveFPS||!liveFps34.Add(dt))return;
            double f=liveFps34.Actual;
            int bucket=f<1?0:f>=999.5?1000:(int)Math.Round(f,MidpointRounding.AwayFromZero);
            if(bucket==lastLiveFps34)return;lastLiveFps34=bucket;
            LiveFpsText34=fpsLabels[bucket]??(fpsLabels[bucket]=bucket==0?"<1 FPS":bucket==1000?"1k+ FPS":bucket.ToString(System.Globalization.CultureInfo.InvariantCulture)+" FPS");
        }
        public void ToggleLiveFPS34(){
            ShowLiveFPS=!ShowLiveFPS;PlayerPrefs.SetInt(LiveFpsKey34,ShowLiveFPS?1:0);PlayerPrefs.Save();ClearLive34();
        }
        const string AdaptiveKey="Northline.AdaptiveGraphics.v1";
        readonly PerformanceMeter meter=new PerformanceMeter();
        readonly LoadGovernor governor=new LoadGovernor();
        readonly FrameTiming[] timingBuffer=new FrameTiming[1];
        int focusEvents66;
        bool unfocused,suspended;double nextDisplayPoll,displayHz;
        public bool Adaptive{get;private set;}
        const string EcoKey63="Northline.EcoMode.v1";
        internal bool Eco63 {get;private set;}
        internal void ToggleEco63(){
            Eco63=!Eco63;
            PlayerPrefs.SetInt(EcoKey63,Eco63?1:0);
            PlayerPrefs.Save();
            ApplyDisplay34();
            ResetPerformance();
        }
        public int RenderPressure=>Eco63?Math.Max(1,governor.Pressure):governor.Pressure;
        readonly MobileDisplay screenRequest34=new MobileDisplay();
        const string HeatKey64="Northline.HeatControl.v1";
        readonly HeatControl64 heat64=new HeatControl64();
        int requested61=-1,configuredCap64=-1;
        float nextHeat61;
        internal bool Background64=>unfocused||suspended;
        internal int HeatMode64=>heat64.Mode;
        internal string HeatLabel64=>HeatMode64==HeatControl64.Balanced?"Сбалансированный":
            HeatMode64==HeatControl64.Saving?"Энергосбережение":"Выключен";
        internal void ChooseHeat64(int mode){
            heat64.Select(mode);
            PlayerPrefs.SetInt(HeatKey64,heat64.Mode);
            PlayerPrefs.Save();
            nextHeat61=0;
            Energy61(Driving64);
        }
        int WindowCap67=>heat64.Drive(FrameCap,Eco63);
        int ActiveCap61=>heat64.UnityCap(FrameCap,Eco63,screenRequest34.State.ActiveHz);
        bool Paused64=>enabled?Page==ScreenMode.Paused:fleet35!=null&&fleet35.Page==FleetPage35.Pause;
        bool Driving64=>enabled?Page==ScreenMode.Running:fleet35!=null&&fleet35.Page==FleetPage35.Driving;
        void ApplyDisplay34(){
            int fps=HeatControl64.Presentation(ActiveCap61,Driving64,Paused64,Background64);
            // Vote for a supported 30 FPS cadence while Unity draws every third slot on pause.
            requested61=Math.Max(30,HeatControl64.Presentation(WindowCap67,Driving64,Paused64,Background64));
            screenRequest34.Apply(requested61,fps);
        }
        internal void Energy61(bool driving){
            if(Background64)return;
            screenRequest34.Poll();
            if(driving)ObserveDisplay65();
            float now=Time.realtimeSinceStartup;
            if(now>=nextHeat61){
                nextHeat61=now+3;
                heat64.Sample(screenRequest34.State.ThermalStatus,now,screenRequest34.BatteryTenths);
            }
            int cap=ActiveCap61;
            int fps=HeatControl64.Presentation(cap,driving,Paused64,false);
            int window=Math.Max(30,HeatControl64.Presentation(WindowCap67,driving,Paused64,false));
            // The caller can be a map test drive, not only a standard or fleet run.
            // Apply this frame's calculated caps instead of reading another mode.
            if(requested61!=window){requested61=window;screenRequest34.Apply(window,fps);}
            if(sky)sky.ThermalAA67(heat64.LightAA);
            if(Application.targetFrameRate!=fps)Application.targetFrameRate=fps;
            if(configuredCap64!=cap)ResetPerformance();
        }
        internal void Focus64(bool focused){
            if(unfocused == !focused)return;
            focusEvents66++;unfocused=!focused;DisplayForeground34();
        }
        internal void Suspend64(bool paused){
            if(suspended==paused)return;
            suspended=paused;DisplayForeground34();
        }
        void DisplayForeground34(){
            heat64.BreakSamples();nextHeat61=0;
            if(Background64){
                StopPerformance();
                screenRequest34.SetForeground(false);
                Application.targetFrameRate=10;
            }else{
                ApplyDisplay34();
                screenRequest34.SetForeground(true);
            }
        }
        static double UnityReportedHz34()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return Screen.currentResolution.refreshRateRatio.value;
#else
            return 0; // Do not assume a refresh divisor on the desktop.
#endif
        }
        void InitialPerformance(){heat64.Select(PlayerPrefs.GetInt(HeatKey64,0));Eco63=PlayerPrefs.GetInt(EcoKey63,0)!=0;ShowLiveFPS=PlayerPrefs.GetInt(LiveFpsKey34,1)!=0;Adaptive=PlayerPrefs.GetInt(AdaptiveKey,0)!=0;}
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
                case 0:return FrameCap+" FPS · в рейсе до "+ActiveCap61+" FPS";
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
            configuredCap64=ActiveCap61;
            governor.Configure(Adaptive,configuredCap64,displayHz);meter.Boundary(true);ClearLive34();
            sky.Apply(Ultra,RenderPressure);
        }
        void StopPerformance(bool clear=false){priorGc65=-1;observed65=null;priorTarget65=-1;SuspendTest57();ClearLive34();meter.Boundary(clear);governor.BreakEvidence();}
        void CheckCadence59(double now){
            if(now>=nextDisplayPoll)
            {
                nextDisplayPoll=now+3;double hz=ReportedCadence34();
                if(Math.Abs(hz-displayHz)>.25){ResetPerformance();ApplyTest57(0);}
            }
        }
        void PollPerformance()
        {
            Energy61(Page==ScreenMode.Running);
            if(Page!=ScreenMode.Running || unfocused || suspended)return;
            double now=Time.realtimeSinceStartupAsDouble;
            CheckCadence59(now);
            double dt=meter.Frame(now);SampleLive34(dt);
            Measure57(dt,Run.Position);
        }

        // Two separate measurements: reversible A/B passes and an unmodified route log.
        // CPU time on the main thread only. Rendering costs are measured separately.
        internal static bool measureScripts57;
        internal static double Clock57=>measureScripts57?Time.realtimeSinceStartupAsDouble:0;
        internal static double stock57,traffic57,world57,grass57,trees57;
        sealed class Sample57 {
            double stock,traffic,world,grass,trees;
            public string Breakdown=>frames==0?"":$"мс  состав {stock/frames:0.00}  трафик {traffic/frames:0.00}  путь {world/frames:0.00}  трава {grass/frames:0.00}  лес {trees/frames:0.00}";
            public double wall,main,gpu,worst;
            public int frames,cpuCount,gpuCount,slow;
            public double Fps=>wall>0?frames/wall:0;
            public void Add(double dt,double cpu,double video){
                stock+=stock57*1000;traffic+=traffic57*1000;world+=world57*1000;
                grass+=grass57*1000;trees+=trees57*1000;
                wall+=dt;frames++;worst=Math.Max(worst,1000*dt);
                if(dt>1.0/30)slow++;
                if(cpu>0&&cpu<5000){main+=cpu;cpuCount++;}
                if(video>0&&video<5000){gpu+=video;gpuCount++;}
            }
            public string Times=> "CPU "+(cpuCount>0?(main/cpuCount).ToString("0.0"):"—")+"   GPU "+(gpuCount>0?(gpu/gpuCount).ToString("0.0"):"—")+" мс";
            public override string ToString()=>$"{Fps:0.0} FPS  {Times}  пик {worst:0.0} мс  >33 мс {slow}/{frames}  {Breakdown}";
        }
        static readonly string[] loads57={"Обычный вид","Трава","Деревья","Тени","Разрешение","Дальность",
            "Тени 88 м","MSAA ×2","Деревья №80"};
        // Each experimental pass is bracketed by the same Ultra control.
        // Reverse the order on the second run to expose drift while warming up.
        static readonly int[] probes78={0,8,0,6,0,7,0,7,0,6,0,8,0};
        readonly Sample57[] passes57=new Sample57[probes78.Length],sections57=new Sample57[82];
        bool compare78,moved78;
        int range78,cap78,settleSlow78,settleFrames78;
        struct ProbeState78 {
            public int peakSkipped,thermal;
            public double minHz,maxHz;
            public void Record(double hz,int status,int skipped){
                if(hz>1&&hz<1000){minHz=minHz>0?Math.Min(minHz,hz):hz;maxHz=Math.Max(maxHz,hz);}
                thermal=Math.Max(thermal,status+1);
                peakSkipped=Math.Max(peakSkipped,skipped);
            }
            public override string ToString()=>"Гц "+(maxHz>0?$"{minHz:0.#}–{maxHz:0.#}":"—")+
                " · нагрев "+(thermal>0?(thermal-1).ToString():"—")+$" · пропуск деревьев до {peakSkipped}";
        }
        readonly ProbeState78[] states78=new ProbeState78[probes78.Length];
        string weather78;
        Vector3 position78,forward78;
        float lens78;
        bool StableProfile78=>Ultra&&!Adaptive&&!Eco63&&HeatMode64==HeatControl64.Off&&RenderPressure==0;
        Action<int> mapProbe79;
        internal bool CanCompare78=>CanTest57&&mapProbe79==null&&world&&world.CanCompare81&&StableProfile78&&sky&&sky.CanProbe80;
        internal string SamplesLabel80=>Ultra?$"Выбор ×{sky.Selected80} · сейчас ×{sky.Samples67}":"Стандарт · ×2";
        internal void ToggleSamples80(){
            if(!Ultra||!sky)return;
            if(mode57==1){moved78=compare78;FinishTest57();}
            sky.ToggleSamples80();
            meter.Boundary(true);ClearLive34();
        }
        int PassCount78=>compare78?probes78.Length:11;
        Sample57 total57=new Sample57();
        int pass57,mode57,applied57;
        double elapsed57,settle57;
        float start57,end57;
        string header57="";
        internal bool Testing57=>mode57!=0;
        internal void ResumeTest57(){
            if(!CanTest57)return;
            if(enabled)TogglePause();else fleet35.Pause();
        }
        internal bool CanTest57=>enabled?Page==ScreenMode.Paused:fleet35&&fleet35.Page==FleetPage35.Pause;
        internal bool HasTest57=>header57.Length!=0;
        internal UnityEngine.UI.Text badge57;
        int labelSecond57=-1;
        int Effect57=>mode57!=1?0:compare78?probes78[pass57]:pass57%2!=0?(pass57+1)/2:0;
        internal void BeginTest57(bool route,bool compare=false){
            if(!CanTest57||compare&&(route||!CanCompare78))return;
            FinishTest57();
            stock57=traffic57=world57=grass57=trees57=0;
            Array.Clear(sections57,0,sections57.Length);
            for(int i=0;i<passes57.Length;i++)passes57[i]=new Sample57();
            total57=new Sample57();
            pass57=0;elapsed57=0;mode57=route?2:1;
            compare78=compare;settle57=compare?3.5:.8;moved78=false;settleSlow78=settleFrames78=0;
            if(compare){
                Array.Clear(states78,0,states78.Length);
                position78=eye.transform.position;forward78=eye.transform.forward;lens78=eye.fieldOfView;
                range78=ViewSettings39.Revision;cap78=FrameCap;weather78=EnvironmentSummary;
            }
            start57=end57=enabled?Run.Position:fleet35.Run.Position;
            string train=enabled?Run.Journey.ToString():fleet35.Run.Built?fleet35.Run.Formation.Engine:fleet35.Run.Kind.ToString();
            header57=SystemInfo.deviceModel+"   "+train+"   "+ProfileName+"   "+ActiveCap61+" FPS   "+ViewSettings39.RangeLabel(Ultra)+"   "+EnvironmentSummary+"   "+(enabled?view.ToString():fleet35.ViewName)+"   "+(enabled?"":fleet35.Run.TargetName);
        }
        void ApplyTest57(int effect,bool control=false){
            if(sky)sky.Control80(control);
            if(applied57==effect)return;
            applied57=effect;
            if(world)world.Probe57(effect);
            mapProbe79?.Invoke(effect);
            if(sky)sky.Probe57(effect);
        }
        void SuspendTest57(){
            measureScripts57=false;ApplyTest57(0);
            settle57=Testing57&&compare78?3.5:.8;labelSecond57=-1;
        }
        internal void FinishTest57(){SuspendTest57();mode57=0;}
        // Fixed-length session log. No strings or Android calls in the sampling loop.
        struct Interval59 {
            public Sample57 sample;
            public double seconds,hz;
            public float position,scale,battery;
            public int thermal,cap,pressure,temp,selected,control,focusChanges,window,aa,choice80;
            public bool warm;
            public bool? saving;
            public bool eco;
            public string Describe(){
                string heat=thermal<0?"—":thermal.ToString();
                string power=saving.HasValue?(saving.Value?"вкл":"выкл"):"—";
                string rate=hz>1?hz.ToString("0.#"):"—";
                return $"{(int)seconds/60:D2}:{(int)seconds%60:D2}   {position:0} м   {sample.Fps:0.0} FPS   {sample.Times}\n"+
                    $"{rate} Гц   цель {cap}   3D {scale*100:0}%   нагрев {heat}   ОС {power} · Эко {(eco?"вкл":"выкл")}";
            }
        }
        readonly Interval59[] history59=new Interval59[180];
        Interval59 first59,low59;
        Sample57 bucket59=new Sample57();
        int windows59;
        double active59;
        // Keep only transitions. Mode, app-visible cadence and window vote are distinct.
        readonly string[] changes65=new string[24];
        int events65,priorTarget65=-1,priorMode65=-1,priorHeat65=-2,priorWindow65=-1;
        double priorHz65,priorRate65;
        MobileDisplayState34 observed65;
        void ObserveDisplay65(){
            var s=screenRequest34.State;
            if(ReferenceEquals(s,observed65))return;
            observed65=s;
            if(s.ActiveHz<=0||s.Status==DisplayRequestStatus34.Pending || s.Target!=WindowCap67)return;
            if(s.Target==priorTarget65 && s.ModeId==priorMode65 && s.WindowModeId==priorWindow65 &&
                s.ThermalStatus==priorHeat65 && Math.Abs(s.ActiveHz-priorHz65)<.5 &&
                Math.Abs(s.WindowRate-priorRate65)<.5)return;
            priorTarget65=s.Target;priorMode65=s.ModeId;priorWindow65=s.WindowModeId;
            priorHz65=s.ActiveHz;priorRate65=s.WindowRate;priorHeat65=s.ThermalStatus;
            changes65[events65++%changes65.Length]=
                $"{active59:0.0} с · цель окна {s.Target} · запрос {s.ChosenModeId}/{s.ChosenHz:0.#} · окно {s.WindowModeId}/{s.WindowRate:0.#} · режим {s.ModeId}/{s.ModeHz:0.#} · доступно {s.ActiveHz:0.#} Гц · нагрев {s.ThermalStatus} · {s.Status}";
        }
        void AppendDisplay65(System.Text.StringBuilder b){
            b.AppendLine("Android · изменения во время движения (ID/Гц, время обнаружения)");
            for(int i=Math.Max(0,events65-changes65.Length);i<events65;i++)b.AppendLine(changes65[i%changes65.Length]);
        }
        int priorGc65=-1;
        // A bounded ranking. Store context only for stalls that make it into the list.
        struct Stall63 {
            internal double at,ms;
            internal float metres;
            internal string train,lens;
            internal double stream,cpu,gpu,hz;
            internal int loaded,built,reused,chunk,gc,station;
        }
        readonly Stall63[] stalls63=new Stall63[5];
        int count63;
        void Observe63(double dt,float metres,double cpu,double gpu){
            int gc=GC.CollectionCount(0);
            int collections=priorGc65<0?0:Math.Max(0,gc-priorGc65);
            priorGc65=gc;
            if(dt<.05)return;
            int k=0;
            while(k<count63&&dt*1000<=stalls63[k].ms)k++;
            if(k==stalls63.Length)return;
            if(count63<stalls63.Length)count63++;
            for(int j=count63-1;j>k;j--)stalls63[j]=stalls63[j-1];
            stalls63[k]=new Stall63{
                at=active59,ms=dt*1000,metres=metres,
                cpu=cpu,gpu=gpu,hz=screenRequest34.State.ActiveHz,gc=collections,
                stream=world.streamMs65,loaded=world.streamed65,built=world.rebuilt65,
                reused=world.reused65,chunk=world.lastChunk65,station=world.stationStage67,
                train=enabled?Run.Journey.ToString():fleet35.Run.Built?fleet35.Run.Formation.Engine:fleet35.Run.Kind.ToString(),
                lens=enabled?view.ToString():fleet35.ViewName
            };
        }
        internal string Stalls63(bool details=false){
            if(count63==0)return "Кадров от 50 мс пока нет.";
            var b=new System.Text.StringBuilder();
            for(int i=0;i<count63;i++){
                var v=stalls63[i];
                b.AppendLine($"{(int)v.at/60:D2}:{v.at%60:00.0}    {v.ms:0.0} мс    {v.metres:0} м    {v.train}  ·  {v.lens}");
                if(details)b.AppendLine($"  Подгрузка {v.stream:0.00} мс · новых {v.loaded} · перестроено {v.built} · из кэша {v.reused} · участок {v.chunk} · этап станции {v.station} · GC {v.gc} · CPU/GPU {v.cpu:0.0}/{v.gpu:0.0} мс · {v.hz:0.#} Гц");
            }
            return b.ToString();
        }
        internal int Bars63=>Math.Min(30,windows59);
        internal float Fps63(int i)=>(float)history59[(windows59-Bars63+i)%history59.Length].sample.Fps;
        void Record59(double dt,double cpu,double gpu,float at){
            if(dt<=0)return;
            bucket59.Add(dt,cpu,gpu);
            active59+=dt;Observe63(dt,at,cpu,gpu);
            if(bucket59.wall<10)return;
            var state=screenRequest34.State;
            var v=new Interval59{sample=bucket59,seconds=active59,hz=ReportedCadence34(),
                position=at,scale=sky.BaseScale59,thermal=state.ThermalStatus,
                window=requested61,aa=sky.Samples67,choice80=Ultra?sky.Selected80:2,temp=screenRequest34.BatteryTenths,selected=FrameCap,control=HeatMode64,warm=heat64.BatteryWarm,focusChanges=focusEvents66,
                battery=SystemInfo.batteryLevel,eco=Eco63,cap=ActiveCap61,pressure=RenderPressure,saving=state.PowerSave};
            if(windows59==0)first59=v;
            if(windows59==0||bucket59.Fps<low59.sample.Fps)low59=v;
            history59[windows59++%history59.Length]=v;
            bucket59=new Sample57();
        }
        internal string History59(bool full){
            if(windows59==0)return "Первый замер появится через 10 секунд езды."+(full?"\n"+Stalls63(true):"");
            var b=new System.Text.StringBuilder();
            if(full)b.AppendLine(SystemInfo.deviceModel).AppendLine("Долгие кадры за сеанс (от 50 мс)").AppendLine(Stalls63(true));
            if(full){
                b.AppendLine("Участок −1 = нет сборки. CPU/GPU — последние доступные данные, 0 = нет замера.");
                AppendDisplay65(b);
            }
            var pct=history59[(windows59-1)%history59.Length].battery;
            if(first59.battery>=0&&pct>=0)b.AppendLine($"Заряд {first59.battery*100:0}% → {pct*100:0}%   ·   расход {(first59.battery-pct)*100:0.#} п.п.");
            b.AppendLine("Начало сеанса").AppendLine(first59.Describe()).AppendLine();
            b.AppendLine("Последний замер").AppendLine(history59[(windows59-1)%history59.Length].Describe()).AppendLine();
            b.AppendLine("Самые медленные 10 секунд").AppendLine(low59.Describe());
            if(full){
                b.AppendLine("Журнал за последние 30 минут. Статус нагрева Android от 0 до 6.");
                for(int i=Math.Max(0,windows59-history59.Length);i<windows59;i++){
                    var row=history59[i%history59.Length];
                    b.AppendLine(row.Describe()).AppendLine((row.battery>=0?$"Заряд {row.battery*100:0}%   ":"")+$"Графика {row.pressure}   пик {row.sample.worst:0.0} мс   >33 мс {row.sample.slow}/{row.sample.frames}");
                    string temp=row.temp==-1000?"—":(row.temp/10f).ToString("0.0")+" °C";
                    string mode=row.control==1?"баланс":row.control==2?"экономия":"выкл";
                    b.AppendLine($"АКБ {temp} · контроль {mode} · выбрано {row.selected} · защита АКБ {(row.warm?"вкл":"выкл")} · окно {row.window} · Unity {row.cap} · MSAA ×{row.aa} (выбор ×{row.choice80}) · смен фокуса {row.focusChanges}");
                }
            }
            return b.ToString();
        }
        void Measure57(double dt,float at){
            double cpu=0,gpu=0;
            if(FrameTimingManager.IsFeatureEnabled()){
                if(FrameTimingManager.GetLatestTimings(1,timingBuffer)>0){
                    var t=timingBuffer[0];
                    if(meter.Native(t.frameStartTimestamp,t.cpuMainThreadFrameTime,t.gpuFrameTime)){
                        cpu=t.cpuMainThreadFrameTime;gpu=t.gpuFrameTime;
                    }
                }
                FrameTimingManager.CaptureFrameTimings();
            }
            if(mode57!=1)Record59(dt,cpu,gpu,at);
            if(mode57!=1&&governor.Frame(dt))sky.Apply(Ultra,RenderPressure);
            if(!Testing57)return;
            if(compare78&&(!world||!world.CanCompare81||!StableProfile78||!sky.CanProbe80||cap78!=FrameCap||range78!=ViewSettings39.Revision||
                (settle57<=0&&passes57[pass57].frames==0&&weather78!=EnvironmentSummary)||
                Mathf.Abs(start57-at)>.5f||(eye.transform.position-position78).sqrMagnitude>.36f||
                Vector3.Dot(eye.transform.forward,forward78)<.9994f||Mathf.Abs(eye.fieldOfView-lens78)>.2f)){
                moved78=true;FinishTest57();
                if(badge57)badge57.text="Замер прерван · смена вида или настроек";
                return;
            }
            measureScripts57=true;ApplyTest57(Effect57,compare78);
            if(dt<=0){if(compare78)settle57=Math.Max(.8,settle57);return;}
            if(settle57>0){
                settle57-=dt;
                if(mode57==1)return;
                // Record59 already includes these active frames. Keep them in
                // the route too, and expose their count after start / resume.
                settleFrames78++;if(dt>1.0/30)settleSlow78++;
            }
            end57=at;elapsed57+=dt;
            var sample=passes57[pass57];
            if(mode57==2){
                int k=Mathf.Clamp(Mathf.FloorToInt(at/100)+1,0,sections57.Length-1);
                sample=sections57[k]??(sections57[k]=new Sample57());
            }
            if(compare78)states78[pass57].Record(screenRequest34.State.ActiveHz,screenRequest34.State.ThermalStatus,world?world.Skipped78:0);
            sample.Add(dt,cpu,gpu);
            if(mode57==2||Effect57==0)total57.Add(dt,cpu,gpu);
            if(badge57&&labelSecond57!=(int)elapsed57){
                labelSecond57=(int)elapsed57;
                badge57.text=(mode57==1?$"ТЕСТ  {pass57+1}/{PassCount78}  ·  "+loads57[Effect57]:$"ЗАПИСЬ  {at:0} м")+$"   {sample.Fps:0} FPS";
            }
            if(mode57==1&&sample.wall>=3.2){
                if(compare78&&weather78!=EnvironmentSummary){
                    moved78=true;FinishTest57();
                    if(badge57)badge57.text="Замер прерван · смена погоды";
                }else if(pass57==PassCount78-1){
                    FinishTest57();
                    if(badge57)badge57.text="Тест готов  ·  Пауза → Графика";
                }else{pass57++;settle57=.8;ApplyTest57(Effect57,compare78);}
            }
        }
        int Worst57(){
            int worst=-1;
            for(int i=0;i<sections57.Length;i++){
                var a=sections57[i];
                if(a!=null&&a.wall>=1&&(worst<0||a.Fps<sections57[worst].Fps))worst=i;
            }
            return worst;
        }
        string Compare78(bool full){
            var b=new System.Text.StringBuilder();
            if(full)b.AppendLine(header57).AppendLine($"Точка пути: {start57:0} м · контроль: Ультра · тени 155 м · MSAA ×4 · деревья №81.");
            else b.AppendLine($"Точка пути: {start57:0} м");
            if(moved78)return b.Append("Замер прерван: изменились вид, погода или настройки. Остановите поезд и повторите тест.").ToString();
            if(passes57[probes78.Length-1].wall<3.2)
                return b.Append(Testing57?"Пауза сравнения GPU":"Сравнение GPU не завершено").ToString();
            b.AppendLine($"Контроль: {total57.Fps:0.0} FPS · {total57.Times}");
            b.AppendLine("Изменения FPS и времени GPU:");
            for(int i=1;i<probes78.Length;i+=2){
                var a=passes57[i-1];var v=passes57[i];var c=passes57[i+1];
                double delta=v.Fps-(a.Fps+c.Fps)*.5;
                bool trees=probes78[i]==8;
                if(trees)delta=-delta;
                bool measured=a.gpuCount>0&&v.gpuCount>0&&c.gpuCount>0;
                string gpu=measured?((trees?-1:1)*(v.gpu/v.gpuCount-(a.gpu/a.gpuCount+c.gpu/c.gpuCount)*.5)).ToString("+0.00;-0.00;0")+" мс":"—";
                string label=trees?"Лес №81 − №80":loads57[probes78[i]];
                b.AppendLine($"{label}   {delta:+0.0;-0.0;0} FPS   {gpu}");
            }
            if(full){
                b.AppendLine("Лес: среднее двух соседних этапов №81 минус №80. Тени и MSAA: проба минус соседние контроли. Минус мс — быстрее.");
                for(int i=0;i<probes78.Length;i++)b.AppendLine($"{i+1} {loads57[probes78[i]]}   {passes57[i]}   nGPU {passes57[i].gpuCount}   {states78[i]}");
            }
            return b.ToString();
        }
        internal string Results57(bool full){
            if(!HasTest57)return "Встаньте на проблемном участке. Сохраните один ракурс во время сравнения.\n\nДля поиска просадок в движении включите запись маршрута перед отправлением.";
            var b=new System.Text.StringBuilder();
            if(compare78)return Compare78(full);
            if(full){b.AppendLine(header57);b.AppendLine(total57.Breakdown);
                if(settleFrames78>0)b.AppendLine($"Включены первые 0,8 с после старта и возобновлений: >33 мс {settleSlow78}/{settleFrames78}");}
            b.AppendLine($"{start57:0} → {end57:0} м    ·    {elapsed57:0} с    ·    "+(Testing57?"пауза":"завершено"));
            if(total57.frames==0)return b.Append("Ожидание замеров").ToString();
            b.AppendLine($"Обычно {total57.Fps:0.0} FPS    "+total57.Times);
            b.AppendLine($"Худший кадр {total57.worst:0.0} мс   ·   дольше 33 мс  {total57.slow}/{total57.frames}");
            int worst=Worst57();
            if(worst>=0){
                b.AppendLine($"Просадка  {(worst-1)*100}–{worst*100} м   ·   {sections57[worst].Fps:0.0} FPS");
                b.AppendLine(sections57[worst].Times);
                if(full){
                    for(int i=0;i<sections57.Length;i++)if(sections57[i]!=null)b.AppendLine($"{(i-1)*100}–{i*100} м   "+sections57[i]);
                }else{
                    for(int i=Math.Max(0,worst-2);i<=Math.Min(sections57.Length-1,worst+2);i++)
                        if(sections57[i]!=null)b.AppendLine($"{(i-1)*100}–{i*100} м    {sections57[i].Fps:0.0} FPS   "+sections57[i].Times);
                }
            }else if(passes57[0].frames>0){
                double best=0;string item="";
                for(int i=1;i<PassCount78;i+=2){
                    if(passes57[i+1].wall<3.2)break;
                    double delta=passes57[i].Fps-(passes57[i-1].Fps+passes57[i+1].Fps)*.5;
                    string label=loads57[(i+1)/2];
                    if(delta>best){best=delta;item=label;}
                    b.AppendLine(label+$"    {delta:+0.0;-0.0;0} FPS     "+passes57[i].Times);
                }
                if(best>Math.Max(2,total57.Fps*.05))b.AppendLine("Наибольший прирост — "+item);
                if(full)for(int i=0;i<PassCount78;i++)if(passes57[i].frames>0)b.AppendLine($"Этап {i+1}   "+passes57[i]);
            }
            return b.ToString();
        }
        public void ToggleAdaptive()
        {
            Adaptive=!Adaptive;PlayerPrefs.SetInt(AdaptiveKey,Adaptive?1:0);PlayerPrefs.Save();
            // The chosen profile is global, not an ephemeral setting in an active journey.
            ResetPerformance();
        }
        public string ProfileName=>Ultra?"Ультра":"Стандарт";
        public string BudgetName=>RenderPressure==0?"Полный":RenderPressure==1?"Умеренный":"Бережный";
        public string PacingNote{get{double h=ReportedCadence34();return h>1?$"ОС: {h:0.##} Гц  ·  лимит сейчас {Application.targetFrameRate} FPS":"Ритм дисплея не определён";}}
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
