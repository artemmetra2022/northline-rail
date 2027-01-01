using System;
namespace RailSim {
 internal sealed partial class FleetPanel35 {
    internal void Open78(){
        Rebuild();Tap("Маршруты   ›",Height-166);Tap("Сортировка",39);
    }
    internal void Road78(int lane){
        Rebuild();Tap(SortPlan78.Names[lane],Height-185);
    }
    internal void Key78(SortCmd78 cmd){
        Rebuild();
        var names=new[]{"← Вытянуть","Подать →","Стоп",WorkName78(host.Run.Sort78),"Время","Вид"};
        Tap(names[(int)cmd],Height-102);
    }
    internal bool Radio78(bool redraw,string expect){
        if(redraw)RadioDesk76(new UnityEngine.RectTransform());
        RadioValues76(host.Run);
        return radioStrip76.gameObject.activeSelf==(expect!="")&&radio76.text==expect;
    }
 }
 static partial class Simulation76 {
    static void SortCheck78(){
        var radio=new FleetHost35();
        var main=radio.ui.Book(5,false,false,true);
        Require(main.Formation.Count>0&&main.Line76!=null,"loaded train");
        main.Radio76("ДНЦ • Проверка связи.",2);
        Require(radio.ui.Radio78(true,"ДНЦ • Проверка связи."),"radio");
        for(int j=0;j<1400&&main.RadioLine76!="";j++)Tick(main);
        Require(radio.ui.Radio78(false,"")&&radio.ui.Radio78(true,""),"strip lingered");
        main.Radio76("Приём второй.",3);
        Require(radio.ui.Radio78(false,"Приём второй."),"redisplay");
        Console.WriteLine("PASS radio on loaded VL10: message, expiry including background, HUD rebuild, next message");
        float worst=0,minRate=1,maxRate=1;
        int wagons=0;
        for(int lane=1;lane<=14;lane++){
            wagons+=SortPlan78.Stored(lane);
            for(int i=31800;i<=51800;i++){
                float s=i*.1f,x=SortPlan78.X(s,lane);
                float arc=SortPlan78.Arc(lane,s);
                float back=SortPlan78.Chain(lane,arc);
                worst=Math.Max(worst,Math.Abs(s-back));
                minRate=Math.Min(minRate,SortPlan78.Rate(s,lane));maxRate=Math.Max(maxRate,SortPlan78.Rate(s,lane));
                Require(x<=.001f&&x>=-86&&Math.Abs(SortPlan78.X(8360-s,lane)-x)<.001f,"mirror");
                if(s>=3340&&s<=5020)Require(x<=-12.49f,"main envelope");
                if(s>=4040&&s<=4320){
                    Require(Math.Abs(x-SortPlan78.Axis(lane))<.001f,"axis");
                    if(lane>1)Require(SortPlan78.X(s,lane-1)-x>5.595f,"clearance");
                }
                if(lane<14){
                    float gap=x-SortPlan78.X(s,lane+1);
                    Require(gap>=-.001f&&gap<=5.601f,"crossed ladder");
                    if(Math.Min(s,8360-s)<=SortPlan78.Point(lane))
                        Require(Math.Abs(gap)<.001f,"not a shared toe");
                }
            }
        }
        Require(worst<.001f&&wagons==99,"arc or stock");
        Console.WriteLine($"PASS 280014 samples through 14 paths, both ladders, 99 parked wagons; metric {minRate:0.000}..{maxRate:0.000}, max inverse error {worst:0.0000} m");
        for(int n=0;n<2;n++)Desk78(n==1);
    }
    static void Desk78(bool fast){
        var host=new FleetHost35();host.ui.Open78();var r=host.Run;var q=r.Sort78;
        Require(r.Diesel&&r.OneOff&&q!=null&&r.CorridorTraffic!=null,"job start");
        void Pause(){
            float x=r.Position,t=r.Elapsed,v=r.Speed;int stage=q.Stage;
            host.Pause();for(int j=0;j<100;j++)host.FrozenTick();host.Pause();
            Require(r.Position==x&&r.Elapsed==t&&r.Speed==v&&q.Stage==stage,"pause drift");
        }
        host.Pause();host.RestartPaused();r=host.Run;q=r.Sort78;
        var cars=(SortCar78[])q.Cars.Clone();
        int keys=0,ticks=0,seen=0;float minGap=1000;
        void Tap(SortCmd78 cmd){keys++;host.ui.Key78(cmd);}
        void Route(int i){keys++;host.ui.Road78(i);}
        void Check(bool ok,string why){if(!ok)throw new Exception(why+" step="+q.Stage+" road="+q.Lane+" m="+r.Position+" gap="+q.Ahead+" "+q.Issue);}
        void Until(Func<bool> done){
            int j=0;
            while(!done()&&++j<17000){
                Tick(r);ticks++;
                Check(r.Position>=3379.98&&r.Position<=4250,"limit");
                for(int a=0;a<r.CorridorTraffic.Count;a++){
                    if(r.CorridorTraffic.Train(a).Phase!=TrafficDispatch56.Phase.Running)continue;
                    float at=r.CorridorTraffic.Chain(a);
                    if(at>3850&&at<4100)seen|=1<<a;
                }
                float shuttle=SortPlan78.Shuttle(q.Elapsed);
                Check(shuttle>=4205&&shuttle<=4950&&!q.Reserved(q.Lane),"east crew or siding clash");
                if(q.Travel>0)Check(q.Ahead>=-.01,"impact");
                for(int a=0;a<6;a++){
                    Require(ReferenceEquals(cars[a],q.Cars[a]),"same car");
                    int way=q.Track(a);
                    var pa=q.Centre(a,q.Datum);
                    if(q.Cars[a].Lane!=0)Check(Math.Abs(pa-SortPlan78.Arc(way,4180))<100,"parked on points");
                    for(int b=a+1;b<6;b++){
                        if(q.Track(b)!=way)continue;
                        float gap=Math.Abs(q.Centre(b,q.Datum)-pa)-(q.Cars[a].Length+q.Cars[b].Length)*.5f;
                        minGap=Math.Min(gap,minGap);Check(gap>=-.003f,"overlap");
                    }
                }
                Check(SortPlan78.X(r.Position,q.Lane)<=-12.49f,"main clash");
            }
            Check(done(),"timeout");
        }
        void Halt(){Until(()=>q.Travel==0&&r.Stopped);}
        Tap(SortCmd78.View);Tap(SortCmd78.View);Check(q.Camera==2,"camera");
        if(fast){Tap(SortCmd78.Clock);Tap(SortCmd78.Clock);Check(q.Clock==6,"time");}
        Route(10);Route(3);Check(q.Lane==2&&q.Rejects==2,"reservation");
        Route(4);Tap(SortCmd78.Push);Check(q.Travel==0,"wrong destination");
        Tap(SortCmd78.Work);Check(q.Count==0,"remote pickup");
        Route(2);Tap(SortCmd78.Push);Check(q.Green,"open M1");Until(()=>r.Position>3690);
        Check(!q.Green,"closed M1");Pause();Tap(SortCmd78.Pull);Check(q.Travel==1,"instant reverse");
        Tap(SortCmd78.Stop);Halt();Route(8);Check(q.Lane==2&&q.Locked,"throw under stopped vehicle");
        Tap(SortCmd78.Work);Check(q.Stage==0,"false pickup");
        var expected=new[]{6,4,2,0,2,0,2,4,0,2,0};
        for(int j=0;j<11;j++){
            if(j>0&&j!=8){
                Tap(SortCmd78.Pull);Check(q.Travel==-1,"pull");
                if(j==1){Until(()=>r.Position<3620);Pause();Route(8);Check(q.Lane==2,"moving blade");}
                Halt();Check(q.Free&&!q.Locked,"fouling mark");
                Route(q.Need);Check(q.Lane==q.Need,"alignment");
            }
            if(j!=8){
                Tap(SortCmd78.Push);Check(q.Travel==1,"push");
                Halt();Check(q.AtMark,"velocity and stop");
            }else{Tap(SortCmd78.Pull);Check(q.Travel==0,"escaped before tie-down");}
            Tap(SortCmd78.Work);Check(q.Stage==j+1&&q.Count==expected[j],"cut");
            Check(r.Formation.Count==q.Count,"plan");
        }
        Tap(SortCmd78.Work);Check(!r.Finished,"early sign-off");
        Tap(SortCmd78.Pull);Halt();Tap(SortCmd78.Work);
        Check(r.Complete&&q.Held(12)==2&&q.Held(13)==4&&q.Free,"finish");
        float mass=0;
        for(int i=0;i<6;i++){
            var c=cars[i];mass+=c.Mass;
            Check(c.Serial==78001+i&&c.Lane==(i<2?12:13)&&c.Code=="TTCCBB"[i],"identity");
            if(i>0&&i!=2)Check(Math.Abs(c.Arc-cars[i-1].Arc-cars[i-1].Length)<.004,"order");
        }
        Check(mass==528000,"weight");
        Check(seen==15,"through traffic "+seen);
        Console.WriteLine("PASS four mainline/loop services passed the yard in both directions; east shunter restricted to C7");
        Console.WriteLine($"PASS sort at x{q.Clock}: {keys} HUD taps, {ticks} fixed steps, {q.Rejects} rejected orders; two ready trains 528 t, minimum joint clearance {minGap:0.0000} m");
    }
 }
}
