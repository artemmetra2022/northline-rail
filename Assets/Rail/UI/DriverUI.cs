using System;
using UnityEngine;
using UnityEngine.UI;

namespace RailSim
{
    public sealed partial class DriverUI : TouchCanvas
    {
        static readonly Color Ink = new Color32(9, 22, 31, 255);
        static readonly Color Panel = new Color32(9, 23, 33, 224);
        static readonly Color Frost = new Color32(225, 238, 239, 255);
        static readonly Color Muted = new Color32(172, 196, 205, 255);
        static readonly Color Amber = new Color32(255, 190, 64, 255);
        static readonly Color Sea = new Color32(95, 235, 206, 255);
        static readonly Color Coral = new Color32(255, 109, 91, 255);
        static readonly Color Slate = new Color32(42, 63, 76, 238);
        const TextAnchor Center = TextAnchor.MiddleCenter;
        const TextAnchor Right = TextAnchor.MiddleRight;

        NorthLine game;
        Trip Run => game.Run;
        Text speed, limit, timer, distance, aspect, advice, power, brake, reverse, urgent, sound, frameCap, doorText, viewText, focusText;
        RectTransform powerHandle, brakeHandle, bar, open, serviceView, cue;
        Text saveStatus,liveFpsBadge34,collectorExterior35;
        Image doorSurface;
        Image lamp;
        JourneyId choice=JourneyId.Clear;
        Text destinationText, timetableText,headKey,wipeKey;bool weatherPanel;
        Image middleTick,lakeTick;
        float refresh;

        public void Initialize(NorthLine host)
        {
            game = host;
            Setup();
        }

        protected override bool PairEnabled39=>game!=null&&game.Extended39&&game.Page==ScreenMode.Running;
        protected override void Pair39(Vector2 delta,float spread)=>game.Pair39(delta,spread);
        protected override void Pan(Vector2 delta) => game.Look(delta);
        protected override bool WorldPointer(int id,Vector2 point,TouchPhase phase,float scale) =>
            game.DirectPointer(id,point,phase,scale);
        protected override void CancelWorldInputs() { if (game) game.ClearDeskTouches(); }

        protected override void Draw(RectTransform page)
        {
            refresh = 0;
            saveStatus=null;
            if (game.NewRunQuestion) { NewRunConfirmation(page); return; }
            if(graphicsPanel && (game.Page==ScreenMode.Menu||game.Page==ScreenMode.Paused)){GraphicsDialog(page);return;}graphicsPanel=false;
            if(weatherPanel && (game.Page==ScreenMode.Menu||game.Page==ScreenMode.Paused)){EnvironmentDialog(page);return;}
            weatherPanel=false;
            if(dispatchPanel && game.Page==ScreenMode.Paused && Run.Meeting){DispatchBoard(page);return;}dispatchPanel=false;
            if(DrawPractice31(page))return;
            if(game.Page==ScreenMode.Menu&&cabPicker){CabMenu(page);return;}
            if(game.Page==ScreenMode.Menu&&(journeyPicker||menuTimetable)){JourneyMenu(page);return;}
            switch (game.Page)
            {
                case ScreenMode.Menu: Menu(page); break;
                case ScreenMode.Running: Driving(page); break;
                case ScreenMode.Paused: Pause(page); break;
                case ScreenMode.Result: Result(page); break;
            }
        }

        Text Key(RectTransform parent, string title, float x, float y, float w, float h,
                 Action tap, Color bg, Color fg, int size = 21)
        {
            var key = Box(parent, x, y, w, h, bg).rectTransform;
            Button(key, tap);
            return Label(key, title, 0, 0, w, h, size, fg, true, Center);
        }

        string AudioText => game.Sound ? "Звук вкл." : "Звук выкл.";

        void Options(RectTransform root, float x, float y)
        {
            Key(root,"Графика",x,y,135,56,OpenGraphics,Slate,Sea,19);
            sound = Key(root, AudioText, x + 144, y, 150, 56, () =>
            {
                game.ToggleSound();
                sound.text = AudioText;
                RefreshSaveText();
            }, Slate, Frost, 19);
            frameCap = Key(root, $"{game.FrameCap} FPS", x + 303, y, 154, 56, () =>
            {
                game.CycleFrameCap();
                // A new cap starts a fresh timing window; never leave frozen
                // statistics from the old target on the pause screen.
                if(game.Page==ScreenMode.Paused){Rebuild();return;}
                frameCap.text = $"{game.FrameCap} FPS";
                RefreshSaveText();
            }, Slate, Amber, 19);
        }

