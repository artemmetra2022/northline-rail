using System;
using UnityEngine;
using UnityEngine.UI;

namespace RailSim
{
    public sealed class DriverUI : TouchCanvas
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
        Text speed, limit, timer, distance, aspect, advice, power, brake, reverse, urgent, sound, quality;
        RectTransform powerHandle, brakeHandle, bar, open, cue;
        Image lamp;
        bool delay;
        float refresh;

        public void Initialize(NorthLine host)
        {
            game = host;
            Setup();
        }

        protected override void Pan(Vector2 delta) => game.Look(delta);

        protected override void Draw(RectTransform page)
        {
            refresh = 0;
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

        string Quality => game.Ultra ? "Ультра" : "Стандарт";
        string AudioText => game.Sound ? "Звук вкл." : "Звук выкл.";

        void Options(RectTransform root, float x, float y)
        {
            quality = Key(root, Quality, x, y, 170, 56, () =>
            {
                game.ToggleQuality();
                quality.text = Quality;
            }, Slate, Sea, 19);
            sound = Key(root, AudioText, x + 182, y, 170, 56, () =>
            {
                game.ToggleSound();
                sound.text = AudioText;
            }, Slate, Frost, 19);
        }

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
            Label(root, "ЭП20-029    /    ПАССАЖИРСКИЙ", left+65, top+43, 480, 38, 19, Frost, true);
            Label(root, "СЕВЕРНАЯ", left-4, top+99, 600, 88, 78, Color.white, true);
            Label(root, "ЛИНИЯ", left-4, top+176, 550, 88, 78, Color.white, true);

            Box(root, left+8, top+297, 2, 60, Muted, ShapeType.Plain);
            Box(root, left, top+288, 18, 18, Sea, ShapeType.Circle);
            Box(root, left, top+348, 18, 18, Amber, ShapeType.Circle);
            Label(root, "Сосновая", left+36, top+276, 270, 42, 29, Frost, true);
            Label(root, "Озёрная", left+36, top+336, 270, 42, 29, Frost, true);
            Label(root, "3,0 км   /   4 вагона", left+268, top+285, 230, 32, 21, Muted);
            Label(root, "По графику   03:52", left+268, top+345, 230, 32, 21, Muted);

            Choice(root, left, top+420, 217, "Свободный путь", false);
            Choice(root, left+229, top+420, 228, "Ожидание сигнала", true);
            Label(root, delay ? "Остановитесь перед красным и дождитесь зелёного."
                              : "Соблюдайте скорость и остановитесь у знака «ОП».",
                  left, top+477, 550, 43, 21, Frost);
            var go = Key(root, "Начать рейс", left, top+540, 457, 76,
                         () => game.StartTrip(delay), Amber, Ink, 29);
            var button = (RectTransform)go.transform.parent;
            var up = Box(button, 410, 23, 21, 4, Ink, ShapeType.Plain).rectTransform;
            var down = Box(button, 410, 51, 21, 4, Ink, ShapeType.Plain).rectTransform;
            up.localRotation = Quaternion.Euler(0,0,-45);
            down.localRotation = Quaternion.Euler(0,0,45);
            Options(root, left, top+638);
            int best = PlayerPrefs.GetInt(delay ? "BestDelay" : "BestClear");
            if (best > 0) Label(root, $"Рекорд  {best}", left+370, top+638, 136, 56, 20, Sea, true);
        }

