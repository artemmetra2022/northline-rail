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
            public float Width,FlashUntil;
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

        void BuildDeskKey(CabControl kind,float x,float y,float width,string title,float restDepth=-.021f)
        {
            var key = new CabGeometry(owned);
            key.Plate(kind==CabControl.Emergency?vermilion:graphite, Vector3.zero, new Vector3(width,.052f,.015f),.008f,.002f);
            key.Plate(aluminium,new Vector3(0,-.021f,-.008f),new Vector3(width*.70f,.0025f,.001f));
            var rest = new Vector3(x,y,restDepth);
            var cap = key.Build(fascia,title,rest);
            var labelRest=rest+Vector3.back*.0095f;
            var caption=Label(title,labelRest,.020f,width*.89f,Ice);
            deskKeys.Add(new DeskKey{Kind=kind,Cap=cap,Caption=caption,Rest=rest,LabelRest=labelRest,Width=width});
        }

        int? hornOwner33;System.Action<bool> endHorn33;
        void EndHeldHorn33(bool cancel){
            var stop=endHorn33;hornOwner33=null;endHorn33=null;stop?.Invoke(cancel);
        }
        void Flash33(CabControl kind){
            for(int i=0;i<deskKeys.Count;i++)if(deskKeys[i].Kind==kind){deskKeys[i].FlashUntil=Time.unscaledTime+.15f;break;}
        }
        public void ClearDirectInput()
        {
            gestures.Clear();EndHeldHorn33(true);
        }
        public void ResetControlPanel()
        {
            ClearDirectInput();foreach(var key in deskKeys)key.FlashUntil=0; wipers=false; sweep=0; PoseWipers(0);
        }
        public bool WipersEnabled => wipers;
        public float WiperSweep => sweep;
        public void RestoreWipers(bool enabled,float phase)
        {
            ClearDirectInput();wipers=enabled;sweep=Mathf.Clamp01(phase);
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
            DrawPanelR4(trip.DoorsLocked,trip.State==RunState.Driving&&trip.Stopped&&trip.Power==0&&!trip.Emergency&&trip.DoorsLocked,trip.LocalGear39,trip.Emergency,trip.Stopped,trip.PantographStatus,trip.CanOpenDoors,trip.CanCloseDoors);
        }
        internal void DrawPanelR4(bool locked,bool permit,int direction,bool emergency,bool stopped,PantographPhase collector,bool canOpen,bool canClose)
        {
            if (!gameObject.activeInHierarchy) return;
            if(NewCab39&&ep39!=null)ep39.Buttons(gestures,cabLit,headLit,wipers,emergency,collector==PantographPhase.RaisedContact);
            if (proved.gameObject.activeSelf!=locked) proved.gameObject.SetActive(locked);
            if (unproved.gameObject.activeSelf==locked) unproved.gameObject.SetActive(!locked);
            foreach(var key in deskKeys)
            {
                bool down=gestures.Down(key.Kind)||Time.unscaledTime<key.FlashUntil;
                if (!key.VisualSet || key.Pressed!=down)
                {
                    var push=down ? Vector3.forward*.007f : Vector3.zero;
                    key.Cap.localPosition=key.Rest+push;
                    key.Caption.rectTransform.localPosition=(key.LabelRest+push)*PixelsPerMetre;
                    key.Pressed=down;
                }
                Color tint;
                switch(key.Kind)
                {
                    case CabControl.Direction:
                        
                        tint=permit?(direction>0?Aqua:Amber):InactiveKey;
                        string rev=direction>0?"РЕВЕРС +":"РЕВЕРС −";if(key.Caption.text!=rev)key.Caption.text=rev;break;
                    case CabControl.Emergency:tint=down?Warning:emergency?Amber:Ice;
                        string emergencyKey=emergency&&stopped?"СБРОС":"ЭКСТР.";
                        if(key.Caption.text!=emergencyKey)key.Caption.text=emergencyKey;break;
                    case CabControl.Pantograph:
                        string term;
                        switch(collector){
                            case PantographPhase.RaisedContact:term="ПАНТ. ↑";tint=Aqua;break;
                            case PantographPhase.RaisedNoContact:term="НЕТ СЕТИ";tint=Warning;break;
                            case PantographPhase.Raising:term="ПОДЪЁМ";tint=Amber;break;
                            case PantographPhase.Lowering:term="СПУСК";tint=Amber;break;
                            default:term="ПАНТ. ↓";tint=InactiveKey;break;
                        }
                        if(key.Caption.text!=term)key.Caption.text=term;break;
                    case CabControl.DoorOpen: tint=canOpen ? Aqua : InactiveKey; break;
                    case CabControl.DoorClose: tint=canClose ? Amber : InactiveKey; break;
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
        internal interface IDeskR4 {
            float Power{get;} float Brake{get;} bool Emergency{get;} bool Stopped{get;}
            void Lever(bool power,float value);void Look(Vector2 delta);
            void Key(CabControl kind,bool held,bool wasEmergency);void BeginHorn();void EndHorn(bool cancel);
        }
        readonly struct RegularDeskR4:IDeskR4 {
            readonly NorthLine game;internal RegularDeskR4(NorthLine g){game=g;}
            public float Power=>game.Run.Power;public float Brake=>game.Run.Brake;public bool Emergency=>game.Run.Emergency;public bool Stopped=>game.Run.Stopped;
            public void Lever(bool p,float v){if(p)game.Run.SetPower(v);else game.Run.SetBrake(v);}
            public void Look(Vector2 v)=>game.Look(v);public void Key(CabControl k,bool held,bool was){if(k==CabControl.Whistle)game.CabWhistle39();else game.DeskKeyAction33(k,held,was);}
            public void BeginHorn()=>game.DeskHornBegin33();public void EndHorn(bool c)=>game.DeskHornEnd33(c);
        }
        public bool DirectPointer(NorthLine game,Camera eye,int id,Vector2 point,TouchPhase phase,float scale)
            =>DirectR4(new RegularDeskR4(game),eye,id,point,phase,scale);

        // A gesture belongs to exactly one active journey. Both EP20 services share the same picking and hold rules.
        internal bool DirectR4<T>(T game,Camera eye,int id,Vector2 point,TouchPhase phase,float scale) where T:IDeskR4
        {
            if(scale<=0)return false;float x=point.x/scale, y=point.y/scale;
            double now=Time.realtimeSinceStartupAsDouble;
            if (phase==TouchPhase.Began)
            {
                CabControl k=Pick(eye,point,scale);
                return gestures.Begin(id,k,x,y,k==CabControl.Power ? game.Power : game.Brake,now,game.Emergency,game.Stopped);
            }
            if (!gestures.Advance(id,x,y,phase==TouchPhase.Ended,phase==TouchPhase.Canceled,out CabMotion motion,now)) return false;
            if (motion.SetLever)
            {
                game.Lever(motion.Control==CabControl.Power,motion.LeverValue);
            }
            if (motion.PanX!=0 || motion.PanY!=0) game.Look(new Vector2(motion.PanX,motion.PanY));
            bool ending=phase==TouchPhase.Ended||phase==TouchPhase.Canceled;
            if(hornOwner33==id && (ending||!gestures.StillDown33(id,CabControl.Horn)))
                EndHeldHorn33(phase!=TouchPhase.Ended);
            if(!ending && gestures.HoldCandidate33(id,now)!=CabControl.None &&
               gestures.FireHold33(id,Pick(eye,point,scale),now,out var held)){
                Flash33(held.Control);
                if(held.Control==CabControl.Horn){endHorn33=game.EndHorn;hornOwner33=id;game.BeginHorn();}
                else game.Key(held.Control,held.Armed,held.EmergencyWasActive);
            }
            if(motion.Tap && Pick(eye,point,scale)==motion.Control){
                Flash33(motion.Control);game.Key(motion.Control,motion.Armed,motion.EmergencyWasActive);
            }
            return true;
        }
    }
}