        partial void FleetMenuEntry35(RectTransform root,float x,float y,float width);

        bool journeyPicker, menuTimetable, cabPicker;
        bool CompactMenu => game && game.Page == ScreenMode.Menu && !practiceHub31 &&
            !graphicsPanel && !weatherPanel;
        protected override Vector2 ReferenceSize(Rect safeArea)
        {
            return CompactMenu && safeArea.width < safeArea.height
                ? new Vector2(640, 1050) : base.ReferenceSize(safeArea);
        }

        static string MenuJourneyName(JourneyId id)
        {
            switch (id)
            {
                case JourneyId.SignalHold: return "Ожидание у красного";
                case JourneyId.Local703: return "№703 · Местный";
                case JourneyId.Coast705: return "№705 · Береговой";
                case JourneyId.Meet707: return "№707 · Встречный на разъезде";
                default: return "Свободный рейс";
            }
        }

        void Menu(RectTransform root)
        {
            bool stacked=Width<1100;
            const float left=0;
            float top=0;
            float scale=stacked?1f:.88f;
            float panelHeight=game.ShowResumePanel?758:616;
            float y=stacked?Height-panelHeight-24:(Height-panelHeight*scale)*.5f;
            if(stacked)
                Box(root,-32,y-12,Width+64,Height-y+44,Panel,ShapeType.Plain);
            else
                Box(root,-180,-100,1030,Height+200,new Color(.02f,.065f,.10f,.94f),ShapeType.Fade);

            var content=Box(root,stacked?(Width-600)*.5f:42,y,600,panelHeight,
                Color.clear,ShapeType.Plain).rectTransform;
            content.localScale=Vector3.one*scale;
            root=content;
            Label(root,"Северная линия",left,0,600,63,46,Frost,true);

            if(game.ShowResumePanel)
            {
                var saved=Box(root,left,top+77,600,125,Panel).rectTransform;
                Box(saved,0,0,4,125,game.CanResume?Sea:Amber,ShapeType.Plain);
                Label(saved,game.ResumeTitle,20,12,560,31,24,Frost,true);
                Label(saved,game.ResumeDetails,20,46,560,27,17,Muted);
                if(game.CanResume)
                    Key(saved,"Продолжить рейс",20,78,560,40,game.ResumeTrip,Sea,Ink,21);
                else
                    Label(saved,game.ResumeSource,20,78,560,36,17,Amber);
            }

            float routeY=top+(game.ShowResumePanel?219:77);
            var route=Box(root,left,routeY,600,255,new Color32(36,56,69,199)).rectTransform;
            bool coast=CapePlan.Coastal(choice);
            string destination=coast?CapePlan.Name:"Озёрная";
            Label(route,MenuJourneyName(choice),20,12,560,40,29,Frost,true);
            Label(route,"Сосновая — "+destination,20,57,560,35,23,Sea,true);
            string details=choice==JourneyId.Meet707?"5,4 км · Пропустите встречный №706":coast?"5,4 км · Лесная Поляна, Озёрная":choice==JourneyId.Local703?
                "3,0 км · Остановка на Лесной Поляне":choice==JourneyId.SignalHold?
                "Остановитесь перед красным и дождитесь зелёного.":"3,0 км · Остановка у знака «ОП»";
            Label(route,details,20,99,560,40,19,Muted);
            int best=PlayerPrefs.GetInt(ServicePlan.RecordKey(choice));
            if(best>0)Label(route,"Рекорд  "+best,20,145,560,29,18,Sea);
            Key(route,"Сменить рейс",20,190,268,48,OpenJourneyPicker,Ink,Frost,20);
            Key(route,"Расписание",300,190,280,48,()=>{menuTimetable=true;Rebuild();},Ink,Frost,20);

            float linksY=routeY+270;
            Key(root,game.ModernEp39?"ЭП20 · Duo2":"ЭП20 · Классика",0,linksY,210,48,
                ()=>{cabPicker=true;Rebuild();},Slate,Sea,19);
            FleetMenuEntry35(root,220,linksY,136);
            PracticeMenuEntry31(root,366,linksY,234);
            float optionsY=linksY+62;
            float actionY=optionsY+72;
            Options(root,left,optionsY);
            Key(root,"Погода",left+468,optionsY,132,56,OpenEnvironment,Slate,Sea,19);
            Key(root,game.ShowResumePanel?"Новый рейс":"Начать рейс",left,actionY,405,66,
                ()=>game.StartTrip(choice),game.CanResume?Slate:Amber,game.CanResume?Frost:Ink,26);
            Key(root,"Наблюдать",left+417,actionY,183,66,()=>game.StartTrip39(choice,true),Slate,Sea,20);
        }

