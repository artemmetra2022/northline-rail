using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RailSim
{
    public sealed partial class DriverCab
    {
        sealed class DeskKey
        {
            public CabControl Kind;
            public Transform Cap;
            public Text Caption;
            public Vector3 Rest, LabelRest;
            public float Width;
            public bool VisualSet, Pressed;
            public Color Tint;
        }
        readonly List<DeskKey> deskKeys = new List<DeskKey>(8);
        readonly CabGestures gestures = new CabGestures();
        readonly Transform[] wiperArms = new Transform[2], wiperBlades = new Transform[2];
        Transform proved, unproved;
        void BuildDoorProofLamp(CabGeometry panel)
        {
            Vector3 spot=new Vector3(.425f,-.127f,-.021f);
            panel.Disc(gasket,spot,.016f,.007f);
            Label("КД",new Vector3(.425f,-.101f,-.031f),.012f,.056f,Ice);
            var ok=new CabGeometry(owned);
            ok.Disc(green,Vector3.zero,.012f,.003f);
            proved=ok.Build(fascia,"Doors proved",spot+Vector3.back*.005f);
            var open=new CabGeometry(owned);
            open.Disc(honey,Vector3.zero,.012f,.003f);
            unproved=open.Build(fascia,"Door circuit open",spot+Vector3.back*.005f);
        }
        static readonly Color InactiveKey = new Color32(143,161,170,255);
        bool wipers;
        float sweep;

        void BuildDeskKey(CabControl kind,float x,float y,float width,string title)
        {
            var key = new CabGeometry(owned);
            key.Plate(kind==CabControl.Emergency?vermilion:graphite, Vector3.zero, new Vector3(width,.052f,.015f),.008f,.002f);
            key.Plate(aluminium,new Vector3(0,-.021f,-.008f),new Vector3(width*.70f,.0025f,.001f));
            var rest = new Vector3(x,y,-.021f);
            var cap = key.Build(fascia,title,rest);
            var labelRest=rest+Vector3.back*.0095f;
            var caption=Label(title,labelRest,.020f,width*.89f,Ice);
            deskKeys.Add(new DeskKey{Kind=kind,Cap=cap,Caption=caption,Rest=rest,LabelRest=labelRest,Width=width});
        }

        public void ClearDirectInput()
        {
            gestures.Clear();
        }
        public void ResetControlPanel()
        {
            gestures.Clear(); wipers=false; sweep=0; PoseWipers(0);
        }
        public bool WipersEnabled => wipers;
        public float WiperSweep => sweep;
        public void RestoreWipers(bool enabled,float phase)
        {
            gestures.Clear();wipers=enabled;sweep=Mathf.Clamp01(phase);
            PoseWipers(GlassKinematics.Degrees(sweep));
        }

        public void ToggleWipers() => wipers=!wipers;

        public void AdvancePanel(Trip trip,float dt)
        {
            if (dt>0 && (wipers || sweep > 0))
            {
                sweep=GlassKinematics.PhaseAfter(sweep,wipers,dt);
                PoseWipers(GlassKinematics.Degrees(sweep));
            }
            if (!gameObject.activeInHierarchy) return;
            if (proved.gameObject.activeSelf!=trip.DoorsLocked) proved.gameObject.SetActive(trip.DoorsLocked);
            if (unproved.gameObject.activeSelf==trip.DoorsLocked) unproved.gameObject.SetActive(!trip.DoorsLocked);
            foreach(var key in deskKeys)
            {
                bool down=gestures.Down(key.Kind);
                if (!key.VisualSet || key.Pressed!=down)
                {
                    var push=down ? Vector3.forward*.004f : Vector3.zero;
                    key.Cap.localPosition=key.Rest+push;
                    key.Caption.rectTransform.localPosition=(key.LabelRest+push)*PixelsPerMetre;
                    key.Pressed=down;
                }
                Color tint;
                switch(key.Kind)
                {
                    case CabControl.Direction:tint=trip.State==RunState.Driving&&trip.Stopped&&trip.Power==0&&!trip.Emergency?Aqua:InactiveKey;break;
                    case CabControl.Emergency:tint=down?Warning:trip.Emergency?Amber:Ice;
                        string emergencyKey=trip.Emergency&&trip.Stopped?"СБРОС":"ЭКСТР.";
                        if(key.Caption.text!=emergencyKey)key.Caption.text=emergencyKey;break;
                    case CabControl.DoorOpen: tint=trip.CanOpenDoors ? Aqua : InactiveKey; break;
                    case CabControl.DoorClose: tint=trip.CanCloseDoors ? Amber : InactiveKey; break;
                    case CabControl.Wipers: tint=wipers ? Aqua : Ice; break;
                    case CabControl.Headlamps: tint=headLit?Amber:InactiveKey;break;
                    case CabControl.CabLamp: tint=cabLit?Amber:InactiveKey;break;
                    default: tint=down ? Amber : Ice; break;
                }
                if (!key.VisualSet || key.Tint!=tint) {key.Caption.color=tint;key.Tint=tint;}
                key.VisualSet=true;
            }
        }

        void PoseWipers(float degrees)
        {
            for(int i=0;i<2;i++)
            {
                float a=i==0 ? degrees : -degrees;
                wiperArms[i].localRotation=Quaternion.AngleAxis(a,Vector3.forward);
                wiperBlades[i].localRotation=Quaternion.AngleAxis(-.65f*a,Vector3.forward);
            }
        }
        // HUD regions take priority. Capture remains attached to one finger until release/cancel.
        // Taps on physical buttons become a look gesture after a drag, not a delayed activation.
        public bool DirectPointer(NorthLine game,Camera eye,int id,Vector2 point,TouchPhase phase,float scale)
        {
            float x=point.x/scale, y=point.y/scale;
            if (phase==TouchPhase.Began)
            {
                CabControl k=Pick(eye,point,scale);
                return gestures.Begin(id,k,x,y,k==CabControl.Power ? game.Run.Power : game.Run.Brake,Time.realtimeSinceStartupAsDouble);
            }
            if (phase==TouchPhase.Stationary) return gestures.Has(id);
            if (!gestures.Advance(id,x,y,phase==TouchPhase.Ended,phase==TouchPhase.Canceled,out CabMotion motion,Time.realtimeSinceStartupAsDouble)) return false;
            if (motion.SetLever)
            {
                if(motion.Control==CabControl.Power) game.Run.SetPower(motion.LeverValue);
                else game.Run.SetBrake(motion.LeverValue);
            }
            if (motion.PanX!=0 || motion.PanY!=0) game.Look(new Vector2(motion.PanX,motion.PanY));
            if (motion.Tap && Pick(eye,point,scale)==motion.Control)
            {
                switch(motion.Control)
                {
                    case CabControl.Direction: game.DeskDirection();break;
                    case CabControl.Emergency: game.DeskEmergency(motion.Armed);break;
                    case CabControl.DoorOpen: game.RequestOpen(); break;
                    case CabControl.DoorClose: game.RequestClose(); break;
                    case CabControl.Horn: game.Horn(); break;
                    case CabControl.Wipers: game.ToggleWeatherWipers();break;
                    case CabControl.Headlamps: game.ToggleHeadlamps();break;
                    case CabControl.CabLamp: game.ToggleCabLamp();break;
                }
            }
            return true;
        }
    }
}
