using System;
using UnityEngine;
using UnityEngine.UI;

namespace RailSim
{
    internal sealed partial class MapStudio : DriveCanvas
    {
        enum Page { Shelf, Plan, Save, Confirm, Typing, Guide, Prepare, Drive, Pause, Result }
        enum Tab { Track, Stations, Signals, Scenery }
        Page page;
        Tab tab;
        StudioStore files;
        StudioBook book;
        StudioLine projected;
        RailRoute rail;
        StudioRun run;
        readonly StudioPlot.Lens lens=new StudioPlot.Lens();
        StudioPlot plot;
        Rect view;
        string notice="", question, explanation, accept;
        Action yes, no;
        bool warning, pending, touched;
        float draftAt;
        Text status;
        bool Tall=>Width<1050;
        internal void Enter(NorthLine host)
        {
            game=host;
            files=new StudioStore(Application.persistentDataPath);
            Setup();
        }

        protected override Vector2 ReferenceSize(Rect area)=>area.width<area.height?
            new Vector2(650,1080):new Vector2(1120,700);
        static Text Fit(Text text,int min=13)
        {
            text.supportRichText=false;
            text.resizeTextForBestFit=true;
            text.resizeTextMinSize=min;
            text.resizeTextMaxSize=text.fontSize;
            text.horizontalOverflow=HorizontalWrapMode.Wrap;
            text.verticalOverflow=VerticalWrapMode.Truncate;
            return text;
        }
        Text Caption(RectTransform root,string label,float x,float y,float w,float h,int size,Color ink,bool bold=false,
            TextAnchor align=TextAnchor.MiddleLeft)=>Fit(Label(root,label,x,y,w,h,size,ink,bold,align));
        Text Tap(RectTransform root,string title,float x,float y,float w,float h,Action action,
            Color fill,Color ink,int size=19)
        {
            var pad=Box(root,x,y,w,h,fill).rectTransform;
            if (action!=null) Button(pad,action);
            return Caption(pad,title,5,0,w-10,h,size,action==null?Muted:ink,true,Center);
        }
        void Message(string text,bool error=false)
        {
            notice=text??""; warning=error;
            if (status) {status.text=notice; status.color=warning?Coral:Sea;}
        }
        void Go(Page target,string text="",bool error=false)
        {
            page=target; Message(text,error); Rebuild();
        }
        void Confirm(string title,string details,string ok,Action onYes,Action onNo)
        {
            question=title; explanation=details; accept=ok; yes=onYes; no=onNo;
            Go(Page.Confirm);
        }
        protected override void Draw(RectTransform root)
        {
            plot=null; status=null;
            if (page>=Page.Prepare) { DrivePage(root); return; }
            Box(root,-Width,-Height,Width*3,Height*3,Ink,ShapeType.Plain);
            switch (page)
            {
                case Page.Shelf: case Page.Save: Shelf(root); break;
                case Page.Plan: Plan(root); break;
                case Page.Typing: Keyboard(root); break;
                case Page.Guide: Guide(root); break;
                case Page.Confirm:
                    var p=Card(root,580,284);
                    Caption(p,question,22,18,536,58,29,Frost,true,Center);
                    Caption(p,explanation,22,82,536,91,21,Muted,false,Center);
                    Tap(p,"Отмена",20,198,256,64,no,Ink,Frost);
                    Tap(p,accept,288,198,272,64,yes,Amber,Ink);
                    break;
            }
        }
        RectTransform Card(RectTransform parent,float w,float h)=>
            Box(parent,(Width-w)*.5f,(Height-h)*.5f,w,h,new Color32(23,43,56,255)).rectTransform;
        void Status(RectTransform parent,float x,float y,float w,float h)
        {
            status=Caption(parent,notice,x,y,w,h,18,warning?Coral:Sea,false,Center);
        }