        void CabMenu(RectTransform page)
        {
            var panel=Modal(page,536);
            Label(panel,"ЭП20 · Кабина машиниста",20,14,520,50,29,Frost,true,Center);
            var frame=Box(panel,20,78,520,275,Slate,ShapeType.Plain);
            var image=new GameObject("Duo2",typeof(RectTransform),typeof(RawImage));
            var rect=(RectTransform)image.transform;
            rect.SetParent(frame.transform,false);
            rect.anchorMin=Vector2.zero;
            rect.anchorMax=Vector2.one;
            rect.offsetMin=rect.offsetMax=Vector2.zero;
            var graphic=image.GetComponent<RawImage>();
            graphic.texture=Resources.Load<Texture2D>("Ep20DuoMenu");
            graphic.raycastTarget=false;
            Label(panel,"Вид из кабины Duo2",20,354,520,32,17,Muted,false,Center);
            void Select(bool modern)
            {
                if(game.ModernEp39!=modern)game.NextEp39();
                TryCloseJourneyMenu();
            }
            bool duo=game.ModernEp39;
            Key(panel,"Классическая",20,393,254,55,()=>Select(false),duo?Slate:Sea,duo?Frost:Ink);
            Key(panel,"Duo2",286,393,254,55,()=>Select(true),duo?Sea:Slate,duo?Ink:Frost);
            Key(panel,"Назад",20,462,520,55,()=>TryCloseJourneyMenu(),Slate,Frost);
        }

        void OpenJourneyPicker(){journeyPicker=true;Rebuild();}
        public bool TryCloseJourneyMenu()
        {
            if(!journeyPicker&&!menuTimetable&&!cabPicker)return false;
            journeyPicker=menuTimetable=cabPicker=false;
            Rebuild();
            return true;
        }

        void JourneyMenu(RectTransform page)
        {
            var panel=Modal(page,530);
            Label(panel,journeyPicker?"Выбор рейса":"Расписание",20,18,520,50,33,Frost,true,Center);
            if(journeyPicker)
            {
                Label(panel,"Свободная поездка и сигналы",24,72,512,26,17,Muted);
                Label(panel,"По графику",24,233,512,26,17,Muted);
                for(int i=0;i<5;i++)
                {
                    var route=(JourneyId)i;
                    Key(panel,MenuJourneyName(route),24,103+i*60+(i>=2?41:0),512,51,
                        ()=>{choice=route;TryCloseJourneyMenu();},choice==route?Sea:Slate,
                        choice==route?Ink:Frost,21);
                }
            }
            else
            {
                bool coast=CapePlan.Coastal(choice);
                bool local=choice==JourneyId.Local703||coast;
                Label(panel,MenuJourneyName(choice),24,79,512,42,24,Sea,true);
                Label(panel,"Сосновая  ·  отправление 00:00",24,142,512,44,21,Frost);
                if(local)
                    Label(panel,ServicePlan.HaltName+"  ·  "+Clock(ServicePlan.MidArrivalDue)+" / "+
                        Clock(ServicePlan.MidDepartureDue),24,194,512,44,21,Frost);
                Label(panel,"Озёрная  ·  "+(coast?Clock(CapePlan.LakeArrival)+" / "+
                    Clock(CapePlan.LakeDeparture):local?Clock(ServicePlan.FinalDue):"03:52"),
                    24,246,512,44,21,Frost);
                if(coast)
                    Label(panel,CapePlan.Name+"  ·  прибытие "+Clock(CapePlan.Due(choice)),
                        24,298,512,44,21,Frost);
            }
            Key(panel,"Назад",24,457,512,53,()=>TryCloseJourneyMenu(),Ink,Frost,21);
        }

