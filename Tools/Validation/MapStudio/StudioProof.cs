using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

namespace RailSim
{
    internal sealed partial class MapStudio
    {
        internal StudioRun TestRun=>run;
        internal StudioBook TestBook=>book;
        internal RailRoute TestTrack=>rail;
        internal int PlotVertices=>plot.Vertices();
        internal float Magnification=>lens.Zoom;
        internal void Refresh()=>Update();
        internal void FinishLoading()
        {
            for(int i=0;i<25 && page==Page.Prepare;i++) Update();
            if (page!=Page.Drive) throw new Exception("incomplete map construction");
        }
        internal void AppPause(bool value)=>OnApplicationPause(value);
        internal void Tick(int count=1)
        {
            for(int i=0;i<count;i++)
            {
                Time.time+=Time.fixedDeltaTime;
                Time.fixedTime=Time.time-Time.fixedDeltaTime;
                Time.unscaledTime+=Time.fixedDeltaTime;
                game.fleet35.Tick();
            }
            SceneryInstances29.Reset();
            game.fleet35.Frame();
        }
    }

    static class StudioProof
    {
        static NorthLine host;
        static MapStudio Studio=>host.Active;
        static TouchCanvas Current=>host.fleet35?host.fleet35.ui:Studio?(TouchCanvas)Studio:host.ui;
        static bool mouse;
        static int assertions,taps;
        static string layout;
        static void Check(bool test,string message)
        {
            assertions++;
            if (!test) throw new Exception(layout+": "+message);
        }
        // Query registered targets rather than invoking their delegates.
        static List<(string text,Rect rect)> Controls()
        {
            var list=(IEnumerable)typeof(TouchCanvas).GetField("controls",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(Current);
            var result=new List<(string,Rect)>();
            foreach (var item in list)
            {
                var t=(RectTransform)item.GetType().GetField("Target").GetValue(item);
                if (!t.gameObject.activeInHierarchy) continue;
                var r=RectTransformUtility.ScreenRect(t);
                var title=t.children.Select(c=>c.GetComponent<Text>()).FirstOrDefault(c=>c)?.text??"";
                Check(r.x>=Screen.safeArea.x-1 && r.y>=Screen.safeArea.y-1 &&
                    r.x+r.width<=Screen.safeArea.x+Screen.safeArea.width+1 && r.yMax<=Screen.safeArea.yMax+1,
                    "outside safe area: "+title);
                foreach(var other in result) Check(!r.Overlaps(other.Item2),"overlap: "+title+" and "+other.Item1);
                result.Add((title,r));
            }
            return result;
        }
        static void Send(TouchPhase phase,Vector2 p,Vector2? second=null)
        {
            var touch=new Touch{fingerId=20,phase=phase,position=p};
            if (mouse)
            {
                Input.mousePosition=p;
                Input.down=phase==TouchPhase.Began;
                Input.up=phase==TouchPhase.Ended;
            }
            else Input.touches=second.HasValue?
                new[]{touch,new Touch{fingerId=42,phase=phase,position=second.Value}}:new[]{touch};
            if(host.fleet35)host.fleet35.ui.ReadInput();else if (Studio) Studio.Refresh(); else host.ui.ReadInput();
            Input.down=Input.up=false;
            Input.touches=Array.Empty<Touch>();
        }
        static void Tap(string title,int index=0)
        {
            var candidates=Controls();
            var pads=candidates.Where(x=>x.text==title).ToArray();
            if (index>=pads.Length) throw new Exception(layout+" no key: "+title+" #"+index+"; actual: "+string.Join(" / ",candidates.Select(x=>x.text)));
            Rect pad=pads[index].rect;
            TapPoint(pad.position+pad.size*.5f);
        }
        static void TapPoint(Vector2 point)
        {
            Send(TouchPhase.Began,point);
            Send(TouchPhase.Ended,point);
            taps++;
        }
        static void Keys(string keys)
        {
            Input.inputString=keys;
            Studio.Refresh();
            Input.inputString="";
        }
        static void Configure(int width,int height,int inset,bool desktop)
        {
            layout=$"{width}x{height} {(desktop?"mouse":"touch")}";
            Screen.height=height;
            Screen.safeArea=new Rect(inset,9,width-inset-12,height-27);
            mouse=desktop;
            host.ui.Rebuild();
        }
        static void TestLayout(int width,int height,int inset,bool desktop)
        {
            int before=taps;
            Configure(width,height,inset,desktop);
            host.ShowResumePanel=true;host.ui.Rebuild();
            Tap("Редактор карт");
            Check(!host.enabled && !host.world.gameObject.activeSelf && Studio,"menu entry");
            Tap("Новая линия"); Tap("Моя линия *"); Tap("Очистить");
            if (height>width) ScreenTrace.Dump(Studio,"keyboard");
            Tap("М"); Tap("Ы"); Tap("С"); Tap("Готово");
            Check(Studio.TestBook.Line.Title=="Мыс","onscreen Russian keyboard");
            if (height>width) ScreenTrace.Dump(Studio,"portrait");
            Tap("Справка"); Tap("К схеме"); Tap("Станции"); Tap("СЦБ"); Tap("Пейзаж"); Tap("Путь");
            Check(Studio.PlotVertices>100,"map canvas mesh");
            Tap("+ Участок"); Tap("+",0); Check(Studio.Magnification>1,"zoom button");
            Tap("Вся"); Check(Studio.Magnification==1,"fit route");
            Tap("Удалить"); Tap("Удалить"); Check(Studio.TestBook.Line.Count==1,"remove");
            Tap("Отменить"); Check(Studio.TestBook.Line.Count==2,"undo remove");
            Tap("Повторить"); Check(Studio.TestBook.Line.Count==1,"redo remove");
            Tap("Сохранить"); Tap("К схеме");
            Tap("Проехать"); Tap("Вручную"); Studio.FinishLoading(); Studio.Tick();
            Check(Studio.TestRun!=null && host.eye.cullingMask!=0&&host.fleet35.Run.Formation.Code=="EDDDDDD","scene entry");
            Tap("Камера"); Studio.Tick();Check(host.fleet35.View==FleetView35.Train,"outside camera");
            Tap("Опустить токоприёмник"); Studio.Tick();
            Check(!host.fleet35.Run.PantographACommand,"collector");
            Tap("Поднять токоприёмник");Studio.Tick();
            Tap("Экстренный"); Studio.Tick(); Tap("Сброс");
            Check(!host.fleet35.Run.Emergency,"manual emergency");
            Tap(""); Tap("Продолжить"); Tap(""); Tap("В редактор");
            Tap("Карты"); Tap("К списку"); Tap("В меню");
            Check(host.enabled && !Studio && host.world.gameObject.activeSelf,"back to menu");
            Console.WriteLine("PASS  "+layout+"  controls inside safe area; "+(taps-before)+" taps");
        }

        static void CheckForest81(bool reject)
        {
            var local=typeof(NorthLine).GetField("studioWorld",BindingFlags.Instance|BindingFlags.NonPublic);
            var instance=(StudioWorld)local.GetValue(host);
            var root=(Transform)instance.GetType().GetField("root",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(instance);
            MeshRenderer[] Active()=>Find<MeshRenderer>(root).Where(r=>r.gameObject.name=="Кроны • карта"&&r.enabled).ToArray();
            int Repr(){
                var a=Active();
                Check(a.Length>0,"no retained map trees");
                int roots=0;
                foreach(var renderer in a){
                    var mesh=renderer.GetComponent<MeshFilter>().sharedMesh;
                    Check(renderer.sharedMaterial.name=="Лес • ярусные кроны"&&mesh.vertices.Length%12==0,"tree cards");
                    Check(mesh.vertices.Length==mesh.uv.Length&&mesh.delta.Length==mesh.uv.Length,"tree channels");
                    for(int i=0;i<mesh.vertices.Length;i+=12){
                        Check((mesh.vertices[i]-mesh.vertices[i+11]).sqrMagnitude<.0001f,"card root");
                        roots++;
                    }
                }
                return roots;
            }
            Studio.Tick();
            var active=Active();
            int count=Repr();
            bool Detail()=>SceneryInstances29.Submitted.Any(draw=>draw.Params.material.name=="Лес • стволы и ветви");
            Check(Detail(),"missing near trees");
            if(reject)SystemInfo.reject81=true;else SystemInfo.supportsInstancing=false;
            Studio.Tick();SystemInfo.reject81=false;SystemInfo.supportsInstancing=true;
            Check(count==Repr()&&!Detail()&&active[0].sharedMaterial.vec["_NLTreeLod74"].x==0,"no retained fallback");
            if(reject)for(int i=0;i<120;i++)Studio.Tick(0);
            Studio.Tick();
            Check(Detail()&&active[0].sharedMaterial.vec["_NLTreeLod74"].x>0,"trees not recovered");
            instance.Probe79(2);Studio.Tick();
            Check(!Detail()&&Active().Length==0,"tree diagnostic did not isolate trees");
            instance.Probe79(0);Studio.Tick();
            Check(Detail()&&count==Repr(),"diagnostic failed to restore trees");
            Console.WriteLine($"PASS editor trees {count} roots; {(reject?"rejected":"unsupported")} instancing, fallback and resume");
        }

        static void ThroughMenu()
        {
            Configure(2750,1260,96,false);
            ScreenTrace.Dump(host.ui,"menu");
            var legacy=host.Run;
            var point=host.route.At(1375).Position;
            Tap("Редактор карт"); Tap("Новая линия");
            Tap("Моя линия *"); Tap("Очистить"); Keys("Север 17"); Tap("Готово");
            Tap("+",1); Tap("+",2); Tap("+",2); Tap("+",3); Tap("+",4);
            var section=Studio.TestBook.Current;
            Check(section.Metres==650 && section.Turn==6 && section.Rise==2 && section.Speed==80,"geometry and speed");
            Tap("СЦБ"); Tap("–",1); Tap("+",2);
            Check(Studio.TestBook.Current.Signal==StudioSignal.Hold && Studio.TestBook.Current.Post==250,"timed red");
            Tap("Пейзаж"); Tap("–",1); Tap("+",2); Tap("+",3); Tap("+",4);
            Check(Studio.TestBook.Current.Object==StudioObject.Cottage &&
                  Studio.TestBook.Current.Land==StudioLand.Lake && Studio.TestBook.Current.Side==1,"scenery");
            Tap("Путь"); Tap("+ Участок"); Tap("<"); Tap("Станции");
            Tap("+ Поставить станцию"); Keys("Берег"); Tap("Готово");
            Check(Studio.TestBook.Line.Stops==3,"station");
            Tap("Начальная"); Tap("Очистить"); Keys("Берег"); Tap("Готово"); Tap("Отмена");
            Check(Studio.TestBook.Line.Origin=="Начальная","duplicate stop rejected");

            var plot=Find<StudioPlot>(Studio.transform).First(r=>r.gameObject.activeInHierarchy);
            var rect=RectTransformUtility.ScreenRect(plot.rectTransform);
            var centre=rect.position+rect.size*.5f;
            Send(TouchPhase.Began,centre-Vector2.right*55,centre+Vector2.right*55);
            Send(TouchPhase.Moved,centre-Vector2.right*120,centre+Vector2.right*120);
            Send(TouchPhase.Ended,centre-Vector2.right*120,centre+Vector2.right*120);
            Check(Studio.Magnification>2,"two-finger zoom");
            Tap("Вся");
            // Tap on a real sample of the rendered plan.
            var p=(Vector2)typeof(StudioPlot).GetMethod("Point",BindingFlags.Instance|BindingFlags.NonPublic)
                .Invoke(plot,new object[]{930f});
            TapPoint(new Vector2(rect.x+p.x*rect.width/plot.rectTransform.sizeDelta.x,
                rect.yMax-p.y*rect.height/plot.rectTransform.sizeDelta.y));
            Check(Studio.TestBook.Index==1,"tap on route selects section");
            Tap("Сохранить"); Tap("Записать"); Check(!Studio.TestBook.Dirty,"saved");
            Tap("Карты"); Tap("В меню");
            Check(host.enabled && !Studio && host.Run==legacy,"release first controller");
            Tap("Редактор карт"); Tap("Открыть");
            var book=Studio.TestBook;
            Check(book.Line.Title=="Север 17" && book.Line.Length==1250 && book.Line.Sections[0].Station=="Берег" &&
                  book.Line.Sections[0].Signal==StudioSignal.Hold && book.Line.Sections[0].Turn==6,"reload disk");
            Tap("Проехать"); Tap("Авто"); Studio.FinishLoading(); Studio.Tick(); Studio.Tick(200);
            float here=Studio.TestRun.Vehicle79.Position;
            host.fleet35.AppPause79(true);Studio.Tick(60);host.fleet35.AppPause79(false);
            Check(here==Studio.TestRun.Vehicle79.Position,"app pause stops motion");
            Tap("Продолжить"); Studio.Tick();
            Check(SceneryInstances29.Submitted.Count>0,"real Flora29 mesh batches");
            CheckForest81(false);
            var first=Studio.TestTrack;var anchor=first.At(712).Position;
            Check(first.Table78!=host.route.Table78,"custom route used main cache");
            RunToEnd(true);
            Tap("Повторить рейс"); Studio.Tick();
            Check(Studio.TestRun.Vehicle79.Position==0 && Studio.TestRun.Vehicle79.Observer39,"rewind trip");
            Tap(""); Tap("В редактор"); Check(Studio.TestBook==book,"back to same document");
            Tap("+",1); Tap("Отменить"); Check(Studio.TestBook.Line.Length==1250,"undo after drive");
            Tap("Карты"); Tap("Демо · Приозёрный ход");
            ScreenTrace.Dump(Studio,"plan"); Tap(">"); Tap("Пейзаж"); ScreenTrace.Dump(Studio,"lake"); Tap("<"); Tap("+",1); Tap("Проехать"); Tap("Авто"); Studio.FinishLoading();
            CheckForest81(true);
            var second=Studio.TestTrack;
            Check(!ReferenceEquals(second.Table78,first.Table78)&&second.Table78!=host.route.Table78,"second route cache");
            Check((first.At(712).Position-anchor).sqrMagnitude==0,"first route changed");
            Check((second.At(712).Position-anchor).sqrMagnitude>1,"routes not distinct");
            RunToEnd(true);
            Tap("В редактор"); Tap("Карты"); Tap("К списку"); Tap("В меню");
            Check(host.enabled && host.Run==legacy && host.route.At(1375).Position.x==point.x &&
                host.route.At(1375).Position.z==point.z && host.consist.CoachBody(0).position.magnitude<.01,"native route and EP20 restored");
        }
        static Vector3 Rain(string key){
            var field=Find<MeshRenderer>(host.transform).Single(m=>m.gameObject.name=="Local rainfall volume");
            var v=field.sharedMaterial.vec[key];return new Vector3(v.x,v.y,v.z);
        }
        static void RoundTripWeather(){
            var standard=new RailRoute();
            Check(ReferenceEquals(standard.Table78,host.route.Table78),"standard route not reused");
            var a=host.atmosphere;
            foreach(var sky in new[]{WeatherKind.Snow,WeatherKind.Rain}){
                a.Set(new WeatherChoice{Sky=sky},true);
                foreach(var path in new[]{new RailRoute(StudioLine.Demo()),new RailRoute(StudioLine.New()),standard}){
                    foreach(int mark in new[]{600,0,Line.Terminus}){
                        if(path==standard&&mark!=Line.Terminus)continue;
                        var v=path.At(mark).Position;
                        var beam=HeadlightFrame39.Ep20Chord(path,mark,false);
                        if(path==standard)host.weatherFx.Present39(a,mark,v,true,true,1,1,PlatformStop.Ozyornaya,beam);
                        else host.weatherFx.PresentOn(a,mark,v,true,true,1,1,PlatformStop.Ozyornaya,beam,path,mark-Line.Terminus);
                        Check((Rain("_Station")-v).magnitude<.001f&& (Rain("_Car")-v).magnitude<.001f,"rain station cache");
                        Check(Shader.GlobalFloats39["_NLSnow39"]==(sky==WeatherKind.Snow?1:0),"rain or snow");
                    }
                }
            }
            Check(Find<MeshRenderer>(host.transform).Count(m=>m.gameObject.name=="Local rainfall volume")==1,"single rain volume");
            var shifted=new[]{new RailRoute(StudioLine.Demo()),new RailRoute(StudioLine.New()),standard};
            foreach(var path in shifted){
                var frame=path.At(578);
                var expected=frame.Position+frame.Rotation*new Vector3(3.92f,PassengerFlow.Deck,0);
                host.crowd.PresentAt(host.Run,600,0,0,expected,true,.01f,0,path,PlatformStop.Ozyornaya,600-Line.Terminus);
                var actor=host.crowd.transform.children.Single(t=>t.gameObject.name=="Passenger 5");
                Check(actor.gameObject.activeSelf&&(actor.position-expected).magnitude<.003f,"same-mark rider reused previous route");
                Check(Enumerable.Range(1,PassengerFlow.Slots).All(i=>host.crowd.transform.children.Count(t=>t.gameObject.name=="Passenger "+i)==1),"duplicate passenger");
                host.weatherFx.PresentOn(a,600,expected,false,false,1,2,PlatformStop.Ozyornaya,
                    HeadlightFrame39.Ep20Chord(path,600,false),path,600-Line.Terminus);
                Check((Rain("_Station")-path.At(600).Position).magnitude<.001f,"same-mark rain cache");
            }
            host.crowd.Present(host.Run,0,0,0,standard.At(0).Position,true);
            host.weatherFx.Present39(a,0,standard.At(0).Position,true,false,2,0,PlatformStop.Ozyornaya,
                HeadlightFrame39.Ep20Chord(standard,0,false));
            Check((Rain("_Station")-standard.At(Line.Terminus).Position).magnitude<.001f,"home rain station");
            Console.WriteLine("PASS  same-mark passengers and rain A/B/main; no duplicate rider pool");
            Console.WriteLine("PASS  separate pose tables; rain/snow uniforms restored across two edited routes and main, single rain field");
        }
        static IEnumerable<T> Find<T>(Transform root) where T:Component,new()
        {
            var obj=root.GetComponent<T>();
            if (obj) yield return obj;
            foreach (var child in root.children) if(child.gameObject.activeInHierarchy)
                foreach (var candidate in Find<T>(child)) yield return candidate;
        }
        static void RunToEnd(bool expectHold)
        {
            var r=Studio.TestRun.Vehicle79;
            int samples=0;bool red=false;
            while(!r.Finished&&samples++<2200){
                Studio.Tick(25);
                if(Studio.TestRun.Waiting)red=true;
                host.fleet35.CheckSignal79();
                var aspect=Studio.TestRun.Signal79(r,out float metres);
                Check(host.fleet35.Safety.Code==aspect,"KLUB vs visual signal");
            }
            Check(r.Complete&&(!expectHold||red),"auto run "+r.Notice);
            Console.WriteLine($"PASS {r.Formation.Code} {r.LineEnd}m, {samples} scenery samples, waited at red={red}");
        }
        static void Manual()
        {
            Configure(2750,1260,96,false);
            Tap("Редактор карт");Tap("Новая линия");Tap("Проехать");Tap("Вручную");
            Tap("К схеме");
            Check(Studio.TestRun==null&&!host.world.gameObject.activeSelf,"abort while building");
            Tap("Проехать");Tap("Вручную");Studio.FinishLoading();
            var trip=Studio.TestRun.Vehicle79;
            Tap("Открыть двери"); Studio.Tick(100);
            Check(trip.Doors==FleetDoor35.Open && trip.DoorTravel==1,"full open");
            var force=Controls().First(x=>x.text=="ТЯГА").rect;
            TapPoint(force.position+force.size*.5f);
            Studio.Tick(400); Check(trip.Power==0 && trip.Stopped,"manual interlock");
            Tap("Закрыть двери"); Studio.Tick(100);
            Check(trip.DoorsLocked&&!trip.Observer39,"manual service");
            var brake=Controls().First(x=>x.text=="ТОРМОЗ").rect;
            TapPoint(brake.position+new Vector2(brake.width*.5f,brake.height*.08f));
            TapPoint(force.position+force.size*.5f);
            Studio.Tick(150);Check(trip.Position>0&&trip.Power>0,"lever drive");
            Tap("");Tap("Наблюдатель: выкл");Tap("Продолжить");RunToEnd(false);
            Tap("В редактор");Tap("СЦБ");Tap("–",1);Tap("–",3);
            Check(Studio.TestBook.Current.Facing==0,"paired posts");
            Tap("Проехать");Tap("Обратный рейс");Tap("Авто");Studio.FinishLoading();
            Check(Studio.TestRun.Vehicle79.Return39&&Studio.TestRun.Vehicle79.Position==600,"return end");
            Studio.Tick(8);Tap("");Tap("Начать заново");Tap("Начать заново");
            Check(Studio.TestRun.Vehicle79.Return39&&Studio.TestRun.Vehicle79.Position==600,"reverse restart");
            RunToEnd(true);
            Tap("В редактор"); Tap("Карты"); Tap("К списку"); Tap("В меню");
        }
        static void Storage()
        {
            var dir="NorthLineMaps";
            var files=new StudioStore(Application.persistentDataPath);
            Check(File.Exists("native-test.sav")&&File.ReadAllText("native-test.sav")=="old","native save untouched");
            var before=files.Load(1);
            Check(before.Line.Title=="Север 17","named slot unaffected by demo");
            var corrupt=Path.Combine(dir,"map1-1.nmap");
            File.WriteAllBytes(corrupt,new byte[]{1,2,3});
            var restored=files.Load(1);
            Check(restored.Backup && restored.Line.Title=="Север 17","fallback");
            Tap("Редактор карт"); Tap("Открыть"); Tap("Сохранить"); Tap("Заменить"); Tap("Заменить");
            Check(!files.Load(1).Backup,"repair after confirmation");
            Tap("Карты"); Tap("В меню");
            var valid=File.ReadAllBytes(corrupt);
            for (int i=0;i<valid.Length;i++)
            {
                var copy=(byte[])valid.Clone(); copy[i]^=7;
                Check(StudioStore.Decode(copy).Line==null,"bit flip accepted at "+i);
                Check(StudioStore.Decode(valid.Take(i).ToArray()).Line==null,"short stream");
            }
            var future=(byte[])valid.Clone(); future[4]=20;
            File.WriteAllBytes(corrupt,future);
            Check(files.Load(1).Future && files.Save(1,StudioLine.New())!=null &&
                files.Erase(1)!=null && File.ReadAllBytes(corrupt).SequenceEqual(future),"preserve future format");
            File.WriteAllBytes(corrupt,valid);
            File.WriteAllBytes(Path.Combine(dir,"map1-0.nmap.tmp"),new byte[]{0});
            Check(files.Load(1).Line.Title=="Север 17","unfinished commit ignored");
            File.WriteAllBytes(corrupt,new byte[10000]);
            File.WriteAllBytes(Path.Combine(dir,"map1-0.nmap"),new byte[20000]);
            Check(files.Load(1).Corrupt && files.Load(1).Line==null,"two bad generations");
            Check(files.Erase(1)==null && !files.Load(1).Occupied,"erase broken slot");
            Check(new StudioStore(Path.GetFullPath("native-test.sav")).Save(1,StudioLine.New())!=null,"write failure");
            Check(files.Load(0).Line.Sections[0].Facing==0,"recoverable paired-signal draft");
            Console.WriteLine("PASS  storage: every byte corrupted, truncations, two damaged generations, repair, future version, interrupted writes, blocked path, draft and native sentinel.");
        }
        static void MatchingHud79(int width,int height,int inset)
        {
            Configure(width,height,inset,false);
            var prior=host.Run;
            Tap("Редактор карт");Tap("Демо · Приозёрный ход");
            var document=Studio.TestBook;
            int comparisons=0;
            for(int i=0;i<FleetPanel35.codes45.Length;i++){
                string code=FleetPanel35.codes45[i];
                var ordinary=new GameObject("ordinary").AddComponent<FleetHost35>();
                host.fleet35=ordinary;
                ordinary.Bind(host,host.route,host.world,host.consist,host.cab,host.eye,new RailAudio(),false);
                ordinary.Depart45(new Consist41(code),0,false,false,false);
                ordinary.Tick();ordinary.ui.Refresh();
                var regular=Controls();
                var freight=ordinary.IsFreight;
                string knob=freight?"КМ • ТЯГА":"ТЯГА",valve=freight?"КРАН • ТМ":"ТОРМОЗ";
                var power=regular.Single(x=>x.text==knob).rect;
                var brake=regular.Single(x=>x.text==valve).rect;
                void DragLever(Rect spot,float amount){
                    Vector2 At(float f)=>new Vector2(spot.x+.5f*spot.width,
                        spot.yMax-spot.height*(freight?(211-130*f)/245:(308-212*f)/342));
                    Send(TouchPhase.Began,At(0));
                    Send(TouchPhase.Moved,At(amount));
                    Send(TouchPhase.Ended,At(amount));
                }
                DragLever(brake,.60f);DragLever(power,.65f);
                var expected=ordinary.Run;
                ordinary.gameObject.SetActive(false);host.fleet35=null;
                Tap("Проехать");Tap(FleetPanel35.names45[i]);Tap("Вручную");
                Studio.FinishLoading();Studio.Tick();
                var actual=Studio.TestRun.Vehicle79;
                Check(actual.Formation.Code==code&&actual!=expected,"vehicle selection");
                var current=Controls();
                Check(current.Count==regular.Count,"control count "+code);
                for(int j=0;j<current.Count;j++){
                    var a=current[j];var b=regular[j];
                    Check(a.text==b.text&&(a.rect.position-b.rect.position).sqrMagnitude<.001f&&
                        (a.rect.size-b.rect.size).sqrMagnitude<.001f,"layout "+code+" "+a.text+" vs "+b.text);
                    comparisons++;
                }
                DragLever(brake,.60f);DragLever(power,.65f);
                Check(actual.Power==expected.Power&&actual.Brake==expected.Brake&&actual.EdHandle==expected.EdHandle,
                    "same lever inputs "+code);
                if(!actual.PassengerService)Check(actual.Power>.5f,"drag not applied");
                Tap(freight?"Пауза":"");Tap("Наблюдатель: выкл");Tap("Продолжить");
                Check(actual.Observer39&&actual.Power==0,"manual -> auto");
                Studio.Tick(825);
                Tap(freight?"Пауза":"");Tap("Наблюдатель: вкл");Tap("Продолжить");
                Check(!actual.Observer39&&actual.Power==0,"auto -> manual");
                Tap(freight?"Пауза":"");Tap("Начать заново");Tap("Начать заново");
                Check(Studio.TestRun.Vehicle79.Position==0&&Studio.TestRun.Vehicle79!=actual,"restart");
                Tap(freight?"Пауза":"");Tap("В редактор");
                Check(!host.fleet35&&Studio.TestBook==document&&host.Run==prior,"restore");
            }
            Tap("Карты");Tap("В меню");
            Console.WriteLine($"PASS {width}x{height}: eight depot/map HUD pairs, {comparisons} equal hit rectangles & labels, two levers, auto/manual, restart and return");
        }
        static void Crossing79(){
            Configure(2400,1080,110,false);
            Tap("Редактор карт");Tap("Новая линия");Tap("+ Участок");Tap("+ Участок");
            Tap("<");Tap("<");Tap("СЦБ");Tap("+ Разъезд и встречный №706");
            Check(Studio.TestBook.Line.Loop79==0,"add crossing");
            Tap("Сохранить");Tap("Записать");Tap("Карты");Tap("Открыть");
            Check(Studio.TestBook.Line.Loop79==0,"open crossing");
            Tap("Проехать");Tap("2ЭС5К · 14 ваг.");Tap("Авто");Studio.FinishLoading();
            var local=typeof(NorthLine).GetField("studioWorld",BindingFlags.Instance|BindingFlags.NonPublic);
            var instance=local.GetValue(host);
            var root=(Transform)instance.GetType().GetField("root",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(instance);
            var names=Find<MeshFilter>(root).Select(n=>n.gameObject.name).ToArray();
            var grass=(IMeadow79)instance;
            Check(!grass.Ground79(700,8,true,out _)&&!grass.Ground79(700,12,false,out _)&&
                grass.Ground79(700,-8,true,out var left)&&Math.Abs(left.y+.72f)<.001f&&
                !grass.Ground79(0,8,true,out _),"grass: ballast/platform reserved");
            for(int i=0;i<2000;i++){
                float s=MeetPlan.LowJoin+i*.57f;
                Check(Math.Abs(MeetPlan.FlatChain79(MeetPlan.FlatArc79(s))-s)<.001f,"tangent loop inverse");
            }
            Check(names.Count(n=>n=="Светофор · Mast")==7,"native masts");
            Check(names.Count(n=>n=="Lens")==28,"native apertures");
            Check(names.Count(n=>n.Contains("movable tongues"))==2,"turnout mechanisms");
            Check(names.Count(n=>n=="Контррельсы")==2,"cast frogs");
            Check(names.Count(n=>n=="Путь II")>0,"second track");
            RunToEnd(false);
            Check(Studio.TestRun.Traffic79.WestProved,"tail clearance");
            Tap("В редактор"); Tap("Карты"); Tap("В меню");
            Check(!root.gameObject.activeSelf&&host.world.gameObject.activeSelf,"world restored");
            Console.WriteLine("PASS loop via editor slots, two frogs, two machines, 7 native signal masts and 28 lenses");
        }
        static void SeparateWorld(){
            Configure(2750,1260,96,false);
            var main=host.route.At(4180).Position;
            var old=host.Run;
            var marker=new GameObject("Main-world probe");
            marker.transform.SetParent(host.world.transform,false);
            Tap("Редактор карт"); Tap("Новая линия");
            for(int i=0;i<7;i++)Tap("+ Участок");
            Tap("<"); Tap("Пейзаж"); Tap("–",1); Tap("+",2);
            var line=Studio.TestBook.Line;
            Check(line.Length==4800&&line.Sections[6].Land==StudioLand.Lake&&line.Sections[6].Object==StudioObject.Cottage,"lake on 3600-4200");
            Tap("Проехать"); Tap("Авто"); Studio.FinishLoading();
            var local=typeof(NorthLine).GetField("studioWorld",BindingFlags.Instance|BindingFlags.NonPublic);
            var instance=local.GetValue(host);
            var root=(Transform)instance.GetType().GetField("root",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(instance);
            var walk=new FootPath44(11,-175,8,true,true,false,line.Length){
                Studio79=Studio.TestRun,S=0,X=3.35f};
            Check(walk.OnDeck,"start platform");
            walk.S=ServicePlan.Halt;
            Check(!walk.OnDeck,"phantom native stop");
            walk.S=3750;walk.X=-7;
            walk.Move(0,-8);
            Check(walk.X> -9,"walk through cottage");
            walk.S=4750;walk.X=3.35f;
            Check(walk.OnDeck,"custom end platform");
            int near=0,wet=0;
            for(int i=0;i<2600&&!Studio.TestRun.Vehicle79.Finished;i++){
                Studio.Tick(20);
                float s=Studio.TestRun.Vehicle79.Position;
                if(s<3180||s>4760)continue;
                near++;
                Check(!marker.activeInHierarchy&&!host.world.gameObject.activeSelf,"stock world active on custom map");
                if((near%24)!=1)continue;
                var names=Find<MeshFilter>(root).Select(n=>n.gameObject.name).ToArray();
                Check(!names.Any(n=>n.Contains("Горловина")||n.Contains("Отстой")||n.Contains("Озёрная-Сорт")||n.Contains("Парковые указатели")),"stock yard on lake");
                if(s<3750||s>4150)continue;
                var row=root.children.Single(r=>r.name=="ПК 3700"&&r.gameObject.activeInHierarchy);
                var ground=Find<MeshFilter>(row).Single(m=>m.gameObject.name=="Рельеф");
                Check(ground.sharedMesh.colors32.Any(c=>c.a==SceneryMesh.Water),"lake water absent");
                Check(names.Count(n=>n=="Объект пути")==1,"missing/duplicated cottage");
                Check(Find<MeshFilter>(row).Count(m=>m.gameObject.name=="Путь и контактная сеть")==1,"not single road");
                var grass=(IMeadow79)instance;
                Check(!grass.Ground79(3760,90,false,out _)&&grass.Ground79(3760,-90,false,out _)&&
                    !grass.Ground79(3750,-13,false,out _),"grass on lake or cottage");
                var meadow=Find<MeshFilter>(root).FirstOrDefault(f=>f.gameObject.name=="Meadow strip"&&f.sharedMesh.vertices.Length>0);
                Check(meadow&&meadow.sharedMesh.triangles.Length>0,"grass rendered");
                wet++;
            }
            Check(Studio.TestRun.Vehicle79.Complete&&near>100&&wet>0,"custom drive completion");
            Tap("В редактор");Tap("Карты");Tap("К списку");Tap("В меню");
            Check(!root.gameObject.activeSelf&&marker.activeInHierarchy&&host.Run==old&&
                 (host.route.At(4180).Position-main).sqrMagnitude==0,"stock 4180 restored");
            Console.WriteLine($"PASS  4800 m edited line through 3180-4760: {near} samples, lake and cottage, no yard; stock world restored");
        }
        static void Extremes()
        {
            var lights=new SceneLamps();
            var route=new RailRoute(StudioLine.Demo());
            foreach (int mark in new[]{0,1700,2450,0})
            {
                Check(lights.AlignDeck(route,mark-Line.Terminus),"move canopy");
                Check(!lights.AlignDeck(route,mark-Line.Terminus),"cache unchanged canopy");
                var f=route.At(mark-16);
                var eye=f.Position+f.Rotation*new Vector3(6.92f,6.82f,0);
                lights.Apply(route,PlatformStop.Ozyornaya,eye,default,default);
                var v=Shader.G["_NLStationLamp0"];
                Check((eye-new Vector3(v.x,v.y,v.z)).magnitude<.01f,"night light alignment");
            }
            int wires=0;
            float maxOffset=0, minHeight=10,maxHeight=0;
            for (int length=500;length<=1000;length+=50)
            foreach(int sign in new[]{-1,1})
            {
                var line=StudioLine.New();
                var span=line.Sections[0];
                span.Metres=length;
                span.Turn=sign*span.MaxTurn;
                span.Rise=sign*8;
                var path=new RailRoute(line);
                var stock=host.consist;
                stock.StudioRoute(path);
                for(float s=0;s<length;s+=1)
                {
                    stock.Place(s,1,JourneyId.Coast705);
                    var p=Ep20Collector35.WireBelow(path,stock.CoachBody(0),s);
                    maxOffset=Math.Max(maxOffset,Math.Abs(p.x)); minHeight=Math.Min(minHeight,p.y); maxHeight=Math.Max(maxHeight,p.y);
                    Check(Math.Abs(p.x)<=PantographGeometry35.ShoeHalfWidth && p.y>=PantographGeometry35.MinSpringHeight &&
                        p.y<=PantographGeometry35.MaxSpringHeight,"wire geometry");
                    wires++;
                }
            }
            Console.WriteLine($"PASS  {wires} real EP20 contact samples; X max {maxOffset:0.000} m, height {minHeight:0.000}..{maxHeight:0.000} m.");
            var random=new Random(98765);
            var cold=new RailClimate(Season.Winter,new WeatherChoice{Sky=WeatherKind.Snow},new WeatherFrame{Rain=1,Wet=1});
            int stops=0;
            for(int n=0;n<200;n++)
            {
                var map=n==0?StudioLine.New():StudioLine.Demo();
                if (n>1) foreach (var s in map.Sections)
                {
                    s.Signal=(StudioSignal)random.Next(4); s.Metres=500+random.Next(11)*50;
                    s.Post=random.Next(2,s.LastPost/50+1)*50;
                    s.Rise=2*random.Next(-4,5); s.Turn=0; s.Speed=40+10*random.Next(8); s.Object=StudioObject.None; s.Site=100;
                }
                Check(map.Problem()==null,"map validity");
                var run=new StudioRun(map);
                var r=run.Start79(new Consist41(FleetPanel35.codes45[n%8]),new RailRoute(map),true);
                r.Climate=(n/8)%2==0?cold:default;
                for(int i=0;i<60000&&!r.Finished;i++) r.Step(true,true);
                Check(r.Complete,"unreachable stop "+n+" at "+r.Position+" "+r.Notice);
                stops+=r.StopCount-1;
            }
            var red=StudioLine.New();
            red.Sections[0].Signal=StudioSignal.Hold;
            var manual=new StudioRun(red);
            var freight=manual.Start79(new Consist41("KAUBUPNFUTCGUBP"),new RailRoute(red),false);
            freight.SetBrake(0);freight.SetPower(1);
            for(int i=0;i<8000 && !freight.Finished;i++) freight.Step(true,true);
            Check(freight.Failed&&manual.Result.StartsWith("Проезд на красный"),"red violation");
            var b=new StudioBook(StudioLine.New());
            for(int i=1;i<10;i++)
            {
                Check(b.Edit((m,s)=>s.Metres=500)==null,"set minimum");
                Check(b.Insert()==null,"new section");
            }
            Check(b.Line.Length==5000 && b.Insert()!=null && b.Edit((m,s)=>s.Turn=150)!=null,"maximum geometry");
            Console.WriteLine($"PASS  200 dry/winter runs, {stops} completed stops, red overrun, section limits.");
        }
        static void Main(string[] args)
        {
            Resources.Directory=args[0];
            Application.persistentDataPath=Directory.GetCurrentDirectory();
            File.WriteAllText("native-test.sav","old");
            Screen.height=900; Screen.safeArea=new Rect(0,0,1600,900);
            host=new GameObject("NorthLine").AddComponent<NorthLine>();
            host.Setup();
            ThroughMenu();
            RoundTripWeather();
            Manual();
            Storage();
            TestLayout(2750,1260,96,false);
            TestLayout(2400,1080,110,false);
            TestLayout(1280,720,28,false);
            TestLayout(1080,2400,32,false);
            TestLayout(1024,768,12,false);
            TestLayout(1920,1080,0,true);
            RoundTripWeather();
            MatchingHud79(2750,1260,96);
            MatchingHud79(2400,1080,110);
            MatchingHud79(1280,720,28);
            Crossing79();
            SeparateWorld();
            Extremes();
            Console.WriteLine("PASS  "+taps+" pointer taps; "+assertions+" checks. No Unity player or GPU.");
        }
    }
}