        void Shelf(RectTransform root)
        {
            bool writing=page==Page.Save;
            float w=Mathf.Min(900,Width-28);
            var p=Card(root,w,664);
            Caption(p,writing?"Сохранить карту":"Редактор карт",20,12,w-207,62,34,Frost,true);
            Tap(p,writing?"К схеме":"В меню",w-177,14,157,58,Back,Slate,Frost);
            if (!writing)
            {
                Tap(p,"Новая линия",20,88,w*.5f-25,62,()=>Open(StudioLine.New(),0),Sea,Ink,22);
                Tap(p,"Демо · Приозёрный ход",w*.5f+5,88,w*.5f-25,62,()=>Open(StudioLine.Demo(),0),Slate,Sea,20);
            }
            else Caption(p,book.Line.Title+"   /   "+book.Line.Length+" м",20,88,w-40,62,25,Sea,true);
            for (int i=0;i<=StudioStore.Slots;i++)
            {
                int slot=i;
                var entry=files.Load(i);
                bool draft=i==0, locked=entry.Future || entry.Fault;
                float y=166+63*i;
                if (draft && writing)
                {
                    Caption(p,"Выберите слот. Именованные карты не меняются автоматически.",20,y,w-40,55,18,Muted);
                    continue;
                }
                var row=Box(p,16,y,w-32,56,Ink).rectTransform;
                string prefix=draft?"Авто  ":i+"    ";
                string title=entry.Line==null?entry.Status:entry.Line.Title;
                Caption(row,prefix+title,13,0,w-260,entry.Line==null?56:33,19,entry.Line==null?Muted:Frost,true);
                if (entry.Line!=null)
                {
                    string sub=entry.Line.Length+" м   ·   Станций: "+entry.Line.Stops;
                    if (entry.Backup) sub+="   ·   "+entry.Status;
                    Caption(row,sub,13,30,w-260,24,16,entry.Backup?Amber:Muted);
                }
                if (!locked && (writing || entry.Line!=null))
                {
                    string action=writing?(entry.Occupied?"Заменить":"Записать"):draft?"Восстановить":"Открыть";
                    Tap(row,action,w-234,3,133,50,()=>{
                        if (writing)
                        {
                            if (entry.Occupied)
                                Confirm("Заменить карту №"+slot+"?",title+"   →   "+book.Line.Title,
                                    "Заменить",()=>Save(slot),()=>Go(Page.Save));
                            else Save(slot);
                        }
                        else Open(entry.Line,slot,entry.Backup);
                    },Slate,writing?Amber:Sea,17);
                }
                if (!writing && !locked && entry.Occupied)
                    Tap(row,"Уд.",w-94,3,58,50,()=>Confirm("Удалить карту?",title+" и её резервная копия будут удалены.",
                        "Удалить",()=>{var e=files.Erase(slot); Go(Page.Shelf,e??"Карта удалена",e!=null);},
                        ()=>Go(Page.Shelf)),Slate,Coral,16);
            }
            Status(p,16,607,w-32,49);
        }

        void Open(StudioLine line,int slot,bool backup=false)
        {
            book=new StudioBook(line,slot);
            tab=Tab.Track; lens.Reset(); pending=touched=false;
            Go(Page.Plan,backup?"Восстановлена исправная копия. Сохраните её в слот.":
                "Касание — выбор участка. Перетаскивание — обзор.");
        }

