using System;
using UnityEngine;
using UnityEngine.UI;

namespace RailSim
{
    internal sealed partial class MapStudio
    {
        static readonly string[] Tabs={"Путь","Станции","СЦБ","Пейзаж"};
        static readonly string[] Lands={"Хвойный лес","Берёзки","Луг","Озеро"};
        static readonly string[] Objects={"Нет объекта","Дом","Водонапорная башня","Путепровод"};
        static readonly string[] Signals={"Нет светофора","Зелёный","Жёлтый · 40","Красный · 8 с"};

        void Plan(RectTransform p)
        {
            var line=book.Line;
            if (projected!=line) { rail=new RailRoute(line); projected=line; }
            Tap(p,"Карты",14,12,100,59,Back,Slate,Frost);
            Tap(p,line.Title+(book.Dirty?" *":""),123,12,Width-435,59,
                ()=>Rename("Название карты",line.Title,(map,s,n)=>map.Title=n),Ink,Frost,25);
            Tap(p,"Сохранить",Width-303,12,139,59,()=>Go(Page.Save),Slate,Sea);
            Tap(p,"Проехать",Width-155,12,141,59,BeginRide,Amber,Ink);
            float bottom=Height-(Tall?116:90);
            float h=bottom-83, w=Tall?Width-28:448;
            float plotWidth=Tall?w:Width-w-40;
            float plotHeight=Tall?h-505:h;
            var panel=Box(p,14,83,plotWidth,plotHeight,new Color32(14,37,48,255)).rectTransform;
            Caption(panel,line.Length+" м   /   Станций: "+line.Stops,16,5,plotWidth*.5f-16,38,19,Frost,true);
            Caption(panel,(line.Loop79>=0?"Разъезд":"Один путь")+"    ·    1520 мм",plotWidth*.5f,5,plotWidth*.5f-15,38,17,Muted,false,Right);
            view=new Rect(14,127,plotWidth,plotHeight-111);
            var clip=Box(panel,0,44,view.width,view.height,new Color32(10,31,42,255),ShapeType.Plain).rectTransform;
            clip.gameObject.AddComponent<RectMask2D>();
            var drawing=new GameObject("План пути",typeof(RectTransform),typeof(CanvasRenderer));
            var rect=(RectTransform)drawing.transform;
            rect.SetParent(clip,false); rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.up;
            rect.anchoredPosition=Vector2.zero; rect.sizeDelta=view.size;
            plot=drawing.AddComponent<StudioPlot>(); plot.Bind(book,rail,lens);
            var signs=new RectTransform[line.Count+1];
            for (int i=0;i<=line.Count;i++)
            {
                string name=i==0?line.Origin:line.Sections[i-1].Station;
                if (name=="") continue;
                float labelWidth=Mathf.Min(180,Mathf.Max(76,18+name.Length*11));
                var sign=Box(rect,0,0,labelWidth,33,Panel).rectTransform;
                Caption(sign,name,4,0,labelWidth-8,33,16,MintText(i),true,Center);
                signs[i]=sign;
            }
            plot.Labels(signs);
            Color MintText(int boundary)=>boundary==book.Index+1?Amber:Sea;
            float y=plotHeight-60;
            Caption(panel,line.Origin+" — "+line.Sections[line.Count-1].Station,14,y,plotWidth-260,52,19,Sea,true);
            Vector2 middle=view.size*.5f;
            Tap(panel,"–",plotWidth-230,y,62,52,()=>plot.Zoom(.68f,middle),Slate,Frost,28);
            Tap(panel,"Вся",plotWidth-160,y,80,52,()=>{ lens.Reset(); plot.Pan(Vector2.zero); },Slate,Frost);
            Tap(panel,"+",plotWidth-72,y,62,52,()=>plot.Zoom(1.48f,middle),Slate,Frost,28);

            var controls=Box(p,Tall?14:Width-w-14,Tall?bottom-493:83,w,Tall?493:h,Panel).rectTransform;
            Inspector(controls,w);
            float k=Height-69;
            Tap(p,"Отменить",14,k,142,55,book.CanUndo?(Action)(()=>{book.Undo(); Change();}):null,Slate,Sea);
            Tap(p,"Повторить",166,k,142,55,book.CanRedo?(Action)(()=>{book.Redo(); Change();}):null,Slate,Sea);
            Tap(p,"Справка",Width-146,k,132,55,()=>Go(Page.Guide),Slate,Frost);
            Status(p,Tall?14:318,Tall?bottom:k,Tall?Width-28:Width-474,Tall?44:55);
        }

