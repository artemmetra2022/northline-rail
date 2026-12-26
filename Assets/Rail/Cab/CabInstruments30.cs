using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RailSim
{
    public sealed partial class DriverCab
    {
        static readonly Color muted30=new Color32(143,177,192,255);
        static readonly Color good30=new Color32(115,236,163,255);
        static readonly Color panelDark30=new Color32(11,28,40,255);
        static readonly Color ruleTint30=new Color32(53,92,114,255);
        Material tapeBack30,tapeRule30,tapeWhite30,tapeAmber30,tapeAqua30,tapeRed30,tapeGreen30;
        readonly Dictionary<Text,Color> displayTints30=new Dictionary<Text,Color>();
        readonly Text[] tape30=new Text[7];
        readonly int[] tapeValues30={-1,-1,-1,-1,-1,-1,-1};
        Text targetTitle30,target30,doors30,aspect30,commandGauge30,cylinderGauge30;
        int previousTape30=int.MinValue,previousTarget30=int.MinValue,previousCylinder30=-1,previousCommand30=-1;
        int previousLimitMarker30=int.MinValue;
        int previousPowerPose30=-1,previousBrakePose30=-1,previousCylinderPose30=-1;
        bool night30,nightReady30;

        void InitInstrumentPalette30()
        {
            tapeBack30=Art.Glow("Instrument · inset",panelDark30,1);
            tapeRule30=Art.Glow("Instrument · grid",ruleTint30,1);
            tapeWhite30=Art.Glow("Instrument · index",Ice,.85f);
            tapeAmber30=Art.Glow("Instrument · caution",Amber,.95f);
            tapeAqua30=Art.Glow("Instrument · traction",Aqua,.86f);
            tapeRed30=Art.Glow("Instrument · stop",Warning,1);
            tapeGreen30=Art.Glow("Instrument · clear",good30,.88f);
        }

        Text Display30(string value,float x,float y,float height,float width,Color tint,
            TextAnchor align=TextAnchor.MiddleCenter,float depth=-.029f)
        {
            // Non-centred layout coordinates denote the visible text edge. Unity
            // Label creates centred RectTransforms; convert edge to rect centre.
            if(align==TextAnchor.MiddleLeft)x+=width*.5f;
            else if(align==TextAnchor.MiddleRight)x-=width*.5f;
            var label=Label(value,new Vector3(x,y,depth),height,width,tint,align);
            displayTints30.Add(label,tint);
            return label;
        }

        void Title30(string caption,float x,float y,float width)
            =>Display30(caption,x,y,.019f,width,muted30);

        void Rule30(CabGeometry panel,float x,float y,float width)
            =>panel.Plate(tapeRule30,new Vector3(x,y,-.022f),new Vector3(width,.0018f,.001f));

        static Color Dim30(Color tint,bool night)
        {
            if(!night)return tint;
            // Keep the black instrument background and soften scale illumination
            // without dimming a red STOP/emergency message below the text target.
            float f=tint==Warning?.91f:tint==muted30?.79f:.72f;
            return new Color(tint.r*f,tint.g*f,tint.b*f,tint.a);
        }

        void Paint30(Text label,Color tint)
        {
            if(displayTints30[label]!=tint)displayTints30[label]=tint;
            Color colour=Dim30(tint,night30);
            if(label.color!=colour)label.color=colour;
        }

        void SetNight30(bool night)
        {
            if(nightReady30&&night==night30)return;
            nightReady30=true;night30=night;
            foreach(var pair in displayTints30)pair.Key.color=Dim30(pair.Value,night);
            void Glow(Material m,Color c,float strength)
                =>m.SetColor("_EmissionColor",c.linear*strength*(night?.57f:1f));
            Glow(tapeBack30,panelDark30,1f);
            Glow(tapeRule30,ruleTint30,1f);
            Glow(tapeWhite30,Ice,.85f);
            Glow(tapeAmber30,Amber,.95f);
            Glow(tapeAqua30,Aqua,.86f);
            Glow(tapeRed30,Warning,1f);
            Glow(tapeGreen30,good30,.88f);
        }

        static void SetActive30(Transform element,bool active)
        {
            if(element.gameObject.activeSelf!=active)element.gameObject.SetActive(active);
        }

        static void SetCaption30(Text field,string caption)
        {
            if(field.text!=caption)field.text=caption;
        }

        static float TapeY30(float value,float centre)
            =>.017f+(value-centre)*.00235f;

        // Fixed aperture; moving values never spill onto the physical buttons.
        void MoveTape30(float speedKmh,int limitKmh)
        {
            int halfSteps=Mathf.RoundToInt(Mathf.Abs(speedKmh)*2);
            if(halfSteps==previousTape30&&limitKmh==previousLimitMarker30)return;
            previousTape30=halfSteps;previousLimitMarker30=limitKmh;
            float centre=halfSteps*.5f;
            int baseTick=Mathf.FloorToInt(centre/10f)*10;
            for(int i=0;i<tape30.Length;i++)
            {
                int value=baseTick+(i-3)*10;
                float y=TapeY30(value,centre);
                bool visible=value>=0&&value<=200&&y>=-.027f&&y<=.062f;
                Text label=tape30[i];
                SetActive30(label.transform,visible);
                if(!visible)continue;
                if(tapeValues30[i]!=value)
                {
                    tapeValues30[i]=value;
                    label.text=value.ToString()+" –";
                }
                label.rectTransform.localPosition=new Vector3(-.143f,y,-.029f)*PixelsPerMetre;
                Paint30(label,value>limitKmh?muted30:Ice);
            }
            float ly=TapeY30(limitKmh,centre);
            bool show=ly>=-.036f&&ly<=.070f;
            SetActive30(speedMark,show);
            if(show)speedMark.localPosition=new Vector3(-.116f,ly,-.027f);
        }

        void UpdateInstruments30(float speedKmh,float power,float brake,int direction,
            int limitKmh,bool emergency,float metresToStop,Aspect signal,float cylinder,
            DoorPhase doors,bool night,float targetDistance=0f,int targetLimit=-1)
        {
            SetNight30(night);
            power=Mathf.Clamp01(power);
            brake=emergency?1f:Mathf.Clamp01(brake);
            cylinder=Mathf.Clamp01(cylinder);
            SetNumber(speed,ref lastSpeed,Mathf.RoundToInt(Mathf.Abs(speedKmh)));
            SetNumber(limit,ref lastLimit,limitKmh);
            bool exceeding=Mathf.Abs(speedKmh)>limitKmh;
            Paint30(speed,exceeding?Warning:Ice);
            Paint30(limit,exceeding?Warning:Amber);
            SetCaption30(reverser,emergency?"ЭКСТРЕННО":direction>0?"ВПЕРЁД":direction<0?"НАЗАД":"НЕЙТРАЛЬ");
            Paint30(reverser,emergency?Warning:Aqua);
            MoveTape30(speedKmh,limitKmh);

            SetActive30(stopLamp,signal==Aspect.Stop);
            SetActive30(cautionLamp,signal==Aspect.Caution);
            SetActive30(goLamp,signal==Aspect.Clear);
            SetCaption30(aspect30,signal==Aspect.Stop?"СТОП":signal==Aspect.Caution?"ВНИМ.":"ХОД");
            Paint30(aspect30,signal==Aspect.Stop?Warning:signal==Aspect.Caution?Amber:good30);

            SetCaption30(targetTitle30,targetLimit<0?"ДО СТ.":targetLimit==0?"ЦЕЛЬ":"ДАЛЕЕ");
            if(previousTarget30!=targetLimit)
            {
                previousTarget30=targetLimit;
                target30.text=targetLimit<0?"—":targetLimit==0?"СТОП":targetLimit.ToString();
            }
            SetNumber(remaining,ref lastMetres,Mathf.RoundToInt(targetLimit<0?metresToStop:targetDistance)," м");

            SetCaption30(doors30,doors==DoorPhase.Locked?"ЗАКРЫТЫ":doors==DoorPhase.Opening?"ОТКРЫТИЕ":
                doors==DoorPhase.Closing?"ЗАКРЫТИЕ":"ОТКРЫТЫ");
            Paint30(doors30,doors==DoorPhase.Locked?good30:Amber);

            int powerPercent=Mathf.RoundToInt(power*100f);
            int brakePercent=Mathf.RoundToInt(brake*100f);
            SetNumber(traction,ref lastTraction,powerPercent,"%");
            SetNumber(braking,ref lastBrake,brakePercent,"%");
            SetNumber(commandGauge30,ref previousCommand30,brakePercent,"%");
            SetNumber(cylinderGauge30,ref previousCylinder30,Mathf.RoundToInt(cylinder*100f),"%");
            Paint30(braking,emergency?Warning:Amber);
            Paint30(commandGauge30,emergency?Warning:Amber);
            // Gate the analog pivots and bar poses at 0.1% increments.
            int pp=Mathf.RoundToInt(power*1000f),bp=Mathf.RoundToInt(brake*1000f),cp=Mathf.RoundToInt(cylinder*1000f);
            if(pp!=previousPowerPose30)
            {
                previousPowerPose30=pp;
                tractionBar.localScale=new Vector3(Mathf.Max(.001f,pp*.001f),1f,1f);
            }
            if(bp!=previousBrakePose30)
            {
                previousBrakePose30=bp;
                brakeBar.localScale=new Vector3(Mathf.Max(.001f,bp*.001f),1f,1f);
                lineNeedle.localRotation=DialAngle(bp*.001f);
            }
            if(cp!=previousCylinderPose30)
            {
                previousCylinderPose30=cp;
                cylinderNeedle.localRotation=DialAngle(cp*.001f);
            }
        }
    }
}
