using UnityEngine;
using UnityEngine.UI;
namespace RailSim {
    internal sealed partial class FleetHost35 {
        internal bool Available78=>CanBuild(new Consist41("MTTCCBB"));
        internal void Begin78(){
            if(Page!=FleetPage35.Depot||!Available78)return;
            ui.EndRouteSelection45();Begin(FleetDrive35.Marshall78());
        }
        partial void SortSync78(bool couple);
        internal void Dispatch78(SortCmd78 command,int road=-1){
            if(Page!=FleetPage35.Driving||Run==null||Run.Sort78==null)return;
            var q=Run.Sort78;
            if(road>=0?q.Select(road):q.Command(command))
                SortSync78(road<0&&command==SortCmd78.Work&&!Run.Finished);
        }
    }
    internal sealed partial class FleetPanel35 {
        readonly Text[] roads78=new Text[SortPlan78.Count+1];
        Text order78,hint78,speed78,work78,clock78,cam78,roster78;
        static string WorkName78(SortDuty78 q)=>q.Stage==11?"Сдать смену":q.Pick?"Сцепить":q.Stage==8?"Закрепить 4":"Отцепить 2";
        static string Advice78(SortDuty78 q){
            if(q.Issue!="")return q.Issue;
            if(q.Stage==8)return "Группы соединены. Закрепите четыре вагона на О2 и отцепите ТЭМ.";
            if(q.Ready)return "О1 и О2 готовы. Сдайте смену.";
            if(q.Travel<0)return "Бригада вытягивает состав за М1. Автоостановка на вытяжке.";
            if(q.Travel>0)return "Маршрут замкнут. ТЭМ сам снизит скорость у цели. Можно ускорить время.";
            if(q.Stage==11)return "Верните ТЭМ за М1 кнопкой «Вытянуть».";
            if(q.Back)return "Вытяните весь состав за стрелки кнопкой «Вытянуть».";
            if(q.Lane!=q.Need)return "Выберите путь "+SortPlan78.Names[q.Need]+" на схеме, затем дайте команду «Подать».";
            if(q.Ahead<.06f&&!q.AtMark)return "У метки без разрешения: сдайте немного назад, остановитесь и подайте повторно.";
            if(q.AtMark)return q.Pick?"Автосцепки сближены. Нажмите «Сцепить».":"Остановка у метки. Оставьте два последних вагона.";
            return "Дайте бригаде команду «Подать» на "+SortPlan78.Names[q.Need]+"; «Стоп» прерывает движение.";
        }
        void SortDesk78(RectTransform p){
            var r=host.Run;
            float y=Height-191;
            Box(p,18,13,Width-36,116,new Color(.021f,.053f,.073f,.94f));
            order78=Label(p,"",38,18,Width-533,42,21,Sea,true);
            speed78=Label(p,"",38,64,Width-533,45,18,Light,true);
            roster78=Label(p,"",Width-477,22,310,92,17,Light,true);
            Key35(p,"Пауза",Width-154,32,112,66,host.Pause,Slate,Light,18);
            Box(p,18,y-41,Width-36,219,new Color(.021f,.053f,.073f,.95f));
            hint78=Label(p,"",30,y-40,Width-60,43,18,Orange,true,C);
            float w=(Width-146)/14;
            for(int j=1;j<=14;j++){
                int k=j;
                float gap=j<=3?0:j<=11?13:26;
                roads78[k]=Key35(p,SortPlan78.Names[j],33+gap+(w+4)*(j-1),y+6,w,69,()=>{
                    if(host.Run!=r)return;
                    host.Dispatch78(SortCmd78.Stop,k);SortValues78(r);
                },r.Sort78.Reserved(j)?Ink:Slate,Light,18);
            }
            Text Cmd(SortCmd78 cmd,string title,int i,bool hot=false){
                float width=(Width-116)/6;
                return Key35(p,title,33+i*(width+10),y+89,width,72,()=>{
                    if(host.Run!=r)return;
                    host.Dispatch78(cmd);SortValues78(r);
                },hot?Orange:Slate,hot?Ink:Light,18);
            }
            Cmd(SortCmd78.Pull,"← Вытянуть",0);
            Cmd(SortCmd78.Stop,"Стоп",1);
            Cmd(SortCmd78.Push,"Подать →",2);
            work78=Cmd(SortCmd78.Work,WorkName78(r.Sort78),3,true);
            clock78=Cmd(SortCmd78.Clock,"Время",4);
            cam78=Cmd(SortCmd78.View,"Вид",5);
            SortValues78(r);
        }
        void SortValues78(FleetDrive35 r){
            var q=r.Sort78;
            Set(order78,"ОЗЁРНАЯ-СОРТ.   /   "+(q.Stage+1)+" из 12   /   "+(q.Need==0?"":SortPlan78.Names[q.Need]+": ")+q.Task);
            Set(speed78,"ТЭМ18ДМ   •   "+r.Kmh.ToString("0.0")+" км/ч    •    "+q.Count+" ваг.    •    "+
                (q.Travel<0?"До вытяжки "+System.Math.Max(0,r.Position-SortPlan78.Leads).ToString("0")+" м":
                 q.Lane==q.Need?"До цели "+q.Ahead.ToString("0.00")+" м":q.Locked?"Маршрут занят":"Стрелки свободны"));
            Set(roster78,"П  приём   /   С  сортировка\nО1  цистерны  "+q.Held(12)+"/2\nО2  крытые + уголь  "+q.Held(13)+"/4");
            Set(work78,WorkName78(q));
            Set(clock78,"Время  ×"+q.Clock);
            Set(cam78,q.Camera==0?"Вид: состав":q.Camera==1?"Вид: парк":"Вид: сцепка");
            Set(hint78,Advice78(q));
            for(int i=1;i<=14;i++){
                bool reserved=q.Reserved(i);
                string tag=i==10?"ДСП":reserved?SortPlan78.Stored(i).ToString():q.Held(i)>0?q.Held(i)+" в.":"—";
                Set(roads78[i],(q.Lane==i?"• ":"")+SortPlan78.Names[i]+"\n"+tag);
                roads78[i].color=reserved?Muted:q.Lane==i?Sea:q.Need==i?Orange:Light;
            }
        }
    }
}