        void Inspector(RectTransform p,float w)
        {
            var s=book.Current;
            int id=book.Index, at=book.Line.Start(id), count=book.Line.Count;
            Tap(p,"<",4,4,66,56,()=>Select((id+count-1)%count,true),Slate,Frost,23);
            Caption(p,"Участок "+(id+1)+" / "+count,75,0,w-150,36,23,Frost,true,Center);
            Caption(p,at+" — "+(at+s.Metres)+" м",75,35,w-150,26,17,Muted,false,Center);
            Tap(p,">",w-70,4,66,56,()=>Select((id+1)%count,true),Slate,Frost,23);
            for (int i=0;i<Tabs.Length;i++)
            {
                var choice=(Tab)i;
                Tap(p,Tabs[i],3+i*w/4,72,w/4-6,57,()=>{tab=choice; Go(Page.Plan);},
                    tab==choice?Sea:Slate,tab==choice?Ink:Frost,17);
            }
            void Stepper(int row,string label,string value,Action<StudioSection,int> move)
            {
                float y=142+row*68;
                Tap(p,"–",4,y,65,58,()=>Change(book.Edit((_,part)=>move(part,-1))),Slate,Frost,25);
                Caption(p,label,76,y,w-153,23,16,Muted,false,Center);
                Caption(p,value,76,y+20,w-153,38,21,Frost,true,Center);
                Tap(p,"+",w-69,y,65,58,()=>Change(book.Edit((_,part)=>move(part,1))),Slate,Frost,25);
            }
            switch (tab)
            {
                case Tab.Track:
                    Stepper(0,"Длина",s.Metres+" м",(part,d)=>{
                        part.Metres+=50*d;
                        if (part.Signal==StudioSignal.None) part.Post=Math.Min(part.Post,part.LastPost);
                        if (part.Object==StudioObject.None) part.Site=Math.Min(part.Site,part.LastPost);
                    });
                    Stepper(1,"Поворот",s.Turn==0?"Прямо":Math.Abs(s.Turn)+"° "+(s.Turn<0?"влево":"вправо"),
                        (part,d)=>part.Turn+=d*3);
                    Stepper(2,"Уклон",s.Rise.ToString("+0;-0;0")+" ‰",(part,d)=>part.Rise+=d*2);
                    Stepper(3,"Скорость",s.Speed+" км/ч",(part,d)=>part.Speed+=d*10);
                    Tap(p,"+ Участок",4,422,w*.55f-8,61,()=>Change(book.Insert()),Sea,Ink,20);
                    Tap(p,"Удалить",w*.55f+4,422,w*.45f-8,61,()=>Confirm("Удалить участок №"+(id+1)+"?",
                        "Вместе с путевыми объектами. Действие можно отменить.",
                        "Удалить",()=>{Go(Page.Plan); Change(book.Remove());},()=>Go(Page.Plan)),Slate,Coral);
                    break;
                case Tab.Stations:
                    Caption(p,"Начало линии   /   0 м",8,146,w-16,31,19,Muted);
                    Tap(p,book.Line.Origin,4,181,w-8,58,()=>Rename("Станция отправления",book.Line.Origin,
                        (map,part,n)=>map.Origin=n),Slate,Sea);
                    Caption(p,"Конец участка   /   "+(at+s.Metres)+" м",8,249,w-16,31,19,Muted);
                    bool stop=s.Station!="";
                    Tap(p,stop?s.Station:"+ Поставить станцию",4,284,w-8,58,()=>Rename("Имя станции",
                        s.Station,(map,part,n)=>part.Station=n),Slate,Sea);
                    bool end=id==count-1;
                    if (!end && stop)
                        Tap(p,"Убрать остановку",4,353,w-8,57,()=>Change(book.Edit((_,part)=>part.Station="")),Slate,Coral);
                    Caption(p,end?"Конечная обязательна. Чтобы добавить промежуточную, вставьте ещё участок.":
                        "Коснитесь названия для правки. Длина платформы — 204 м.",8,416,w-16,63,18,Muted);
                    break;
                case Tab.Signals:
                    Stepper(0,"Светофор",Signals[(int)s.Signal],(part,d)=>part.Signal=(StudioSignal)(((int)part.Signal+d+4)%4));
                    Stepper(1,"От начала участка",s.Post+" м",(part,d)=>part.Post+=50*d);
                    string signalHelp=s.Signal==StudioSignal.Hold?"Остановка перед красным на 8 с. Не проезжайте сигнал. Дистанция ожидания — до 110 м.":
                        s.Signal==StudioSignal.Yellow?"За жёлтым разрешено не больше 40 км/ч до конца участка.":
                        s.Signal==StudioSignal.Clear?"Разрешает движение. Перед следующим красным станет предупредительным.":
                        "Задайте тип стрелками верхней строки. На участке можно поставить один светофор.";
                    Stepper(2,"Направление",s.Facing==1?"По ходу":s.Facing==0?"Оба":"Обратное",
                        (part,d)=>part.Facing=(part.Facing+4+d)%3-1);
                    Tap(p,s.Passing?"Убрать разъезд":book.Line.Loop79<0?"+ Разъезд и встречный №706":"Разъезд на "+book.Line.Loop79+" м",
                        4,348,w-8,56,()=>Change(book.Edit((_,part)=>part.Passing=!part.Passing)),Slate,s.Passing?Coral:Sea);
                    Caption(p,s.Passing?"Два пути, стрелки и автоблокировка. Встречный ждёт освобождения пути.":
                        s.Signal==StudioSignal.None?"Разъезд: нужно 1800 м прямого пути без уклона, объектов и промежуточной платформы.":
                        (at+s.Post)+" м · "+signalHelp,8,409,w-16,70,17,Muted);
                    break;
                case Tab.Scenery:
                    Stepper(0,"Ландшафт",Lands[(int)s.Land],(part,d)=>part.Land=(StudioLand)(((int)part.Land+d+4)%4));
                    Stepper(1,"Объект пути",Objects[(int)s.Object],(part,d)=>part.Object=(StudioObject)(((int)part.Object+d+4)%4));
                    Stepper(2,"От начала участка",s.Site+" м",(part,d)=>part.Site+=50*d);
                    if (s.Object!=StudioObject.Bridge)
                        Stepper(3,"Сторона",s.Side<0?"Слева":"Справа",(part,d)=>part.Side=-part.Side);
                    Caption(p,s.Object==StudioObject.None?"Добавьте дом, башню или путепровод.":"От начала линии: "+(at+s.Site)+" м",
                        8,416,w-16,63,18,Muted);
                    break;
            }
        }