        void OpenEnvironment(){weatherPanel=true;Rebuild();}
        public bool TryCloseEnvironment()
        {if(!weatherPanel)return false;weatherPanel=false;Rebuild();return true;}
        void EnvironmentDialog(RectTransform page)
        {
            var p=Modal(page,570);Label(p,"Погода и свет",22,20,516,55,36,Frost,true,Center);
            Label(p,"Условия меняются плавно. График рейса прежний.",16,82,528,34,18,Muted,false,Center);
            void Item(int y,string label,string value,Action action)
            {
                Label(p,label,30,y,245,54,22,Frost);
                Key(p,value,288,y,240,54,()=>{action();Rebuild();},Slate,Sea,21);
            }
            var c=game.Conditions;
            Item(133,"Погода",NorthLine.WeatherName(c.Sky),game.NextWeather);
            Item(199,"Время суток",NorthLine.HourName(c.Hour),game.NextHour);
            Item(265,"Фары локомотива",c.HeadOff?"Фары выкл.":"Фары вкл.",game.ToggleHeadlamps);
            Item(331,"Освещение кабины",c.CabOn?"Свет вкл.":"Свет выкл.",game.ToggleCabLamp);
            Item(397,"Освещение станций",NorthLine.LampName(c.Stations),game.NextStationLamps);
            Key(p,"Назад",52,485,456,62,()=>TryCloseEnvironment(),Amber,Ink,23);
        }
        void RefreshSaveText()
        {
            if(saveStatus && saveStatus.gameObject.activeInHierarchy)
            {saveStatus.text=game.SaveMessage;saveStatus.color=game.SaveProblem?Amber:Sea;}
        }
        void NewRunConfirmation(RectTransform page)
        {
            var p=Modal(page,365);
            bool off=game.OfflineQuestion;
            Label(p,off?"Нет записи на диск":"Заменить рейс?",12,23,536,57,38,Frost,true,Center);
            Label(p,off?"Предыдущий файл останется без изменений.":"Текущая поездка будет заменена новой.",12,92,536,35,22,Muted,false,Center);
            Label(p,off?"Новый рейс будет доступен только до выхода.":"Рекорды и настройки останутся.",12,131,536,34,21,Muted,false,Center);
            Key(p,"Назад",52,194,456,58,()=>game.AnswerNew(false),Slate,Frost,22);
            Key(p,off?"Начать без записи":"Заменить и начать",52,266,456,62,()=>game.AnswerNew(true),Amber,Ink,23);
        }

        RectTransform Modal(RectTransform page, float height)
        {
            Box(page, -150,-150,Width+300,Height+300,new Color(.01f,.04f,.07f,.54f), ShapeType.Plain);
            return Box(page,(Width-560)*.5f,(Height-height)*.5f,560,height,Ink).rectTransform;
        }

        void Pause(RectTransform page)
        {
            var p = Modal(page, 606);
            Label(p,"Пауза",0,26,560,60,44,Frost,true,Center);
            saveStatus=Label(p,game.SaveMessage,8,97,544,32,17,game.SaveProblem?Amber:Sea,false,Center);
            Label(p,Run.Meeting?$"№707  ·  №706 отправится +{Clock(MeetPlan.Depart)}  ·  Мыс +{Clock(MeetPlan.ArrivalDue)}":Run.Coastal ? $"№705  ·  Озёрная +{Clock(CapePlan.LakeDeparture)}  ·  Мыс +{Clock(CapePlan.EndDue)}":Run.Local ? $"№703  ·  Поляна +{Clock(ServicePlan.MidArrivalDue)}  ·  Озёрная +{Clock(ServicePlan.FinalDue)}" :
                "Для разгона отпустите тормоз.",0,131,560,32,Run.Local?20:23,Muted,false,Center);
            Options(p,51,197);
            Label(p,game.PerformanceSummary,10,254,540,27,17,Muted,false,Center);
            Key(p,"Погода и свет",55,288,Run.Meeting?220:450,55,OpenEnvironment,Slate,Sea,Run.Meeting?19:22);
            if(Run.Meeting)Key(p,"Диспетчер",285,288,220,55,OpenDispatch,Slate,Amber,19);
            Key(p,"Продолжить",55,358,450,67,game.TogglePause,Amber,Ink,26);
            Key(p,"Начать заново",55,430,209,72,() => game.StartTrip(Run.Journey),Slate,Frost,19);
            Key(p,Run.Observer39?"Наблюдатель: вкл":"Наблюдатель: выкл",272,430,233,72,game.ObserverToggle39,Slate,Sea,18);
            Key(p,"В меню",55,507,450,57,game.Menu,Slate,Frost);
        }

