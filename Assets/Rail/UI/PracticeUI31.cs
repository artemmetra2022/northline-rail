using System;
using UnityEngine;
using UnityEngine.UI;

namespace RailSim
{
    // Practice navigation owns no simulation, record, or preferences. The host
    // controls both independent slots and all changes to the current run.
    public sealed partial class DriverUI
    {
        bool practiceHub31, summaryOpen31, summaryStops31;
        int localPracticeQuestion31;
        JourneyId practiceRoute31 = JourneyId.Clear;
        WeatherKind practiceSky31;
        DayPart practiceHour31;

        void PracticeMenuEntry31(RectTransform root, float top)
        {
            // Fits directly under the right resume card and aligns with options.
            // At Width=1180 the left options end at 642; this starts at 718.
            Key(root,"Учебный центр  /  Свободная поездка",Width-462,top+638,424,56,
                OpenPracticeHub31,Slate,Sea,18);
        }

        void OpenPracticeHub31()
        {
            if(game.Page != ScreenMode.Menu)return;
            practiceSky31=game.Conditions.Sky;practiceHour31=game.Conditions.Hour;
            practiceHub31=true;Rebuild();
        }

        public bool TryClosePractice31()
        {
            if(game.PracticeQuestion31){game.AnswerPractice31(false);return true;}
            if(localPracticeQuestion31!=0){localPracticeQuestion31=0;Rebuild();return true;}
            if(summaryOpen31){summaryOpen31=false;summaryStops31=false;Rebuild();return true;}
            if(practiceHub31){practiceHub31=false;Rebuild();return true;}
            return false;
        }

        void OpenSummary31()
        {
            summaryOpen31=true;summaryStops31=false;Rebuild();
        }

        bool DrawPractice31(RectTransform page)
        {
            if(game.Page!=ScreenMode.Menu)practiceHub31=false;
            if(game.Page!=ScreenMode.Result){summaryOpen31=false;summaryStops31=false;}
            if(game.Page!=ScreenMode.Paused)localPracticeQuestion31=0;
            if(game.PracticeQuestion31){DrawPracticeQuestion31(page);return true;}
            if(localPracticeQuestion31!=0){DrawLessonQuestion31(page);return true;}
            if(summaryOpen31){DrawSummary31(page);return true;}
            if(practiceHub31){DrawPracticeHub31(page);return true;}
            if(game.PracticeMode==PracticeMode31.None)return false;
            if(game.Page==ScreenMode.Paused){DrawPracticePause31(page);return true;}
            if(game.Page==ScreenMode.Result){DrawPracticeResult31(page);return true;}
            return false;
        }

        RectTransform PracticeModal31(RectTransform page,float width,float height)
        {
            Box(page,-150,-150,Width+300,Height+300,new Color(.01f,.04f,.07f,.64f),ShapeType.Plain);
            return Box(page,(Width-width)*.5f,(Height-height)*.5f,width,height,Ink).rectTransform;
        }

        static string PracticeWrap31(string s,int max)
        {
            if(string.IsNullOrEmpty(s))return "";
            var result=new System.Text.StringBuilder(s.Length+12);
            int used=0;
            foreach(string word in s.Split(' '))
            {
                if(used!=0)
                {
                    if(used+1+word.Length>max){result.Append('\n');used=0;}
                    else{result.Append(' ');used++;}
                }
                result.Append(word);used+=word.Length;
            }
            return result.ToString();
        }

        string PracticeName31 => game.PracticeMode==PracticeMode31.Lesson?"Учебный центр":"Свободная поездка";