        string prompt, typing;
        bool latin;
        Text typed;
        Action<StudioLine,StudioSection,string> commit;
        void Rename(string title,string original,Action<StudioLine,StudioSection,string> rename)
        {
            prompt=title; typing=original; commit=rename;
            Go(Page.Typing);
        }
        void ApplyName()
        {
            string value=typing.Trim();
            if (!StudioLine.ValidName(value)) { Message("Нужна хотя бы одна буква или цифра.",true); return; }
            Change(book.Edit((line,s)=>commit(line,s,value)));
        }
        void Add(char key)
        {
            if (key=='\b') { if (typing.Length>0) typing=typing.Substring(0,typing.Length-1); }
            else if (!StudioLine.Allowed(key)) { Message("Буквы, цифры и знаки: пробел - . , №",true); return; }
            else if (typing.Length>=StudioLine.MaxTitle) { Message("Не более 20 символов.",true); return; }
            else typing+=key;
            typed.text=typing+"|"; Message("");
        }
        void TypeKeys()
        {
            foreach (char c in Input.inputString)
            {
                if (c=='\r' || c=='\n') { ApplyName(); return; }
                Add(c);
            }
        }
        void Keyboard(RectTransform root)
        {
            float w=Mathf.Min(860,Width-24);
            var p=Card(root,w,638);
            Caption(p,prompt,15,8,w-190,48,26,Frost,true);
            Caption(p,"До 20 знаков",w-170,8,153,48,17,Muted,false,Right);
            var field=Box(p,12,62,w-24,67,Ink).rectTransform;
            typed=Caption(field,typing+"|",15,0,w-54,67,25,Sea,true);
            string[] rows=latin?new[]{"1234567890-","QWERTYUIOP","ASDFGHJKL","ZXCVBNM.,№"}:
                new[]{"1234567890-","ЙЦУКЕНГШЩЗХЪ","ФЫВАПРОЛДЖЭЁ","ЯЧСМИТЬБЮ.№"};
            for (int row=0;row<rows.Length;row++)
            {
                string letters=rows[row]; float step=(w-20)/letters.Length;
                for (int i=0;i<letters.Length;i++)
                {
                    char key=letters[i];
                    Tap(p,key.ToString(),12+i*step,144+row*67,step-4,61,
                        ()=>Add(typing.Length==0 || typing.EndsWith(" ")?key:char.ToLowerInvariant(key)),Slate,Frost,22);
                }
            }
            float unit=(w-20)/6;
            Tap(p,latin?"АБВ":"ABC",12,413,unit-4,60,()=>{latin=!latin; Rebuild();},Slate,Sea);
            Tap(p,"Пробел",12+unit,413,unit*2-4,60,()=>Add(' '),Slate,Frost);
            Tap(p,"Стереть",12+unit*3,413,unit*1.5f-4,60,()=>Add('\b'),Slate,Frost);
            Tap(p,"Очистить",12+unit*4.5f,413,unit*1.5f-4,60,()=>{typing=""; Add('\b');},Slate,Coral);
            Status(p,16,480,w-32,59);
            Tap(p,"Отмена",12,554,w*.5f-18,65,Back,Ink,Frost);
            Tap(p,"Готово",w*.5f+6,554,w*.5f-18,65,ApplyName,Sea,Ink);
        }

