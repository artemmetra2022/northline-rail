using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RailSim
{
    internal static class FleetPanelProof35
    {
        static int frames,assertions,taps,rects,drags,issues;
        static float minimum=10000;
        static readonly List<string> findings=new List<string>();
        static readonly List<string> labels=new List<string>{"layout\tpage\tcaption\tleft\ttop\twidth\theight\tfontsize\talign\tfont"};
        static string layout="";
        static readonly List<string> actionRows=new List<string>{"layout\tpage\tcaption\tdrag\tleft\ttop\twidth\theight"};
        static readonly List<string> graphicsRows=new List<string>{"layout\tpage\ttype\tcaption\tleft\ttop\twidth\theight\tsize\talign\tfont\tr\tg\tb\ta"};
        static BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
        static void Q(bool pass,string why){assertions++;if(!pass)throw new Exception(layout+" "+why);}
        static void Warn(string why){issues++;findings.Add(layout+" "+why);}
        struct Hit
        {
            public RectTransform Target;public string Label;public bool Drag;
            public float L,R,B,T;
            public Vector2 Mid=>new Vector2((L+R)/2,(B+T)/2);
            public bool Contains(Vector2 q)=>q.x>=L&&q.x<=R&&q.y>=B&&q.y<=T;
        }
        static readonly FieldInfo regions=typeof(TouchCanvas).GetField("controls",flags);
        static readonly FieldInfo root=typeof(TouchCanvas).GetField("root",flags);
        static readonly FieldInfo display=typeof(TouchCanvas).GetField("display",flags);
        static IEnumerable<Transform> Tree(Transform node)
        {if(node.gameObject.activeInHierarchy){yield return node;foreach(var a in node.children)foreach(var b in Tree(a))yield return b;}}
        static List<Hit> Targets(FleetPanel35 panel)
        {
            var list=new List<Hit>();
            foreach(var region in (IEnumerable)regions.GetValue(panel))
            {
                var t=(RectTransform)region.GetType().GetField("Target",flags).GetValue(region);
                var a=RectTransformUtility.ScreenPoint(t,new Vector2(0,0));var b=RectTransformUtility.ScreenPoint(t,new Vector2(t.sizeDelta.x,-t.sizeDelta.y));
                var label=Tree(t).Skip(1).Select(c=>c.GetComponent<Text>()).FirstOrDefault(c=>c!=null);
                list.Add(new Hit{Target=t,L=a.x,T=a.y,R=b.x,B=b.y,Label=label==null?"(no label)":label.text,Drag=region.GetType().GetField("Drag",flags).GetValue(region)!=null});
            }
            return list;
        }
        static bool Seen(FleetPanel35 p,string caption)=>Tree((Transform)root.GetValue(p)).Select(t=>t.GetComponent<Text>()).Any(t=>t!=null&&t.text.Contains(caption));
        static void ScreenProof(FleetHost35 h,string page)
        {
            var p=h.Panel;var r=Screen.safeArea;var hits=Targets(p);float cscale=Math.Min(r.height/720,r.width/1180);
            for(int i=0;i<hits.Count;i++)
            {
                var a=hits[i];rects++;minimum=Math.Min(minimum,Math.Min(a.R-a.L,a.T-a.B));
                actionRows.Add(string.Join("\t",layout,page,a.Label.Replace("\t"," "),a.Drag,((a.L-r.xMin)/cscale).ToString("F3"),((r.yMax-a.T)/cscale).ToString("F3"),((a.R-a.L)/cscale).ToString("F3"),((a.T-a.B)/cscale).ToString("F3")));
                if(a.L<r.xMin-.05||a.R>r.xMax+.05||a.B<r.yMin-.05||a.T>r.yMax+.05)Warn(page+" clipped action "+a.Label);
                if(a.R-a.L<44-.01||a.T-a.B<44-.01)Warn(page+" smaller than 44 physical px "+a.Label+" "+(a.R-a.L)+"x"+(a.T-a.B));
                for(int j=i+1;j<hits.Count;j++){var b=hits[j];if(Math.Min(a.R,b.R)-Math.Max(a.L,b.L)>.05&&Math.Min(a.T,b.T)-Math.Max(a.B,b.B)>.05)Warn(page+" overlap action "+a.Label+" & "+b.Label);}
                Q(hits.Count(b=>b.Contains(a.Mid))==1,"unique action centre "+a.Label);
            }
            // Label positions exported in design units for actual-font extent estimates.
            float scale=Math.Min(r.height/720,r.width/1180);
            foreach(var t in Tree((Transform)root.GetValue(p)))
            {
                var txt=t.GetComponent<Text>();var im=t.GetComponent<Image>();
                if(im==null&&txt==null)continue;var tr=(RectTransform)t;var a=RectTransformUtility.ScreenPoint(tr,new Vector2());
                string font=txt==null?"":ReferenceEquals(txt.font,display.GetValue(p))?"Russo":"PTS";
                var color=txt==null?im.color:txt.color;
                graphicsRows.Add(string.Join("\t",layout,page,txt==null?"image":"label",txt==null?"":(txt.text??"").Replace("\n"," / ").Replace("\t"," "),((a.x-r.xMin)/scale).ToString("F3"),((r.yMax-a.y)/scale).ToString("F3"),(tr.sizeDelta.x*(im!=null?t.localScale.x:1)).ToString("F3"),tr.sizeDelta.y.ToString("F3"),txt==null?0:txt.fontSize,txt==null?"":txt.alignment.ToString(),font,color.r,color.g,color.b,color.a));
                if(txt==null||string.IsNullOrEmpty(txt.text))continue;
                labels.Add(string.Join("\t",layout,page,txt.text.Replace("\n"," / ").Replace("\t"," "),((a.x-r.xMin)/scale).ToString("F3"),((r.yMax-a.y)/scale).ToString("F3"),tr.sizeDelta.x.ToString("F3"),tr.sizeDelta.y.ToString("F3"),txt.fontSize,txt.alignment,ReferenceEquals(txt.font,display.GetValue(p))?"Russo":"PTS"));
            }
        }
        static Touch Event(int id,Vector2 p,TouchPhase phase)=>new Touch{fingerId=id,position=p,phase=phase};
        static void Frame(FleetPanel35 p,params Touch[] t){Time.unscaledTime=frames*.02f;Time.realtimeSinceStartupAsDouble=frames*.02;Input.Frame=t;p.ReadInput();frames++;}
        static Hit Find(FleetPanel35 p,string prefix,int ordinal=0)
        {var r=Targets(p).Where(a=>a.Label.StartsWith(prefix,StringComparison.Ordinal)).ToArray();Q(r.Length>ordinal,prefix+" action missing");return r[ordinal];}
        static void Tap(FleetPanel35 p,string prefix,int ordinal=0)
        {var r=Find(p,prefix,ordinal);Q(!r.Drag,"attempted tap on slider "+prefix);var q=r.Mid;Frame(p,Event(91,q,TouchPhase.Began));Frame(p,Event(91,q,TouchPhase.Ended));taps++;}
        static Vector2 SliderPoint(Hit h,float percent)
        {float unit=(h.R-h.L)/h.Target.sizeDelta.x;return new Vector2(h.L+unit*(14+(h.Target.sizeDelta.x-28)*percent),h.Mid.y);}
        static void TwoSlides(FleetHost35 h)
        {var p=h.Panel;var a=Find(p,"Тяга");var b=Find(p,"Тормоз");Q(a.Drag&&b.Drag,"two actual registered drag targets");
         Frame(p,Event(12,SliderPoint(a,.13f),TouchPhase.Began),Event(13,SliderPoint(b,.82f),TouchPhase.Began));
         Q(Math.Abs(h.Run.Power-.13)<.002&&Math.Abs(h.Run.Brake-.82)<.002,"two initial drag values");
         Frame(p,Event(12,SliderPoint(a,.63f),TouchPhase.Moved),Event(13,SliderPoint(b,.29f),TouchPhase.Moved));
         Q(Math.Abs(h.Run.Power-.63)<.002&&Math.Abs(h.Run.Brake-.29)<.002,"two moved values");
         Frame(p,Event(12,SliderPoint(a,0),TouchPhase.Ended),Event(13,SliderPoint(b,1),TouchPhase.Ended));
         Q(h.Run.Power==0&&h.Run.Brake==1,"two final values");drags+=6;}
        static FleetHost35 StartHost(string disk,bool ok=true)
        {var h=new FleetHost35(disk){FreightOK=ok,PassengerOK=ok};h.Panel=new GameObject("Fleet QA").AddComponent<FleetPanel35>();h.Panel.Bind(h);return h;}
        static readonly int[] marks={360,1180,1610,2220,2650,3160,4540,5030};
        static readonly int[] limits={100,50,100,60,40,85,65,40};
        static void Drive(FleetHost35 h)
        {
            var d=h.Run;double remaining=d.DistanceToTarget;
            double want=Math.Min((d.MaxKmh-1.6f)/3.6,Math.Sqrt(2*.32*Math.Max(0,remaining-1.15)));
            for(int i=0;i<marks.Length;i++)if(marks[i]>d.Position&&marks[i]<d.Target)want=Math.Min(want,Math.Sqrt(Math.Pow((limits[i]-2.0)/3.6,2)+2*.44*Math.Max(0,marks[i]-d.Position-12)));
            if(remaining<90)want=Math.Min(want,Math.Max(.64,.075*(remaining-1.75)));if(remaining<=2.1)want=0;
            double err=want-d.Speed;if(want==0||err<-.20){d.SetPower(0);d.SetBrake(want==0?1f:(float)Math.Min(.93,Math.Max(.14,-err*.43)));}
            else if(err>.16){d.SetBrake(0);d.SetPower((float)Math.Min(1,Math.Max(.09,err*.45)));}else{d.SetPower(0);d.SetBrake(0);}h.Tick();
        }
        static void RunToService(FleetHost35 h)
        {int n=0;while(h.Page==FleetPage35.Driving&&h.Run.Phase==FleetPhase35.Running&&n++<35000)Drive(h);Q(h.Page==FleetPage35.Driving&&h.Run.Phase!=FleetPhase35.Running,"actual service reached");h.Panel.Refresh();}
        static void Board(FleetHost35 h)
        {
            var p=h.Panel;Tap(p,"Открыть двери");
            Q(h.Run.Doors==FleetDoor35.Opening,"real door begins");
            for(int i=0;i<FleetDrive35.OpenTicks+FleetDrive35.BoardTicks;i++)h.Tick();
            p.Refresh();Tap(p,"Закрыть двери");Q(h.Run.Doors==FleetDoor35.Closing,"real door closing");
            for(int i=0;i<FleetDrive35.CloseTicks;i++)h.Tick();Q(h.Run.DoorsLocked,"locked again");p.Refresh();
        }
        static void Layout(string disk)
        {
            var h=StartHost(disk);var p=h.Panel;
            ScreenProof(h,"Depot-empty");Q(Seen(p,"Нет записи")&&Targets(p).All(a=>a.Label!="Нет записи"),"empty continuation not tappable");Tap(p,"←");Q(h.LeaveCount==1,"depot leave");
            Tap(p,"Новый рейс",0);Q(h.Page==FleetPage35.Driving&&h.IsFreight,"freight start");
            h.Tick();p.Refresh();Tap(p,"Станция");Q(h.ViewName=="Станция","station camera action");Tap(p,"Манёвр");Q(h.Run.ShuntRequested37&&!h.StationShuntReady37,"station authorised request");ScreenProof(h,"Freight");TwoSlides(h);
            Tap(p,"Пульт");Q(h.Controls,"pult opens");ScreenProof(h,"Freight-pult");TwoSlides(h);
            Tap(p,"Реверс");Q(h.Run.Reverse,"reverse button");Tap(p,"Реверс");Q(h.Run.Direction==1,"forward button");
            Tap(p,"Пант. I");Q(!h.Run.PantographACommand&&h.Run.PantographBCommand,"A button only");
            Tap(p,"Пант. II");Q(!h.Run.PantographBCommand,"B button only");Tap(p,"Пант. I");Tap(p,"Пант. II");Q(h.Run.PantographACommand&&h.Run.PantographBCommand,"raise both");
            Tap(p,"Гудок");Tap(p,"Фары");Tap(p,"Свет кабины");Q(h.HornCount==1&&h.Owner.Heads==1&&h.Owner.Lights==1,"secondary controls");
            Tap(p,"Экстр.");Q(h.Run.Emergency,"emergency while pult open");Tap(p,"Экстр.");Q(!h.Run.Emergency,"stationary reset");
            Tap(p,"Камера");Q(h.CameraCount==1,"panel camera");Tap(p,"Закрыть");Q(!h.Controls,"close pult");
            Tap(p,"Пауза");Q(h.Page==FleetPage35.Pause,"pause action");ScreenProof(h,"Pause");Tap(p,"Счётчик FPS");Q(!h.Owner.ShowLiveFPS,"fps toggle");Tap(p,"Продолжить");Q(h.Page==FleetPage35.Driving,"resume pause");
            Tap(p,"Пауза");Tap(p,"В депо");Q(h.Page==FleetPage35.Depot&&h.HasSave(FleetJourney35.Freight),"saved card");ScreenProof(h,"Depot-save");Tap(p,"Новый рейс",0);Q(h.Page==FleetPage35.Confirm,"confirm page");ScreenProof(h,"Confirm");Tap(p,"Сохранить прежнюю");Q(h.Page==FleetPage35.Depot&&h.HasSave(FleetJourney35.Freight),"keep prior");
            Tap(p,"Новый рейс",0);Tap(p,"Начать новый рейс");Q(h.Page==FleetPage35.Driving&&h.ReplaceCount==1,"confirmed new");
            RunToService(h);Tap(p,"Погрузить уголь");Q(!h.Run.Loaded&&h.Run.MassKg==960000&&h.Run.CargoFill01==0&&!h.Run.CargoCommandAvailable,"actual load control starts transfer");ScreenProof(h,"Freight-service");
            for(int i=0;i<FleetDrive35.CargoTicks;i++)h.Tick();Q(h.Run.Phase==FleetPhase35.Running&&h.Run.Loaded&&h.Run.MassKg==1380000&&h.Run.CargoFill01==1,"loading dwell commits");
            RunToService(h);Tap(p,"Выгрузить уголь");Q(h.Run.Loaded&&h.Run.MassKg==1380000&&h.Run.CargoFill01==1&&!h.Run.CargoCommandAvailable,"actual unload control starts transfer");for(int i=0;i<FleetDrive35.CargoTicks;i++)h.Tick();
            Q(h.Page==FleetPage35.Result&&h.Run.Complete&&!h.Run.Loaded&&h.Run.MassKg==960000&&h.Run.CargoFill01==0,"freight result commits unload");ScreenProof(h,"Result");Tap(p,"Вернуться в депо");
            Q(!h.HasSave(FleetJourney35.Freight),"completed card no false resume");
            Tap(p,"Новый рейс",1);Q(!h.IsFreight&&h.Run.Phase==FleetPhase35.Start,"passenger start");ScreenProof(h,"Passenger-start");
            Board(h);Q(h.Run.Phase==FleetPhase35.Running,"origin passenger board");TwoSlides(h);Tap(p,"Пульт");ScreenProof(h,"Passenger-pult");Tap(p,"Щётки");Q(h.Owner.Wipers==1,"passenger wipers");Q(Targets(p).All(a=>a.Label!="Пант. II"),"second pantograph button absent");Tap(p,"Закрыть");
            // Real pause-to-depot and continuation of distinct passenger slot.
            Tap(p,"Пауза");Tap(p,"В депо");var old=h.ChooseCount;Q(h.HasSave(FleetJourney35.Passenger),"passenger independent save");Tap(p,"Продолжить");Q(h.ChooseCount==old+1&&!h.IsFreight&&h.Run.StopIndex==1,"resume correct passenger card");
            // Drive true passenger at all later stops via actual action buttons.
            for(int i=0;i<3;i++){RunToService(h);Board(h);}
            Q(h.Page==FleetPage35.Result&&h.Run.Complete,"passenger result");
            ScreenProof(h,"Passenger-result");Tap(p,"Вернуться в депо");
            var unavailable=StartHost(disk+"-missing",false);Q(Targets(unavailable.Panel).Count==1,"missing models no misleading new/resume");ScreenProof(unavailable,"Missing-model");
            string blocked=disk+"-file";File.WriteAllText(blocked,"not a directory");
            var failed=StartHost(blocked);Tap(failed.Panel,"Новый рейс");Tap(failed.Panel,"Пауза");Q(failed.Page==FleetPage35.Pause&&failed.SaveProblem,"storage failure");ScreenProof(failed,"Pause-no-save");
            Tap(failed.Panel,"Выйти без сохранения");Q(failed.Page==FleetPage35.Depot&&!failed.HasSave(FleetJourney35.Freight),"explicit discard only, no false resume");
        }
        public static int Main(string[] args)
        {
            var dims=new[]{(2750,1260,0,0,0,0),(2750,1260,89,50,0,40),(1920,1080,75,0,0,32),(2340,1080,48,48,0,0),(1600,900,0,0,0,0),(1280,960,0,0,0,0),(1280,1024,0,0,0,0),(1280,800,0,0,0,16),(1180,720,0,0,0,0),(1024,768,0,0,0,0),(800,480,0,0,0,0),(800,480,43,22,12,16)};
            int count=0;foreach(var (w,h,l,r,t,b) in dims)
            {
                layout=$"{w}x{h}:{l}/{r}/{t}/{b}";Screen.width=w;Screen.height=h;Screen.safeArea=new Rect(l,b,w-l-r,h-t-b);
                Layout(Path.Combine(args[0],"ui-"+count++));Console.WriteLine("PASS event paths "+layout);
            }
            File.WriteAllLines(args[1],labels);File.WriteAllLines(args[2],findings);string parent=Path.GetDirectoryName(args[1]);File.WriteAllLines(Path.Combine(parent,"actions.tsv"),actionRows);File.WriteAllLines(Path.Combine(parent,"graphics.tsv"),graphicsRows);
            foreach(string issue in findings)Console.WriteLine("ISSUE "+issue);
            Console.WriteLine($"{count} layouts, {taps} taps, {drags} simultaneous drag actions, {frames} touch frames, {rects} bounds, {assertions} action assertions; {issues} geometry issues; min physical action span {minimum:F2}px. Actual FleetPanel35/TouchCanvas with instrumented host boundary; not native Unity.");
            return issues==0?0:1;
        }
    }
}