        void DrawPracticeHub31(RectTransform page)
        {
            var p=PracticeModal31(page,900,650);
            Label(p,"ПРАКТИКА   /   СЕВЕРНАЯ ЛИНИЯ",22,13,856,35,18,Sea,true,Center);
            Label(p,"Учитесь и исследуйте без баллов",22,50,856,55,34,Frost,true,Center);
            Label(p,"Две отдельные записи. Оценочный рейс и его рекорд не изменяются.",22,106,856,30,18,Muted,false,Center);
            var lesson=Box(p,20,155,418,416,Slate).rectTransform;
            var free=Box(p,452,155,428,416,Slate).rectTransform;
            Box(lesson,0,9,4,398,Sea,ShapeType.Plain);
            Box(free,0,9,4,398,Amber,ShapeType.Plain);

            Label(lesson,"Учебный центр",20,10,378,48,29,Frost,true);
            Label(lesson,"5 коротких упражнений",20,62,378,30,20,Sea,true);
            string[] stages={"Осмотр кабины","Двери и посадка","Набор скорости","Служебное торможение","Красный сигнал"};
            for(int i=0;i<stages.Length;i++)
            {
                Box(lesson,20,104+i*30,22,22,Panel,ShapeType.Circle);
                Label(lesson,(i+1).ToString(),20,104+i*30,22,22,14,Sea,true,Center);
                Label(lesson,stages[i],54,101+i*30,340,28,18,Frost);
            }
            Key(lesson,"Начать обучение",20,260,378,54,()=>game.StartPractice31(PracticeMode31.Lesson,JourneyId.Clear,WeatherKind.Clear,DayPart.Day),Amber,Ink,22);
            PracticeSlot31(lesson,PracticeMode31.Lesson,20,326,378,"Продолжить обучение");

            Label(free,"Свободная поездка",20,8,388,39,29,Frost,true);
            Label(free,"Параметры новой поездки",20,47,388,17,14,Amber);
            Label(free,"Линия",20,64,75,39,20,Muted);
            Key(free,"3,0 км",112,64,140,45,()=>{practiceRoute31=JourneyId.Clear;Rebuild();},
                practiceRoute31==JourneyId.Clear?Frost:Panel,practiceRoute31==JourneyId.Clear?Ink:Frost,20);
            Key(free,"5,4 км",269,64,139,45,()=>{practiceRoute31=JourneyId.Coast705;Rebuild();},
                practiceRoute31==JourneyId.Coast705?Frost:Panel,practiceRoute31==JourneyId.Coast705?Ink:Frost,20);
            Label(free,practiceRoute31==JourneyId.Clear?"Сосновая — Озёрная":"Сосновая — Северный Мыс",20,113,388,29,18,Muted);
            Label(free,"Погода",20,153,154,48,20,Frost);
            Key(free,NorthLine.WeatherName(practiceSky31),190,153,218,48,
                ()=>{practiceSky31=(WeatherKind)(((int)practiceSky31+1)%4);Rebuild();},Panel,Sea,20);
            Label(free,"Время суток",20,207,168,45,20,Frost);
            Key(free,NorthLine.HourName(practiceHour31),190,207,218,45,
                ()=>{practiceHour31=(DayPart)(((int)practiceHour31+1)%3);Rebuild();},Panel,Sea,20);
            Key(free,"Начать поездку",20,260,388,54,
                ()=>game.StartPractice31(PracticeMode31.Free,practiceRoute31,practiceSky31,practiceHour31),Amber,Ink,22);
            PracticeSlot31(free,PracticeMode31.Free,20,326,388,"Продолжить поездку");

            Key(p,"Назад к рейсам",230,587,440,48,()=>TryClosePractice31(),Panel,Frost,21);
        }

        void PracticeSlot31(RectTransform card,PracticeMode31 mode,float x,float y,float width,string title)
        {
            bool exists=game.PracticeHasSave31(mode);
            Label(card,PracticeWrap31(game.PracticeSlotText31(mode),42),x,y,width,30,14,exists?Sea:Muted);
            if(exists)Key(card,title,x,y+34,width,51,()=>game.ResumePractice31(mode),Sea,Ink,20);
            else
            {
                Box(card,x,y+34,width,51,Panel);
                Label(card,"Нет записи для продолжения",x,y+34,width,51,17,Muted,false,Center);
            }
        }

        void DrawPracticeQuestion31(RectTransform page)
        {
            var p=PracticeModal31(page,640,355);
            Label(p,PracticeWrap31(game.PracticeQuestionTitle31,36),18,17,604,72,30,Frost,true,Center);
            Label(p,PracticeWrap31(game.PracticeQuestionBody31,62),26,100,588,92,20,Muted,false,Center);
            Key(p,"Отмена",40,211,560,55,()=>game.AnswerPractice31(false),Slate,Frost,23);
            Key(p,"Подтвердить",40,277,560,56,()=>game.AnswerPractice31(true),Amber,Ink,23);
        }

        void BuildPracticeCue31()
        {
            if(game.PracticeMode==PracticeMode31.None)return;
            // Keep the normal advisory band and touch-blocking policy, not a new
            // layer over the cab. The narrower band also clears the Centre key.
            cue.anchoredPosition=new Vector2(Width*.5f-237,cue.anchoredPosition.y);
            cue.sizeDelta=new Vector2(474,47);
            advice.rectTransform.sizeDelta=new Vector2(474,47);
            advice.fontSize=17;
        }

        void AskLessonChange31(int action){localPracticeQuestion31=action;Rebuild();}
        void DrawLessonQuestion31(RectTransform page)
        {
            int action=localPracticeQuestion31;bool skip=action==1;
            var p=PracticeModal31(page,600,340);
            Label(p,skip?"Пропустить упражнение?":"Повторить упражнение?",10,16,580,67,30,Frost,true,Center);
            string description=skip?"Этот этап будет отмечен как пропущенный.\nОн не считается выполненным.":"Текущая демонстрация начнётся заново.\nПоложение поезда может измениться.";
            Label(p,description,20,94,560,72,20,Muted,false,Center);
            Key(p,"Отмена",38,191,524,53,()=>TryClosePractice31(),Slate,Frost,22);
            Key(p,skip?"Да, пропустить":"Да, повторить",38,257,524,59,()=>{
                localPracticeQuestion31=0;
                if(skip)game.SkipLesson31();else game.RepeatLesson31();
                Rebuild();
            },Amber,Ink,23);
        }

