using System;
using System.Collections.Generic;

namespace RailSim
{
    internal enum StudioSignal { None, Clear, Yellow, Hold }
    internal enum StudioLand { Pine, Birch, Meadow, Lake }
    internal enum StudioObject { None, Cottage, WaterTower, Bridge }

    // One section starts immediately after a node and ends at the next node.
    // Positions are integral chainages, never scene coordinates or object IDs.
    internal sealed class StudioSection
    {
        internal int Metres = 600, Turn, Rise, Speed = 70;
        internal string Station = "";
        internal StudioSignal Signal;
        internal int Post = 200;
        internal int Facing=1; // +1 eastbound, -1 westbound, 0 paired
        internal bool Passing;
        internal StudioLand Land;
        internal StudioObject Object;
        internal int Site = 150;
        internal int Side = -1;
        internal StudioSection Copy() => (StudioSection)MemberwiseClone();
        internal int MaxTurn => (Metres-225)*35/3000*3;
        internal int LastPost => Metres-250;

        // Leave 25 m behind the origin and a 200 m level tangent for
        // PassengerStation (-186..+18 m). Peak curvature < 1 / 1090 m.
        float Fraction(float s) => Math.Max(0,Math.Min(1,(s-25)/(Metres-225)));
        internal float Heading(float s)
        {
            float u = Fraction(s);
            return Turn*u*u*(3-2*u);
        }
        internal float Grade(float s)
        {
            float u = Fraction(s);
            if (Rise == 0 || u <= 0 || u >= 1) return 0;
            double wave = Math.Sin(u*Math.PI);
            return (float)(Rise*.001*wave*wave);
        }

        internal string Problem()
        {
            if (Metres<500 || Metres>1000 || Metres%50!=0) return "Длина участка — от 500 до 1000 м, шаг 50 м.";
            if (Turn < -MaxTurn || Turn > MaxTurn || Turn%3!=0)
                return "Для такого поворота удлините участок. Предел здесь: ±"+MaxTurn+"°.";
            if (Rise < -8 || Rise > 8 || Rise%2!=0) return "Уклон — от –8 до +8 ‰, шаг 2 ‰.";
            if (Speed<40 || Speed>110 || Speed%10!=0) return "Скорость — от 40 до 110 км/ч, шаг 10.";
            if (Facing< -1 || Facing>1 || (uint)Signal>3 || (uint)Land>3 || (uint)Object>3 || Side!=1 && Side!=-1)
                return "Неизвестный тип объекта.";
            if (Post<100 || Post>LastPost || Post%50!=0)
                return "Светофор: от 100 до "+LastPost+" м от начала участка.";
            if (Site<100 || Site>LastPost || Site%50!=0)
                return "Объект: от 100 до "+LastPost+" м от начала участка.";
            if (Signal!=StudioSignal.None && Object==StudioObject.Bridge && Site==Post)
                return "Сместите мост или светофор хотя бы на 50 м.";
            return null;
        }
    }

    internal sealed class StudioLine
    {
        internal const int MaxMetres = 5000, MaxSections = 10, MaxTitle = 20;
        internal string Title = "Моя линия", Origin = "Начальная";
        internal readonly List<StudioSection> Sections = new List<StudioSection>();
        internal int Count => Sections.Count;
        internal int Length => Start(Count);
        internal int Loop79 {
            get {
                for(int i=0;i<Count;i++)if(Sections[i].Passing)return Start(i);
                return -1;
            }
        }
        internal int Stops
        {
            get { int n=1; foreach (var s in Sections) if (s.Station!="") n++; return n; }
        }
        internal int Start(int index)
        {
            int m=0;
            for (int i=0;i<index;i++) m+=Sections[i].Metres;
            return m;
        }
        internal int SectionAt(float chain)
        {
            int i=0;
            while (i+1<Count && chain>=Sections[i].Metres) chain-=Sections[i++].Metres;
            return i;
        }
        internal float Grade(float chain)
        {
            int i=SectionAt(chain);
            return Sections[i].Grade(chain-Start(i));
        }

        internal static bool Allowed(char c) =>
            c>='А' && c<='я' || c=='Ё' || c=='ё' || c>='A' && c<='Z' ||
            c>='a' && c<='z' || c>='0' && c<='9' || " -.,№".IndexOf(c)>=0;

        internal static bool ValidName(string name)
        {
            if (string.IsNullOrEmpty(name) || name.Length>MaxTitle || name!=name.Trim()) return false;
            bool readable=false;
            foreach (char c in name)
            {
                if (!Allowed(c)) return false;
                readable |= char.IsLetterOrDigit(c);
            }
            return readable;
        }