        void Result(RectTransform page)
        {
            var p = Modal(page,Run.Local?642:578);
            bool arrived = Run.State == RunState.Complete;
            string reason = Run.State switch
            {
                RunState.Complete => Run.Return39?"Возвращение на Сосновую":Run.Coastal?"Прибытие на Северный Мыс":"Прибытие на Озёрную",
                RunState.SignalPassed => "Проезд на красный",
                RunState.ReverseBlockPassed => "Закрытый блок позади",
                RunState.Overrun => "Пропуск остановки",
                RunState.MissedIntermediate => Run.Coastal&&Run.MidServed?"Пропуск Озёрной":"Пропуск Лесной Поляны",
                _ => "Выезд за границу пути"
            };
            Label(p,reason,0,28,560,58,33,arrived ? Sea : Coral,true,Center);
            Label(p,$"{Run.Score} / 100",0,89,560,86,59,Frost,true,Center);
            Row(p,186,"Время рейса",Clock(Run.Elapsed));
            Row(p,234,"Максимальная скорость",$"{Run.Peak:0} км/ч");
            Row(p,282,"Превышение скорости",$"{Run.SpeedingTime:0.0} с");
            Row(p,330,"Экстренные торможения",Run.Emergencies.ToString());
            if (arrived) Row(p,378,"Отклонение от метки",$"{Mathf.Abs(Run.Remaining):0.0} м");
            if(Run.Local)
            {
                Row(p,420,"Лесная Поляна",Run.MidServed?Clock(Run.MidArrival)+" / "+Clock(Run.MidDeparture):"не обслужена");
                if(Run.Coastal)Row(p,461,"Озёрная",Run.LakeServed?Clock(Run.LakeArrival)+" / "+Clock(Run.LakeDeparture):"не обслужена");
                else if(Run.MidServed)Row(p,462,"Точность на Поляне",$"{Run.MidError:0.0} м");
            }
            if(Run.Meeting&&!game.SaveProblem)Label(p,$"Разъезд: ожидание {Run.DispatchWaitSeconds:0.0} с  ·  №706",14,505,532,31,18,Sea,false,Center);
            if(game.SaveProblem)Label(p,"Диск не подтвердил закрытие сохранения.",10,Run.Local?509:423,540,30,16,Amber,false,Center);
            int rowY=Run.Local?548:466;
            if(Run.CanTurn39){
                Key(p,"Сменить кабину",16,rowY,174,74,game.Turn39,Amber,Ink,19);
                Key(p,"Повторить",196,rowY,125,74,()=>game.StartTrip(Run.Journey),Slate,Frost,17);
                Key(p,"Разбор",327,rowY,99,74,OpenSummary31,Slate,Sea,17);
                Key(p,"В меню",432,rowY,112,74,game.Menu,Slate,Frost,17);
            }else{
                Key(p,"Повторить",28,rowY,166,70,()=>game.StartTrip(Run.Journey),Amber,Ink,21);
                Key(p,"Разбор",204,rowY,151,70,OpenSummary31,Slate,Sea,21);Key(p,"В меню",365,rowY,167,70,game.Menu,Slate,Frost,21);
            }
        }

        void Row(RectTransform parent, int y, string title, string value)
        {
            Label(parent,title,43,y,310,46,22,Muted);
            Label(parent,value,322,y,192,46,22,Frost,true,Right);
        }

