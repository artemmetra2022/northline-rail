using System;
using UnityEngine;
using UnityEngine.UI;

namespace RailSim
{
    // The editor only chooses the formation, owns the draft and prepares
    // scenery. No parallel driver UI, input handling or driving loop.
    internal sealed partial class MapStudio
    {
        Text progress;
        int choice79;
        bool reverse79;
        protected override void Pan(Vector2 delta) { } // gestures on the drawing are handled by StudioPlot
        void BeginRide()
        {
            string problem=book.Line.Problem();
            if (problem!=null) { Message(problem,true); return; }
            if (!Draft()) { pending=true; return; }
            reverse79=false;
            Go(Page.Choose);
        }
        string Problem79(Consist41 plan)
        {
            if (!plan.Fits) return "Этот состав не помещается на платформе.";
            if (plan.Length+50>book.Line.Length) return "Путь короткий. Требуется не менее "+Mathf.CeilToInt(plan.Length+50)+" м.";
            if (!FleetHost35.CanBuild79(plan)) return "Модель состава недоступна в этой сборке.";
            return book.Line.Problem();
        }
        void DrivePage(RectTransform p)
        {
            Box(p,-Width,-Height,Width*3,Height*3,Ink,ShapeType.Plain);
            if (page==Page.Prepare)
            {
                var loader=Card(p,540,220);
                progress=Caption(loader,"Сборка пути…",16,20,508,78,25,Frost,true,Center);
                Tap(loader,"К схеме",125,120,290,70,EndRide,Slate,Sea);
                return;
            }
            var panel=Card(p,612,650);
            Caption(panel,"Выберите поезд",20,10,572,58,31,Frost,true,Center);
            Caption(panel,book.Line.Title+"   ·   "+book.Line.Length+" м",20,68,572,44,21,Muted,false,Center);
            for (int i=0;i<FleetPanel35.codes45.Length;i++)
            {
                int slot=i;
                bool selected=slot==choice79;
                Tap(panel,FleetPanel35.names45[i],18+292*(i%2),122+84*(i/2),282,74,
                    ()=>{choice79=slot;Rebuild();},selected?Sea:Slate,selected?Ink:Frost,22);
            }
            string issue=Problem79(new Consist41(FleetPanel35.codes45[choice79]));
            if(issue!=null)Caption(panel,issue,18,460,576,76,19,Coral,false,Center);
            else if(book.Line.Loop79>=0)
                Caption(panel,"Обратный конец пути занят встречным №706.",18,460,576,76,19,Muted,false,Center);
            else{
                string from=reverse79?book.Line.Sections[book.Line.Count-1].Station:book.Line.Origin;
                Caption(panel,"Старт: "+from,18,462,316,72,19,Muted,false,Center);
                Tap(panel,reverse79?"Прямой рейс":"Обратный рейс",342,464,252,68,
                    ()=>{reverse79=!reverse79;Rebuild();},Slate,Sea,21);
            }
            Tap(panel,"К схеме",18,552,162,78,Back,Slate,Frost);
            Tap(panel,"Вручную",192,552,195,78,issue==null?(Action)(()=>Start79(false)):null,Slate,Sea,22);
            Tap(panel,"Авто",399,552,195,78,issue==null?(Action)(()=>Start79(true)):null,issue==null?Amber:Slate,Ink,22);
        }
        void Start79(bool automatic)
        {
            try
            {
                var plan=new Consist41(FleetPanel35.codes45[choice79]);
                string issue=Problem79(plan);
                if (issue!=null) { Go(Page.Plan,issue,true); return; }
                run=new StudioRun(book.Line);
                rail=new RailRoute(run.Map);
                projected=null;
                run.Start79(plan,rail,automatic,reverse79);
                game.PrepareStudio(run,rail);
                Go(Page.Prepare);
            }
            catch(Exception e) { Failed79(e); }
        }
        void Prepare()
        {
            try
            {
                float ready=game.PrepareStudioFrame();
                if (ready<1) { progress.text="Сборка пути    "+Mathf.RoundToInt(ready*100)+" %"; return; }
                CancelCaptures();
                page=Page.Drive;
                gameObject.SetActive(false);
                game.DriveStudio79(run,rail);
            }
            catch(Exception e) { Failed79(e); }
        }
        void Failed79(Exception e)
        {
            Debug.LogException(e);
            EndRide(e is InvalidOperationException?e.Message:"Не удалось открыть 3D. Карта осталась в редакторе.");
        }
        void EndRide()=>EndRide("");
        internal void EndRide(string error)
        {
            game.StopStudio();
            run=null;
            gameObject.SetActive(true);
            bool failed=!string.IsNullOrEmpty(error);
            Go(Page.Plan,failed?error:"Испытание окончено. Правки на месте.",failed);
        }
        void OnDestroy() { if (game && run!=null) game.ReleaseStudioWorld(); }
    }
}
