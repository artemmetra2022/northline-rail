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

        partial void FleetMenuEntry35(RectTransform root,float top);

        void Menu(RectTransform root)
        {
            Box(root, -180, -100, 1050, Height + 200, new Color(.02f,.065f,.10f,.96f), ShapeType.Fade);
            float top = (Height - 720) * .5f;
            const int left = 54;
            for (int i = 0; i < 3; i++)
            {
                var slat = Box(root, left + 10 + i * 14, top + 50, 9, 24,
                               i == 2 ? Frost : Amber, ShapeType.Plain);
                slat.rectTransform.localRotation = Quaternion.Euler(0, 0, -26);
            }
            Key(root,game.ModernEp39?"ЭП20  /  Новая кабина  ›":"ЭП20  /  Старая кабина  ›",left+65,top+25,356,72,()=>{game.NextEp39();Rebuild();},Slate,Sea,20);
            Label(root, "СЕВЕРНАЯ", left-4, top+99, 600, 88, 78, Color.white, true);
            Label(root, "ЛИНИЯ", left-4, top+176, 550, 88, 78, Color.white, true);

            if(choice==JourneyId.Local703 || CapePlan.Coastal(choice))
            {
                bool coast=CapePlan.Coastal(choice);
                string[] stops=coast?new[]{"Сосновая",ServicePlan.HaltName,"Озёрная",CapePlan.Name}:new[]{"Сосновая",ServicePlan.HaltName,"Озёрная"};
                string[] times=coast?new[]{"Отправление  00:00","Приб.  "+Clock(ServicePlan.MidArrivalDue)+"   /   отпр.  "+Clock(ServicePlan.MidDepartureDue),"Приб.  "+Clock(CapePlan.LakeArrival)+"   /   отпр.  "+Clock(CapePlan.LakeDeparture),"Прибытие  "+Clock(CapePlan.Due(choice))}:
                    new[]{"Отправление  00:00","Приб.  "+Clock(ServicePlan.MidArrivalDue)+"   /   отпр.  "+Clock(ServicePlan.MidDepartureDue),"Прибытие  "+Clock(ServicePlan.FinalDue)};
                int gap=coast?32:42;
                Box(root,left+8,top+288,2,(stops.Length-1)*gap,Muted,ShapeType.Plain);
                for(int i=0;i<stops.Length;i++)
                {
                    float y=top+275+i*gap;
                    Box(root,left,y+9,17,17,i>0&&i<stops.Length-1?Amber:Sea,ShapeType.Circle);
                    Label(root,stops[i],left+31,y,227,35,coast?21:23,Frost,true);
                    Label(root,times[i],left+265,y,285,35,coast?18:19,Muted);
                }
            }
            else
            {
                Box(root,left+8,top+297,2,60,Muted,ShapeType.Plain);
                Box(root,left,top+288,18,18,Sea,ShapeType.Circle);
                Box(root,left,top+348,18,18,Amber,ShapeType.Circle);
                Label(root,"Сосновая",left+36,top+276,270,42,29,Frost,true);
                Label(root,"Озёрная",left+36,top+336,270,42,29,Frost,true);
                Label(root,"3,0 км   /   4 вагона",left+268,top+285,230,32,21,Muted);
                Label(root,"По графику   03:52",left+268,top+345,230,32,21,Muted);
            }
            Choice(root,left,top+420,130,"Свободный",JourneyId.Clear);
            Choice(root,left+137,top+420,104,"Сигнал",JourneyId.SignalHold);
            Choice(root,left+248,top+420,153,"№703 местный",JourneyId.Local703);
            Choice(root,left+408,top+420,176,"№705 береговой",JourneyId.Coast705);
            MeetCard(root,top);
            string description=choice==JourneyId.Meet707?"№707  ·  Скрещение со встречным №706 на разъезде.":choice==JourneyId.Coast705?"5,4 км  ·  Две стоянки, сигнал и конечная у маяка.":
                choice==JourneyId.Local703?"Две остановки: Поляна, затем Озёрная. Следите за графиком.":
                choice==JourneyId.SignalHold?"Остановитесь перед красным и дождитесь зелёного.":
                                             "Соблюдайте скорость и остановитесь у знака «ОП».";
            Label(root,description,left,top+477,600,43,20,Frost);
            var go = Key(root, game.ShowResumePanel ? "Новый рейс" : "Начать рейс", left, top+540, 268, 76,
                         () => game.StartTrip(choice), Amber, Ink, 26);
            Key(root,"Наблюдать",left+278,top+540,179,76,()=>game.StartTrip39(choice,true),Slate,Sea,23);
            var button = (RectTransform)go.transform.parent;
            var up = Box(button, 245, 23, 21, 4, Ink, ShapeType.Plain).rectTransform;
            var down = Box(button, 245, 51, 21, 4, Ink, ShapeType.Plain).rectTransform;
            up.localRotation = Quaternion.Euler(0,0,-45);
            down.localRotation = Quaternion.Euler(0,0,45);
            if (game.ShowResumePanel) ResumeCard(root,top);
            Options(root, left, top+638);
            Key(root,"Погода",left+468,top+638,120,56,OpenEnvironment,Slate,Sea,19);
            PracticeMenuEntry31(root,top);
            FleetMenuEntry35(root,top);
            int best = PlayerPrefs.GetInt(ServicePlan.RecordKey(choice));
            if (best > 0) Label(root, $"Рекорд  {best}", left+471, top+548, 160, 56, 20, Sea, true);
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
        void ResumeCard(RectTransform page,float top)
        {
            var card=Box(page,Width-462,top+407,424,214,Panel).rectTransform;
            Box(card,0,14,4,185,game.CanResume?Sea:Amber,ShapeType.Plain);
            Label(card,game.ResumeSource,23,14,382,24,16,game.CanResume?Sea:Amber,true);
            Label(card,game.ResumeTitle,23,46,382,39,26,Frost,true);
            Label(card,game.ResumeDetails,23,90,382,34,18,Muted);
            if(game.CanResume)Key(card,"Продолжить рейс",21,139,382,54,game.ResumeTrip,Sea,Ink,22);
            else Label(card,"Можно начать новый рейс.",23,144,375,42,19,Frost);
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

        void Choice(RectTransform root, float x, float y, float w, string text, JourneyId id)
        {
            bool selected = choice == id;
            Key(root, text, x, y, w, 52, () =>
            {
                choice = id;
                Rebuild();
            }, selected ? Frost : Slate, selected ? Ink : Frost, 18);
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