        void Driving(RectTransform page)
        {
            var pace = Box(page,20,20,262,93,Panel).rectTransform;
            OpaqueHUD(pace);
            speed = Label(pace,"0",9,2,106,82,56,Color.white,true,Right);
            Label(pace,"км/ч",121,27,64,43,20,Muted);
            Box(pace,180,13,66,66,new Color32(234,63,52,255),ShapeType.Circle);
            Box(pace,186,19,54,54,Frost,ShapeType.Circle);
            limit = Label(pace,"60",180,13,66,66,24,Ink,true,Center);

            // Inside the existing speed tile: no new rectangle can swallow a cab tap.
            // Keep the counter separate from the speed number, km/h label and limit sign.
            liveFpsBadge34=Label(pace,game.LiveFpsText34,116,68,64,23,15,Sea,false,Center);
            Active(liveFpsBadge34.gameObject,game.ShowLiveFPS);

            var trip = Box(page,Width/2-237,20,474,Run.Meeting?151:Run.Local?124:93,Panel).rectTransform;
            OpaqueHUD(trip);
            destinationText=Label(trip,Run.GoalName,20,5,170,41,Run.Local?19:23,Frost,true);
            timer = Label(trip,"00:00",313,5,139,41,23,Frost,true,Right);
            distance = Label(trip,"",Run.Local?186:167,5,Run.Local?122:140,41,Run.Local?20:22,Frost,false,Center);
            lamp = Box(trip,20,52,14,14,Sea,ShapeType.Circle);
            aspect = Label(trip,"",46,42,405,32,20,Muted);
            Box(trip,20,80,434,3,Slate,ShapeType.Plain);
            bar = Box(trip,20,80,2,3,Sea,ShapeType.Plain).rectTransform;

            timetableText=null;middleTick=lakeTick=null;
            if(Run.Local)
            {
                middleTick=Box(trip,16+434f*ServicePlan.Halt/Run.EndMark,76,8,9,Amber,ShapeType.Circle);
                if(Run.Coastal)lakeTick=Box(trip,16+434f*Line.Terminus/Run.EndMark,76,8,9,Amber,ShapeType.Circle);
                timetableText=Label(trip,"",20,89,434,29,17,Sea);
                if(Run.Meeting)dispatchText=Label(trip,"",20,116,434,26,16,Amber);
            }
            focusText=Key(page,"Пульт",Width-350,20,93,68,game.ToggleDeskView,Panel,Sea,16);
            cinemaLabel39=Key(page,game.CameraName39,Width-248,20,142,68,game.CycleCamera,Panel,Frost);
            CameraHold(cinemaLabel39,12,()=>game.CameraIndex,game.CameraLabel,game.CanUseCamera,game.SelectCamera);
            headKey=Key(page,"Фары",Width-248,98,107,48,game.ToggleHeadlamps,Panel,Sea,17);
            wipeKey=Key(page,"Щётки",Width-132,98,112,48,game.ToggleWeatherWipers,Panel,Sea,17);
            if(Run.Meeting)Key(page,"Диспетчер",Width-248,153,228,45,OpenDispatch,Panel,Amber,17);
            var pause = Box(page,Width-90,20,70,68,Panel).rectTransform;
            Button(pause,game.TogglePause);
            Box(pause,24,21,7,26,Frost,ShapeType.Plain);
            Box(pause,39,21,7,26,Frost,ShapeType.Plain);
            cue = Box(page,Width/2-273,Run.Meeting?184:Run.Local?155:125,546,47,Panel).rectTransform;
            OpaqueHUD(cue);
            advice = Label(cue,"",0,0,546,47,21,Amber,true,Center);BuildPracticeCue31();

            powerHandle = Lever(page,20,true,Sea,out power);
            brakeHandle = Lever(page,Width-146,false,Amber,out brake);
            reverse = Key(page,"Вперёд",20,Height-88,136,68,Run.ToggleDirection,Panel,Frost,19);
            Key(page,"Гудок",166,Height-88,121,68,game.Horn,Panel,Frost,19);
            urgent = Key(page,"Экстренный",Width-206,Height-88,186,68,
                         Run.EmergencyButton,new Color32(168,42,38,245),Color.white,19);
            doorText = Key(page,"Открыть двери",Width/2-224,Height-93,258,72,game.DoorCommand,Sea,Ink,22);
            open = (RectTransform)doorText.transform.parent;
            doorSurface=open.GetComponent<Image>();
            viewText = Key(page,"К дверям",Width/2+45,Height-93,179,72,game.ToggleDoorCamera,Panel,Frost,20);
            serviceView=(RectTransform)viewText.transform.parent;
            // Outside the cab the player can operate the collector while looking at its roof linkage.
            collectorExterior35=Key(page,game.CollectorButton35,20,123,262,48,game.TogglePantograph35,Panel,Sea,17);
            Active(collectorExterior35.transform.parent.gameObject,!game.IsCab);
            BuildCabGuide(page);UpdateReadouts();
        }