        internal string Problem()
        {
            if (!ValidName(Title) || !ValidName(Origin)) return "Введите название: от 1 до 20 букв или цифр.";
            if (Count<1 || Count>MaxSections) return "На карте должно быть от 1 до 10 участков.";
            int bearing=0, metres=0;
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase){Origin};
            foreach (var s in Sections)
            {
                if (s==null) return "Пустой участок.";
                string error = s.Problem();
                if (error!=null) return error;
                metres+=s.Metres;
                bearing+=s.Turn;
                if (Math.Abs(bearing)>45) return "Общий поворот больше 45°. Измените один из изгибов.";
                if (s.Station=="") continue;
                if (!ValidName(s.Station)) return "Название станции: от 1 до 20 букв или цифр.";
                if (!names.Add(s.Station)) return "На линии уже есть станция с таким именем.";
            }
            if (metres>MaxMetres) return "Линия длиннее 5 км. Укоротите один из участков.";
            // A whole standard 1140 m passing loop plus approaches.
            // No crossing, platform, building or unprotected third route.
            int loop=Loop79;
            if(loop>=0){
                if(loop%100!=0)return "Начало разъезда должно совпадать с пикетом (100 м).";
                if(Length-loop<1800)return "Для разъезда нужны 1800 м от начала участка. Добавьте участки.";
                for(int i=0;i<Count;i++){
                    int start=Start(i),end=start+Sections[i].Metres;
                    var part=Sections[i];
                    if(part.Passing&&start!=loop)return "Для этой линии доступен один разъезд.";
                    if(start>=loop+1650||end<=loop)continue;
                    if(end<loop+1670&&part.Station!="")return "Сместите платформу за выход с разъезда.";
                    if(part.Turn!=0||part.Rise!=0)return "Участки разъезда должны быть прямыми и ровными.";
                    if(part.Signal!=StudioSignal.None||part.Object!=StudioObject.None)
                        return "Уберите объекты и сигналы с участков разъезда. СЦБ ставится автоматически.";
                }
            }
            return Sections[Count-1].Station=="" ? "На последнем участке нужна конечная станция." : null;
        }

        internal StudioLine Copy()
        {
            var line=new StudioLine{Title=Title,Origin=Origin};
            foreach (var s in Sections) line.Sections.Add(s.Copy());
            return line;
        }
        internal static StudioLine New()
        {
            var line=new StudioLine();
            line.Sections.Add(new StudioSection{Station="Конечная"});
            return line;
        }
        internal static StudioLine Demo()
        {
            var line=new StudioLine{Title="Приозёрный ход",Origin="Ключи"};
            line.Sections.Add(new StudioSection{Metres=800,Turn=-18,Rise=6,Signal=StudioSignal.Clear,
                Land=StudioLand.Birch,Object=StudioObject.Cottage,Site=350});
            line.Sections.Add(new StudioSection{Metres=900,Turn=21,Speed=80,Signal=StudioSignal.Hold,Post=250,
                Land=StudioLand.Lake,Object=StudioObject.WaterTower,Site=500,Station="Белый залив"});
            line.Sections.Add(new StudioSection{Metres=750,Turn=12,Rise=-6,Speed=60,Signal=StudioSignal.Yellow,
                Post=350,Object=StudioObject.Bridge,Site=150,Station="Кедровая"});
            return line;
        }
    }

    // Revisions are copy-on-write. A rejected edit changes neither selection
    // nor undo/redo history. A drive borrows a frozen revision.
    internal sealed class StudioBook
    {
        const int Capacity=48;
        readonly List<(StudioLine line,int index)> past=new List<(StudioLine,int)>();
        readonly Stack<(StudioLine line,int index)> future=new Stack<(StudioLine,int)>();
        StudioLine saved;
        internal StudioLine Line { get; private set; }
        internal int Index { get; private set; }
        internal StudioSection Current => Line.Sections[Index];
        internal bool CanUndo=>past.Count>0;
        internal bool CanRedo=>future.Count>0;
        internal bool Dirty=>Line!=saved;
        internal int Slot { get; private set; }
        internal StudioBook(StudioLine line,int slot=0)
        {
            Line=line;
            if (slot>0) Saved(slot);
        }
        internal void Saved(int slot){ Slot=slot; saved=Line; }
        internal void Select(int index){ Index=Math.Max(0,Math.Min(index,Line.Count-1)); }
        internal string Edit(Action<StudioLine,StudioSection> edit,int select=-1)
        {
            var next=Line.Copy();
            edit(next,next.Sections[Index]);
            string error=next.Problem();
            if (error!=null) return error;
            if (past.Count==Capacity) past.RemoveAt(0);
            past.Add((Line,Index)); future.Clear();
            Line=next;
            Select(select<0?Index:select);
            return null;
        }
        internal string Insert()
        {
            int room=StudioLine.MaxMetres-Line.Length;
            if (room<500) return "Для нового участка освободите не менее 500 м.";
            return Edit((line,s)=>{
                var added=new StudioSection{Metres=Math.Min(600,room)};
                if (Index==line.Count-1) { added.Station=s.Station; s.Station=""; }
                line.Sections.Insert(Index+1,added);
            },Index+1);
        }
        internal string Remove()
        {
            if (Line.Count==1) return "Нельзя удалить последний участок.";
            return Edit((line,s)=>{
                line.Sections.RemoveAt(Index);
                if (Index==line.Count && line.Sections[Index-1].Station=="")
                    line.Sections[Index-1].Station=s.Station;
            });
        }
        internal void Undo()
        {
            if (!CanUndo) return;
            future.Push((Line,Index)); (Line,Index)=past[past.Count-1]; past.RemoveAt(past.Count-1);
        }
        internal void Redo()
        {
            if (!CanRedo) return;
            past.Add((Line,Index)); (Line,Index)=future.Pop();
        }
    }
}