        void DrawPracticePause31(RectTransform page)
        {
            var p=PracticeModal31(page,600,660);
            Label(p,"Пауза  /  "+PracticeName31,14,14,572,58,32,Frost,true,Center);
            Label(p,PracticeWrap31(game.PracticeSaveNote31,60),22,78,556,45,17,Sea,false,Center);
            bool lesson=game.PracticeMode==PracticeMode31.Lesson;
            string objective=lesson?game.PracticeStageTitle31:Run.GoalName;
            Label(p,objective,16,126,568,35,23,Amber,true,Center);
            Label(p,PracticeWrap31(game.PracticeHint31,62),22,163,556,54,18,Frost,false,Center);
            if(lesson)
            {
                Key(p,"Пропустить этап",46,232,248,53,()=>AskLessonChange31(1),Slate,Frost,19);
                Key(p,"Повторить этап",306,232,248,53,()=>AskLessonChange31(2),Slate,Sea,19);
            }
            else
            {
                if(game.PracticeCanReturn31)
                    Key(p,"Вернуться к метке",46,232,508,53,game.ReturnPracticeToMark31,Slate,Sea,21);
                else Label(p,"Погода: "+NorthLine.WeatherName(game.Conditions.Sky)+" · "+NorthLine.HourName(game.Conditions.Hour),24,232,552,53,20,Muted,false,Center);
            }
            Options(p,71,301);
            Label(p,game.PerformanceSummary,20,360,560,29,17,Muted,false,Center);
            Key(p,"Продолжить",46,400,508,66,game.TogglePause,Amber,Ink,26);
            Key(p,"В меню",46,478,508,60,game.Menu,Slate,Frost,23);
            if(!lesson)Key(p,"Закончить свободную поездку",46,550,508,59,game.RequestEndPractice31,Slate,Amber,21);
            Label(p,"В меню — с сохранением записи",16,612,568,32,17,Muted,false,Center);
        }

        void DrawPracticeResult31(RectTransform page)
        {
            var p=PracticeModal31(page,640,406);
            RunSummary31 summary=game.Summary31();
            Label(p,PracticeName31,16,13,608,38,19,Sea,true,Center);
            Label(p,PracticeWrap31(game.PracticeMode==PracticeMode31.Lesson?game.PracticeStageTitle31:summary.Title,31),18,59,604,90,35,Frost,true,Center);
            Label(p,"Тренировка без баллов и рекордов",19,165,602,43,22,Muted,false,Center);
            Label(p,PracticeWrap31(game.PracticeSaveNote31,66),20,216,600,36,17,Muted,false,Center);
            Key(p,"Разбор",52,266,536,58,OpenSummary31,Amber,Ink,23);
            Key(p,"В меню",52,336,536,51,game.Menu,Slate,Frost,22);
        }

        void DrawSummary31(RectTransform page)
        {
            RunSummary31 summary=game.Summary31();
            var p=PracticeModal31(page,900,690);
            bool lesson=game.PracticeMode==PracticeMode31.Lesson;
            Label(p,PracticeWrap31(lesson?game.PracticeStageTitle31:summary.Title,52),20,8,860,lesson?45:64,30,Frost,true,Center);
            if(lesson)Label(p,"Данные последнего упражнения",20,53,860,26,17,Muted,false,Center);
            Key(p,"Показатели",30,82,410,52,()=>{summaryStops31=false;Rebuild();},summaryStops31?Slate:Sea,summaryStops31?Frost:Ink,22);
            Key(p,"Остановки",460,82,410,52,()=>{summaryStops31=true;Rebuild();},summaryStops31?Sea:Slate,summaryStops31?Ink:Frost,22);
            string[] rows=summaryStops31?summary.StopRows:summary.Rows;
            int gap=summaryStops31?112:43;
            int font=summaryStops31?18:17;
            for(int i=0;i<rows.Length;i++)
            {
                float y=145+i*gap;
                Box(p,30,y,840,gap-3,i%2==0?Slate:Panel,ShapeType.Plain);
                Label(p,PracticeWrap31(rows[i],84),44,y+2,812,gap-7,font,Frost,false);
            }
            Key(p,"Назад к результату",215,633,470,48,()=>TryClosePractice31(),Slate,Frost,22);
        }
    }
}
