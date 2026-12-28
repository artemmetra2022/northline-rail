using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
namespace RailSim
{
    public sealed partial class NorthLine
    {
        sealed class PSlot31
        {
            internal PracticeStore31 Store;internal PracticeSlot31 Disk;
            internal bool InMemory;internal PracticeRecord31 Memory;internal long MemoryEpoch,MemorySeq,Blocked;
            internal bool Usable=>InMemory || Disk.Usable && Disk.Epoch!=Blocked;
            internal PracticeRecord31 Data=>InMemory?Memory:Disk.Record;
        }
        enum Ask31{None,Replace,Offline,End}
        readonly PSlot31 lessonSlot31=new PSlot31(),freeSlot31=new PSlot31();
        public PracticeMode31 PracticeMode{get;private set;}
        PracticeDrive31 freeDrive31;PracticeLesson31 lesson31;
        PracticeDrive31 Driver31=>PracticeMode==PracticeMode31.Lesson?lesson31?.Drive:freeDrive31;
        bool InPractice31=>PracticeMode!=PracticeMode31.None;
        bool ActivePractice31=>InPractice31&&Run!=null&&!Run.Finished&&(Page==ScreenMode.Running||Page==ScreenMode.Paused);
        long pe31,seq31,jobEpoch31,jobSeq31,expected31;float due31;
        Task<WriteStatus> pjob31;PracticeRecord31 jobData31;PracticeMode31 jobKind31,pendingPractice31;
        JourneyId pendingRoute31;WeatherKind pendingSky31;DayPart pendingHour31;Ask31 ask31;bool endedEarly31,endedByUser31;string demonstrationNotice31="";float demonstrationUntil31;
        public string PracticeSaveNote31{get;private set;}="";
        public bool PracticeQuestion31=>ask31!=Ask31.None;
        public string PracticeQuestionTitle31=>ask31==Ask31.End?"Закончить поездку?":ask31==Ask31.Offline?"Диск недоступен":"Заменить эту запись?";
        public string PracticeQuestionBody31=>ask31==Ask31.End?"Будет показан разбор. Продолжить эту поездку будет нельзя.":ask31==Ask31.Offline?
            "Продолжение будет доступно только до закрытия приложения.":pendingPractice31==PracticeMode31.Lesson?
            "Будет заменён только прежний урок. Рейсы и прогулка сохранятся.":"Будет заменена только прежняя прогулка. Рейсы и урок сохранятся.";
        PSlot31 Slot31(PracticeMode31 k)=>k==PracticeMode31.Lesson?lessonSlot31:freeSlot31;
        static bool RealMode31(PracticeMode31 k)=>k==PracticeMode31.Free||k==PracticeMode31.Lesson;
        void OpenPracticeStorage31()
        {
            foreach(var k in new[]{PracticeMode31.Lesson,PracticeMode31.Free})
            {
                var slot=Slot31(k);
                try{string app=Application.persistentDataPath;if(string.IsNullOrEmpty(app))throw new IOException();
                    slot.Store=new PracticeStore31(Path.Combine(app,"northline-practice-31",k==PracticeMode31.Free?"excursion":"school"),k);slot.Disk=slot.Store.Read();}
                catch(Exception e)when(e is IOException||e is UnauthorizedAccessException||e is ArgumentException||e is NotSupportedException)
                {slot.Disk=new PracticeSlot31{Status=SlotStatus.Unavailable};}
            }
        }
        void RefreshPracticeSlot31(PracticeMode31 k)
        {
            var slot=Slot31(k);if(slot.Store==null)return;
            if(slot.Blocked>0){
                var closed=slot.Store.Finish(slot.Blocked);
                if(closed==WriteStatus.Saved||closed==WriteStatus.Conflict)slot.Blocked=0;
            }
            slot.Disk=slot.Store.Read();
        }
        public bool PracticeHasSave31(PracticeMode31 k)=>RealMode31(k)&&Slot31(k).Usable;
        public string PracticeSlotText31(PracticeMode31 k)
        {
            if(!RealMode31(k))return "";var s=Slot31(k);
            if(!s.Usable){
                if(s.Blocked>0)return "Завершено · диск не подтвердил закрытие";
                return s.Disk.Status==SlotStatus.Incompatible?"Несовместимая запись":
                    s.Disk.Status==SlotStatus.Damaged?"Повреждённая запись":s.Disk.Status==SlotStatus.Unavailable?"Нет доступа к диску":"Нет сохранения";
            }
            var d=s.Data;string tag=s.InMemory?"Память":s.Disk.Status==SlotStatus.Backup?"Резерв":"Сохранено";
            return k==PracticeMode31.Lesson?tag+" · "+StageName31(d.Stage):tag+" · "+(d.Base.Trip.Journey==JourneyId.Clear?"Озёрная":"Северный Мыс")+$" · {d.Base.Trip.Position/1000f:0.00} км";
        }
        static string StageName31(PracticeStage31 s)=>s==PracticeStage31.Camera?"Обзор":s==PracticeStage31.Doors?"Двери":s==PracticeStage31.Traction?"Тяга":
            s==PracticeStage31.Brake?"Тормоз":s==PracticeStage31.Signal?"Сигнал":"Урок завершён";
        public string PracticeStageTitle31
        {
            get {
                if(PracticeMode!=PracticeMode31.Lesson||lesson31==null)return "Свободная поездка";
                if(Page==ScreenMode.Result && endedEarly31)return Run!=null&&(Run.State==RunState.EndOfLine||Run.State==RunState.Overrun)?"Достигнут край учебного пути":"Обучение остановлено";
                if(lesson31.Stage!=PracticeStage31.Complete)return "Урок · "+StageName31(lesson31.Stage);
                int mask=lesson31.Snapshot().SkippedMask,n=0;for(int i=0;i<5;i++)n+=(mask>>i)&1;
                return n==0?"Курс пройден":n==5?"Все этапы пропущены":"Завершено · пропущено "+n;
            }
        }
        public bool PracticeCanReturn31=>ActivePractice31&&Driver31!=null&&Driver31.CanReturnToMark;
        public string PracticeHint31
        {
            get {
                if(!InPractice31||Run==null)return "";
                var p=Driver31;
                if(demonstrationNotice31.Length>0 && Time.unscaledTime<demonstrationUntil31)return demonstrationNotice31;
                if(PracticeMode==PracticeMode31.Free&&p.Protection==PracticeProtection31.Signal)return p.CanReturnToMark?"Красный проехали. В паузе: «Вернуться к метке» или сдайте назад.":"Красный проехали. Остановитесь сами или вернитесь задним ходом.";
                if(p!=null&&p.CanReturnToMark)return PracticeMode==PracticeMode31.Lesson?
                    "Вы остановились за меткой. В паузе нажмите «Повторить этап».":"Вы остановились за меткой. В паузе: «Вернуться к метке».";
                if(Run.State==RunState.Boarding){
                    if(Run.Doors==DoorPhase.Opening)return "Двери открываются. Поезд остаётся на месте.";
                    if(Run.Doors==DoorPhase.Closing)return "Дождитесь запирания дверей.";
                    if(Run.CanCloseDoors)return "Нажмите «Закрыть двери» и дождитесь запирания.";
                    return Run.DispatchWait>0?"Стоянка: дождитесь разрешения отправления.":"Идёт обслуживание. Дождитесь разрешения закрыть.";
                }
                if(PracticeMode==PracticeMode31.Lesson){
                    switch(lesson31.Stage){
                        case PracticeStage31.Camera:return "Осмотрите путь: нажмите «Камера» или «Пульт».";
                        case PracticeStage31.Doors:return "Начните посадку: на стоянке без тяги нажмите «Открыть двери».";
                        case PracticeStage31.Traction:return "Отпустите тормоз. Добавьте тягу и наберите больше 10 км/ч.";
                        case PracticeStage31.Brake:return lesson31.BrakeMotionObserved?"Снимите тягу и тормозите до полной остановки.":"Наберите больше 10 км/ч, затем затормозите до нуля.";
                        case PracticeStage31.Signal:if(p.ProtectionCount>0)return "Этап не засчитан. В паузе: повторите его для зачёта.";return Run.WaitingForSignal?"Поезд в зоне ожидания. Дождитесь зелёного.":"Остановитесь за 10–110 м до красного: здесь ждут зелёного.";
                        default:return "Учебные упражнения завершены.";
                    }
                }
                if(p.Protection!=PracticeProtection31.None)return "Метка пропущена. Остановитесь сами или продолжайте поездку.";
                if(Run.WaitingForSignal)return "Ожидайте зелёного; баллы не начисляются.";
                if(Run.CanServeGoal)return "Остановились у метки. Обслужите платформу.";
                if(Run.Speeding)return "Снизьте скорость до лимита. Штрафа за опоздание нет.";
                if(Run.Red&&Run.SignalDistance<340)return "Красный впереди: остановитесь до сигнала.";
                if(Run.ToGoal<250)return "Цель: остановка у метки «ОП» ближайшей платформы.";
                return Run.Goal==PlatformStop.ForestHalt?"Цель: Лесная Поляна · без оценки":Run.Goal==PlatformStop.Cape?"Цель: Северный Мыс · без оценки":"Цель: Озёрная · без оценки";
            }
        }
        public RunSummary31 Summary31()=>RunSummary31.Build(Run,!InPractice31,endedByUser31,Driver31?.ProtectionCount??0);
        PracticeRecord31 MakePractice31(PracticeMode31 mode,PracticeDrive31 driver,PracticeLesson31 lesson,RunRecord record)
        {
            var snap=driver.Snapshot();var doc=new PracticeRecord31{Mode=mode,Base=record,Protection=snap.Protection,GuardCount=snap.ProtectionCount};
            if(lesson!=null){var v=lesson.Snapshot();doc.Stage=v.Stage;doc.BrakeMotion=v.BrakeMotion;doc.Skipped=v.SkippedMask;}
            return doc;
        }
        PracticeRecord31 CapturePractice31()=>MakePractice31(PracticeMode,Driver31,lesson31,CaptureCurrent());
        public void StartPractice31(PracticeMode31 mode,JourneyId route,WeatherKind skyKind,DayPart hour)
        {
            if(Page!=ScreenMode.Menu||!RealMode31(mode)||ask31!=Ask31.None||NewRunQuestion)return;
            if(mode==PracticeMode31.Free && route!=JourneyId.Clear && route!=JourneyId.Coast705)return;
            var choice=Conditions;choice.Sky=skyKind;choice.Hour=hour;if(!choice.Valid)return;
            pendingPractice31=mode;pendingRoute31=route;pendingSky31=skyKind;pendingHour31=hour;RefreshPracticeSlot31(mode);
            var slot=Slot31(mode);expected31=slot.Disk.Epoch;
            if(slot.Usable||slot.Disk.NeedsReplacementConsent){
                ask31=slot.Disk.Status==SlotStatus.Unavailable&&!slot.InMemory?Ask31.Offline:Ask31.Replace;ui.Rebuild();return;
            }
            BeginPractice31(false);
        }
        public void AnswerPractice31(bool yes)
        {
            if(ask31==Ask31.None)return;var q=ask31;ask31=Ask31.None;
            if(!yes){ui.Rebuild();return;}
            if(q==Ask31.End){FinishPractice31(true);return;}BeginPractice31(q==Ask31.Offline);
        }
        void BeginPractice31(bool offline)
        {
            if(Page!=ScreenMode.Menu)return;var k=pendingPractice31;var slot=Slot31(k);
            var lesson=k==PracticeMode31.Lesson?new PracticeLesson31():null;var drive=lesson!=null?lesson.Drive:new PracticeDrive31(pendingRoute31);
            var choice=Conditions;choice.Sky=RailClimate.Adapt(ActiveSeason,pendingSky31);choice.Hour=pendingHour31;
            var weather=new Atmosphere();weather.Set(choice,true);
            var v=new ViewSnapshot{ViewIndex=0,FrameCap=FrameCap,Ultra=Ultra,Sound=Sound,Weather=weather.Snapshot()};
            var data=MakePractice31(k,drive,lesson,MakeRecord(drive.Trip,v));PracticeSlot31 created=default;
            var st=!offline&&slot.Store!=null?slot.Store.Begin(expected31,data,out created):WriteStatus.Unavailable;
            if(!offline&&st!=WriteStatus.Saved){
                if(st==WriteStatus.Conflict){RefreshPracticeSlot31(k);expected31=slot.Disk.Epoch;ask31=Ask31.Replace;}
                else {ask31=Ask31.Offline;}
                ui.Rebuild();return;
            }
            slot.InMemory=offline;slot.Memory=data;slot.Blocked=0;
            if(offline){pe31=seq31=0;slot.MemoryEpoch=slot.MemorySeq=0;}else{slot.Disk=created;pe31=created.Epoch;seq31=created.HighWater;}
            PracticeMode=k;freeDrive31=k==PracticeMode31.Free?drive:null;lesson31=lesson;Run=drive.Trip;endedByUser31=endedEarly31=false;demonstrationNotice31="";
            Page=ScreenMode.Running;ResetScene(View.Cab);atmosphere.Restore(v.Weather);RememberPracticeSeason();due31=Time.unscaledTime+15;
            PracticeSaveNote31=offline?"Практика только в памяти.":"Сохранено отдельно от рейсов.";ui.Rebuild();
        }
        public void ResumePractice31(PracticeMode31 k)
        {
            if(Page!=ScreenMode.Menu||!RealMode31(k)||ask31!=Ask31.None||NewRunQuestion)return;
            RefreshPracticeSlot31(k);var s=Slot31(k);if(!s.Usable){PracticeSaveNote31="Целой записи нет.";ui.Rebuild();return;}
            var d=s.Data;if(d.Mode!=k||!d.Valid){PracticeSaveNote31="Не удалось проверить сохранение.";ui.Rebuild();return;}
            PracticeLesson31 l=null;PracticeDrive31 v=null;
            bool ok=k==PracticeMode31.Free?PracticeDrive31.TryRestore(d.Drive,out v):PracticeLesson31.TryRestore(d.Lesson,out l);
            if(!ok)return;
            PracticeMode=k;freeDrive31=v;lesson31=l;Run=Driver31.Trip;pe31=s.InMemory?s.MemoryEpoch:s.Disk.Epoch;seq31=s.InMemory?s.MemorySeq:s.Disk.HighWater;
            endedByUser31=endedEarly31=false;demonstrationNotice31="";Page=ScreenMode.Paused;var viewState=d.Base.View;
            // Keep the user's current global graphics/audio choices; restore this session's own weather and desk.
            ResetPerformance();atmosphere.Restore(viewState.Weather);RestorePracticeSeason();
            railAudio.ResetSound();SetView((View)viewState.ViewIndex);CabFocus=viewState.CabFocus;yaw=viewState.Yaw;pitch=viewState.Pitch;
            if(CabFocus)eye.fieldOfView=70;cab.RestoreWipers(viewState.Wipers,viewState.Sweep);
            SyncPracticePose31();PracticeSaveNote31=s.InMemory?"Восстановлено из памяти.":s.Disk.Status==SlotStatus.Backup?"Восстановлена резервная копия.":"Восстановлено на паузе.";
            due31=Time.unscaledTime+15;ui.Rebuild();
        }
        void SyncPracticePose31()
        {
            previousPosition=Run.Position;previousDoor=Run.DoorTravel;previousPanto35=Run.PantographTravel;previousOppArc=Run.Meeting?Run.Traffic.Arc:0;
            consist.Place(previousPosition,Run.PantographTravel,Run.Journey);consist.SetDoors(previousDoor);consist.SetDoorLights(Run.Doors);
            world.SelectService(Run.Journey);world.UpdateView(previousPosition,Ultra,Run.Red);PositionCamera(previousPosition);consist.UpdateDetail(eye.transform.position,Ultra);
        }
        void RecordPracticeWrite31(PracticeMode31 k,long e,long sequence,PracticeRecord31 d,WriteStatus st)
        {
            if(PracticeMode!=k||pe31!=e||seq31!=sequence||!ActivePractice31)return;
            var slot=Slot31(k);
            if(st==WriteStatus.Saved){slot.Disk=new PracticeSlot31{Epoch=e,HighWater=sequence,ReadSequence=sequence,Status=SlotStatus.Active,Format=PracticeCodec31.Current,Record=d};
                slot.InMemory=false;PracticeSaveNote31="Практика сохранена на устройстве.";}
            else if(st!=WriteStatus.Stale){slot.InMemory=true;slot.Memory=d;slot.MemoryEpoch=e;slot.MemorySeq=sequence;
                if(st==WriteStatus.Conflict)slot.MemoryEpoch=pe31=0;PracticeSaveNote31="Запись не подтверждена. Копия в памяти.";}
        }
        void SavePractice31(bool sync)
        {
            if(!ActivePractice31||lesson31!=null&&lesson31.Stage==PracticeStage31.Complete)return;
            if(!sync&&pjob31!=null)return;
            due31=Time.unscaledTime+15;var k=PracticeMode;var slot=Slot31(k);var d=CapturePractice31();
            if(!d.Valid){PracticeSaveNote31="Проверка практики не пройдена; предыдущая версия сохранена.";return;}
            if(slot.Store==null||pe31<=0||seq31==long.MaxValue){slot.InMemory=true;slot.Memory=d;slot.MemoryEpoch=pe31;slot.MemorySeq=seq31;PracticeSaveNote31="Практика только в памяти.";return;}
            var store=slot.Store;long e=pe31,s=++seq31;
            if(sync){RecordPracticeWrite31(k,e,s,d,store.Save(e,s,d));return;}
            jobEpoch31=e;jobSeq31=s;jobKind31=k;jobData31=d;
            try{pjob31=Task.Run(()=>store.Save(e,s,d));}catch(NotSupportedException){RecordPracticeWrite31(k,e,s,d,store.Save(e,s,d));}
        }
        void TickPracticeSaves31()
        {
            if(pjob31!=null&&pjob31.IsCompleted){WriteStatus result;try{result=pjob31.GetAwaiter().GetResult();}catch(Exception){result=WriteStatus.Unavailable;}
                pjob31=null;RecordPracticeWrite31(jobKind31,jobEpoch31,jobSeq31,jobData31,result);}
            if(Page==ScreenMode.Running&&ActivePractice31&&Time.unscaledTime>=due31&&pjob31==null)SavePractice31(false);
        }
        void ChangePractice31(Trip before,PracticeStage31 stage,PracticeProtection31 protection)
        {
            var d=Driver31;Run=d.Trip;
            if(!ReferenceEquals(before,Run)){
                if(lesson31!=null&&lesson31.Stage==PracticeStage31.Signal&&stage!=PracticeStage31.Signal){
                    SetView(View.Cab);demonstrationNotice31="Новый учебный участок: поезд поставлен перед красным.";demonstrationUntil31=Time.unscaledTime+3.2f;
                }
                SyncPracticePose31();ui.CancelCaptures();
            }
            if(lesson31!=null&&lesson31.Stage==PracticeStage31.Complete||Run.Finished){FinishPractice31(false,lesson31!=null&&lesson31.Stage!=PracticeStage31.Complete);return;}
            if((lesson31!=null&&lesson31.Stage!=stage)||protection!=d.Protection||!ReferenceEquals(before,Run))MarkCheckpointSoon();
        }
        void StepPractice31()
        {
            var before=Run;var stage=lesson31?.Stage??PracticeStage31.Camera;var d=Driver31;var prot=d.Protection;
            var doors=Run.Doors;bool red=Run.Red;
            if(lesson31!=null)lesson31.Step();else d.Step();
            ChangePractice31(before,stage,prot);if(ActivePractice31&&(doors!=Run.Doors||red!=Run.Red))MarkCheckpointSoon();
        }
        void ObservePracticeCamera31()
        {
            if(Page!=ScreenMode.Running||lesson31==null)return;
            var before=Run;var stage=lesson31.Stage;var prot=Driver31.Protection;
            lesson31.ObserveCamera(InstrumentView?6:CabFocus?5:(int)view);ChangePractice31(before,stage,prot);
        }
        public void RepeatLesson31()=>ChangeLessonStage31(false);
        public void SkipLesson31()=>ChangeLessonStage31(true);
        void ChangeLessonStage31(bool skip)
        {
            if(Page!=ScreenMode.Paused||!ActivePractice31||lesson31==null||ask31!=Ask31.None)return;
            var before=Run;var stage=lesson31.Stage;var prot=Driver31.Protection;
            if(skip)lesson31.Skip();else lesson31.Repeat();
            ChangePractice31(before,stage,prot);if(ActivePractice31){SavePractice31(true);ui.Rebuild();}
        }
        public void ReturnPracticeToMark31()
        {
            if(!PracticeCanReturn31||ask31!=Ask31.None)return;
            Driver31.ReturnToMark();Run=Driver31.Trip;SyncPracticePose31();SavePractice31(true);ui.Rebuild();
        }
        public void RequestEndPractice31()
        {
            if(!ActivePractice31||ask31!=Ask31.None)return;if(Page==ScreenMode.Running)TogglePause();ask31=Ask31.End;ui.Rebuild();
        }
        void FinishPractice31(bool early,bool incomplete=false)
        {
            var k=PracticeMode;var slot=Slot31(k);endedByUser31=early;endedEarly31=early||incomplete;slot.InMemory=false;
            if(pe31>0){slot.Blocked=pe31;RefreshPracticeSlot31(k);}
            pe31=seq31=0;ask31=Ask31.None;ClearWalker();Page=ScreenMode.Result;
            PracticeSaveNote31=slot.Blocked==0?"Практика завершена. Рекорды не изменены.":"Диск не подтвердил закрытие практики.";ui.Rebuild();
        }
        void LeavePractice31()
        {
            if(ActivePractice31)SavePractice31(true);RefreshPracticeSlot31(PracticeMode);
            PracticeMode=PracticeMode31.None;freeDrive31=null;lesson31=null;ask31=Ask31.None;pe31=seq31=0;endedByUser31=endedEarly31=false;demonstrationNotice31="";
            InitialWeather(); // scoped weather choice must never leak to scored sessions
        }
    }
}