        void Save(int slot)
        {
            string error=files.Save(slot,book.Line);
            if (error!=null) { Go(Page.Save,error,true); return; }
            book.Saved(slot); pending=touched=false;
            Go(Page.Plan,"Сохранено в слот №"+slot+".");
        }
        bool Draft()
        {
            if (!pending) return true;
            pending=false;
            string error=files.Save(0,book.Line);
            if (error==null) return true;
            Message("Черновик: "+error,true); return false;
        }
        void RequestShelf()
        {
            if (book.Dirty && touched)
            {
                pending=true;
                if (!Draft())
                {
                    Confirm("Черновик не записан","Выйти без сохранения изменений?",
                        "Выйти",CloseBook,()=>Go(Page.Plan,"Попробуйте сохранить в слот.",true));
                    return;
                }
                Confirm("Перейти к списку?","Изменения есть в «Авто». Правки другой карты заменят этот черновик.",
                    "К списку",CloseBook,()=>Go(Page.Plan));
            }
            else CloseBook();
        }
        void CloseBook()
        {
            book=null; rail=null; projected=null; pending=false;
            Go(Page.Shelf);
        }
        void Change(string problem=null)
        {
            if (problem!=null) { Message(problem,true); return; }
            pending=touched=true; draftAt=Time.unscaledTime+1.5f;
            Go(Page.Plan,"Изменено. Для постоянной копии выберите «Сохранить».");
        }
        void Select(int index,bool centre)
        {
            book.Select(index);
            Go(Page.Plan);
            if (centre && lens.Zoom>1) plot.CentreSelection();
        }
        void Back()
        {
            switch(page)
            {
                case Page.Shelf: game.LeaveStudio(this); break;
                case Page.Plan: RequestShelf(); break;
                case Page.Confirm: no(); break;
                case Page.Prepare: EndRide(); break;
                case Page.Drive: PauseDrive(); break;
                case Page.Pause: Go(Page.Drive); break;
                case Page.Result: EndRide(); break;
                default: Go(Page.Plan); break;
            }
        }
        void Guide(RectTransform root)
        {
            float w=Mathf.Min(830,Width-32);
            var p=Card(root,w,652);
            Caption(p,"Как построить линию",24,12,w-48,52,29,Frost,true);
            string[] hints={
                "1   Нажмите на имя линии, чтобы переименовать её. «+ Участок» вставляет отрезок после выбранного.",
                "2   Выберите участок касанием или стрелками. Зум: два пальца, колесо или + / –. Свайп перемещает схему.",
                "3   Станция ставится в конце участка. Синий квадрат — объект. Цветные точки на ножках — светофоры.",
                "4   Красный: остановитесь перед светофором не дальше 110 м и ждите 8 с. Жёлтый: до 40 км/ч до конца участка.",
                "5   «Проехать»: цель — ОП ±8 м. Снимите тягу, остановитесь, откройте двери, дождитесь посадки и закройте.",
                "6   ПК: W/S — тяга, D/A — тормоз, Enter — двери, R — реверс, C — вид, пробел — экстренное, Esc — назад.",
                "7   «Авто» в списке — один общий черновик. Для хранения разных линий используйте шесть слотов."
            };
            for (int i=0;i<hints.Length;i++) Caption(p,hints[i],24,69+71*i,w-48,66,21,i%2==0?Frost:Muted);
            Tap(p,"К схеме",24,575,w-48,57,Back,Sea,Ink);
        }
        void Update()
        {
            if (game.Background64) return;
            game.Energy61(page==Page.Drive);
            ReadInput();
            if (!isActiveAndEnabled) return;
            if (Input.GetKeyDown(KeyCode.Escape)) { Back(); return; }
            if (pending && Time.unscaledTime>=draftAt) Draft();
            if (page==Page.Typing) TypeKeys();
            else if (page==Page.Prepare) Prepare();
            else if (page==Page.Drive) DriveKeys();
            else if (page==Page.Plan && Input.mouseScrollDelta.y!=0)
            {
                var point=GuideCanvasPoint30(Input.mousePosition);
                if (view.Contains(point)) plot.Zoom(Mathf.Pow(1.2f,Input.mouseScrollDelta.y),point-view.position);
            }
        }
        void OnApplicationPause(bool paused)
        {
            if (!game) return;
            game.Suspend64(paused);
            if (paused) Suspend();
        }
        void OnApplicationFocus(bool focused)
        {
            if (!game) return;
            game.Focus64(focused);
            if (!focused) Suspend();
        }
        void Suspend()
        {
            CancelCaptures();
            if (page==Page.Drive) PauseDrive();
            Draft();
        }
        void OnApplicationQuit()=>Draft();
    }
}