        const int Free=int.MinValue;
        int first=Free, second=Free;
        Vector2 start, a, b;
        bool moved;
        protected override void CancelWorldInputs(){first=second=Free;}
        protected override bool WorldPointer(int id,Vector2 point,TouchPhase phase,float scale)
        {
            if (page!=Page.Plan) return false;
            Vector2 p=GuideCanvasPoint30(point)-view.position;
            if (phase==TouchPhase.Began)
            {
                if (!view.Contains(p+view.position)) return false;
                if (first==id || Input.touchCount<=1) first=second=Free;
                if (first==Free) { first=id; start=a=p; moved=false; }
                else if (second==Free) { second=id; b=p; moved=true; }
                return true;
            }
            if (id!=first && id!=second) return false;
            if (phase==TouchPhase.Ended || phase==TouchPhase.Canceled)
            {
                if (id==first) {first=second; a=b;}
                second=Free;
                if (phase==TouchPhase.Ended && !moved && (p-start).sqrMagnitude<100)
                {
                    int index=plot.Pick(p);
                    if (index>=0) Select(index,false);
                }
                return true;
            }
            if (second==Free)
            {
                if ((p-start).sqrMagnitude>=100) moved=true;
                if (moved) plot.Pan(p-a);
                a=p;
            }
            else
            {
                Vector2 before=(a+b)*.5f;
                float span=(a-b).magnitude;
                if (id==first) a=p; else b=p;
                if (span>9) plot.Zoom((a-b).magnitude/span,before);
                plot.Pan((a+b)*.5f-before);
            }
            return true;
        }
    }
}
