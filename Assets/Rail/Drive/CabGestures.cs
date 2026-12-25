using System;
using System.Collections.Generic;

namespace RailSim
{
    internal enum CabControl { None, Power, Brake, DoorOpen, DoorClose, Horn, Wipers, Headlamps, CabLamp, Direction, Emergency }
    internal struct CabMotion
    {
        public CabControl Control;
        public float LeverValue, PanX, PanY;
        public bool SetLever, Tap,Armed;
    }
    // Screen geometry is resolved by DriverCab. This class uses safe-area scaled
    // coordinates only, so the exact gesture/ownership rules run in the C# checks.
    internal sealed class CabGestures
    {
        struct Contact
        {
            public CabControl Kind;
            public float FirstX,FirstY,LastX,LastY,StartSetting;
            public bool Panning,LeverMoved;public float LastCommand;public double BeganAt;
        }
        readonly Dictionary<int,Contact> active=new Dictionary<int,Contact>();
        public void Clear() => active.Clear();
        public bool Down(CabControl kind)
        {
            foreach(var c in active.Values) if(!c.Panning && c.Kind==kind) return true;
            return false;
        }
        public bool Begin(int id,CabControl kind,float x,float y,float setting,double now=0)
        {
            if(kind==CabControl.None) return false;
            // Keep a second finger on the same key consumed, without stealing the key.
            if(Down(kind)) kind=CabControl.None;
            active[id]=new Contact { Kind=kind,FirstX=x,FirstY=y,LastX=x,LastY=y,StartSetting=setting,LastCommand=setting,BeganAt=now };
            return true;
        }
        public bool Has(int id) => active.ContainsKey(id);
        public bool Advance(int id,float x,float y,bool end,bool cancel,out CabMotion motion,double now=0)
        {
            motion=default;
            if(!active.TryGetValue(id,out Contact c)) return false;
            if(cancel) {active.Remove(id);return true;}
            motion.Control=c.Kind;
            if(c.Kind!=CabControl.None)
            {
                float dx=x-c.FirstX,dy=y-c.FirstY;
                if(c.Kind==CabControl.Power || c.Kind==CabControl.Brake)
                {
                    c.LeverMoved|=Math.Abs(dy)>4.5f;
                    if(c.LeverMoved)
                    {
                        float value=Math.Max(0f,Math.Min(1f,c.StartSetting+dy/145f));
                        float cmd=(float)Math.Round(value*20f)/20f;
                        if(Math.Abs(cmd-c.LastCommand)>.00001f)
                        {motion.SetLever=true;motion.LeverValue=cmd;c.LastCommand=cmd;}
                    }
                }
                else
                {
                    c.Panning |= dx*dx+dy*dy > 13f*13f;
                    if(c.Panning) {motion.PanX=x-c.LastX;motion.PanY=y-c.LastY;}
                    else if(end){motion.Tap=true;motion.Armed=c.Kind!=CabControl.Emergency||now-c.BeganAt>=.60;}
                }
            }
            c.LastX=x;c.LastY=y;
            if(end) active.Remove(id); else active[id]=c;
            return true;
        }
    }
}