        RectTransform Lever(RectTransform page, float x, bool traction, Color accent, out Text amount)
        {
            var body = Box(page,x,Height-443,126,342,Panel).rectTransform;
            Label(body,traction ? "ТЯГА" : "ТОРМОЗ",0,8,126,31,18,Muted,true,Center);
            amount = Label(body,"0%",0,37,126,39,26,accent,true,Center);
            Box(body,58,96,10,212,Ink,ShapeType.Plain);
            for (int i=0; i<=10; ++i)
            {
                float w = i%5 == 0 ? 21 : 11;
                Box(body,43-w,95+21.2f*i,w,2,Muted,ShapeType.Plain);
                Box(body,83,95+21.2f*i,w,2,Muted,ShapeType.Plain);
            }
            var handle = Box(body,15,286,96,43,accent).rectTransform;
            for (int i=0; i<3; ++i) Box(handle,29,14+i*6,38,2,Ink,ShapeType.Plain);
            Drag(body, p =>
            {
                float amount01 = Mathf.Round(20 * Mathf.Clamp01((308-p.y)/212)) / 20;
                if (traction) Run.SetPower(amount01);
                else Run.SetBrake(amount01);
            });
            return handle;
        }

        static string Clock(float seconds) => $"{(int)seconds / 60:00}:{(int)seconds % 60:00}";

        Text cinemaLabel39;
        public void RefreshDrivingView()
        {
            refresh=0;
            if (speed && speed.gameObject.activeInHierarchy) UpdateReadouts();
        }

        public void UpdateReadouts()
        {
            if(liveFpsBadge34 && game.ShowLiveFPS)SetText(liveFpsBadge34,game.LiveFpsText34);

            if (game.Page != ScreenMode.Running || Time.unscaledTime < refresh) return;
            refresh = Time.unscaledTime + .065f;
            EnsureReadoutCulture();
            SetText(speed,Number(ref speedMemo,Run.Kmh));
            speed.color = Run.Speeding ? Coral : Frost;
            SetText(limit,IntText(ref limitMemo,Run.Limit));
            SetText(timer,TimerLabel());
            SetText(destinationText,Run.GoalName);if(cinemaLabel39)SetText(cinemaLabel39,game.CameraName39);
            SetText(distance,DistanceLabel());
            if(Run.Local)
            {
                middleTick.color=Run.MidServed?Sea:Amber;
                if(lakeTick)lakeTick.color=Run.LakeServed?Sea:Amber;
                if(Run.Meeting)SetText(dispatchText,Run.DispatchText);
                SetText(timetableText,TimetableLabel());
            }
            bar.sizeDelta = new Vector2(434 * Mathf.Clamp01(Run.Return39?1-Run.Position/Run.EndMark:Run.Position/Run.EndMark),3);
            lamp.color = Run.Reversing!=Run.Return39 ? Muted : Run.NextAspect == Aspect.Clear ? Sea : Run.NextAspect == Aspect.Caution ? Amber : Coral;
            Run.NextTarget(out float range, out int upcoming);
            SetText(aspect,AspectLabel(range,upcoming));
            powerHandle.anchoredPosition = new Vector2(15, -286+Run.Power*212);
            brakeHandle.anchoredPosition = new Vector2(15, -286+Run.Brake*212);
            SetText(power,Number(ref powerMemo,Run.Power*100,1));
            SetText(brake,Number(ref brakeMemo,Run.Brake*100,1));
            SetText(reverse,Run.LocalGear39 > 0 ? "Вперёд" : "Назад");
            reverse.color = Run.Stopped && Run.Power == 0 ? Frost : Muted;
            SetText(urgent,Run.Emergency && Run.Stopped ? "Сброс" : "Экстренный");
            bool platformUI=Run.State==RunState.Boarding || (Run.AtPlatform!=PlatformStop.None && Run.Stopped);
            Active(open.gameObject,platformUI);
            Active(serviceView.gameObject,platformUI || game.DoorCamera);
            if (platformUI)
            {
                bool enabled=Run.CanOpenDoors || Run.CanCloseDoors;
                doorSurface.color=enabled ? (Run.CanCloseDoors ? Amber : Sea) : Slate;
                doorText.color=enabled ? Ink : Frost;
                SetText(doorText,DoorLabel());
            }
            headKey.color=game.Conditions.HeadOff?Muted:Amber;wipeKey.color=game.WipersActive?Sea:Muted;
            if(collectorExterior35){Active(collectorExterior35.transform.parent.gameObject,!game.IsCab);
                if(!game.IsCab)SetText(collectorExterior35,game.CollectorButton35);}
            SetText(focusText,game.CabFocus ? "Обзор" : "Пульт");
            SetText(viewText,game.DoorCamera ? "В кабину" : "К дверям");
            Active(powerHandle.parent.gameObject,!game.CabFocus);
            Active(brakeHandle.parent.gameObject,!game.CabFocus);
            string hint=HintLabel();
            SetText(advice,hint);
            advice.color = Run.Speeding || Run.Emergency ? Coral : Amber;
            Active(cue.gameObject,hint.Length != 0);
        }

