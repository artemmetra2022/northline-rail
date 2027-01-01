using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RailSim
{
    public sealed partial class DriverCab : MonoBehaviour
    {
        const float PixelsPerMetre = 3200f;
        static readonly Color Ink = new Color32(18, 30, 42, 255);
        static readonly Color Ice = new Color32(217, 240, 249, 255);
        static readonly Color Aqua = new Color32(99, 229, 215, 255);
        static readonly Color Amber = new Color32(255, 190, 73, 255);
        static readonly Color Warning = new Color32(255, 93, 73, 255);

        readonly List<Mesh> owned = new List<Mesh>();
        Material liner, console, graphite, gasket, aluminium, ivory, vermilion;
        Material glass, divisions, cyan, honey, green, red,cabBulb; Light cabinLight; bool cabLit,headLit,lightingReady;
        Transform fascia, lettering, speedMark, lineNeedle, cylinderNeedle;
        Transform tractionBar, brakeBar, throttle, brakeHandle, stopLamp, cautionLamp, goLamp;
        Text speed, limit, remaining, reverser, traction, braking;
        float lastPowerPose=-1,lastBrakePose=-1;
        int lastSpeed = -1;
        int lastLimit = -1;
        int lastMetres = int.MinValue;
        int lastTraction = -1;
        int lastBrake = -1;

        public void Initialize()
        {
            if (fascia != null)
                return;

            liner = Art.Surface("Cab · headlining", new Color32(176, 183, 183, 255));
            console = Art.Surface("Cab · powder coat", new Color32(71, 99, 117, 255), .13f, .34f);
            graphite = Art.Surface("Cab · bezel", new Color32(42, 54, 65, 255), .05f, .44f);
            gasket = Art.Surface("Cab · rubber", new Color32(20, 26, 32, 255), .02f, .19f);
            aluminium = Art.Surface("Cab · satin metal", new Color32(185, 194, 198, 255), .65f, .52f);
            ivory = Art.Glow("Cab · scales", new Color32(226, 232, 223, 255), .88f);
            vermilion = Art.Surface("Cab · handles", new Color32(194, 54, 34, 255), .08f, .48f);
            glass = Art.Glow("Cab · display", new Color32(6, 18, 31, 255), 1f);
            divisions = Art.Glow("Cab · divisions", new Color32(53, 84, 105, 255), 1f);
            cyan = Art.Glow("Cab · traction", Aqua, 1.2f);
            honey = Art.Glow("Cab · brake", Amber, 1.2f);
            green = Art.Glow("Cab · clear", new Color32(69, 239, 123, 255), 1.6f);
            red = Art.Glow("Cab · stop", Warning, 1.5f);

            cabBulb=Art.Glow("Cab · saloon light",new Color(.72f,.68f,.57f),0);
            var dome=new GameObject("Cab dome illumination");dome.transform.SetParent(transform,false);dome.transform.localPosition=new Vector3(-.72f,.36f,-.12f);
            cabinLight=dome.AddComponent<Light>();cabinLight.type=LightType.Point;cabinLight.color=new Color(1f,.84f,.64f);cabinLight.range=3.15f;
            cabinLight.intensity=1.10f;cabinLight.shadows=LightShadows.None;cabinLight.enabled=false;
            BuildShell();
            fascia = new GameObject("Driver's desk").transform;
            fascia.SetParent(transform, false);
            fascia.localPosition = new Vector3(0f, -.408f, .90f);
            fascia.localRotation = Quaternion.Euler(22f, 0f, 0f);
            lettering = CreateLettering();

            var panel = new CabGeometry(owned);
            BuildDesk(panel);
            BuildSpeedDisplay(panel);
            BuildEffortDisplay(panel);
            lineNeedle = BuildManometer(panel, .333f, "КОМАНДА");
            cylinderNeedle = BuildManometer(panel, .531f, "ЦИЛИНДР");
            panel.Build(fascia, "Instrument panel", Vector3.zero);

            throttle = BuildLever(-.408f, graphite);
            brakeHandle = BuildLever(.408f, vermilion);
            InitCab39();
            SetInstruments(0f, 0f, 0f, 0, 60, false, Line.Terminus, Aspect.Clear, 0);
        }

        public void SetLighting(bool powered,bool headlights)
        {
            headLit=headlights;if(lightingReady&&cabLit==powered)return;lightingReady=true;cabLit=powered;cabinLight.enabled=powered;
            var warm=new Color(1,.79f,.54f).linear;
            cabBulb.SetColor("_EmissionColor",powered?warm*1.6f:Color.black);
            // A small local fill keeps the controls legible on renderers with
            // additional lights disabled; it never illuminates the external world.
            void Fill(Material m,float factor){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",powered?m.color.linear*warm*factor:Color.black);}
            Fill(liner,.19f);Fill(console,.27f);Fill(graphite,.15f);Fill(aluminium,.12f);
        }

        public void SetInstruments(float speedKmh, float power, float brake, int direction,
            int limitKmh, bool emergency, float metresToStop, Aspect signal, float cylinder,DoorPhase doors=DoorPhase.Locked,bool night=false,float targetDistance=0,int targetLimit=-1,FleetDrive35 motion76=null)
        {
            if(NewCab39&&ep39!=null)ep39.Instruments(speedKmh,power,brake,direction,limitKmh,emergency,cylinder,doors,signal,night,metresToStop,motion76);
            UpdateInstruments30(speedKmh,power,brake,direction,limitKmh,emergency,metresToStop,signal,cylinder,doors,night,targetDistance,targetLimit);
            float pc=Mathf.Clamp01(power),bc=emergency?1:Mathf.Clamp01(brake);
            if(pc!=lastPowerPose){throttle.localRotation=DeskMechanics30.PowerRotation(pc);lastPowerPose=pc;}
            if(bc!=lastBrakePose){brakeHandle.localRotation=DeskMechanics30.BrakeRotation(bc);lastBrakePose=bc;}
        }

        static void SetNumber(Text field, ref int previous, int value, string unit = "")
        {
            if (value == previous)
                return;
            previous = value;
            field.text = value.ToString() + unit;
        }

        static Quaternion DialAngle(float fraction)
        {
            return Quaternion.AngleAxis(Mathf.Lerp(125f, -125f, fraction), Vector3.forward);
        }

        Transform CreateLettering()
        {
            var canvas = new GameObject("Panel lettering", typeof(RectTransform), typeof(Canvas));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var rect = canvas.GetComponent<RectTransform>();
            rect.SetParent(fascia, false);
            rect.sizeDelta = new Vector2(2.8f, .36f) * PixelsPerMetre;
            rect.localScale = Vector3.one / PixelsPerMetre;
            rect.localPosition = Vector3.zero;
            rect.localRotation = Quaternion.identity;
            return rect;
        }

        Text Label(string content, Vector3 position, float height, float width, Color color,
            TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            var mark = new GameObject(content, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            var rect = mark.GetComponent<RectTransform>();
            rect.SetParent(lettering, false);
            rect.sizeDelta = new Vector2(width, height * 1.4f) * PixelsPerMetre;
            rect.localPosition = position * PixelsPerMetre;
            var label = mark.GetComponent<Text>();
            label.raycastTarget = false;
            label.font = Art.Font;
            label.fontSize = Mathf.RoundToInt(height * PixelsPerMetre);
            label.color = color;
            label.alignment = alignment;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.text = content;
            return label;
        }

        void OnDestroy()
        {
            ep39?.Dispose();
            foreach (var mesh in owned)
                Destroy(mesh);
        }
    }
}
