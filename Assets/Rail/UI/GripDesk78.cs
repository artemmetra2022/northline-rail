using System;
using UnityEngine;
using UnityEngine.UI;

namespace RailSim
{
    // One edge key beside the power controller, never a banner over the road.
    // The top caption follows the valve; the lower one and bar follow the
    // wheel protection independently, including while the lever is unchanged.
    public abstract partial class DriveCanvas
    {
        Text sand78,contact78;
        Image key78,bar78;
        bool available78;
        int previous78;
        static readonly string[] seconds78={"Песок","Песок · 1 с","Песок · 2 с","Песок · 3 с","Песок · 4 с","Песок · 5 с","Песок · 6 с"};
        static readonly string[] trim78=new string[202];

        internal void BuildGrip78(RectTransform page,Action sand,bool freight)
        {
            previous78=-1;available78=false;
            const int w=166;
            key78=Box(page,freight?136:20,Height-(freight?360:527),w,76,Panel);
            var pad=key78.rectTransform;
            Button(pad,()=>{if(available78)sand();});
            sand78=Label(pad,"Песок",0,2,w,32,19,Sea,true,Center);
            contact78=Label(pad,"",0,32,w,27,15,Frost,false,Center);
            Box(pad,11,63,144,4,Slate,ShapeType.Plain);
            bar78=Box(pad,11,63,144,4,Sea,ShapeType.Plain);
        }
        internal void ShowGrip78(Adhesion78 grip,bool manual,bool observer)
        {
            if(!sand78)return;
            available78=manual&&!observer;
            int seconds=Mathf.Clamp(Mathf.CeilToInt(grip.SandSeconds),0,6);
            bool skid=grip.BrakeCut>grip.PowerCut;
            int cut=Mathf.Clamp(Mathf.RoundToInt(100*(skid?grip.BrakeCut:grip.PowerCut)),0,100);
            bool slip=grip.Slide>.035f||grip.Spin>.035f;
            int state=seconds+(grip.AutoSand?8:0)+(observer?16:0)+(manual?32:0)+(slip?64:0)+(skid?128:0)+256*cut;
            if(state==previous78)return;
            previous78=state;
            sand78.text=seconds!=0?seconds78[seconds]:grip.AutoSand?"Автопесок":observer?"Песок · авто":"Песок";
            bool active=grip.AutoSand||seconds>0;
            sand78.color=active?Amber:available78?Sea:Muted;
            key78.color=active?Ink:Panel;
            int index=skid?101+cut:cut;
            string caption=available78?"Подача 6 с":observer?"Наблюдатель":"Ожидание";
            if(slip)caption=skid?"Юз · защита":"Боксование";
            else if(cut>0)
                caption=trim78[index]??(trim78[index]=(skid?"Юз · тормоз −":"Боксование −")+cut+"%");
            else if(active)caption="Подача песка";
            contact78.text=caption;
            contact78.color=slip?Coral:cut>0?Amber:Muted;
            bar78.color=slip?Coral:cut>0?Amber:Sea;
            bar78.rectTransform.sizeDelta=new Vector2(144*(100-cut)*.01f,4);
        }
    }
}
