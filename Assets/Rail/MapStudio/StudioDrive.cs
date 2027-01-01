using System;
using UnityEngine;
using UnityEngine.UI;

namespace RailSim
{
    internal sealed partial class MapStudio
    {
        float prior,priorDoor,azimuth,elevation,refresh,hintUntil;
        int lensIndex;
        Text speedLabel,goalLabel,signalLabel,driveHint,autoLabel,doorsLabel,directionLabel,tractionLabel,brakingLabel;
        Text progress, liveFps;
        string hint;
        void BeginRide()
        {
            string problem=book.Line.Problem();
            if (problem!=null) { Message(problem,true); return; }
            Draft();
            run=new StudioRun(book.Line);
            prior=priorDoor=azimuth=elevation=0;
            lensIndex=0;
            try
            {
                game.PrepareStudio(run,rail);
                Go(Page.Prepare);
            }
            catch(Exception e)
            {
                Debug.LogException(e);
                EndRide();
                Message("Не удалось открыть 3D. Карта осталась в редакторе.",true);
            }
        }
        void Prepare()
        {
            try
            {
                float ready=game.PrepareStudioFrame();
                if (ready>=1)
                {
                    Hint("Нажмите + тяги для разгона или «Авто».");
                    Go(Page.Drive);
                }
                else progress.text="Сборка пути    "+Mathf.RoundToInt(ready*100)+" %";
            }
            catch(Exception e)
            {
                Debug.LogException(e);
                EndRide();
                Message("Не удалось открыть 3D. Карта осталась в редакторе.",true);
            }
        }
        void OnDisable()
        {
            if (game && run!=null) game.ReleaseStudioWorld();
        }
        void PauseDrive()
        {
            prior=run.Engine.Position; priorDoor=run.Engine.DoorTravel;
            game.PauseStudio();
            Go(Page.Pause);
        }
        void EndRide()
        {
            game.StopStudio();
            run=null;
            Go(Page.Plan,"Испытание окончено. Правки на месте.");
        }
        void Again()
        {
            run=new StudioRun(book.Line); prior=priorDoor=azimuth=elevation=0;
            game.RewindStudio(); Go(Page.Prepare);
        }
        void Hint(string text)
        {
            hint=text; hintUntil=Time.unscaledTime+2.7f; refresh=0;
        }
        void CameraKey()
        {
            lensIndex=(lensIndex+1)%4; azimuth=elevation=0;
            Hint(lensIndex==0?"Кабина":lensIndex==1?"Перед поездом":lensIndex==2?"Панорама":"Двери");
        }
        protected override void Pan(Vector2 delta)
        {
            if (page!=Page.Drive) return;
            azimuth=Mathf.Clamp(azimuth-delta.x*.15f,-108,108);
            elevation=Mathf.Clamp(elevation+delta.y*.12f,lensIndex==0?-28:-8,34);
        }
        void ToggleAuto()
        {
            run.TogglePilot();
            Hint(run.Pilot?"Автоведение включено":run.Engine.Emergency?"Сначала сбросьте экстренное":"Ручное управление");
        }
        void Doors()
        {
            var reason=run.DoorButton();
            if (reason!=null) Hint(reason);
        }
        void Reverse()
        {
            if (run.Pilot || run.Engine.Power>0 || !run.Engine.Stopped || !run.Engine.DoorsLocked || run.Engine.Emergency)
            { Hint("Ручной режим, полная остановка, закрытые двери и нулевая тяга."); return; }
            run.Engine.ToggleDirection(); refresh=0;
        }
        void Lever(bool power,float step)
        {
            var t=run.Engine;
            if (run.Pilot) { Hint("Переключитесь на ручное управление."); return; }
            if (t.Emergency || !t.DoorsLocked) return;
            float value=(power?t.Power:t.Brake)+step;
            if (value<.0001f) value=0;
            if (power)
            {
                if (t.Brake>0) { Hint("Сначала нажмите «Отпуск»."); return; }
                t.SetPower(value);
            }
            else t.SetBrake(value);
            refresh=0;
        }
        void DriveKeys()
        {
            if (Input.GetKeyDown(KeyCode.C)) CameraKey();
            if (Input.GetKeyDown(KeyCode.H)) game.Horn();
            if (Input.GetKeyDown(KeyCode.Space)) run.Emergency();
            if (Input.GetKeyDown(KeyCode.Return)) Doors();
            if (Input.GetKeyDown(KeyCode.R)) Reverse();
            if (Input.GetKeyDown(KeyCode.G)) game.StudioWipers();
            if (Input.GetKey(KeyCode.W)) Lever(true,Time.deltaTime);
            if (Input.GetKey(KeyCode.S)) Lever(true,-Time.deltaTime);
            if (Input.GetKey(KeyCode.D)) Lever(false,Time.deltaTime);
            if (Input.GetKey(KeyCode.A)) Lever(false,-Time.deltaTime);
        }
        void FixedUpdate()
        {
            if (run==null || game.Background64 || page!=Page.Drive) return;
            prior=run.Engine.Position; priorDoor=run.Engine.DoorTravel;
            run.Step(game.CurrentClimate);
            if (run.Finished) Go(Page.Result);
        }
        new void LateUpdate()
        {
            if (run==null || page==Page.Prepare || game.Background64) return;
            bool live=page==Page.Drive;
            float fraction=live?Mathf.Clamp01((Time.time-Time.fixedTime)/Time.fixedDeltaTime):1;
            var t=run.Engine;
            game.DrawStudio(run,rail,Mathf.Lerp(prior,t.Position,fraction),
                Mathf.Lerp(priorDoor,t.DoorTravel,fraction),fraction,live,lensIndex,azimuth,elevation);
            if (live && Time.unscaledTime>=refresh) Values();
        }
        void Values()
        {
            refresh=Time.unscaledTime+.1f;
            if (liveFps) liveFps.text=game.LiveFpsText34;
            var t=run.Engine;
            speedLabel.text=$"{t.Kmh:0} / {run.Limit} км/ч";
            speedLabel.color=t.Kmh>run.Limit+1?Coral:Frost;
            goalLabel.text=$"{run.Goal}   ·   {run.Distance:0} м";
            var a=run.AspectAhead;
            signalLabel.color=a==Aspect.Stop?Coral:a==Aspect.Clear?Sea:Amber;
            string state=a==Aspect.Stop?"Красный":a==Aspect.Caution?"Жёлтый":"Зелёный";
            signalLabel.text=run.Waiting?$"Ожидание {run.Wait:0.0} с":$"{state}   {run.SignalDistance:0} м";
            directionLabel.text=t.Direction>0?"Вперёд":"Назад";
            autoLabel.text=run.Pilot?"Вручную":"Авто";
            autoLabel.color=run.Pilot?Amber:Sea;
            doorsLabel.text=t.CanCloseDoors?"Закрыть двери":!t.DoorsLocked?"Посадка":"Открыть двери";
            doorsLabel.color=t.CanCloseDoors || run.Ready?Sea:Frost;
            tractionLabel.text=$"Тяга  {t.Power*100:0} %";
            brakingLabel.text=$"Тормоз  {t.Brake*100:0} %";
            float speed=run.Envelope(out float range,out int limit);
            bool brake=t.Speed>speed+.55f;
            driveHint.color=t.Emergency || brake?Coral:Amber;
            driveHint.text=t.Emergency?"Экстренное! После остановки нажмите «Экстр.» повторно.":
                !t.DoorsLocked?t.CanCloseDoors?"Посадка завершена. Закройте двери.":"Идёт посадка. Тяга заблокирована.":
                run.Waiting?"Дождитесь зелёного сигнала":
                brake?$"Тормозите!   {limit} км/ч через {range:0} м":
                Time.unscaledTime<hintUntil?hint:
                run.Ready?"Поезд у метки ОП. Откройте двери.":
                run.Distance< -Line.Tolerance?"Перелёт метки. Остановитесь и сдайте назад.":
                run.Pilot?"Автоведение   ·   Станций пройдено: "+run.Served:
                $"Путь {t.Position:0} м   ·   Цилиндр {t.Cylinder*100:0} %   ·   Цель {limit} км/ч через {range:0} м";
        }
        void DrivePage(RectTransform p)
        {
            if (page==Page.Prepare)
            {
                Box(p,-Width,-Height,Width*3,Height*3,Ink,ShapeType.Plain);
                var loader=Card(p,585,267);
                Caption(loader,book.Line.Title,18,18,549,61,28,Frost,true,Center);
                progress=Caption(loader,"Сборка пути",18,89,549,48,22,Sea,true,Center);
                Tap(loader,"В редактор",18,180,549,64,EndRide,Slate,Frost);
                return;
            }
            if (page!=Page.Drive)
            {
                var card=Card(p,585,450);
                bool pause=page==Page.Pause;
                var t=run.Engine;
                Caption(card,pause?"Пауза":run.Result,18,14,549,56,30,pause?Frost:run.Arrived?Sea:Coral,true,Center);
                Caption(card,book.Line.Title+"   ·   "+book.Line.Length+" м",18,71,549,42,21,Frost,true,Center);
                Caption(card,$"Пройдено {t.Position:0} м   ·   Время {t.Elapsed:0} с   ·   Пик {t.Peak:0} км/ч",
                    18,117,549,36,19,Muted,false,Center);
                Caption(card,$"Остановки {run.Served} / {book.Line.Stops-1}   ·   Превышение {t.SpeedingTime:0.0} с",
                    18,156,549,36,19,Muted,false,Center);
                Caption(card,pause?"Следующая станция: "+run.Goal:run.Arrived?"Оценка: "+run.Score+" из 100":"Остановка: "+run.Goal,
                    18,195,549,37,20,Amber,true,Center);
                if (pause) Tap(card,"Продолжить",18,240,549,56,Back,Sea,Ink);
                Tap(card,"Сначала",18,309,549,56,Again,Slate,Frost);
                Tap(card,"В редактор",18,378,549,56,EndRide,pause?Slate:Sea,pause?Frost:Ink);
                return;
            }
            float w=Width-28;
            var top=Box(p,14,14,w,Tall?138:85,Panel).rectTransform;
            speedLabel=Caption(top,"",12,4,200,69,26,Frost,true,Center);
            goalLabel=Caption(top,"",228,4,w-241-(Tall?0:296),37,22,Frost,true,Center);
            signalLabel=Caption(top,"",228,40,w-241-(Tall?0:296),36,19,Sea,true,Center);
            Tap(top,"Камера",w-284,Tall?78:10,132,54,CameraKey,Slate,Frost);
            Tap(top,"Пауза",w-142,Tall?78:10,132,54,PauseDrive,Slate,Frost);
            Tap(p,"Тифон",14,Tall?166:112,126,56,game.Horn,Panel,Frost);
            Tap(p,"Щётки",150,Tall?166:112,126,56,game.StudioWipers,Panel,Sea);
            if (game.ShowLiveFPS)
                liveFps=Caption(p,game.LiveFpsText34,Width-148,Tall?166:112,134,48,17,Frost,true,Right);
            float h=Height-88;
            float bar=Tall?w*.5f-4:Mathf.Min(336,w*.31f);
            float pad=Tall?4:8;
            var control=Box(p,14,Height-167,w,153,Panel).rectTransform;
            Text Pair(float at,bool power)
            {
                Tap(control,"–",at,5,65,64,()=>Lever(power,-.1f),Slate,Frost,25);
                Tap(control,"+",at+bar-65,5,65,64,()=>Lever(power,.1f),Slate,Frost,25);
                return Caption(control,"",at+70,5,bar-140,64,19,power?Sea:Amber,true,Center);
            }
            tractionLabel=Pair(0,true);
            brakingLabel=Pair(w-bar,false);
            float a=Tall?Height-246:Height-162;
            float extra=Tall?w:w-bar*2-16;
            float left=Tall?14:14+bar+8;
            Tap(p,"Выбег",left,a,extra*.5f-4,64,()=>Lever(true,-1),Slate,Sea);
            Tap(p,"Отпуск",left+extra*.5f+4,a,extra*.5f-4,64,()=>Lever(false,-1),Slate,Amber);
            autoLabel=Tap(p,"Авто",14,h,w*.19f-pad,64,ToggleAuto,Slate,Sea);
            directionLabel=Tap(p,"Вперёд",14+w*.19f,h,w*.21f-pad,64,Reverse,Slate,Frost);
            doorsLabel=Tap(p,"Открыть двери",14+w*.40f,h,w*.37f-pad,64,Doors,Slate,Frost);
            Tap(p,"Экстр.",14+w*.77f,h,w*.23f,64,run.Emergency,Coral,Ink);
            var hintPanel=Box(p,14,Tall?Height-316:Height-236,w,58,Panel).rectTransform;
            driveHint=Caption(hintPanel,"",12,0,w-24,58,19,Frost,true,Center);
            Values();
        }
    }
}
