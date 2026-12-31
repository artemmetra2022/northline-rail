using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;

namespace RailSim
{
    public sealed partial class NorthLine
    {
        enum NewRunPrompt { None, Replace, Offline }
        RunStore vault;
        SaveSlot slot;
        long liveEpoch,issued,workerEpoch,workerSeq,unretired;
        Task<WriteStatus> worker;
        RunRecord workerRecord, memoryRecord;
        bool memoryOnlyCopy, closingApplication;
        JourneyId pendingJourney;
        long memoryEpoch, memorySequence, expectedEpoch;
        NewRunPrompt prompt;
        float nextAutosave;
        const float AutoSeconds=15f;
        public bool NewRunQuestion => prompt!=NewRunPrompt.None;
        public bool OfflineQuestion => prompt==NewRunPrompt.Offline;
        public bool CanResume => memoryOnlyCopy || (slot.Usable && slot.Epoch!=unretired);
        public bool SaveProblem => memoryOnlyCopy || unretired>0 || prompt==NewRunPrompt.Offline;
        public bool ShowResumePanel => CanResume || slot.Status!=SlotStatus.Empty;
        public string SaveMessage { get; private set; } = "";
        RunRecord ResumeData => memoryOnlyCopy?memoryRecord:slot.Record;

        public string ResumeSource
        {
            get
            {
                if(memoryOnlyCopy)return "В ПАМЯТИ · НЕ ЗАПИСАНО";
                if(unretired>0 && unretired==slot.Epoch)return "ЗАВЕРШЁННЫЙ РЕЙС";
                if(slot.Status==SlotStatus.Backup)return "РЕЗЕРВНАЯ КОПИЯ";
                if(slot.Status==SlotStatus.Incompatible)return "ДРУГАЯ ВЕРСИЯ ФОРМАТА";
                if(slot.Status==SlotStatus.Damaged)return "СОХРАНЕНИЕ ПОВРЕЖДЕНО";
                if(slot.Status==SlotStatus.Unavailable)return "ХРАНИЛИЩЕ НЕДОСТУПНО";
                if(slot.Usable && slot.Format<RunCodec.Current)return "СОХРАНЕНИЕ · ФОРМАТ "+slot.Format;
                return "СОХРАНЁННЫЙ РЕЙС";
            }
        }
        public string ResumeTitle => CanResume ? ServicePlan.Title(ResumeData.Trip.Journey)
                                                   : "Продолжение недоступно";
        public string ResumeDetails
        {
            get
            {
                if(!CanResume && unretired>0 && unretired==slot.Epoch)return "Этот результат нельзя возобновить.";
                if(!CanResume) return slot.Status==SlotStatus.Incompatible?"Исходная запись оставлена без изменений.":
                    slot.Status==SlotStatus.Damaged?"Целую ревизию рейса найти не удалось.":"Файл рейса не удалось открыть.";
                var r=ResumeData.Trip;
                string state = r.State==RunState.Boarding ? (r.ServiceStop==PlatformStop.Sosnovaya?"Посадка":r.ServiceStop==PlatformStop.ForestHalt?"Лесная Поляна":CapePlan.Coastal(r.Journey) && r.ServiceStop==PlatformStop.Ozyornaya?"Озёрная":"Высадка") :
                    r.HeldTicks>0?"У сигнала":r.Emergency?"Экстренный":r.Speed==0?"Стоянка":r.Speed<0?"Задний ход":"В пути";
                return $"{state}  ·  {r.Position/1000f:0.00} км  ·  {Math.Abs(r.Speed)*3.6f:0} км/ч";
            }
        }
        internal void ObserverToggle39(){
            if(Page!=ScreenMode.Paused||InPractice31)return;
            Run.SetObserver39(!Run.Observer39);SaveNow();ui.Rebuild();
        }
        internal void Turn39(){
            if(Page!=ScreenMode.Result||InPractice31||!Run.Turn39())return;
            Page=ScreenMode.Running;previousPosition=Run.Position;previousDoor=Run.DoorTravel;previousPanto35=Run.PantographTravel;
            previousOppArc=Run.Meeting?Run.Traffic.Arc:0;SetView(View.Cab);railAudio.ResetSound();PositionCamera(Run.Position);
            var first=CaptureCurrent();SaveSlot made=default;
            if(vault!=null&&slot.Status==SlotStatus.Empty&&vault.Begin(slot.Epoch,first,out made)==WriteStatus.Saved){
                slot=made;liveEpoch=made.Epoch;issued=made.HighWater;memoryOnlyCopy=false;
            }else{liveEpoch=issued=0;KeepInMemory(first);}
            nextAutosave=Time.unscaledTime+AutoSeconds;ui.Rebuild();
        }
        void OpenStorage()
        {
            try
            {
                string app=Application.persistentDataPath;
                if(String.IsNullOrEmpty(app))throw new IOException();
                vault=new RunStore(Path.Combine(app,"northline-journeys"));slot=vault.Read();
            }
            catch(Exception e) when(e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException)
            {slot=new SaveSlot{Status=SlotStatus.Unavailable};}
        }
        static RunRecord MakeRecord(Trip trip,ViewSnapshot settings) =>
            new RunRecord{Trip=trip.Snapshot(),View=settings,UtcTicks=DateTime.UtcNow.Ticks};
        RunRecord CaptureCurrent()
        {
            var v=new ViewSnapshot{ViewIndex=(int)view,CabFocus=CabFocus,Yaw=Mathf.DeltaAngle(0,SavedYaw30),Pitch=SavedPitch30,
                Weather=atmosphere.Snapshot(),Wipers=cab.WipersEnabled,Sweep=cab.WiperSweep,Ultra=Ultra,Sound=Sound,FrameCap=FrameCap,WasPaused=Page==ScreenMode.Paused};
            return MakeRecord(Run,v);
        }
        bool CanCapture => !InPractice31 && Run!=null && !Run.Finished && (Page==ScreenMode.Running||Page==ScreenMode.Paused);
        void KeepInMemory(RunRecord r)
        {
            memoryOnlyCopy=true;memoryRecord=r;memoryEpoch=liveEpoch;memorySequence=issued;
            SaveMessage="Не записано на диск. Рейс доступен только в памяти.";
        }
        void Saved(long e,long seq,RunRecord r)
        {
            slot=new SaveSlot{Status=SlotStatus.Active,Epoch=e,ReadSequence=seq,HighWater=seq,Format=RunCodec.Current,Record=r};
            memoryOnlyCopy=false;
            SaveMessage="Рейс сохранён на устройстве.";
        }
        void SaveNow()
        {
            if(InPractice31){SavePractice31(true);return;}
            if(!CanCapture)return;
            var data=CaptureCurrent();
            if(!data.Valid){SaveMessage="Сохранение пропущено: состояние не прошло проверку.";return;}
            if(vault==null||liveEpoch<=0||issued==long.MaxValue){KeepInMemory(data);return;}
            if(worker==null && !memoryOnlyCopy && slot.Status==SlotStatus.Active && slot.Epoch==liveEpoch &&
               slot.Record.Trip.Equals(data.Trip) && slot.Record.View.Equals(data.View)){SaveMessage="Рейс сохранён на устройстве.";return;}
            long seq=++issued;var status=vault.Save(liveEpoch,seq,data);
            if(status==WriteStatus.Saved)Saved(liveEpoch,seq,data);
            else {KeepInMemory(data);if(status==WriteStatus.Conflict){memoryEpoch=liveEpoch=0;}}
            nextAutosave=Time.unscaledTime+AutoSeconds;
        }
        void MarkCheckpointSoon() {if(InPractice31){due31=Mathf.Min(due31,Time.unscaledTime+.15f);return;}nextAutosave=Mathf.Min(nextAutosave,Time.unscaledTime+.15f);}
        void ProcessSaves()
        {
            if(worker!=null && worker.IsCompleted)
            {
                WriteStatus result;
                try{result=worker.GetAwaiter().GetResult();}catch(Exception){result=WriteStatus.Unavailable;}
                worker=null;
                if(liveEpoch==workerEpoch && issued==workerSeq && CanCapture)
                {
                    if(result==WriteStatus.Saved)Saved(workerEpoch,workerSeq,workerRecord);
                    else if(result!=WriteStatus.Stale){KeepInMemory(CaptureCurrent());if(result==WriteStatus.Conflict)memoryEpoch=liveEpoch=0;}
                }
            }
            if(Page!=ScreenMode.Running || !CanCapture || worker!=null || liveEpoch<=0 || vault==null ||
               issued==long.MaxValue || Time.unscaledTime<nextAutosave)return;
            nextAutosave=Time.unscaledTime+AutoSeconds;
            var data=CaptureCurrent();if(!data.Valid)return;
            long e=liveEpoch,seq=++issued;
            workerEpoch=e;workerSeq=seq;workerRecord=data;var store=vault;
            try{worker=Task.Run(()=>store.Save(e,seq,data));}
            catch(NotSupportedException){if(store.Save(e,seq,data)==WriteStatus.Saved)Saved(e,seq,data);else KeepInMemory(data);}
        }
        void RetireCurrent()
        {
            memoryOnlyCopy=false;
            if(liveEpoch>0)unretired=liveEpoch;
            liveEpoch=0;RetryRetirement();
        }
        void RetryRetirement()
        {
            if(unretired<=0||vault==null)return;
            var status=vault.Finish(unretired);
            if(status==WriteStatus.Saved || status==WriteStatus.Conflict)
            {unretired=0;slot=vault.Read();SaveMessage="";}
            else SaveMessage="Рейс завершён, но диск не подтвердил закрытие сохранения.";
        }
        void BeforeMenu()
        {
            if(CanCapture)SaveNow();RetryRetirement();
            liveEpoch=0;prompt=NewRunPrompt.None;
            if(vault!=null)slot=vault.Read();
        }
        public void StartTrip(bool delayed) => StartTrip(delayed?JourneyId.SignalHold:JourneyId.Clear);
        bool wantObserver39;
        public void StartTrip(JourneyId journey)=>StartTrip39(journey,false);
        internal void StartTrip39(JourneyId journey,bool observer)
        {
            if(InPractice31||PracticeQuestion31||!ServicePlan.Valid(journey))return;
            if(prompt!=NewRunPrompt.None)return;
            if(Page==ScreenMode.Running)TogglePause();
            wantObserver39=observer;pendingJourney=journey;expectedEpoch=slot.Epoch;
            if(slot.Status==SlotStatus.Unavailable && !CanCapture && !memoryOnlyCopy)
            {prompt=NewRunPrompt.Offline;ui.Rebuild();return;}
            if(CanCapture || memoryOnlyCopy || slot.NeedsReplacementConsent)
            {prompt=NewRunPrompt.Replace;ui.Rebuild();return;}
            BeginConfirmed(false);
        }
        public void AnswerNew(bool accept)
        {
            if(prompt==NewRunPrompt.None)return;
            var choice=prompt;prompt=NewRunPrompt.None;
            if(!accept){ui.Rebuild();return;}
            BeginConfirmed(choice==NewRunPrompt.Offline);
        }
        void BeginConfirmed(bool offline)
        {
            var next=new Trip(pendingJourney);next.SetObserver39(wantObserver39);
            var first=MakeRecord(next,new ViewSnapshot{ViewIndex=0,FrameCap=FrameCap,Ultra=Ultra,Sound=Sound,Weather=WeatherForNew()});
            SaveSlot created=default;
            var result=(!offline && vault!=null)?vault.Begin(expectedEpoch,first,out created):WriteStatus.Unavailable;
            if(!offline && result!=WriteStatus.Saved)
            {
                if(result==WriteStatus.Conflict)
                {
                    slot=vault.Read();expectedEpoch=slot.Epoch;prompt=NewRunPrompt.Replace;
                    SaveMessage="Запись изменилась. Подтвердите новый рейс ещё раз.";
                }
                else{prompt=NewRunPrompt.Offline;SaveMessage="Не удалось записать новый рейс. Старый файл не заменён.";}
                ui.Rebuild();return;
            }
            memoryOnlyCopy=false;unretired=0;prompt=NewRunPrompt.None;
            if(offline){liveEpoch=issued=0;SaveMessage="Рейс без записи. После закрытия приложения он не сохранится.";}
            else{slot=created;liveEpoch=created.Epoch;issued=created.HighWater;SaveMessage="Рейс сохранён на устройстве.";}
            Page=ScreenMode.Running;Run=next;ResetScene(View.Cab);
            nextAutosave=Time.unscaledTime+AutoSeconds;
            if(offline)Tell("Рейс без записи на диск");
        }
        public void ResumeTrip()
        {
            if(InPractice31||PracticeQuestion31||Page!=ScreenMode.Menu || prompt!=NewRunPrompt.None)return;
            if(!memoryOnlyCopy && vault!=null)slot=vault.Read();
            if(!CanResume || !Trip.TryRestore(ResumeData.Trip,out Trip restored)){SaveMessage="Проверенного сохранения нет.";ui.Rebuild();return;}
            var r=ResumeData;var v=r.View;bool backup=!memoryOnlyCopy && slot.Status==SlotStatus.Backup;
            liveEpoch=memoryOnlyCopy?memoryEpoch:slot.Epoch;issued=memoryOnlyCopy?memorySequence:slot.HighWater;
            // Last explicit choice in menu wins. Snapshot supplies fallback if preferences are absent.
            bool savedUltra=PlayerPrefs.GetInt("Ultra",v.Ultra?1:0)!=0;
            Sound=PlayerPrefs.GetInt("Sound",v.Sound?1:0)!=0;
            FrameCap=RenderBudget.ValidRate(PlayerPrefs.GetInt("TargetFps",v.FrameCap));ApplyDisplay34();
            Ultra=savedUltra;ResetPerformance();
            Page=ScreenMode.Paused;Run=restored;RestoreWeather(v.Weather);
            previousOppArc=Run.Meeting?Run.Traffic.Arc:0;previousPosition=Run.Position;previousDoor=Run.DoorTravel;previousPanto35=Run.PantographTravel;noticeUntil=0;
            railAudio.ResetSound();SetView((View)v.ViewIndex);CabFocus=v.CabFocus;yaw=v.Yaw;pitch=v.Pitch;
            if(CabFocus)eye.fieldOfView=70;
            cab.RestoreWipers(v.Wipers,v.Sweep);consist.Place(previousPosition,Run.PantographTravel,Run.Journey);consist.SetDoors(previousDoor);
            if(Run.Meeting&&!Run.Traffic.Exited)otherTrain.Prepare();
            consist.SetDoorLights(Run.Doors);world.SelectService(Run.Journey);world.UpdateView(previousPosition,Ultra,Run.Red);
            PositionCamera(previousPosition);consist.UpdateDetail(eye.transform.position,Ultra);
            SaveMessage=backup?"Восстановлено из резервной копии. Рейс на паузе.":
                memoryOnlyCopy?"Восстановлено из памяти. Запись на диск не подтверждена.":"Рейс восстановлен на паузе.";
            nextAutosave=Time.unscaledTime+AutoSeconds;ui.Rebuild();
        }
        void OnApplicationQuit()
        {
            if(closingApplication)return;closingApplication=true;
            if(InPractice31){if(ActivePractice31)SavePractice31(true);else RefreshPracticeSlot31(PracticeMode);return;}
            if(CanCapture) SaveNow();
            else if(Page==ScreenMode.Menu && memoryOnlyCopy && memoryEpoch>0 && vault!=null && memorySequence<long.MaxValue)
            {
                long n=memorySequence+1;
                if(vault.Save(memoryEpoch,n,memoryRecord)==WriteStatus.Saved)Saved(memoryEpoch,n,memoryRecord);
            }
            RetryRetirement();
        }
    }
}
