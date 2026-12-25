using UnityEngine;
namespace RailSim
{
    public sealed partial class NorthLine
    {
        // Production input gate, shared by the ordinary forward cab and working-desk view.
        public bool DirectPointer(int id,Vector2 point,TouchPhase phase,float scale)
        {
            return Page==ScreenMode.Running && IsCab &&
                cab.DirectPointer(this,eye,id,point,phase,scale);
        }
        public void ClearDeskTouches() { if (cab) cab.ClearDirectInput(); }

    }
}