        string Hint()
        {
            if (Run.State == RunState.Boarding)
            {
                switch(Run.Doors)
                {
                    case DoorPhase.Opening: return "Открываются двери. Тяга заблокирована";
                    case DoorPhase.Exchange: if(Run.Return39)return "Обслуживание: "+ServicePlan.StopName(Run.ServiceStop);return Run.ServiceStop==PlatformStop.Sosnovaya ? "Идёт посадка на Сосновой" : Run.AtIntermediate?"Посадка и высадка: "+Run.GoalName:Run.Coastal?"Идёт высадка на Северном Мысе":"Идёт высадка на Озёрной";
                    case DoorPhase.AwaitClose: return Run.DispatchWait>0?$"По графику: подождите {Mathf.CeilToInt(Run.DispatchWait)} с":"Обслуживание завершено. Закройте двери";
                    case DoorPhase.Closing: return "Двери закрываются. Тяга заблокирована";
                }
            }
            if (Run.CanServeGoal) return "Откройте двери со стороны платформы";
            if (Run.Emergency) return Run.Stopped ? "Нажмите «Сброс» для отпуска тормоза" : "Экстренное торможение";
            if(Run.Meeting && Run.Red && Run.Stopped && Line.InWaitWindow(Run.SignalDistance))
                return Run.Traffic.EastClear?"Хвост прошёл. Проверка стрелки":$"Ждите №706 · хвосту до границы {Mathf.Max(0,Run.OppTail-MeetPlan.HighClear):0} м";
            if(Run.WestGuard&&Run.Reversing&&Run.Position-MeetPlan.PlayerTail<MeetPlan.LowClear+120)return "Позади занят блок. Не сдавайте к стрелке";
            if (Run.WaitingForSignal) return $"Ожидание зелёного    ·    {Mathf.CeilToInt(Run.WaitRemaining)} с";
            if (Run.Speeding) return "Превышение скорости";
            if (game.Notice.Length!=0) return game.Notice;
            if(Run.Observer39)return Run.Return39?"Режим просмотра · обратный рейс":"Режим просмотра · автоматическое ведение";
            if (Run.Reversing!=Run.Return39)
            {
                if (Run.BrakeAdvised) return "Снижайте скорость при движении назад";
                if (Run.ToGoal <= Line.Tolerance) return "Сдайте назад и остановитесь у метки «ОП»";
                if (Run.Red && Run.SignalDistance < Line.WaitNear) return "Сдайте назад в зону ожидания";
                if (Run.Red && Line.InWaitWindow(Run.SignalDistance)) return "Остановитесь в зоне ожидания";
                return "Манёвр назад";
            }
            if (Run.ToGoal < -Line.Tolerance) return "Остановитесь и сдайте назад к метке";
            if (Run.Red && Run.Stopped && Run.SignalDistance < Line.WaitNear) return "Сдайте назад: до сигнала меньше 10 м";
            if (Run.BrakeAdvised) return Run.Red && (!Run.Coastal || Run.SignalDistance<700) ? "Тормозите перед красным сигналом" : "Снижайте скорость";
            if (Run.Stopped && Run.Brake > 0) return "Для разгона отпустите тормоз";
            if (Run.Stopped && Run.AtPlatform==PlatformStop.Sosnovaya)
                return game.CabFocus ? "Тяните рукоятки пульта вверх или вниз" : "Начните рейс или откройте двери для посадки";
            if (Run.Red && Run.SignalDistance < 340) return "Остановитесь за 10–110 м до сигнала";
            if (Run.ToGoal < 160) return "Остановитесь в пределах 8 м от метки";
            return "";
        }
    }
}
