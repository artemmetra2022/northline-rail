using UnityEngine;
using UnityEngine.UI;
namespace RailSim {
    internal sealed partial class FleetPanel35 {
        Text radio76,action76,gauges76,advice76;
        readonly Text[] keys76=new Text[6];
        RectTransform radioStrip76;
        string shownRadio76;
        void ShiftDesk76(RectTransform p){
            var r=host.Run;
            float y=(Height-720)*.5f,x=Width*.5f-433;
            Box(p,x,y+109,866,509,new Color(.024f,.062f,.077f,.95f));
            Label(p,r.Surrender76?"ПОЛНАЯ СМЕНА   /   СДАЧА":"ПОЛНАЯ СМЕНА   /   ЦЕХ 07",
                x+26,y+122,550,35,18,Sea,true);
            Label(p,r.Formation.Engine+"   →   "+r.Terminus45,x+25,y+159,641,54,29,Light,true);
            Key35(p,"Пауза",x+682,y+130,155,61,host.Pause,Slate,Light,19);
            gauges76=Label(p,"",x+26,y+219,814,49,20,Light);
            action76=Label(p,"",x+26,y+271,814,50,22,Orange,true);
            for(int i=0;i<6;i++){
                int k=i;
                keys76[k]=Key35(p,r.CardLabel76(k),x+26+274*(k%3),y+334+89*(k/3),263,78,
                    ()=>{if(host.Page==FleetPage35.Driving&&host.Run==r){r.TouchCard76(k);ShiftValues76(r);}},
                    Slate,Light,18);
            }
            advice76=Label(p,"",x+26,y+512,816,76,19,Muted);
        }
        void ShiftValues76(FleetDrive35 r){
            Set(gauges76,$"Запас воздуха  {r.Air:0%}      ТЦ головы  {r.BrakeCylinder:0%}      ТЦ хвоста  {r.Line76.TailBrake:0%}");
            Set(action76,r.CardHint76);
            for(int i=0;i<6;i++){
                Set(keys76[i],r.CardLabel76(i));
                keys76[i].color=i==r.CardKey76?Sea:r.Surrender76&&i!=0&&i!=1&&i!=4?Muted:Light;
            }
            Set(advice76,r.LastRadio76);
        }
        void RadioDesk76(RectTransform p){
            float x=Width*.5f-292;
            var strip=Box(p,x,205,584,37,new Color(.024f,.062f,.077f,.82f));
            strip.raycastTarget=false;
            radioStrip76=strip.rectTransform;
            radio76=Label(radioStrip76,"",5,-1,574,38,16,Sea,true,C);
            radio76.raycastTarget=false;shownRadio76=null;
            RadioValues76(host.Run);
        }
        void RadioValues76(FleetDrive35 r){
            // The entire strip, including its background, exists on screen
            // only while the dispatcher or the crew is transmitting.
            string line=r.RadioLine76;
            if(shownRadio76==line)return;
            shownRadio76=line;
            Set(radio76,line);
            radioStrip76.gameObject.SetActive(!string.IsNullOrEmpty(line));
        }
    }
}