        void Choice(RectTransform root, float x, float y, float w, string text, bool delayed)
        {
            bool selected = delay == delayed;
            Key(root, text, x, y, w, 52, () =>
            {
                delay = delayed;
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
            var p = Modal(page, 534);
            Label(p,"Пауза",0,26,560,60,44,Frost,true,Center);
            Label(p,"Обзор меняется движением по стеклу.",0,97,560,32,23,Muted,false,Center);
            Label(p,"Для разгона отпустите тормоз.",0,131,560,32,23,Muted,false,Center);
            Options(p,104,197);
            Key(p,"Продолжить",55,289,450,67,game.TogglePause,Amber,Ink,26);
            Key(p,"Начать заново",55,370,450,57,() => game.StartTrip(delay),Slate,Frost);
            Key(p,"В меню",55,441,450,57,game.Menu,Slate,Frost);
        }

        void Result(RectTransform page)
        {
            var p = Modal(page,578);
            bool arrived = Run.State == RunState.Complete;
            string reason = Run.State switch
            {
                RunState.Complete => "Прибытие на Озёрную",
                RunState.SignalPassed => "Проезд на красный",
                RunState.Overrun => "Пропуск остановки",
                _ => "Выезд за границу пути"
            };
            Label(p,reason,0,28,560,58,33,arrived ? Sea : Coral,true,Center);
            Label(p,$"{Run.Score} / 100",0,89,560,86,59,Frost,true,Center);
            Row(p,186,"Время рейса",Clock(Run.Elapsed));
            Row(p,234,"Максимальная скорость",$"{Run.Peak:0} км/ч");
            Row(p,282,"Превышение скорости",$"{Run.SpeedingTime:0.0} с");
            Row(p,330,"Экстренные торможения",Run.Emergencies.ToString());
            if (arrived) Row(p,378,"Отклонение от метки",$"{Mathf.Abs(Run.Remaining):0.0} м");
            Key(p,"Повторить",43,466,222,70,() => game.StartTrip(delay),Amber,Ink,23);
            Key(p,"В меню",280,466,235,70,game.Menu,Slate,Frost,23);
        }

        void Row(RectTransform parent, int y, string title, string value)
        {
            Label(parent,title,43,y,310,46,22,Muted);
            Label(parent,value,322,y,192,46,22,Frost,true,Right);
        }

        void Driving(RectTransform page)
        {
            var pace = Box(page,20,20,262,93,Panel).rectTransform;
            speed = Label(pace,"0",9,2,106,82,56,Color.white,true,Right);
            Label(pace,"км/ч",121,27,64,43,20,Muted);
            Box(pace,180,13,66,66,new Color32(234,63,52,255),ShapeType.Circle);
            Box(pace,186,19,54,54,Frost,ShapeType.Circle);
            limit = Label(pace,"60",180,13,66,66,24,Ink,true,Center);

            var trip = Box(page,Width/2-237,20,474,93,Panel).rectTransform;
            Label(trip,"Озёрная",20,5,170,41,23,Frost,true);
            timer = Label(trip,"00:00",313,5,139,41,23,Frost,true,Right);
            distance = Label(trip,"",167,5,140,41,22,Frost,false,Center);
            lamp = Box(trip,20,52,14,14,Sea,ShapeType.Circle);
            aspect = Label(trip,"",46,42,405,32,20,Muted);
            Box(trip,20,80,434,3,Slate,ShapeType.Plain);
            bar = Box(trip,20,80,2,3,Sea,ShapeType.Plain).rectTransform;

            Key(page,"Камера",Width-248,20,142,68,game.CycleCamera,Panel,Frost);
            var pause = Box(page,Width-90,20,70,68,Panel).rectTransform;
            Button(pause,game.TogglePause);
            Box(pause,24,21,7,26,Frost,ShapeType.Plain);
            Box(pause,39,21,7,26,Frost,ShapeType.Plain);
            cue = Box(page,Width/2-273,125,546,47,Panel).rectTransform;
            advice = Label(cue,"",0,0,546,47,21,Amber,true,Center);

            powerHandle = Lever(page,20,true,Sea,out power);
            brakeHandle = Lever(page,Width-146,false,Amber,out brake);
            reverse = Key(page,"Вперёд",20,Height-88,136,68,Run.ToggleDirection,Panel,Frost,19);
            Key(page,"Гудок",166,Height-88,121,68,game.Horn,Panel,Frost,19);
            urgent = Key(page,"Экстренный",Width-206,Height-88,186,68,
                         Run.EmergencyButton,new Color32(168,42,38,245),Color.white,19);
            var doors = Key(page,"Открыть двери",Width/2-145,Height-100,290,75,Run.OpenDoors,Sea,Ink,24);
            open = (RectTransform)doors.transform.parent;
            UpdateReadouts();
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

        public void UpdateReadouts()
        {
            if (game.Page != ScreenMode.Running || Time.unscaledTime < refresh) return;
            refresh = Time.unscaledTime + .065f;
            speed.text = Run.Kmh.ToString("0");
            speed.color = Run.Speeding ? Coral : Frost;
            limit.text = Run.Limit.ToString();
            timer.text = Clock(Run.Elapsed);
            distance.text = Run.Remaining > 1000 ? $"{Run.Remaining/1000:0.00} км" : $"{Run.Remaining:0} м";
            bar.sizeDelta = new Vector2(434 * Mathf.Clamp01(Run.Position/Line.Terminus),3);
            lamp.color = Run.NextAspect == Aspect.Clear ? Sea : Run.NextAspect == Aspect.Caution ? Amber : Coral;
            Run.NextTarget(out float range, out int upcoming);
            if (Run.Red && Run.NextAspect == Aspect.Stop)
                aspect.text = $"Красный   /   до сигнала {Line.Signal-Run.Front:0} м";
            else if (Run.Red && Run.NextAspect == Aspect.Caution)
                aspect.text = $"Жёлтый   /   до красного {Line.Signal-Run.Front:0} м";
            else if (Run.Position < 360) aspect.text = $"Через {360-Run.Position:0} м    ·    100 км/ч";
            else if (upcoming > 0) aspect.text = $"Через {range:0} м    ·    {upcoming} км/ч";
            else aspect.text = $"Метка «ОП»    ·    {range:0.0} м";

            powerHandle.anchoredPosition = new Vector2(15, -286+Run.Power*212);
            brakeHandle.anchoredPosition = new Vector2(15, -286+Run.Brake*212);
            power.text = $"{Run.Power*100:0}%";
            brake.text = $"{Run.Brake*100:0}%";
            reverse.text = Run.Direction > 0 ? "Вперёд" : "Назад";
            reverse.color = Run.Stopped && Run.Power == 0 ? Frost : Muted;
            urgent.text = Run.Emergency && Run.Stopped ? "Сброс" : "Экстренный";
            open.gameObject.SetActive(Run.CanBoard);
            advice.text = Hint();
            advice.color = Run.Speeding || Run.Emergency ? Coral : Amber;
            cue.gameObject.SetActive(advice.text.Length != 0);
        }

        string Hint()
        {
            if (Run.State == RunState.Boarding) return $"Высадка пассажиров    ·    {Mathf.CeilToInt(6-Run.Dwell)} с";
            if (Run.CanBoard) return "Остановка выполнена";
            if (Run.Emergency) return Run.Stopped ? "Нажмите «Сброс» для отпуска тормоза" : "Экстренное торможение";
            if (Run.SignalWait > 0) return $"Ожидание зелёного    ·    {Mathf.CeilToInt(8-Run.SignalWait)} с";
            if (Run.Speeding) return "Превышение скорости";
            if (Run.Remaining < -Line.Tolerance) return "Остановитесь и сдайте назад к метке";
            if (Run.BrakeAdvised) return Run.Red ? "Тормозите перед красным сигналом" : "Снижайте скорость";
            if (Run.Stopped && Run.Brake > 0) return "Для разгона отпустите тормоз";
            if (Run.Stopped && Run.Position < 2) return "Поднимите рычаг тяги слева";
            if (Run.Red && Line.Signal - Run.Front < 340) return "Остановитесь за 10–110 м до сигнала";
            if (Run.Remaining < 160) return "Остановитесь в пределах 8 м от метки";
            return "";
        }
    }
}
